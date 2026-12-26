using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using HugoUtils.Core.Chats;

namespace HugoUtils.App.ViewModels;

/// <summary>
/// Saved chat that the user can select.
/// </summary>
/// <param name="chat">Saved chat.</param>
/// <param name="untitled">Title of the chats without one.</param>
/// <param name="onSelectionChanged">Action that runs when the user changes the selection.</param>
public sealed partial class ChatItem(ChatSession chat, string untitled, Action onSelectionChanged) : ObservableObject
{
    /// <summary>
    /// Gets the saved chat.
    /// </summary>
    public ChatSession Chat { get; } = chat;

    /// <summary>
    /// Gets the title.
    /// </summary>
    public string Title { get; } = chat.Title.Length > 0 ? chat.Title : untitled;

    /// <summary>
    /// Gets the assistant, the folder and the date.
    /// </summary>
    public string Detail { get; } = string.Join(" · ", ((string[])
    [
        chat.Tool.ToString(),
        Path.GetFileName(Path.TrimEndingDirectorySeparator(chat.Folder)),
        chat.Updated > DateTimeOffset.MinValue ? chat.Updated.LocalDateTime.ToString("g", CultureInfo.CurrentCulture) : "",
    ]).Where(text => text.Length > 0));

    /// <summary>
    /// Gets or sets whether the chat will be deleted.
    /// </summary>
    [ObservableProperty]
    public partial bool IsSelected { get; set; } = true;

    partial void OnIsSelectedChanged(bool value) => onSelectionChanged();
}
