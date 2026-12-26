using HugoUtils.App.ViewModels;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace HugoUtils.App.Views;

/// <summary>
/// Page that saves the audio of YouTube videos.
/// </summary>
public sealed partial class AudioPage : Page
{
    /// <summary>
    /// Initializes the page.
    /// </summary>
    public AudioPage() => InitializeComponent();

    /// <summary>
    /// Gets the view model.
    /// </summary>
    public AudioViewModel ViewModel { get; } = App.GetService<AudioViewModel>();

    private void OnLinkKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter && ViewModel.SearchCommand.CanExecute(null))
        {
            ViewModel.SearchCommand.Execute(null);
            e.Handled = true;
        }
    }
}
