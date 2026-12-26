using HugoUtils.Core.Data;

namespace HugoUtils.Core.Chats;

/// <summary>
/// Removes the deleted chats from the lists that VS Code and its extensions keep.
/// </summary>
internal static class VsCodeState
{
    /// <summary>
    /// Removes every reference to the chats.
    /// </summary>
    /// <param name="user">User folder of VS Code.</param>
    /// <param name="ids">Identifiers of the chats.</param>
    /// <exception cref="IOException">VS Code is using its data.</exception>
    public static void Clean(string user, IReadOnlySet<string> ids)
    {
        string global = Path.Combine(user, "globalStorage");
        IEnumerable<string> databases = ChatFiles.GetEntries(Path.Combine(user, "workspaceStorage"))
            .Prepend(global)
            .SelectMany(folder => ChatFiles.GetEntries(folder, "state.vscdb"));
        foreach (string path in databases)
        {
            CleanDatabase(path, ids);
        }

        IEnumerable<string> files =
        [
            .. ChatFiles.GetEntries(global, "agent-host-storage.json"),
            .. ChatFiles.GetEntries(Path.Combine(global, "openai.chatgpt"), "*.json"),
        ];
        foreach (string path in files)
        {
            if (ChatReferences.Remove(File.ReadAllText(path), ids) is { } json)
            {
                File.WriteAllText(path, json);
            }
        }
    }

    private static void CleanDatabase(string path, IReadOnlySet<string> ids)
    {
        using SqliteDatabase database = new(path);
        List<string[]> changes = [.. database.Query("SELECT key, value FROM ItemTable")
            .Select(row => (Key: row[0], Value: ChatReferences.Remove(row[1], ids)))
            .Where(change => change.Value is not null)
            .Select(change => (string[])[change.Value!, change.Key])];
        if (changes.Count == 0)
        {
            return;
        }

        database.Query("PRAGMA secure_delete = ON");
        database.RunTransaction(() => changes.ForEach(change =>
            database.Query("UPDATE ItemTable SET value = ? WHERE key = ?", change)));
    }
}
