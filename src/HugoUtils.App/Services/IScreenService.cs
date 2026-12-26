using System.Drawing;

namespace HugoUtils.App.Services;

/// <summary>
/// Lists the connected screens.
/// </summary>
public interface IScreenService
{
    /// <summary>
    /// Gets the screens in physical pixels, with the primary one first.
    /// </summary>
    /// <returns>Bounds of every screen.</returns>
    IReadOnlyList<Rectangle> GetScreens();
}
