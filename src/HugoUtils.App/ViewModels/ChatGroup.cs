using CommunityToolkit.Mvvm.ComponentModel;

namespace HugoUtils.App.ViewModels;

/// <summary>
/// Selects every chat of an assistant at once.
/// </summary>
/// <param name="name">Name of the assistant.</param>
/// <param name="items">Chats of the assistant.</param>
public sealed partial class ChatGroup(string name, IReadOnlyList<ChatItem> items) : ObservableObject
{
    private bool _isUpdating;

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
            // The check box returns every state it receives. Null is a partial selection, never a click.
            if (_isUpdating || value is not { } isSelected)
            {
                return;
            }

            _isUpdating = true;
            foreach (ChatItem item in items)
            {
                item.IsSelected = isSelected;
            }

            _isUpdating = false;
            Refresh();
        }
    }

    /// <summary>
    /// Updates the state after a change in the chats.
    /// </summary>
    public void Refresh()
    {
        // While its chats change one by one, the group would look partially selected.
        if (!_isUpdating)
        {
            OnPropertyChanged(nameof(IsSelected));
        }
    }
}
