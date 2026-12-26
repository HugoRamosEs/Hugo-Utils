namespace HugoUtils.Core.Chats;

/// <summary>
/// Knows where an assistant saves its chats.
/// </summary>
internal interface IChatSource
{
    /// <summary>
    /// Finds the chats of the assistant.
    /// </summary>
    /// <returns>Saved chats.</returns>
    IEnumerable<ChatSession> Find();

    /// <summary>
    /// Gets the databases that mention the chats.
    /// </summary>
    /// <returns>Paths of the existing databases.</returns>
    IEnumerable<string> GetDatabases();

    /// <summary>
    /// Gets the text files with a JSON object per line that mention the chats.
    /// </summary>
    /// <returns>Paths of the existing files.</returns>
    IEnumerable<string> GetLogs();
}
