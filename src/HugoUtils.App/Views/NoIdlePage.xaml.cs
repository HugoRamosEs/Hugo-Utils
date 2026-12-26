using HugoUtils.App.ViewModels;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace HugoUtils.App.Views;

/// <summary>
/// Page that keeps the PC active.
/// </summary>
public sealed partial class NoIdlePage : Page
{
    /// <summary>
    /// Initializes the page.
    /// </summary>
    public NoIdlePage() => InitializeComponent();

    /// <summary>
    /// Gets the view model.
    /// </summary>
    public NoIdleViewModel ViewModel { get; } = App.GetService<NoIdleViewModel>();

    /// <inheritdoc />
    protected override void OnNavigatedTo(NavigationEventArgs e) => ViewModel.RefreshScreens();
}
