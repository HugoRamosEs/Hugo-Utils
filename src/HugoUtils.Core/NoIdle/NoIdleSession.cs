using System.Drawing;

namespace HugoUtils.Core.NoIdle;

/// <summary>
/// Decides every mouse step of a session. It holds no timers, so it is easy to test.
/// </summary>
/// <param name="options">Session configuration.</param>
/// <param name="mouse">Mouse to move.</param>
internal sealed class NoIdleSession(NoIdleOptions options, IMouse mouse)
{
    private const int StepPixels = 10;
    private const int RangePixels = 100;

    // Ignore the hand movement that follows the click on the start button.
    private static readonly TimeSpan s_grace = TimeSpan.FromSeconds(1);

    private readonly Point _origin = GetOrigin(options.Screen);
    private TimeSpan _phaseEnd = options.Active;
    private bool _paused;
    private int _direction = 1;

    /// <summary>
    /// Moves the cursor to the starting point.
    /// </summary>
    public void Begin() => mouse.MoveTo(_origin);

    /// <summary>
    /// Runs one step of the session.
    /// </summary>
    /// <param name="elapsed">Time since the session started.</param>
    /// <returns>State of the session after the step.</returns>
    public NoIdleState Step(TimeSpan elapsed)
    {
        if (options.Mode == NoIdleMode.Timed && elapsed >= options.Active)
        {
            return NoIdleState.Completed;
        }

        Point position = mouse.Position;
        if (position.Y != _origin.Y)
        {
            if (elapsed >= s_grace)
            {
                return NoIdleState.Interrupted;
            }

            position = _origin;
        }

        if (options.Mode == NoIdleMode.Interval && elapsed >= _phaseEnd)
        {
            _paused = !_paused;
            _phaseEnd = elapsed + (_paused ? options.Pause : options.Active);
        }

        if (!_paused)
        {
            mouse.MoveTo(new Point(NextX(position.X), _origin.Y));
        }

        return NoIdleState.Running;
    }

    /// <summary>
    /// Gets a starting point away from the taskbar and the notification area.
    /// </summary>
    /// <param name="screen">Target screen in physical pixels.</param>
    /// <returns>Starting point in physical pixels.</returns>
    internal static Point GetOrigin(Rectangle screen) =>
        new(screen.Right - (screen.Width / 10), screen.Bottom - (screen.Height * 2 / 5));

    private int NextX(int x)
    {
        int next = x + (_direction * StepPixels);
        if (Math.Abs(next - _origin.X) > RangePixels)
        {
            _direction = next > _origin.X ? -1 : 1;
            next = x + (_direction * StepPixels);
        }

        return next;
    }
}
