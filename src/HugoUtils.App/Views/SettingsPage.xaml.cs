using HugoUtils.App.Services;
using HugoUtils.App.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace HugoUtils.App.Views;

/// <summary>
/// Page with the preferences.
/// </summary>
public sealed partial class SettingsPage : Page
{
    /// <summary>
    /// Initializes the page.
    /// </summary>
    public SettingsPage() => InitializeComponent();

    /// <summary>
    /// Gets the view model.
    /// </summary>
    public SettingsViewModel ViewModel { get; } = App.GetService<SettingsViewModel>();

    /// <summary>
    /// Gets the view model of the updates.
    /// </summary>
    public UpdateViewModel Update { get; } = App.GetService<UpdateViewModel>();

    /// <inheritdoc />
    protected override void OnNavigatedTo(NavigationEventArgs e) => ViewModel.RefreshStartup();

    private async void OnResetClick(object sender, RoutedEventArgs e)
    {
        ILocalizer localizer = App.GetService<ILocalizer>();
        if (await Dialogs.ConfirmAsync(
            this, localizer.GetString("ResetTitle"), localizer.GetString("ResetText"), localizer.GetString("ResetAccept")))
        {
            ViewModel.Reset();
        }
    }

    private async void OnUninstallClick(object sender, RoutedEventArgs e)
    {
        ILocalizer localizer = App.GetService<ILocalizer>();
        if (await Dialogs.ConfirmAsync(
            this, localizer.GetString("UninstallTitle"), localizer.GetString("UninstallText"), localizer.GetString("UninstallAccept")))
        {
            ViewModel.Uninstall();
        }
    }
}
