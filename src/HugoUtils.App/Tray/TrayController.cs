using HugoUtils.App.Services;
using HugoUtils.Core.NoIdle;
using HugoUtils.Core.Shutdown;

namespace HugoUtils.App.Tray;

/// <summary>
/// Connects the tray icon with the rest of the application.
/// </summary>
/// <param name="menu">Menu of the icon.</param>
/// <param name="windows">Service that opens the main window.</param>
/// <param name="dispatcher">Access to the interface thread.</param>
/// <param name="localizer">Translated texts.</param>
/// <param name="scheduler">Scheduler shown in the text of the icon.</param>
/// <param name="noIdle">No Idle state shown in the text of the icon.</param>
internal sealed partial class TrayController(
    TrayMenu menu,
    IWindowService windows,
    IUiDispatcher dispatcher,
    ILocalizer localizer,
    ShutdownScheduler scheduler,
    NoIdleService noIdle) : IDisposable
{
    private readonly TrayIcon _icon = new();

    /// <summary>
    /// Shows the icon and keeps its text up to date.
    /// </summary>
    public void Start()
    {
        _icon.Clicked += (_, _) => windows.Show();
        _icon.MenuRequested += (_, _) => menu.Show();
        scheduler.Changed += (_, _) => dispatcher.Run(UpdateTip);
        noIdle.StateChanged += (_, _) => dispatcher.Run(UpdateTip);
        _icon.Show(GetTip());
    }

    /// <inheritdoc />
    public void Dispose() => _icon.Dispose();

    private void UpdateTip() => _icon.SetTip(GetTip());

    private string GetTip()
    {
        List<string> lines = ["Hugo-Utils"];
        if (scheduler.Deadline is { } deadline)
        {
            lines.Add(localizer.Format("ShutdownAt", deadline.LocalDateTime));
        }

        if (noIdle.IsRunning)
        {
            lines.Add(localizer.GetString("NoIdleRunning"));
        }

        return string.Join('\n', lines);
    }
}
