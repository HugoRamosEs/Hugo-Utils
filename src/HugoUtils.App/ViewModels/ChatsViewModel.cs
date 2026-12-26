using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using HugoUtils.App.Services;
using HugoUtils.Core.Chats;

namespace HugoUtils.App.ViewModels;

/// <summary>
/// Finds the chats of the AI assistants and deletes the selected ones.
/// </summary>
/// <param name="cleaner">Service that finds and deletes the chats.</param>
/// <param name="localizer">Translated texts.</param>
public sealed partial class ChatsViewModel(IChatCleaner cleaner, ILocalizer localizer) : PageViewModel(localizer)
{
    /// <summary>
    /// Gets the saved chats, from the most recent to the oldest.
    /// </summary>
    public ObservableCollection<ChatItem> Items { get; } = [];

    /// <summary>
    /// Gets the assistants that have chats.
    /// </summary>
    public ObservableCollection<ChatGroup> Groups { get; } = [];

    /// <summary>
    /// Gets the number of selected chats.
    /// </summary>
    public int SelectedCount => Items.Count(item => item.IsSelected);

    /// <summary>
    /// Gets the text of the button that deletes the selection.
    /// </summary>
    public string DeleteText => Localizer.Format("ChatsDelete", SelectedCount);

    /// <summary>
    /// Gets whether the selection can be deleted.
    /// </summary>
    public bool CanDelete => IsIdle && SelectedCount > 0;

    /// <summary>
    /// Gets whether the search has finished without finding any chat.
    /// </summary>
    public bool IsEmpty => IsIdle && Items.Count == 0;

    /// <summary>
    /// Checks that no open application can write the deleted chats again.
    /// </summary>
    /// <returns>Whether the chats can be deleted now.</returns>
    public bool CheckRunningApps()
    {
        IReadOnlyList<string> names = cleaner.GetRunningApps();
        if (names.Count > 0)
        {
            ShowError(Localizer.Format("ChatsClose", string.Join(", ", names)));
        }

        return names.Count == 0;
    }

    /// <summary>
    /// Deletes the selected chats.
    /// </summary>
    /// <returns>Task that ends when the chats are deleted.</returns>
    public async Task DeleteAsync()
    {
        await RunAsync(async () =>
        {
            List<ChatSession> selected = [.. Items.Where(item => item.IsSelected).Select(item => item.Chat)];
            int deleted = await cleaner.DeleteAsync(selected);
            await LoadAsync();
            if (deleted == selected.Count)
            {
                ShowSuccess(Localizer.Format("ChatsDeleted", deleted));
            }
            else
            {
                ShowError(Localizer.Format("ChatsPartial", deleted, selected.Count));
            }
        });
        RefreshSelection();
    }

    [RelayCommand]
    private async Task FindAsync()
    {
        await RunAsync(LoadAsync);
        RefreshSelection();
    }

    // The chats that the user wanted to keep are still not selected after searching again.
    private async Task LoadAsync()
    {
        HashSet<string> kept = [.. Items.Where(item => !item.IsSelected).Select(item => item.Chat.Id)];
        IReadOnlyList<ChatSession> chats = await cleaner.FindAsync();
        Items.Clear();
        Groups.Clear();
        foreach (ChatSession chat in chats)
        {
            Items.Add(new ChatItem(chat, Localizer.GetString("ChatsUntitled"), RefreshSelection)
            {
                IsSelected = !kept.Contains(chat.Id),
            });
        }

        foreach (IGrouping<ChatTool, ChatItem> group in Items.GroupBy(item => item.Chat.Tool).OrderBy(group => group.Key))
        {
            Groups.Add(new ChatGroup(group.Key.ToString(), [.. group]));
        }
    }

    private void RefreshSelection()
    {
        foreach (ChatGroup group in Groups)
        {
            group.Refresh();
        }

        OnPropertyChanged(nameof(SelectedCount));
        OnPropertyChanged(nameof(DeleteText));
        OnPropertyChanged(nameof(CanDelete));
        OnPropertyChanged(nameof(IsEmpty));
    }
}
