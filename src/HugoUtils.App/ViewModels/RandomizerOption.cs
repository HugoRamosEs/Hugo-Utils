using CommunityToolkit.Mvvm.Input;

namespace HugoUtils.App.ViewModels;

/// <summary>
/// Option of the random choice.
/// </summary>
/// <param name="text">Text of the option.</param>
/// <param name="remove">Action that removes the option.</param>
public sealed partial class RandomizerOption(string text, Action<RandomizerOption> remove)
{
    /// <summary>
    /// Gets the text of the option.
    /// </summary>
    public string Text { get; } = text;

    [RelayCommand]
    private void Remove() => remove(this);
}
