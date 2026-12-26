namespace HugoUtils.Core.Chats;

/// <summary>
/// Chat saved on this PC.
/// </summary>
/// <param name="Tool">Assistant that owns the chat.</param>
/// <param name="Id">Unique identifier of the chat.</param>
/// <param name="Title">Title, or an empty text if it has none.</param>
/// <param name="Folder">Folder where the chat was used, or an empty text.</param>
/// <param name="Updated">Last time the chat was used.</param>
/// <param name="Paths">Files and folders that belong only to this chat.</param>
public sealed record ChatSession(
    ChatTool Tool, string Id, string Title, string Folder, DateTimeOffset Updated, IReadOnlyList<string> Paths);
