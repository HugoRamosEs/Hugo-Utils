using HugoUtils.App.Interop;
using HugoUtils.Core.Settings;
using Microsoft.UI;

namespace HugoUtils.App.Services;

/// <summary>
/// Creates the main window on demand, so the app uses less memory while it is in the tray.
/// </summary>
internal sealed class WindowService : IWindowService
{
    private readonly ISettingsStore _settings;
    private MainWindow? _window;

    /// <summary>
    /// Initializes the service.
    /// </summary>
    /// <param name="settings">Store with the selected theme.</param>
    public WindowService(ISettingsStore settings)
    {
        _settings = settings;
        settings.Changed += (_, _) => _window?.ApplyTheme(settings.Current.Theme);
    }

    /// <inheritdoc />
    public WindowId WindowId => _window?.AppWindow.Id ?? default;

    /// <inheritdoc />
    public void Show(AppPage? page = null)
    {
        if (_window is null)
        {
            _window = new MainWindow();
            _window.ApplyTheme(_settings.Current.Theme);
        }

        // Closing the window only hides it, so it opens again as if it were new.
        if (!_window.AppWindow.IsVisible)
        {
            _window.ResetPosition();
            page ??= AppPage.Home;
        }

        if (page is { } target)
        {
            _window.Navigate(target);
        }

        _window.Activate();
        NativeMethods.SetForegroundWindow(Win32Interop.GetWindowFromWindowId(_window.AppWindow.Id));
    }

    /// <inheritdoc />
    public void Hide() => _window?.HideToTray();
}
