using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using Microsoft.Win32;

namespace HugoUtils.Core.Shutdown;

/// <summary>
/// Schedules shutdowns with Windows, so they still happen if the app is closed.
/// </summary>
public sealed class WindowsShutdownBackend : IShutdownBackend
{
    private const string SessionKey = @"Software\Hugo-Utils\Session";
    private const string DeadlineValue = "ShutdownDeadline";
    private const int AlreadyScheduled = 1190;
    private const int NothingScheduled = 1116;

    /// <inheritdoc />
    public DateTimeOffset? Deadline
    {
        get
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(SessionKey);
            return key?.GetValue(DeadlineValue) is long seconds ? DateTimeOffset.FromUnixTimeSeconds(seconds) : null;
        }

        set
        {
            // A volatile key disappears when the user signs out, just like the shutdown itself.
            using RegistryKey key = Registry.CurrentUser.CreateSubKey(SessionKey, true, RegistryOptions.Volatile);
            if (value is { } deadline)
            {
                key.SetValue(DeadlineValue, deadline.ToUnixTimeSeconds(), RegistryValueKind.QWord);
            }
            else
            {
                key.DeleteValue(DeadlineValue, throwOnMissingValue: false);
            }
        }
    }

    /// <inheritdoc />
    public async Task ScheduleAsync(TimeSpan delay)
    {
        string seconds = ((int)delay.TotalSeconds).ToString(CultureInfo.InvariantCulture);
        int exitCode = await RunAsync("/s", "/t", seconds);
        if (exitCode == AlreadyScheduled)
        {
            await CancelAsync();
            exitCode = await RunAsync("/s", "/t", seconds);
        }

        ThrowIfFailed(exitCode);
    }

    /// <inheritdoc />
    public async Task CancelAsync()
    {
        int exitCode = await RunAsync("/a");
        if (exitCode != NothingScheduled)
        {
            ThrowIfFailed(exitCode);
        }
    }

    private static async Task<int> RunAsync(params string[] arguments)
    {
        string executable = Path.Combine(Environment.SystemDirectory, "shutdown.exe");
        using Process process = Process.Start(new ProcessStartInfo(executable, arguments) { CreateNoWindow = true })!;
        await process.WaitForExitAsync();
        return process.ExitCode;
    }

    private static void ThrowIfFailed(int exitCode)
    {
        if (exitCode != 0)
        {
            throw new Win32Exception(exitCode);
        }
    }
}
