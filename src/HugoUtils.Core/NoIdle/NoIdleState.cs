namespace HugoUtils.Core.NoIdle;

/// <summary>
/// State of a No Idle session.
/// </summary>
public enum NoIdleState
{
    /// <summary>
    /// The mouse is being moved.
    /// </summary>
    Running,

    /// <summary>
    /// Stopped from the application.
    /// </summary>
    Stopped,

    /// <summary>
    /// Stopped because the user moved the mouse.
    /// </summary>
    Interrupted,

    /// <summary>
    /// The configured time is over.
    /// </summary>
    Completed,

    /// <summary>
    /// Windows rejected the movement.
    /// </summary>
    Failed,
}
