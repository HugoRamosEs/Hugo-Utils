namespace HugoUtils.Core.NoIdle;

/// <summary>
/// Data of the event raised when a No Idle session changes.
/// </summary>
/// <param name="state">New state of the session.</param>
public sealed class NoIdleStateChangedEventArgs(NoIdleState state) : EventArgs
{
    /// <summary>
    /// Gets the new state of the session.
    /// </summary>
    public NoIdleState State { get; } = state;
}
