using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HugoUtils.App.Services;
using HugoUtils.Core.Maintenance;

namespace HugoUtils.App.ViewModels;

/// <summary>
/// Runs the Windows maintenance operations.
/// </summary>
/// <param name="maintenance">Windows maintenance.</param>
/// <param name="notifications">Service that announces the end of the work.</param>
/// <param name="localizer">Translated texts.</param>
public sealed partial class SystemViewModel(
    IMaintenanceService maintenance, INotificationService notifications, ILocalizer localizer) : PageViewModel(localizer)
{
    private const double BytesPerMegabyte = 1024 * 1024;

    /// <summary>
    /// Gets or sets whether the temporary files of the user are cleaned.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CleanCommand))]
    public partial bool CleanUserTemp { get; set; } = true;

    /// <summary>
    /// Gets or sets whether the temporary files of Windows are cleaned.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CleanCommand))]
    public partial bool CleanWindowsTemp { get; set; } = true;

    /// <summary>
    /// Gets or sets whether the old Windows components are cleaned.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CleanCommand))]
    public partial bool CleanComponents { get; set; } = true;

    /// <summary>
    /// Gets or sets whether the Windows Disk Cleanup tool runs with every category.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CleanCommand))]
    public partial bool RunDiskCleanup { get; set; }

    private CleanupTasks SelectedTasks =>
        (CleanUserTemp ? CleanupTasks.UserTemp : CleanupTasks.None)
        | (CleanWindowsTemp ? CleanupTasks.WindowsTemp : CleanupTasks.None)
        | (CleanComponents ? CleanupTasks.ComponentStore : CleanupTasks.None)
        | (RunDiskCleanup ? CleanupTasks.DiskCleanup : CleanupTasks.None);

    private bool CanClean => SelectedTasks != CleanupTasks.None;

    [RelayCommand(CanExecute = nameof(CanClean))]
    private Task CleanAsync() => RunAsync(async () =>
    {
        long bytes = await maintenance.CleanAsync(SelectedTasks);
        Finish(Localizer.Format("CleanDone", bytes / BytesPerMegabyte));
    });

    [RelayCommand]
    private Task OptimizeAsync() => RunAsync(async () =>
    {
        await maintenance.OptimizeDrivesAsync();
        Finish(Localizer.GetString("OptimizeDone"));
    });

    [RelayCommand]
    private Task RestartExplorerAsync() => RunAsync(async () =>
    {
        await maintenance.RestartExplorerAsync();
        ShowSuccess(Localizer.GetString("ExplorerDone"));
    });

    // These operations can take several minutes, so the user may be in another window.
    private void Finish(string message)
    {
        ShowSuccess(message);
        notifications.Show("Hugo-Utils", message);
    }
}
