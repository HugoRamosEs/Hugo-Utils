namespace HugoUtils.Core.Maintenance;

/// <summary>
/// Windows maintenance operations.
/// </summary>
public interface IMaintenanceService
{
    /// <summary>
    /// Cleans the selected areas.
    /// </summary>
    /// <param name="tasks">Areas to clean.</param>
    /// <returns>Bytes freed on the system drive.</returns>
    /// <exception cref="OperationCanceledException">The user declined the permission request.</exception>
    Task<long> CleanAsync(CleanupTasks tasks);

    /// <summary>
    /// Optimizes every internal drive: defragments hard disks and trims SSDs.
    /// </summary>
    /// <returns>Task that ends with the optimization.</returns>
    /// <exception cref="OperationCanceledException">The user declined the permission request.</exception>
    Task OptimizeDrivesAsync();

    /// <summary>
    /// Restarts the desktop, the taskbar and the open folders.
    /// </summary>
    /// <returns>Task that ends when the desktop is back.</returns>
    Task RestartExplorerAsync();
}
