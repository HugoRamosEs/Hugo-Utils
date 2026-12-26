using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using HugoUtils.Core.Interop;

namespace HugoUtils.Core.NoIdle;

/// <summary>
/// Moves the cursor with real input events, so Windows counts them as activity.
/// </summary>
public sealed class WindowsMouse : IMouse
{
    // MOVE | ABSOLUTE | VIRTUALDESK
    private const uint MoveFlags = 0x0001 | 0x8000 | 0x4000;

    /// <inheritdoc />
    public Point Position => NativeMethods.GetCursorPos(out NativeMethods.NativePoint point)
        ? new Point(point.X, point.Y)
        : throw new Win32Exception(Marshal.GetLastPInvokeError());

    /// <inheritdoc />
    public void MoveTo(Point position)
    {
        NativeMethods.Input input = new()
        {
            Mouse = new NativeMethods.MouseInput
            {
                X = Normalize(position.X, NativeMethods.VirtualScreenX, NativeMethods.VirtualScreenWidth),
                Y = Normalize(position.Y, NativeMethods.VirtualScreenY, NativeMethods.VirtualScreenHeight),
                Flags = MoveFlags,
            },
        };

        if (NativeMethods.SendInput(1, input, Marshal.SizeOf<NativeMethods.Input>()) != 1)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }
    }

    /// <summary>
    /// Converts a pixel to the 0-65535 range, aiming at its centre to avoid rounding drift.
    /// </summary>
    /// <param name="coordinate">Coordinate in pixels.</param>
    /// <param name="origin">First pixel of the virtual screen.</param>
    /// <param name="extent">Size of the virtual screen in pixels.</param>
    /// <returns>Absolute coordinate for SendInput.</returns>
    internal static int NormalizeCoordinate(int coordinate, int origin, int extent)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(extent);
        long pixel = Math.Clamp((long)coordinate - origin, 0, extent - 1);
        return (int)Math.Min(65535, ((pixel * 2) + 1) * 65536 / (extent * 2L));
    }

    private static int Normalize(int coordinate, int originMetric, int extentMetric) => NormalizeCoordinate(
        coordinate,
        NativeMethods.GetSystemMetrics(originMetric),
        NativeMethods.GetSystemMetrics(extentMetric));
}
