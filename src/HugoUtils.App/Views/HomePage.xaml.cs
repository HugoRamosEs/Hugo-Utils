using HugoUtils.App.Services;
using HugoUtils.App.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace HugoUtils.App.Views;

/// <summary>
/// Start page with the active tools and a shortcut to each one.
/// </summary>
public sealed partial class HomePage : Page
{
    private readonly IWindowService _windows = App.GetService<IWindowService>();

    /// <summary>
    /// Initializes the page.
    /// </summary>
    public HomePage()
    {
        InitializeComponent();
        CountdownTimer.Attach(this, Shutdown);

        ILocalizer localizer = App.GetService<ILocalizer>();
        Cards.ItemsSource = new List<HomeCard>
        {
            CreateCard(AppPage.Shutdown),
            CreateCard(AppPage.NoIdle),
            CreateCard(AppPage.Plugs),
            CreateCard(AppPage.System),
            CreateCard(AppPage.Randomizer),
        };

        HomeCard CreateCard(AppPage page) =>
            new(page, localizer.GetString($"Nav{page}/Content"), localizer.GetString($"Card{page}"), (Style)Application.Current.Resources[$"{page}Icon"]);
    }

    /// <summary>
    /// Gets the state of the shutdown timer.
    /// </summary>
    public ShutdownViewModel Shutdown { get; } = App.GetService<ShutdownViewModel>();

    /// <summary>
    /// Gets the state of No Idle.
    /// </summary>
    public NoIdleViewModel NoIdle { get; } = App.GetService<NoIdleViewModel>();

    /// <summary>
    /// Gets the state of the updates.
    /// </summary>
    public UpdateViewModel Update { get; } = App.GetService<UpdateViewModel>();

    private void OnCardClick(object sender, RoutedEventArgs e) =>
        _windows.Show((AppPage)((Button)sender).Tag);
}
