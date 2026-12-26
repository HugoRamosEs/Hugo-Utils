using HugoUtils.Core.Maintenance;
using HugoUtils.Core.Settings;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.Windows.AppLifecycle;
using Microsoft.Windows.AppNotifications;

namespace HugoUtils.App;

/// <summary>
/// Entry point of the application.
/// </summary>
internal static class Program
{
    private const string InstanceKey = "Hugo-Utils";
    private const string UninstallArgument = "--uninstall";

    [STAThread]
    private static int Main(string[] arguments)
    {
        // The elevated copy only cleans and closes. It never shows a window.
        if (ElevatedCleanup.TryRun(arguments, out int exitCode))
        {
            return exitCode;
        }

        WinRT.ComWrappersSupport.InitializeComWrappers();
        if (arguments.Contains(UninstallArgument))
        {
            RemoveRegistration();
            return 0;
        }

        if (RedirectToRunningInstance())
        {
            return 0;
        }

        Application.Start(parameters =>
        {
            SynchronizationContext.SetSynchronizationContext(
                new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));
            _ = new App(arguments);
        });
        return 0;
    }

    // The uninstaller deletes the files, but only the app knows what it has registered in Windows.
    private static void RemoveRegistration()
    {
        StartupRegistration.IsEnabled = false;
        if (!AppNotificationManager.IsSupported())
        {
            return;
        }

        try
        {
            AppNotificationManager.Default.UnregisterAll();
        }
        catch (FileNotFoundException)
        {
            // The app was never opened, so there is nothing to remove.
        }
    }

    // Opening the app again shows the window of the copy that is already running.
    private static bool RedirectToRunningInstance()
    {
        AppInstance instance = AppInstance.FindOrRegisterForKey(InstanceKey);
        if (instance.IsCurrent)
        {
            return false;
        }

        // Waiting on another thread avoids blocking the COM calls of this one.
        AppActivationArguments activation = AppInstance.GetCurrent().GetActivatedEventArgs();
        using ManualResetEventSlim redirected = new();
        _ = Task.Run(async () =>
        {
            await instance.RedirectActivationToAsync(activation);
            redirected.Set();
        });
        redirected.Wait(TimeSpan.FromSeconds(5));
        return true;
    }
}
