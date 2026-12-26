using HugoUtils.App.Services;
using HugoUtils.App.Tray;
using HugoUtils.App.ViewModels;
using HugoUtils.Core.NoIdle;
using HugoUtils.Core.Settings;
using HugoUtils.Core.Shutdown;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.Windows.AppLifecycle;
using Microsoft.Windows.Globalization;

namespace HugoUtils.App;

/// <summary>
/// Builds the services, starts the tray icon and connects the background events.
/// </summary>
public sealed partial class App : Application, IDisposable
{
    private readonly ServiceProvider _services;
    private readonly bool _startInBackground;

    /// <summary>
    /// Initializes the application.
    /// </summary>
    /// <param name="arguments">Command-line arguments.</param>
    public App(string[] arguments)
    {
        _startInBackground = arguments.Contains(StartupRegistration.BackgroundArgument);
        _services = ServiceRegistration.Build(this);

        // The language must be set before loading any text. Windows rejects an empty one.
        string language = GetService<ISettingsStore>().Current.Language;
        if (language.Length > 0)
        {
            ApplicationLanguages.PrimaryLanguageOverride = language;
        }

        InitializeComponent();
        DispatcherShutdownMode = DispatcherShutdownMode.OnExplicitShutdown;
        UnhandledException += (_, e) => ErrorLog.Write(e.Exception);
    }

    /// <summary>
    /// Gets a registered service.
    /// </summary>
    /// <typeparam name="T">Type of the service.</typeparam>
    /// <returns>Instance of the service.</returns>
    public static T GetService<T>()
        where T : notnull => ((App)Current)._services.GetRequiredService<T>();

    /// <summary>
    /// Releases the services and the tray icon, and closes the application.
    /// </summary>
    public void Shutdown()
    {
        Dispose();
        Exit();
    }

    /// <inheritdoc />
    public void Dispose() => _services.Dispose();

    /// <inheritdoc />
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        if (AppPaths.IsPortable)
        {
            StartupRegistration.Repair();
        }

        INotificationService notifications = GetService<INotificationService>();
        notifications.Start();
        GetService<TrayController>().Start();

        GetService<ShutdownScheduler>().Warning += (_, e) => notifications.ShowShutdownWarning(e.Remaining);
        GetService<NoIdleService>().StateChanged += (_, e) => NotifyNoIdle(notifications, e.State);
        AppInstance.GetCurrent().Activated += (_, _) =>
            GetService<IUiDispatcher>().Run(() => GetService<IWindowService>().Show());

        _ = GetService<UpdateViewModel>().WatchAsync();
        if (!_startInBackground)
        {
            GetService<IWindowService>().Show();
        }
    }

    // Stopping it from the app needs no notification: the user has just done it.
    private static void NotifyNoIdle(INotificationService notifications, NoIdleState state)
    {
        if (state is NoIdleState.Interrupted or NoIdleState.Completed or NoIdleState.Failed)
        {
            ILocalizer localizer = GetService<ILocalizer>();
            notifications.Show(localizer.GetString("NoIdle"), localizer.GetString($"NoIdle{state}"));
        }
    }
}
