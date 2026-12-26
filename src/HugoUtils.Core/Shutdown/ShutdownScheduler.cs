namespace HugoUtils.Core.Shutdown;

/// <summary>
/// Schedules, postpones and cancels the PC shutdown, and warns before it happens.
/// </summary>
public sealed class ShutdownScheduler : IDisposable
{
    private static readonly TimeSpan[] s_warnings = [TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(1)];

    private readonly IShutdownBackend _backend;
    private readonly TimeProvider _time;
    private readonly ITimer _warningTimer;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private TimeSpan _nextWarning;

    /// <summary>
    /// Initializes the scheduler and recovers the countdown if the app was restarted.
    /// </summary>
    /// <param name="backend">System operations that schedule the shutdown.</param>
    /// <param name="time">Clock used for the countdown.</param>
    public ShutdownScheduler(IShutdownBackend backend, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(backend);
        ArgumentNullException.ThrowIfNull(time);
        _backend = backend;
        _time = time;
        _warningTimer = time.CreateTimer(_ => OnWarning(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);

        // Recover the countdown if the app was restarted.
        if (backend.Deadline is { } deadline && deadline > time.GetUtcNow())
        {
            Deadline = deadline;
            ArmWarning();
        }
    }

    /// <summary>
    /// Raised when a shutdown is scheduled, postponed or cancelled.
    /// </summary>
    public event EventHandler? Changed;

    /// <summary>
    /// Raised five minutes and one minute before the shutdown.
    /// </summary>
    public event EventHandler<ShutdownWarningEventArgs>? Warning;

    /// <summary>
    /// Gets the shutdown time, or null when none is scheduled.
    /// </summary>
    public DateTimeOffset? Deadline { get; private set; }

    /// <summary>
    /// Gets the time left until the shutdown, or null when none is scheduled.
    /// </summary>
    public TimeSpan? Remaining => Deadline is { } deadline
        ? TimeSpan.FromTicks(Math.Max(0, (deadline - _time.GetUtcNow()).Ticks))
        : null;

    /// <summary>
    /// Schedules a shutdown, replacing the previous one.
    /// </summary>
    /// <param name="delay">Time to wait before the shutdown.</param>
    /// <returns>Task that ends when the shutdown is scheduled.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The delay is shorter than one second.</exception>
    public async Task ScheduleAsync(TimeSpan delay)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(delay, TimeSpan.FromSeconds(1));
        await _gate.WaitAsync();
        try
        {
            await _backend.ScheduleAsync(delay);
            SetDeadline(_time.GetUtcNow() + delay);
        }
        finally
        {
            _gate.Release();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Schedules a shutdown at the next occurrence of a local time.
    /// </summary>
    /// <param name="time">Local time of the shutdown.</param>
    /// <returns>Task that ends when the shutdown is scheduled.</returns>
    public Task ScheduleAtAsync(TimeOnly time) => ScheduleAsync(DelayUntil(time, _time.GetLocalNow()));

    /// <summary>
    /// Delays the pending shutdown.
    /// </summary>
    /// <param name="extra">Time added to the countdown.</param>
    /// <returns>Task that ends when the shutdown is rescheduled.</returns>
    public Task PostponeAsync(TimeSpan extra) =>
        Remaining is { } remaining ? ScheduleAsync(remaining + extra) : Task.CompletedTask;

    /// <summary>
    /// Cancels the pending shutdown, if any.
    /// </summary>
    /// <returns>Task that ends when the shutdown is cancelled.</returns>
    public async Task CancelAsync()
    {
        await _gate.WaitAsync();
        try
        {
            await _backend.CancelAsync();
            SetDeadline(null);
        }
        finally
        {
            _gate.Release();
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _warningTimer.Dispose();
        _gate.Dispose();
    }

    /// <summary>
    /// Calculates the time left until the next occurrence of a local time.
    /// </summary>
    /// <param name="time">Local time to reach.</param>
    /// <param name="now">Current local date and time.</param>
    /// <returns>Delay between one second and one day.</returns>
    internal static TimeSpan DelayUntil(TimeOnly time, DateTimeOffset now)
    {
        TimeSpan delay = time.ToTimeSpan() - now.TimeOfDay;
        return delay >= TimeSpan.FromSeconds(1) ? delay : delay + TimeSpan.FromDays(1);
    }

    private void SetDeadline(DateTimeOffset? deadline)
    {
        Deadline = deadline;
        _backend.Deadline = deadline;
        ArmWarning();
    }

    private void ArmWarning()
    {
        TimeSpan remaining = Remaining ?? TimeSpan.Zero;

        // The one-second margin avoids repeating the warning that has just fired.
        _nextWarning = s_warnings.FirstOrDefault(warning => warning < remaining - TimeSpan.FromSeconds(1));
        TimeSpan due = _nextWarning == TimeSpan.Zero ? Timeout.InfiniteTimeSpan : remaining - _nextWarning;
        _warningTimer.Change(due, Timeout.InfiniteTimeSpan);
    }

    private void OnWarning()
    {
        TimeSpan warning = _nextWarning;
        if (Deadline is null)
        {
            return;
        }

        ArmWarning();
        Warning?.Invoke(this, new ShutdownWarningEventArgs(warning));
    }
}
