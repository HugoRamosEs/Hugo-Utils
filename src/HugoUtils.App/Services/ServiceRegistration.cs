using HugoUtils.App.Tray;
using HugoUtils.App.ViewModels;
using HugoUtils.Core.Audio;
using HugoUtils.Core.Chats;
using HugoUtils.Core.Imaging;
using HugoUtils.Core.Maintenance;
using HugoUtils.Core.NoIdle;
using HugoUtils.Core.Plugs;
using HugoUtils.Core.Settings;
using HugoUtils.Core.Shutdown;
using HugoUtils.Core.Updates;
using Microsoft.Extensions.DependencyInjection;

namespace HugoUtils.App.Services;

/// <summary>
/// Registers every service of the application.
/// </summary>
internal static class ServiceRegistration
{
    /// <summary>
    /// Creates the service container.
    /// </summary>
    /// <param name="app">Running application.</param>
    /// <returns>Container with all the services.</returns>
    public static ServiceProvider Build(App app)
    {
        ServiceCollection services = new();
        services.AddSingleton(app);
        AddCore(services);
        AddApp(services);
        AddViewModels(services);
        return services.BuildServiceProvider();
    }

    private static void AddCore(ServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<HttpClient>();
        services.AddSingleton<ISettingsStore>(_ => new SettingsStore(AppPaths.Settings));
        services.AddSingleton<IShutdownBackend, WindowsShutdownBackend>();
        services.AddSingleton<ShutdownScheduler>();
        services.AddSingleton<IMouse, WindowsMouse>();
        services.AddSingleton<NoIdleService>();
        services.AddSingleton<IPlugClient>(_ => new KasaClient());
        services.AddSingleton<PlugService>();
        services.AddSingleton<IMaintenanceService, MaintenanceService>();
        services.AddSingleton<IChatCleaner>(_ => new ChatCleaner(ChatFolders.GetDefault()));
        services.AddSingleton<IImageConverter, ImageConverter>();
        services.AddSingleton<IAudioDownloader>(_ => new YouTubeAudioDownloader(AppPaths.Tools));
        services.AddSingleton<IUpdateService>(provider =>
            new GitHubUpdateService(provider.GetRequiredService<HttpClient>(), AppPaths.Version, AppPaths.Updates));
    }

    private static void AddApp(ServiceCollection services)
    {
        services.AddSingleton<ILocalizer, Localizer>();
        services.AddSingleton<IUiDispatcher, UiDispatcher>();
        services.AddSingleton<IScreenService, ScreenService>();
        services.AddSingleton<IWindowService, WindowService>();
        services.AddSingleton<IPickerService, PickerService>();
        services.AddSingleton<INotificationService, NotificationService>();
        services.AddSingleton<TrayMenu>();
        services.AddSingleton<TrayController>();
    }

    // The view models live as long as the app, so closing the window does not lose any work.
    private static void AddViewModels(ServiceCollection services)
    {
        services.AddSingleton<ShutdownViewModel>();
        services.AddSingleton<NoIdleViewModel>();
        services.AddSingleton<RandomizerViewModel>();
        services.AddSingleton<ImagesViewModel>();
        services.AddSingleton<AudioViewModel>();
        services.AddSingleton<SystemViewModel>();
        services.AddSingleton<ChatsViewModel>();
        services.AddSingleton<PlugsViewModel>();
        services.AddSingleton<UpdateViewModel>();
        services.AddSingleton<SettingsViewModel>();
    }
}
