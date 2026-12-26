using System.Drawing;

namespace HugoUtils.Core.NoIdle;

/// <summary>
/// Reads and moves the system cursor in physical pixels.
/// </summary>
public interface IMouse
{
    /// <summary>
    /// Gets the cursor position.
    /// </summary>
    Point Position { get; }

    /// <summary>
    /// Moves the cursor.
    /// </summary>
    /// <param name="position">New position.</param>
    void MoveTo(Point position);
}
