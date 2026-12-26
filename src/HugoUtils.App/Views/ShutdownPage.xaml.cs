using HugoUtils.App.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace HugoUtils.App.Views;

/// <summary>
/// Page that schedules the PC shutdown.
/// </summary>
public sealed partial class ShutdownPage : Page
{
    /// <summary>
    /// Initializes the page.
    /// </summary>
    public ShutdownPage()
    {
        InitializeComponent();
        CountdownTimer.Attach(this, ViewModel);
    }

    /// <summary>
    /// Gets the view model.
    /// </summary>
    public ShutdownViewModel ViewModel { get; } = App.GetService<ShutdownViewModel>();
}
