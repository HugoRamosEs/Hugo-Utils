using HugoUtils.App.Services;
using HugoUtils.App.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace HugoUtils.App.Views;

/// <summary>
/// Page that deletes the chats of the AI assistants.
/// </summary>
public sealed partial class ChatsPage : Page
{
    private readonly IWindowService _windows = App.GetService<IWindowService>();

    /// <summary>
    /// Initializes the page and searches the chats every time it opens.
    /// </summary>
    public ChatsPage()
    {
        InitializeComponent();
        Loaded += (_, _) => ViewModel.FindCommand.Execute(null);
    }

    /// <summary>
    /// Gets the view model.
    /// </summary>
    public ChatsViewModel ViewModel { get; } = App.GetService<ChatsViewModel>();

    private void OnSystemClick(object sender, RoutedEventArgs e) => _windows.Show(AppPage.System);

    private async void OnDeleteClick(object sender, RoutedEventArgs e)
    {
        ILocalizer localizer = App.GetService<ILocalizer>();
        if (ViewModel.CheckRunningApps() && await Dialogs.ConfirmAsync(
            this,
            localizer.Format("ChatsConfirmTitle", ViewModel.SelectedCount),
            localizer.GetString("ChatsConfirmText"),
            localizer.GetString("ChatsConfirmAccept")))
        {
            await ViewModel.DeleteAsync();
        }
    }
}
