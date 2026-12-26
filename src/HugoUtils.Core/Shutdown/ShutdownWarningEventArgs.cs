namespace HugoUtils.Core.Shutdown;

/// <summary>
/// Data of the warning raised before a shutdown.
/// </summary>
/// <param name="remaining">Time left until the shutdown.</param>
public sealed class ShutdownWarningEventArgs(TimeSpan remaining) : EventArgs
{
    /// <summary>
    /// Gets the time left until the shutdown.
    /// </summary>
    public TimeSpan Remaining { get; } = remaining;
}
