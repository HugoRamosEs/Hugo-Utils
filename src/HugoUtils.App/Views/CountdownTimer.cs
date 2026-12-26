using HugoUtils.App.ViewModels;
using Microsoft.UI.Xaml;

namespace HugoUtils.App.Views;

/// <summary>
/// Updates the shutdown countdown every second while a page is visible.
/// </summary>
internal static class CountdownTimer
{
    /// <summary>
    /// Connects the timer with a page.
    /// </summary>
    /// <param name="page">Page that shows the countdown.</param>
    /// <param name="viewModel">View model with the countdown.</param>
    public static void Attach(FrameworkElement page, ShutdownViewModel viewModel)
    {
        DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(1) };
        timer.Tick += (_, _) => viewModel.Refresh();
        page.Loaded += (_, _) =>
        {
            viewModel.Refresh();
            timer.Start();
        };
        page.Unloaded += (_, _) => timer.Stop();
    }
}
