namespace HugoUtils.Core.Chats;

/// <summary>
/// Finds and deletes the chats that the AI assistants save on this PC.
/// </summary>
public interface IChatCleaner
{
    /// <summary>
    /// Gets the open applications that would write the deleted chats again.
    /// </summary>
    /// <returns>Names of the applications that must be closed first.</returns>
    IReadOnlyList<string> GetRunningApps();

    /// <summary>
    /// Finds the saved chats.
    /// </summary>
    /// <param name="cancellationToken">Token that cancels the search.</param>
    /// <returns>Chats, from the most recent to the oldest.</returns>
    Task<IReadOnlyList<ChatSession>> FindAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes chats and every reference to them, so they no longer appear in VS Code.
    /// </summary>
    /// <param name="chats">Chats to delete.</param>
    /// <param name="cancellationToken">Token that stops the deletion before the next chat.</param>
    /// <returns>Number of deleted chats.</returns>
    Task<int> DeleteAsync(IReadOnlyCollection<ChatSession> chats, CancellationToken cancellationToken = default);
}
