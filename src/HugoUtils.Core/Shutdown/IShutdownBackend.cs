namespace HugoUtils.Core.Shutdown;

/// <summary>
/// System operations needed to schedule a shutdown.
/// </summary>
public interface IShutdownBackend
{
    /// <summary>
    /// Gets or sets the pending shutdown time of this Windows session.
    /// </summary>
    DateTimeOffset? Deadline { get; set; }

    /// <summary>
    /// Schedules the shutdown in Windows.
    /// </summary>
    /// <param name="delay">Time to wait before the shutdown.</param>
    /// <returns>Task that ends when Windows accepts the request.</returns>
    Task ScheduleAsync(TimeSpan delay);

    /// <summary>
    /// Cancels the pending shutdown, if any.
    /// </summary>
    /// <returns>Task that ends when Windows accepts the request.</returns>
    Task CancelAsync();
}
