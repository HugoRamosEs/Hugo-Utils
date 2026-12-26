using System.Text.Json.Nodes;

namespace HugoUtils.Core.Chats;

/// <summary>
/// Chats of GitHub Copilot in VS Code and in the command line. The sessions of its desktop app are not included,
/// because each one is linked to a folder with code.
/// </summary>
/// <param name="folders">Folders of the assistants.</param>
internal sealed class CopilotChats(ChatFolders folders) : IChatSource
{
    private const string IndexQuery = "SELECT value FROM ItemTable WHERE key = 'chat.ChatSessionStore.index'";

    // The memories of Copilot are not here, because they do not belong to a chat.
    private static readonly string[] s_relatedFolders =
    [
        "chatEditingSessions",
        Path.Combine("GitHub.copilot-chat", "transcripts"),
        Path.Combine("GitHub.copilot-chat", "debug-logs"),
        Path.Combine("GitHub.copilot-chat", "chat-session-resources"),
    ];

    /// <inheritdoc />
    public IEnumerable<ChatSession> Find() =>
        [.. folders.VsCode.SelectMany(FindVsCode), .. FindCommandLine()];

    /// <inheritdoc />
    public IEnumerable<string> GetDatabases() =>
    [
        .. ChatFiles.GetEntries(folders.Copilot, "session-store.db"),
        .. folders.VsCode.SelectMany(user => ChatFiles.GetEntries(Path.Combine(user, "globalStorage"), "agent-host.db")),
        .. folders.VsCode.SelectMany(user =>
            ChatFiles.GetEntries(Path.Combine(user, "globalStorage", "github.copilot-chat"), "session-store.db")),
    ];

    /// <inheritdoc />
    public IEnumerable<string> GetLogs() => [];

    private static ChatSession Create(string id, string title, string folder, DateTimeOffset updated, params string[] paths) =>
        new(ChatTool.Copilot, id, ChatFiles.ToTitle(title), folder, updated, paths);

    private static IEnumerable<ChatSession> FindVsCode(string user)
    {
        string global = Path.Combine(user, "globalStorage");
        IEnumerable<ChatSession> withoutFolder =
            FindVsCode(global, Path.Combine(global, "emptyWindowChatSessions"), workspace: "");
        return withoutFolder.Concat(ChatFiles.GetEntries(Path.Combine(user, "workspaceStorage"))
            .Where(Directory.Exists)
            .SelectMany(storage => FindVsCode(storage, Path.Combine(storage, "chatSessions"), GetWorkspace(storage))));
    }

    private static IEnumerable<ChatSession> FindVsCode(string storage, string chats, string workspace)
    {
        ILookup<string, string> files = ChatFiles.GroupById(chats);
        if (files.Count == 0)
        {
            return [];
        }

        JsonNode? index = ChatDatabase.Read(Path.Combine(storage, "state.vscdb"), IndexQuery)
            .Select(row => ChatFiles.Parse(row[0])?["entries"])
            .FirstOrDefault();
        ILookup<string, string> related = ChatFiles.GroupById(
            s_relatedFolders.Select(name => Path.Combine(storage, name)));
        return files.Select(chat => Create(
            chat.Key,
            ChatFiles.GetText(index, chat.Key, "title"),
            workspace,
            chat.Max(File.GetLastWriteTimeUtc),
            [.. chat, .. related[chat.Key]]));
    }

    private static string GetWorkspace(string storage)
    {
        string path = Path.Combine(storage, "workspace.json");
        string folder = File.Exists(path)
            ? ChatFiles.GetText(ChatFiles.Parse(File.ReadAllText(path)), "folder")
            : "";
        return Uri.TryCreate(Uri.UnescapeDataString(folder), UriKind.Absolute, out Uri? uri) && uri.IsFile
            ? uri.LocalPath
            : "";
    }

    private static string GetYamlValue(string path, string name)
    {
        string prefix = name + ": ";
        return File.Exists(path)
            ? File.ReadLines(path).FirstOrDefault(line => line.StartsWith(prefix, StringComparison.Ordinal))?[prefix.Length..]
                .Trim('"', '\'', ' ') ?? ""
            : "";
    }

    private IEnumerable<ChatSession> FindCommandLine()
    {
        string sessions = Path.Combine(folders.Copilot, "session-state");
        ILookup<string, string> locks = ChatFiles.GroupById(Path.Combine(sessions, ".session-operation-locks"));
        return ChatFiles.GroupById(sessions).Select(chat =>
        {
            string information = Path.Combine(chat.First(), "workspace.yaml");
            string name = GetYamlValue(information, "name");
            return Create(
                chat.Key,
                name.Length > 0 ? name : GetYamlValue(information, "summary"),
                GetYamlValue(information, "cwd"),
                chat.Max(File.GetLastWriteTimeUtc),
                [.. chat, .. locks[chat.Key]]);
        });
    }
}
