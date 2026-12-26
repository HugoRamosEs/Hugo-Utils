using System.Collections.ObjectModel;
using System.Security.Cryptography;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace HugoUtils.App.ViewModels;

/// <summary>
/// Chooses one option at random.
/// </summary>
public sealed partial class RandomizerViewModel : ObservableObject
{
    /// <summary>
    /// Initializes the page.
    /// </summary>
    public RandomizerViewModel()
    {
        Options.CollectionChanged += (_, _) =>
        {
            Result = "";
            OnPropertyChanged(nameof(HasOptions));
            OnPropertyChanged(nameof(CanPick));
            ClearCommand.NotifyCanExecuteChanged();
        };
    }

    /// <summary>
    /// Gets the options to choose from.
    /// </summary>
    public ObservableCollection<RandomizerOption> Options { get; } = [];

    /// <summary>
    /// Gets or sets the option being written.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddCommand))]
    public partial string NewOption { get; set; } = "";

    /// <summary>
    /// Gets or sets the chosen option.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasResult))]
    public partial string Result { get; set; } = "";

    /// <summary>
    /// Gets or sets whether the roulette is moving. The options cannot change meanwhile.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanPick))]
    [NotifyCanExecuteChangedFor(nameof(AddCommand), nameof(ClearCommand))]
    public partial bool IsSpinning { get; set; }

    /// <summary>
    /// Gets whether there are options.
    /// </summary>
    public bool HasOptions => Options.Count > 0;

    /// <summary>
    /// Gets whether an option was chosen.
    /// </summary>
    public bool HasResult => Result.Length > 0;

    /// <summary>
    /// Gets whether an option can be chosen.
    /// </summary>
    public bool CanPick => HasOptions && !IsSpinning;

    private bool CanAdd => !string.IsNullOrWhiteSpace(NewOption) && !IsSpinning;

    /// <summary>
    /// Gets the texts of the options.
    /// </summary>
    /// <returns>Texts in the same order as the options.</returns>
    public IReadOnlyList<string> GetTexts() => [.. Options.Select(option => option.Text)];

    /// <summary>
    /// Chooses an option. The result stays hidden until the roulette stops.
    /// </summary>
    /// <returns>Position of the chosen option.</returns>
    public int Pick()
    {
        Result = "";
        IsSpinning = true;
        return RandomNumberGenerator.GetInt32(Options.Count);
    }

    /// <summary>
    /// Shows the chosen option.
    /// </summary>
    /// <param name="winner">Position of the chosen option.</param>
    public void ShowResult(int winner)
    {
        IsSpinning = false;
        Result = Options[winner].Text;
    }

    [RelayCommand(CanExecute = nameof(CanAdd))]
    private void Add()
    {
        Options.Add(new RandomizerOption(NewOption.Trim(), Remove));
        NewOption = "";
    }

    [RelayCommand(CanExecute = nameof(CanPick))]
    private void Clear() => Options.Clear();

    private void Remove(RandomizerOption option)
    {
        if (!IsSpinning)
        {
            Options.Remove(option);
        }
    }
}
