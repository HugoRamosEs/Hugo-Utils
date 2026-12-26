using System.ComponentModel;
using System.Diagnostics;
using HugoUtils.Core.Interop;

namespace HugoUtils.Core.Maintenance;

/// <summary>
/// Windows maintenance operations.
/// </summary>
public sealed class MaintenanceService : IMaintenanceService
{
    private const int CancelledByUser = 1223;

    /// <inheritdoc />
    public async Task<long> CleanAsync(CleanupTasks tasks)
    {
        DriveInfo drive = new(Path.GetPathRoot(Environment.SystemDirectory)!);
        long freeBefore = drive.AvailableFreeSpace;

        // Ask for permission first, so nothing is deleted if the user declines.
        CleanupTasks elevated = tasks & CleanupTasks.Elevated;
        if (elevated != CleanupTasks.None)
        {
            await RunElevatedAsync(Environment.ProcessPath!, $"{ElevatedCleanup.Argument} {(int)elevated}");
        }

        if (tasks.HasFlag(CleanupTasks.UserTemp))
        {
            await Task.Run(() => TempCleaner.Clean(Path.GetTempPath()));
        }

        return Math.Max(0, drive.AvailableFreeSpace - freeBefore);
    }

    /// <inheritdoc />
    public Task OptimizeDrivesAsync()
    {
        IEnumerable<string> drives = DriveInfo.GetDrives()
            .Where(drive => drive is { DriveType: DriveType.Fixed, IsReady: true, DriveFormat: "NTFS" or "ReFS" })
            .Select(drive => drive.Name.TrimEnd('\\'));
        return RunElevatedAsync(
            Path.Combine(Environment.SystemDirectory, "defrag.exe"),
            $"{string.Join(' ', drives)} /O");
    }

    /// <inheritdoc />
    public async Task RestartExplorerAsync()
    {
        using Process current = Process.GetCurrentProcess();
        foreach (Process explorer in Process.GetProcessesByName("explorer"))
        {
            using (explorer)
            {
                if (explorer.SessionId == current.SessionId)
                {
                    explorer.Kill();
                    await explorer.WaitForExitAsync();
                }
            }
        }

        // Windows usually restarts it by itself, so only step in when it does not.
        for (int attempt = 0; attempt < 10; attempt++)
        {
            await Task.Delay(300);
            if (NativeMethods.GetShellWindow() != 0)
            {
                return;
            }
        }

        string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        Process.Start(new ProcessStartInfo(Path.Combine(windows, "explorer.exe")) { UseShellExecute = true })?.Dispose();
    }

    private static async Task RunElevatedAsync(string file, string arguments)
    {
        ProcessStartInfo start = new(file, arguments)
        {
            UseShellExecute = true,
            Verb = "runas",
            WindowStyle = ProcessWindowStyle.Hidden,
        };

        try
        {
            using Process process = Process.Start(start)!;
            await process.WaitForExitAsync();
            if (process.ExitCode != 0)
            {
                throw new Win32Exception(process.ExitCode);
            }
        }
        catch (Win32Exception exception) when (exception.NativeErrorCode == CancelledByUser)
        {
            throw new OperationCanceledException("The permission request was declined.", exception);
        }
    }
}
