using HugoUtils.App.Services;
using HugoUtils.App.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace HugoUtils.App.Views;

/// <summary>
/// Page with the Windows maintenance operations.
/// </summary>
public sealed partial class SystemPage : Page
{
    private readonly IWindowService _windows = App.GetService<IWindowService>();

    /// <summary>
    /// Initializes the page.
    /// </summary>
    public SystemPage() => InitializeComponent();

    /// <summary>
    /// Gets the view model.
    /// </summary>
    public SystemViewModel ViewModel { get; } = App.GetService<SystemViewModel>();

    private void OnChatsClick(object sender, RoutedEventArgs e) => _windows.Show(AppPage.Chats);
}
