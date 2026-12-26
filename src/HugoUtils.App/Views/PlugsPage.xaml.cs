using HugoUtils.App.Services;
using HugoUtils.App.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace HugoUtils.App.Views;

/// <summary>
/// Page that controls the smart plugs.
/// </summary>
public sealed partial class PlugsPage : Page
{
    private readonly ILocalizer _localizer = App.GetService<ILocalizer>();

    /// <summary>
    /// Initializes the page.
    /// </summary>
    public PlugsPage()
    {
        InitializeComponent();
        Loaded += async (_, _) => await ViewModel.RefreshAsync();
    }

    /// <summary>
    /// Gets the view model.
    /// </summary>
    public PlugsViewModel ViewModel { get; } = App.GetService<PlugsViewModel>();

    // The switch also moves when the app reads the state, so act only if they differ.
    private void OnToggled(object sender, RoutedEventArgs e)
    {
        if (sender is ToggleSwitch { Tag: PlugItem plug } toggle && toggle.IsOn != plug.IsOn)
        {
            ViewModel.IsMessageOpen = false;
            plug.ToggleCommand.Execute(null);
        }
    }

    private async void OnRenameClick(object sender, RoutedEventArgs e)
    {
        PlugItem plug = (PlugItem)((FrameworkElement)sender).Tag;
        TextBox name = new() { Text = plug.Name, MaxLength = 60 };
        name.SelectAll();
        if (await ConfirmAsync("PlugRenameTitle", "PlugRenameAccept", name))
        {
            plug.Rename(name.Text);
        }
    }

    private async void OnRemoveClick(object sender, RoutedEventArgs e)
    {
        PlugItem plug = (PlugItem)((FrameworkElement)sender).Tag;
        if (await ConfirmAsync("PlugRemoveTitle", "PlugRemoveAccept", _localizer.Format("PlugRemoveText", plug.Name)))
        {
            ViewModel.Remove(plug);
        }
    }

    private async Task<bool> ConfirmAsync(string titleKey, string acceptKey, object content) =>
        await Dialogs.ConfirmAsync(this, _localizer.GetString(titleKey), content, _localizer.GetString(acceptKey));
}
