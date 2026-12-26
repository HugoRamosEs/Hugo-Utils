using System.Text.Json.Nodes;

namespace HugoUtils.Core.Chats;

/// <summary>
/// Chats of Claude Code. It saves a file per chat inside the folder of its project.
/// </summary>
/// <param name="folders">Folders of the assistants.</param>
internal sealed class ClaudeChats(ChatFolders folders) : IChatSource
{
    // The "memory" folder of each project is not here, because it does not belong to a chat.
    private static readonly string[] s_relatedFolders =
        ["file-history", "session-env", "uploads", "todos", "tasks", "debug"];

    /// <inheritdoc />
    public IEnumerable<ChatSession> Find()
    {
        List<string> projects = [.. ChatFiles.GetEntries(Path.Combine(folders.Claude, "projects")).Where(Directory.Exists)];
        ILookup<string, string> related = ChatFiles.GroupById(
        [
            .. projects,
            .. s_relatedFolders.Select(name => Path.Combine(folders.Claude, name)),
            .. folders.VsCode.Select(user =>
                Path.Combine(user, "globalStorage", "anthropic.claude-code", "session-permission-modes")),
        ]);

        return projects
            .SelectMany(project => ChatFiles.GetEntries(project, "*.jsonl"))
            .Where(path => Guid.TryParse(Path.GetFileNameWithoutExtension(path), out _))
            .Select(path =>
            {
                string id = ChatId.Find(path)!;
                List<JsonNode> lines = ChatFiles.ReadEdges(path);
                return new ChatSession(
                    ChatTool.Claude,
                    id,
                    GetTitle(lines),
                    lines.Select(line => ChatFiles.GetText(line, "cwd")).FirstOrDefault(cwd => cwd.Length > 0) ?? "",
                    File.GetLastWriteTimeUtc(path),
                    [.. related[id]]);
            });
    }

    /// <inheritdoc />
    public IEnumerable<string> GetDatabases() => [];

    /// <inheritdoc />
    public IEnumerable<string> GetLogs() => ChatFiles.GetEntries(folders.Claude, "history.jsonl");

    // The name chosen by the user wins over the automatic one, and the last one is the current one.
    private static string GetTitle(List<JsonNode> lines)
    {
        foreach (string name in (string[])["customTitle", "aiTitle", "summary"])
        {
            if (lines.Select(line => ChatFiles.GetText(line, name)).LastOrDefault(text => text.Length > 0) is { } title)
            {
                return ChatFiles.ToTitle(title);
            }
        }

        return lines
            .Where(line => ChatFiles.GetText(line, "type") == "user" && ChatFiles.GetText(line, "isMeta") != "true")
            .Select(line => ChatFiles.ToTitle(GetMessage(line["message"]?["content"])))
            .FirstOrDefault(title => title.Length > 0) ?? "";
    }

    private static string GetMessage(JsonNode? content) => content is JsonArray parts
        ? parts.Select(part => ChatFiles.GetText(part, "text")).FirstOrDefault(text => text.Length > 0) ?? ""
        : (content as JsonValue)?.ToString() ?? "";
}
