using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HugoUtils.App.Services;
using HugoUtils.Core.Updates;

namespace HugoUtils.App.ViewModels;

/// <summary>
/// Finds new versions of the app and installs them.
/// </summary>
/// <param name="updates">Service that finds and downloads the versions.</param>
/// <param name="notifications">Service that announces a new version.</param>
/// <param name="app">Running application, which closes so the installer can replace it.</param>
/// <param name="localizer">Translated texts.</param>
public sealed partial class UpdateViewModel(
    IUpdateService updates, INotificationService notifications, App app, ILocalizer localizer) : PageViewModel(localizer)
{
    // The installer shows only its progress, closes the app and opens it again.
    private const string InstallerArguments = "/SILENT /SUPPRESSMSGBOXES /NORESTART /UPDATE=1";

    // Replaces the files of the portable version where they are, without installing anything.
    private static readonly string s_portableArguments =
        $"{InstallerArguments} /PORTABLE=1 /DIR=\"{AppContext.BaseDirectory}\"";

    private static readonly TimeSpan s_checkInterval = TimeSpan.FromHours(12);

    /// <summary>
    /// Gets or sets the new version, or null if the current one is the latest.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasUpdate), nameof(Title))]
    public partial AppUpdate? Update { get; set; }

    /// <summary>
    /// Gets or sets the progress of the download, from 0 to 100.
    /// </summary>
    [ObservableProperty]
    public partial double Progress { get; set; }

    /// <summary>
    /// Gets whether there is a new version.
    /// </summary>
    public bool HasUpdate => Update is not null;

    /// <summary>
    /// Gets the text that announces the new version.
    /// </summary>
    public string Title => Localizer.Format("UpdateAvailable", Update?.Version.ToString() ?? "");

    /// <summary>
    /// Searches for new versions while the app is open and announces each one only once.
    /// </summary>
    /// <returns>Task that ends when the app closes.</returns>
    public async Task WatchAsync()
    {
        using PeriodicTimer timer = new(s_checkInterval);
        do
        {
            try
            {
                AppUpdate? found = await updates.CheckAsync();
                if (found is not null && found.Version != Update?.Version)
                {
                    Update = found;
                    notifications.Show(Title, Localizer.GetString("UpdateOpen"));
                }
            }
            catch (Exception exception) when (IsExpected(exception) || exception is OperationCanceledException)
            {
                // Without connection, it will try again later.
            }
        }
        while (await timer.WaitForNextTickAsync());
    }

    [RelayCommand]
    private Task CheckAsync() => RunAsync(async () =>
    {
        Update = await updates.CheckAsync();
        if (!HasUpdate)
        {
            ShowSuccess(Localizer.GetString("UpdateNone"));
        }
    });

    [RelayCommand]
    private Task InstallAsync() => RunAsync(async () =>
    {
        if (AppPaths.IsPortable && !AppPaths.IsPortableWritable)
        {
            ShowError(Localizer.GetString("UpdateReadOnly"));
        }
        else if (Update is { } update)
        {
            string installer = await updates.DownloadAsync(update, new Progress<double>(value => Progress = value));
            string arguments = AppPaths.IsPortable ? s_portableArguments : InstallerArguments;
            Process.Start(new ProcessStartInfo(installer, arguments) { UseShellExecute = true })?.Dispose();
            app.Shutdown();
        }
    });
}
