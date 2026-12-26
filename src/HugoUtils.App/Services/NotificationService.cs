using System.ComponentModel;
using HugoUtils.Core.Shutdown;
using Microsoft.Windows.AppLifecycle;
using Microsoft.Windows.AppNotifications;
using Microsoft.Windows.AppNotifications.Builder;

namespace HugoUtils.App.Services;

/// <summary>
/// Shows notifications through the Windows App SDK.
/// </summary>
/// <param name="localizer">Translated texts.</param>
/// <param name="dispatcher">Access to the interface thread.</param>
/// <param name="windows">Service that opens the main window.</param>
/// <param name="scheduler">Scheduler controlled by the warning buttons.</param>
internal sealed partial class NotificationService(
    ILocalizer localizer, IUiDispatcher dispatcher, IWindowService windows, ShutdownScheduler scheduler)
    : INotificationService, IDisposable
{
    private const string ActionKey = "action";
    private const string PostponeAction = "postpone";
    private const string CancelAction = "cancel";
    private const string ShutdownTag = "shutdown";

    private static readonly TimeSpan s_postponeTime = TimeSpan.FromMinutes(15);

    private bool _isRegistered;

    /// <inheritdoc />
    public void Start()
    {
        if (!AppNotificationManager.IsSupported())
        {
            return;
        }

        // The event must be connected before registering the app. Without the name and the icon,
        // Windows would look for them in the Start menu, which delays every start.
        AppNotificationManager.Default.NotificationInvoked += (_, e) => dispatcher.Run(() => OnInvoked(e));
        AppNotificationManager.Default.Register("Hugo-Utils", new Uri(AppPaths.Asset("AppIcon.png")));
        _isRegistered = true;

        // The app was closed and one of its notifications has opened it.
        AppActivationArguments activation = AppInstance.GetCurrent().GetActivatedEventArgs();
        if (activation is { Kind: ExtendedActivationKind.AppNotification, Data: AppNotificationActivatedEventArgs data })
        {
            OnInvoked(data);
        }
    }

    /// <inheritdoc />
    public void Show(string title, string message) =>
        Send(new AppNotificationBuilder().AddText(title).AddText(message).BuildNotification());

    /// <inheritdoc />
    public void ShowShutdownWarning(TimeSpan remaining)
    {
        int minutes = (int)Math.Round(remaining.TotalMinutes);
        string title = minutes == 1
            ? localizer.GetString("ShutdownWarningOne")
            : localizer.Format("ShutdownWarningMany", minutes);

        // The reminder scenario keeps the notification on the screen until the user answers.
        AppNotification notification = new AppNotificationBuilder()
            .SetScenario(AppNotificationScenario.Reminder)
            .AddText(title)
            .AddText(localizer.GetString("ShutdownWarningText"))
            .AddButton(new AppNotificationButton(localizer.GetString("Postpone15")).AddArgument(ActionKey, PostponeAction))
            .AddButton(new AppNotificationButton(localizer.GetString("CancelShutdown")).AddArgument(ActionKey, CancelAction))
            .BuildNotification();

        // Sharing the tag makes each warning replace the previous one.
        notification.Tag = ShutdownTag;
        Send(notification);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_isRegistered)
        {
            AppNotificationManager.Default.Unregister();
        }
    }

    private void Send(AppNotification notification)
    {
        if (_isRegistered)
        {
            AppNotificationManager.Default.Show(notification);
        }
    }

    private async void OnInvoked(AppNotificationActivatedEventArgs e)
    {
        try
        {
            e.Arguments.TryGetValue(ActionKey, out string? action);
            switch (action)
            {
                case PostponeAction:
                    await scheduler.PostponeAsync(s_postponeTime);
                    break;
                case CancelAction:
                    await scheduler.CancelAsync();
                    break;
                default:
                    windows.Show();
                    break;
            }
        }
        catch (Win32Exception exception)
        {
            Show(localizer.GetString("ShutdownTitle"), exception.Message);
        }
    }
}
