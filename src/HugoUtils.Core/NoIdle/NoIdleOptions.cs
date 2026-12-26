using System.Drawing;

namespace HugoUtils.Core.NoIdle;

/// <summary>
/// Configuration of a No Idle session.
/// </summary>
/// <param name="Screen">Target screen in physical pixels.</param>
/// <param name="Mode">How long the mouse keeps moving.</param>
/// <param name="Active">Total time in timed mode, or active time per cycle in interval mode.</param>
/// <param name="Pause">Pause per cycle in interval mode.</param>
public sealed record NoIdleOptions(Rectangle Screen, NoIdleMode Mode, TimeSpan Active = default, TimeSpan Pause = default)
{
    private static readonly TimeSpan s_maximum = TimeSpan.FromDays(1);

    /// <summary>
    /// Gets whether the times are between zero and one day.
    /// </summary>
    public bool IsValid => Mode switch
    {
        NoIdleMode.Continuous => true,
        NoIdleMode.Timed => IsValidTime(Active),
        NoIdleMode.Interval => IsValidTime(Active) && IsValidTime(Pause),
        _ => false,
    };

    private static bool IsValidTime(TimeSpan time) => time > TimeSpan.Zero && time <= s_maximum;
}
