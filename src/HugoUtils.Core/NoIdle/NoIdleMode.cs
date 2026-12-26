namespace HugoUtils.Core.NoIdle;

/// <summary>
/// How long the mouse keeps moving.
/// </summary>
public enum NoIdleMode
{
    /// <summary>
    /// Until it is stopped.
    /// </summary>
    Continuous,

    /// <summary>
    /// For a fixed time.
    /// </summary>
    Timed,

    /// <summary>
    /// Alternating movement and pauses.
    /// </summary>
    Interval,
}
