namespace HugoUtils.App.Services;

/// <summary>
/// Shows Windows notifications.
/// </summary>
public interface INotificationService
{
    /// <summary>
    /// Registers the app in Windows and starts listening to the notification buttons.
    /// </summary>
    void Start();

    /// <summary>
    /// Shows a notification.
    /// </summary>
    /// <param name="title">Title.</param>
    /// <param name="message">Message.</param>
    void Show(string title, string message);

    /// <summary>
    /// Warns that the PC is about to shut down, with buttons to postpone or cancel it.
    /// </summary>
    /// <param name="remaining">Time left until the shutdown.</param>
    void ShowShutdownWarning(TimeSpan remaining);
}
