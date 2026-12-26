using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace HugoUtils.App.ViewModels;

/// <summary>
/// File or video in a list of conversions.
/// </summary>
/// <param name="key">Path or identifier of the source.</param>
/// <param name="title">Name shown to the user.</param>
/// <param name="remove">Action that removes the item from its list.</param>
public sealed partial class WorkItem(string key, string title, Action<WorkItem> remove) : ObservableObject
{
    /// <summary>
    /// Gets the path or identifier of the source.
    /// </summary>
    public string Key { get; } = key;

    /// <summary>
    /// Gets the name shown to the user.
    /// </summary>
    public string Title { get; } = title;

    /// <summary>
    /// Gets or sets the state of the conversion.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsRunning), nameof(CanRemove), nameof(Glyph))]
    [NotifyCanExecuteChangedFor(nameof(RemoveCommand))]
    public partial WorkState State { get; set; }

    /// <summary>
    /// Gets or sets the progress from 0 to 100.
    /// </summary>
    [ObservableProperty]
    public partial double Progress { get; set; }

    /// <summary>
    /// Gets or sets the result or the error.
    /// </summary>
    [ObservableProperty]
    public partial string Detail { get; set; } = "";

    /// <summary>
    /// Gets whether the conversion is in progress.
    /// </summary>
    public bool IsRunning => State == WorkState.Running;

    /// <summary>
    /// Gets whether the item can be removed from the list.
    /// </summary>
    public bool CanRemove => !IsRunning;

    /// <summary>
    /// Gets the icon of the state.
    /// </summary>
    public string Glyph => State switch
    {
        WorkState.Running => "\uE895",
        WorkState.Done => "\uE73E",
        WorkState.Failed => "\uE783",
        _ => "\uE823",
    };

    [RelayCommand(CanExecute = nameof(CanRemove))]
    private void Remove() => remove(this);
}
