using Microsoft.UI;

namespace HugoUtils.App.Services;

/// <summary>
/// Controls the main window.
/// </summary>
public interface IWindowService
{
    /// <summary>
    /// Gets the identifier of the open window, needed to show system dialogs.
    /// </summary>
    WindowId WindowId { get; }

    /// <summary>
    /// Opens the window or brings it to the front.
    /// </summary>
    /// <param name="page">Page to show, or null to keep the current one.</param>
    void Show(AppPage? page = null);

    /// <summary>
    /// Hides the window and leaves the app in the tray.
    /// </summary>
    void Hide();
}
