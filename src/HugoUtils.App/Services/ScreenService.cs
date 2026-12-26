using System.Drawing;
using Microsoft.UI.Windowing;
using Windows.Graphics;

namespace HugoUtils.App.Services;

/// <summary>
/// Reads the screens from Windows.
/// </summary>
internal sealed class ScreenService : IScreenService
{
    /// <inheritdoc />
    public IReadOnlyList<Rectangle> GetScreens()
    {
        IReadOnlyList<DisplayArea> areas = DisplayArea.FindAll();
        List<(bool IsPrimary, Rectangle Bounds)> screens = [];

        // This list fails when it is enumerated, so it is read by index.
        for (int index = 0; index < areas.Count; index++)
        {
            RectInt32 bounds = areas[index].OuterBounds;
            screens.Add((areas[index].IsPrimary, new Rectangle(bounds.X, bounds.Y, bounds.Width, bounds.Height)));
        }

        return [.. screens.OrderByDescending(screen => screen.IsPrimary).Select(screen => screen.Bounds)];
    }
}
