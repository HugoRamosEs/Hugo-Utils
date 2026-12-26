namespace HugoUtils.Core.Maintenance;

/// <summary>
/// Areas that the cleanup can free.
/// </summary>
[Flags]
public enum CleanupTasks
{
    /// <summary>
    /// Nothing.
    /// </summary>
    None = 0,

    /// <summary>
    /// Temporary files of the current user.
    /// </summary>
    UserTemp = 1,

    /// <summary>
    /// Temporary files of Windows.
    /// </summary>
    WindowsTemp = 2,

    /// <summary>
    /// Old versions of Windows components.
    /// </summary>
    ComponentStore = 4,

    /// <summary>
    /// Every category of the Windows Disk Cleanup tool.
    /// </summary>
    DiskCleanup = 8,

    /// <summary>
    /// Areas that need administrator rights.
    /// </summary>
    Elevated = WindowsTemp | ComponentStore | DiskCleanup,
}
