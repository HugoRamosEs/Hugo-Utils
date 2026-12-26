using CommunityToolkit.Mvvm.ComponentModel;

namespace HugoUtils.App.ViewModels;

/// <summary>
/// Selects every chat of an assistant at once.
/// </summary>
/// <param name="name">Name of the assistant.</param>
/// <param name="items">Chats of the assistant.</param>
public sealed partial class ChatGroup(string name, IReadOnlyList<ChatItem> items) : ObservableObject
{
    /// <summary>
    /// Gets the name of the assistant and its number of chats.
    /// </summary>
    public string Title { get; } = $"{name} ({items.Count})";

    /// <summary>
    /// Gets or sets whether all the chats are selected, or null if only some of them are.
    /// </summary>
    public bool? IsSelected
    {
        get
        {
            int selected = items.Count(item => item.IsSelected);
            if (selected == items.Count)
            {
                return true;
            }

            return selected == 0 ? false : null;
        }

        set
        {
            // Clicking a partial selection sends false, which clears it.
            foreach (ChatItem item in items)
            {
                item.IsSelected = value ?? false;
            }
        }
    }

    /// <summary>
    /// Updates the state after a change in the chats.
    /// </summary>
    public void Refresh() => OnPropertyChanged(nameof(IsSelected));
}
