using System.Text.Json.Nodes;

namespace HugoUtils.Core.Chats;

/// <summary>
/// Chats of Codex. It saves a file per chat, a database and a summary inside VS Code.
/// </summary>
/// <param name="folders">Folders of the assistants.</param>
internal sealed class CodexChats(ChatFolders folders) : IChatSource
{
    // The databases of memories and logs are not here, because they do not contain chats.
    private static readonly string[] s_databases =
        ["state_*.sqlite", "thread_history_*.sqlite", "turn_metadata_*.sqlite", "goals_*.sqlite", "queue_*.sqlite"];

    private static readonly string[] s_relatedFolders =
        ["attachments", "generated_images", "thread-writer-locks", "turn-diff-snapshots"];

    /// <inheritdoc />
    public IEnumerable<ChatSession> Find() => [.. FindNames(), .. FindFiles(), .. FindThreads(), .. FindSummaries()];

    /// <inheritdoc />
    public IEnumerable<string> GetDatabases() =>
        s_databases.SelectMany(pattern => ChatFiles.GetEntries(folders.Codex, pattern));

    /// <inheritdoc />
    public IEnumerable<string> GetLogs() =>
        ((string[])["history.jsonl", "session_index.jsonl"]).SelectMany(name => ChatFiles.GetEntries(folders.Codex, name));

    private static ChatSession Create(string id, string title, string folder, DateTimeOffset updated, params string[] paths) =>
        new(ChatTool.Codex, id, ChatFiles.ToTitle(title), folder, updated, paths);

    // Names chosen by the user or by Codex. The last one of each chat is the current one.
    private IEnumerable<ChatSession> FindNames() => ChatFiles.GetEntries(folders.Codex, "session_index.jsonl")
        .SelectMany(ChatFiles.ReadEdges)
        .Reverse()
        .Where(line => ChatId.Find(ChatFiles.GetText(line, "id")) is not null)
        .Select(line => Create(
            ChatId.Find(ChatFiles.GetText(line, "id"))!,
            ChatFiles.GetText(line, "thread_name"),
            "",
            DateTimeOffset.MinValue));

    private IEnumerable<ChatSession> FindFiles()
    {
        ILookup<string, string> related = ChatFiles.GroupById(
            s_relatedFolders.Select(name => Path.Combine(folders.Codex, name)));
        IEnumerable<string> files = ((string[])["sessions", "archived_sessions"]).SelectMany(name =>
            ChatFiles.GetEntries(Path.Combine(folders.Codex, name), "rollout-*", recursive: true));

        foreach (string path in files)
        {
            if (ChatId.Find(Path.GetFileName(path)) is not { } id)
            {
                continue;
            }

            List<JsonNode> lines = ChatFiles.ReadEdges(path);
            JsonNode? start = lines.Find(line => ChatFiles.GetText(line, "type") == "session_meta");
            string title = lines
                .Where(line => ChatFiles.GetText(line, "payload", "type") == "user_message")
                .Select(line => ChatFiles.GetText(line, "payload", "message"))
                .FirstOrDefault() ?? "";

            // The chat of a subagent belongs to the chat that started it.
            string? parent = ChatId.Find(ChatFiles.GetText(
                start, "payload", "source", "subagent", "thread_spawn", "parent_thread_id"));
            yield return Create(
                parent ?? id,
                parent is null ? title : "",
                ChatFiles.GetText(start, "payload", "cwd"),
                File.GetLastWriteTimeUtc(path),
                [path, .. related[id]]);
        }
    }

    private IEnumerable<ChatSession> FindThreads() => ChatFiles.GetEntries(folders.Codex, "state_*.sqlite")
        .SelectMany(path => ChatDatabase.Read(path, "SELECT id, title, cwd, updated_at FROM threads"))
        .Where(row => ChatId.Find(row[0]) is not null)
        .Select(row => Create(ChatId.Find(row[0])!, row[1], row[2], ChatFiles.ToDate(row[3])));

    // The VS Code extension keeps its own list, even if the chat no longer exists.
    private IEnumerable<ChatSession> FindSummaries() => folders.VsCode
        .SelectMany(user => ChatFiles.GetEntries(Path.Combine(user, "globalStorage"), "state.vscdb"))
        .SelectMany(path => ChatDatabase.Read(path, "SELECT value FROM ItemTable WHERE key = 'openai.chatgpt'"))
        .Select(row => ChatFiles.Parse(row[0])?["persisted-atom-state"])
        .OfType<JsonObject>()
        .SelectMany(state => state)
        .Where(property => property.Key.StartsWith("remote-thread-summaries", StringComparison.Ordinal))
        .SelectMany(property => property.Value as JsonArray ?? [])
        .Where(summary => ChatId.Find(ChatFiles.GetText(summary, "conversationId")) is not null)
        .Select(summary => Create(
            ChatId.Find(ChatFiles.GetText(summary, "conversationId"))!,
            ChatFiles.GetText(summary, "title"),
            ChatFiles.GetText(summary, "cwd"),
            ChatFiles.ToDate(ChatFiles.GetText(summary, "updatedAt"))));
}
