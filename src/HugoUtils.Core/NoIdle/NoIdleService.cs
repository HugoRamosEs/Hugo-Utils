using System.ComponentModel;
using System.Diagnostics;

namespace HugoUtils.Core.NoIdle;

/// <summary>
/// Keeps the PC active by moving the mouse until it is stopped.
/// </summary>
/// <param name="mouse">Mouse to move.</param>
public sealed class NoIdleService(IMouse mouse) : IDisposable
{
    private static readonly TimeSpan s_interval = TimeSpan.FromMilliseconds(30);

    private readonly Lock _lock = new();
    private CancellationTokenSource? _cancellation;

    /// <summary>
    /// Raised when a session starts or stops.
    /// </summary>
    public event EventHandler<NoIdleStateChangedEventArgs>? StateChanged;

    /// <summary>
    /// Gets whether a session is running.
    /// </summary>
    public bool IsRunning => _cancellation is not null;

    /// <summary>
    /// Starts a session, replacing the current one.
    /// </summary>
    /// <param name="options">Session configuration.</param>
    /// <exception cref="ArgumentException">The configuration is not valid.</exception>
    public void Start(NoIdleOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (!options.IsValid)
        {
            throw new ArgumentException("The No Idle configuration is not valid.", nameof(options));
        }

        CancellationTokenSource cancellation = new();
        lock (_lock)
        {
            _cancellation?.Cancel();
            _cancellation = cancellation;
        }

        StateChanged?.Invoke(this, new NoIdleStateChangedEventArgs(NoIdleState.Running));
        _ = Task.Run(() => RunAsync(new NoIdleSession(options, mouse), cancellation), CancellationToken.None);
    }

    /// <summary>
    /// Stops the current session, if any.
    /// </summary>
    public void Stop()
    {
        lock (_lock)
        {
            _cancellation?.Cancel();
        }
    }

    /// <inheritdoc />
    public void Dispose() => Stop();

    private async Task RunAsync(NoIdleSession session, CancellationTokenSource cancellation)
    {
        NoIdleState state = NoIdleState.Running;
        try
        {
            using PeriodicTimer timer = new(s_interval);
            Stopwatch clock = Stopwatch.StartNew();
            session.Begin();
            while (state == NoIdleState.Running && await timer.WaitForNextTickAsync(cancellation.Token))
            {
                state = session.Step(clock.Elapsed);
            }
        }
        catch (OperationCanceledException)
        {
            state = NoIdleState.Stopped;
        }
        catch (Win32Exception)
        {
            // Windows rejects the input when the PC is locked or an elevated window is active.
            state = NoIdleState.Failed;
        }

        bool isCurrent;
        lock (_lock)
        {
            // A replaced session must not clear the new one.
            isCurrent = _cancellation == cancellation;
            if (isCurrent)
            {
                _cancellation = null;
            }

            cancellation.Dispose();
        }

        if (isCurrent)
        {
            StateChanged?.Invoke(this, new NoIdleStateChangedEventArgs(state));
        }
    }
}
