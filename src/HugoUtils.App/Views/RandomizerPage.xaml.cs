using HugoUtils.App.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace HugoUtils.App.Views;

/// <summary>
/// Page that chooses an option at random.
/// </summary>
public sealed partial class RandomizerPage : Page
{
    /// <summary>
    /// Initializes the page.
    /// </summary>
    public RandomizerPage()
    {
        InitializeComponent();
        ViewModel.Options.CollectionChanged += (_, _) => Wheel.Show(ViewModel.GetTexts());
        Wheel.Show(ViewModel.GetTexts());
    }

    /// <summary>
    /// Gets the view model.
    /// </summary>
    public RandomizerViewModel ViewModel { get; } = App.GetService<RandomizerViewModel>();

    private async void OnPickClick(object sender, RoutedEventArgs e)
    {
        int winner = ViewModel.Pick();
        await Wheel.SpinAsync(ViewModel.GetTexts(), winner);
        ViewModel.ShowResult(winner);
    }

    private void OnInputKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter && ViewModel.AddCommand.CanExecute(null))
        {
            ViewModel.AddCommand.Execute(null);
            e.Handled = true;
        }
    }
}
