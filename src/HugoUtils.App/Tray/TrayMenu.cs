using System.ComponentModel;
using HugoUtils.App.Interop;
using HugoUtils.App.Services;
using HugoUtils.App.ViewModels;
using HugoUtils.Core.Maintenance;
using HugoUtils.Core.NoIdle;
using HugoUtils.Core.Plugs;
using HugoUtils.Core.Settings;
using HugoUtils.Core.Shutdown;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;
using Windows.Graphics;

namespace HugoUtils.App.Tray;

/// <summary>
/// Menu of the tray icon, drawn with the same controls as the rest of the app.
/// </summary>
/// <param name="app">Running application.</param>
/// <param name="settings">Preferences with the visible sections.</param>
/// <param name="localizer">Translated texts.</param>
/// <param name="windows">Service that opens the main window.</param>
/// <param name="notifications">Service that reports the results.</param>
/// <param name="scheduler">Shutdown scheduler.</param>
/// <param name="noIdle">No Idle service.</param>
/// <param name="maintenance">Windows maintenance.</param>
/// <param name="plugs">Smart plugs.</param>
internal sealed class TrayMenu(
    App app,
    ISettingsStore settings,
    ILocalizer localizer,
    IWindowService windows,
    INotificationService notifications,
    ShutdownScheduler scheduler,
    NoIdleService noIdle,
    IMaintenanceService maintenance,
    PlugService plugs)
{
    private Window? _host;
    private MenuFlyout? _current;

    /// <summary>
    /// Shows the menu next to the mouse.
    /// </summary>
    public void Show()
    {
        _host ??= CreateHost();
        NativeMethods.GetCursorPos(out NativeMethods.NativePoint cursor);
        _host.AppWindow.MoveAndResize(new RectInt32(cursor.X, cursor.Y, 1, 1));
        _host.Activate();

        // Without the focus, the menu would stay open after clicking outside.
        NativeMethods.SetForegroundWindow(Win32Interop.GetWindowFromWindowId(_host.AppWindow.Id));

        // The first time, the content takes a moment to load and the menu cannot open before.
        FrameworkElement root = (FrameworkElement)_host.Content;
        if (root.IsLoaded)
        {
            Open(root);
        }
        else
        {
            root.Loaded += (_, _) => Open(root);
        }
    }

    // A menu needs a window behind it. This one has an empty region, so it is never seen, and Alt+Tab ignores it.
    private static Window CreateHost()
    {
        Window host = new() { Content = new Grid() };
        NativeMethods.SetWindowRegion(
            Win32Interop.GetWindowFromWindowId(host.AppWindow.Id), NativeMethods.CreateRectangleRegion(0, 0, 0, 0), redraw: false);
        OverlappedPresenter presenter = OverlappedPresenter.CreateForContextMenu();
        host.AppWindow.SetPresenter(presenter);
        host.AppWindow.IsShownInSwitchers = false;
        return host;
    }

    private void Open(FrameworkElement root)
    {
        root.RequestedTheme = MainWindow.ToElementTheme(settings.Current.Theme);
        MenuFlyout menu = CreateMenu();
        _current = menu;
        menu.Closed += (_, _) =>
        {
            // Opening the menu again closes the previous one, and then the window must stay.
            if (_current == menu)
            {
                _host?.AppWindow.Hide();
            }
        };
        menu.ShowAt(root, new FlyoutShowOptions { Position = new Point(0, 0), Placement = FlyoutPlacementMode.TopEdgeAlignedLeft });
    }

    private MenuFlyout CreateMenu()
    {
        AppSettings current = settings.Current;
        MenuFlyout menu = new() { ShouldConstrainToRootBounds = false };
        menu.Items.Add(CreateItem("TrayOpen", "\uE8A7", () => windows.Show()));
        menu.Items.Add(new MenuFlyoutSeparator());
        if (current.ShowShutdown)
        {
            menu.Items.Add(CreateShutdownMenu());
        }

        if (current.ShowNoIdle)
        {
            menu.Items.Add(noIdle.IsRunning
                ? CreateItem("TrayStopNoIdle", "\uE71A", noIdle.Stop)
                : CreateItem("NoIdle", "\uE962", () => windows.Show(AppPage.NoIdle)));
        }

        if (current.ShowTools && (current.ShowImages || current.ShowAudio || current.ShowRandomizer))
        {
            menu.Items.Add(CreateToolsMenu(current));
        }

        if (current.ShowSystem)
        {
            menu.Items.Add(CreateSubmenu("NavSystem/Content", "\uE90F",
                CreateItem("RestartExplorer/Header", "\uE72C", () => RunAsync(maintenance.RestartExplorerAsync, "ExplorerDone")),
                CreateItem("TrayClean", "\uE74D", () => windows.Show(AppPage.System)),
                CreateItem("OptimizeDrives/Header", "\uEDA2", () => RunAsync(maintenance.OptimizeDrivesAsync, "OptimizeDone"))));
        }

        if (current.ShowPlugs)
        {
            menu.Items.Add(CreatePlugsMenu());
        }

        menu.Items.Add(new MenuFlyoutSeparator());
        menu.Items.Add(CreateItem("NavSettings/Content", "\uE713", () => windows.Show(AppPage.Settings)));
        menu.Items.Add(CreateItem("TrayExit", "\uE7E8", Exit));
        return menu;
    }

    // The menu closes after the app has released its window, so it must not use it.
    private void Exit()
    {
        _current = null;
        app.Shutdown();
    }

    private MenuFlyoutSubItem CreateShutdownMenu()
    {
        List<MenuFlyoutItemBase> items = [];
        if (scheduler.Remaining is not null)
        {
            items.Add(CreateItem("CancelShutdown", "\uE711", () => RunAsync(scheduler.CancelAsync)));
            items.Add(new MenuFlyoutSeparator());
        }

        items.AddRange(ShutdownViewModel.Presets.Select(minutes => CreateItem(
            $"Preset{minutes}", "\uE916", () => RunAsync(() => scheduler.ScheduleAsync(TimeSpan.FromMinutes(minutes))))));
        items.Add(CreateItem("TrayCustomTime", "\uE70F", () => windows.Show(AppPage.Shutdown)));
        return CreateSubmenu("TrayShutdown", "\uE7E8", [.. items]);
    }

    private MenuFlyoutSubItem CreateToolsMenu(AppSettings current)
    {
        List<MenuFlyoutItemBase> items = [];
        if (current.ShowImages)
        {
            items.Add(CreateItem("NavImages/Content", "\uE8B9", () => windows.Show(AppPage.Images)));
        }

        if (current.ShowAudio)
        {
            items.Add(CreateItem("NavAudio/Content", "\uE8D6", () => windows.Show(AppPage.Audio)));
        }

        if (current.ShowRandomizer)
        {
            items.Add(CreateItem("NavRandomizer/Content", "\uE8B1", () => windows.Show(AppPage.Randomizer)));
        }

        return CreateSubmenu("TrayTools", "\uE74C", [.. items]);
    }

    private MenuFlyoutItemBase CreatePlugsMenu()
    {
        if (plugs.Plugs.Count == 0)
        {
            return CreateItem("NavPlugs/Content", "\uE945", () => windows.Show(AppPage.Plugs));
        }

        IEnumerable<MenuFlyoutItemBase> items = plugs.Plugs.Select(plug =>
        {
            MenuFlyoutItem item = CreateItem("NavPlugs/Content", "\uE7E8", () => ToggleAsync(plug));
            item.Text = plug.Name;
            return item;
        });
        return CreateSubmenu("TrayPlugs", "\uE945", [.. items]);
    }

    private MenuFlyoutItem CreateItem(string key, string glyph, Action action)
    {
        MenuFlyoutItem item = new() { Text = localizer.GetString(key), Icon = new FontIcon { Glyph = glyph } };
        item.Click += (_, _) => action();
        return item;
    }

    private MenuFlyoutItem CreateItem(string key, string glyph, Func<Task> action) =>
        CreateItem(key, glyph, () => { _ = action(); });

    private MenuFlyoutSubItem CreateSubmenu(string key, string glyph, params MenuFlyoutItemBase[] items)
    {
        MenuFlyoutSubItem submenu = new() { Text = localizer.GetString(key), Icon = new FontIcon { Glyph = glyph } };
        foreach (MenuFlyoutItemBase item in items)
        {
            submenu.Items.Add(item);
        }

        return submenu;
    }

    private Task ToggleAsync(SmartPlug plug) => RunAsync(async () =>
    {
        bool isOn = await plugs.ToggleAsync(plug);
        notifications.Show(plug.Name, localizer.GetString(isOn ? "PlugOn" : "PlugOff"));
    });

    private async Task RunAsync(Func<Task> action, string? successKey = null)
    {
        try
        {
            await action();
            if (successKey is not null)
            {
                notifications.Show("Hugo-Utils", localizer.GetString(successKey));
            }
        }
        catch (OperationCanceledException)
        {
            // The user declined the permission request.
        }
        catch (Exception exception) when (exception is Win32Exception or IOException or TimeoutException or PlugException)
        {
            notifications.Show(localizer.GetString("ErrorTitle"), localizer.Describe(exception));
        }
    }
}
