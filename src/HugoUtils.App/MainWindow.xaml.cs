using HugoUtils.App.Interop;
using HugoUtils.App.Services;
using HugoUtils.App.Views;
using HugoUtils.Core.Settings;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;
using Windows.Graphics;

namespace HugoUtils.App;

/// <summary>
/// Main window, with the navigation menu and the current page.
/// </summary>
public sealed partial class MainWindow : Window
{
    private const int InitialWidth = 1160;
    private const int InitialHeight = 760;
    private const int MinimumWidth = 560;
    private const int MinimumHeight = 480;
    private const double DefaultDpi = 96;

    private static readonly Dictionary<AppPage, Type> s_pages = new()
    {
        [AppPage.Home] = typeof(HomePage),
        [AppPage.Shutdown] = typeof(ShutdownPage),
        [AppPage.NoIdle] = typeof(NoIdlePage),
        [AppPage.Randomizer] = typeof(RandomizerPage),
        [AppPage.System] = typeof(SystemPage),
        [AppPage.Chats] = typeof(ChatsPage),
        [AppPage.Plugs] = typeof(PlugsPage),
        [AppPage.Settings] = typeof(SettingsPage),
    };

    private AppPage? _current;

    /// <summary>
    /// Initializes the window.
    /// </summary>
    public MainWindow()
    {
        InitializeComponent();
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        AppTitleBar.Subtitle = AppPaths.Version.ToString();
        AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;
        AppWindow.SetIcon(AppPaths.Asset("AppIcon.ico"));
        AppWindow.Closing += OnClosing;
    }

    /// <summary>
    /// Converts the theme preference to its XAML value.
    /// </summary>
    /// <param name="theme">Theme preference.</param>
    /// <returns>XAML theme.</returns>
    public static ElementTheme ToElementTheme(AppTheme theme) => theme switch
    {
        AppTheme.Light => ElementTheme.Light,
        AppTheme.Dark => ElementTheme.Dark,
        _ => ElementTheme.Default,
    };

    /// <summary>
    /// Applies a theme to the content and to the window buttons.
    /// </summary>
    /// <param name="theme">Theme preference.</param>
    public void ApplyTheme(AppTheme theme)
    {
        Root.RequestedTheme = ToElementTheme(theme);
        UpdateTitleBarTheme();
    }

    /// <summary>
    /// Shows a page and selects it in the menu.
    /// </summary>
    /// <param name="page">Page to show.</param>
    public void Navigate(AppPage page)
    {
        if (page != _current)
        {
            // Windows Settings slides the inner pages from the right.
            ContentFrame.Navigate(s_pages[page], null, page == GetSection(page)
                ? new EntranceNavigationTransitionInfo()
                : new SlideNavigationTransitionInfo { Effect = SlideNavigationTransitionEffect.FromRight });
        }
    }

    /// <summary>
    /// Centers the window with its initial size.
    /// </summary>
    public void ResetPosition()
    {
        // The window size uses physical pixels, so it depends on the screen scale.
        double scale = NativeMethods.GetDpiForWindow(Win32Interop.GetWindowFromWindowId(AppWindow.Id)) / DefaultDpi;
        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.PreferredMinimumWidth = (int)(MinimumWidth * scale);
            presenter.PreferredMinimumHeight = (int)(MinimumHeight * scale);
            if (presenter.State != OverlappedPresenterState.Restored)
            {
                presenter.Restore();
            }
        }

        RectInt32 area = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Nearest).WorkArea;
        int width = Math.Min((int)(InitialWidth * scale), area.Width);
        int height = Math.Min((int)(InitialHeight * scale), area.Height);
        AppWindow.MoveAndResize(new RectInt32(
            area.X + ((area.Width - width) / 2), area.Y + ((area.Height - height) / 2), width, height));
    }

    /// <summary>
    /// Hides the window and leaves the app in the tray.
    /// </summary>
    public void HideToTray()
    {
        // WinUI does not free all the memory of a closed window, so the same one is used again without its page.
        AppWindow.Hide();
        Navigation.SelectedItem = null;
        ContentFrame.Content = null;
        _current = null;
    }

    private static bool IsMinimal(NavigationViewDisplayMode mode) => mode == NavigationViewDisplayMode.Minimal;

    // The chats are an inner page of System, so they have no entry in the menu.
    private static AppPage GetSection(AppPage page) => page == AppPage.Chats ? AppPage.System : page;

    private static bool TryGetPage(object? item, out AppPage page) =>
        Enum.TryParse((item as NavigationViewItem)?.Tag as string, out page);

    private void OnClosing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        args.Cancel = true;
        HideToTray();
    }

    private void UpdateTitleBarTheme() => AppWindow.TitleBar.PreferredTheme =
        Root.ActualTheme == ElementTheme.Dark ? TitleBarTheme.Dark : TitleBarTheme.Light;

    private void OnActualThemeChanged(FrameworkElement sender, object args) => UpdateTitleBarTheme();

    private void OnPaneToggleRequested(TitleBar sender, object args) => Navigation.IsPaneOpen = !Navigation.IsPaneOpen;

    // Assistive technology selects an item without invoking it.
    private void OnSelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (TryGetPage(args.SelectedItemContainer, out AppPage page) && (_current is not { } current || GetSection(current) != page))
        {
            Navigate(page);
        }
    }

    // Clicking the selected item does not change the selection, but it returns from an inner page.
    private void OnItemInvoked(NavigationView sender, NavigationViewItemInvokedEventArgs args)
    {
        if (TryGetPage(args.InvokedItemContainer, out AppPage page))
        {
            Navigate(page);
        }
    }

    private void OnNavigated(object sender, NavigationEventArgs e)
    {
        // A window that opens again starts without history.
        if (_current is null)
        {
            ContentFrame.BackStack.Clear();
        }

        AppPage page = s_pages.First(pair => pair.Value == e.SourcePageType).Key;
        _current = page;
        AppTitleBar.IsBackButtonEnabled = ContentFrame.CanGoBack;
        Navigation.SelectedItem = Navigation.MenuItems
            .Concat(Navigation.FooterMenuItems)
            .First(item => TryGetPage(item, out AppPage section) && section == GetSection(page));

        // The pages are kept to open them faster, but they start at the top except when going back.
        if (e.NavigationMode != NavigationMode.Back && ContentFrame.Content is Page { Content: ScrollViewer viewer })
        {
            viewer.UpdateLayout();
            viewer.ChangeView(null, 0, null, disableAnimation: true);
        }
    }

    private void OnBackRequested(TitleBar sender, object args) => GoBack();

    private void OnBackAccelerator(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        GoBack();
    }

    private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        // Side button of the mouse.
        if (e.GetCurrentPoint(null).Properties.IsXButton1Pressed)
        {
            e.Handled = true;
            GoBack();
        }
    }

    private void GoBack()
    {
        if (ContentFrame.CanGoBack)
        {
            ContentFrame.GoBack();
        }
    }
}
