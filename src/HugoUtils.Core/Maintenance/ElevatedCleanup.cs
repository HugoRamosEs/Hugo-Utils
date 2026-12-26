using System.Diagnostics;

namespace HugoUtils.Core.Maintenance;

/// <summary>
/// Cleanup steps that run in a separate process with administrator rights.
/// </summary>
public static class ElevatedCleanup
{
    /// <summary>
    /// Argument that requests the elevated cleanup.
    /// </summary>
    public const string Argument = "--elevated-cleanup";

    /// <summary>
    /// Runs the requested steps when the arguments ask for it.
    /// </summary>
    /// <param name="arguments">Command-line arguments of the process.</param>
    /// <param name="exitCode">Exit code for the process.</param>
    /// <returns>Whether the arguments requested a cleanup.</returns>
    public static bool TryRun(string[] arguments, out int exitCode)
    {
        exitCode = 0;
        if (arguments is not [Argument, string value] || !Enum.TryParse(value, out CleanupTasks tasks))
        {
            return false;
        }

        if (tasks.HasFlag(CleanupTasks.WindowsTemp))
        {
            string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            TempCleaner.Clean(Path.Combine(windows, "Temp"));
        }

        if (tasks.HasFlag(CleanupTasks.DiskCleanup))
        {
            exitCode = Run("cleanmgr.exe", "/VERYLOWDISK");
        }

        if (tasks.HasFlag(CleanupTasks.ComponentStore))
        {
            int result = Run("Dism.exe", "/Online", "/Cleanup-Image", "/StartComponentCleanup", "/NoRestart", "/Quiet");

            // 3010 means success, but Windows needs a restart.
            exitCode = result is 0 or 3010 ? exitCode : result;
        }

        return true;
    }

    private static int Run(string file, params string[] arguments)
    {
        ProcessStartInfo start = new(Path.Combine(Environment.SystemDirectory, file), arguments) { CreateNoWindow = true };
        using Process process = Process.Start(start)!;
        process.WaitForExit();
        return process.ExitCode;
    }
}
