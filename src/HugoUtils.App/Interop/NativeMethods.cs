using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HugoUtils.App.Interop;

/// <summary>
/// Windows functions used by the tray icon and the windows.
/// </summary>
internal static partial class NativeMethods
{
    /// <summary>
    /// Handles the messages of a window (WNDPROC).
    /// </summary>
    /// <param name="window">Window that receives the message.</param>
    /// <param name="message">Identifier of the message.</param>
    /// <param name="wParam">First value of the message.</param>
    /// <param name="lParam">Second value of the message.</param>
    /// <returns>Result of the message.</returns>
    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    public delegate nint WindowProcedure(nint window, uint message, nint wParam, nint lParam);

    /// <summary>
    /// Data of a tray icon (NOTIFYICONDATAW).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct NotifyIconData
    {
        public uint Size;
        public nint Window;
        public uint Id;
        public uint Flags;
        public uint CallbackMessage;
        public nint Icon;
        public Text128 Tip;
        public uint State;
        public uint StateMask;
        public Text256 Info;
        public uint Version;
        public Text64 InfoTitle;
        public uint InfoFlags;
        public Guid ItemGuid;
        public nint BalloonIcon;
    }

    /// <summary>
    /// Text of 64 UTF-16 characters stored inside a structure.
    /// </summary>
    [InlineArray(64)]
    public struct Text64
    {
        public ushort First;
    }

    /// <summary>
    /// Text of 128 UTF-16 characters stored inside a structure.
    /// </summary>
    [InlineArray(128)]
    public struct Text128
    {
        public ushort First;
    }

    /// <summary>
    /// Text of 256 UTF-16 characters stored inside a structure.
    /// </summary>
    [InlineArray(256)]
    public struct Text256
    {
        public ushort First;
    }

    /// <summary>
    /// Data of a window class (WNDCLASSW).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct WindowClass
    {
        public uint Style;
        public nint Procedure;
        public int ClassExtra;
        public int WindowExtra;
        public nint Instance;
        public nint Icon;
        public nint Cursor;
        public nint Background;
        public nint MenuName;
        public nint ClassName;
    }

    /// <summary>
    /// Position in physical pixels (POINT).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct NativePoint
    {
        public int X;
        public int Y;
    }

    [LibraryImport("shell32.dll", EntryPoint = "Shell_NotifyIconW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool ShellNotifyIcon(uint message, in NotifyIconData data);

    [LibraryImport("user32.dll", EntryPoint = "RegisterClassW", SetLastError = true)]
    public static partial ushort RegisterClass(in WindowClass windowClass);

    [LibraryImport("user32.dll", EntryPoint = "CreateWindowExW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    public static partial nint CreateWindow(
        uint extendedStyle, string className, string? name, uint style, int x, int y, int width, int height,
        nint parent, nint menu, nint instance, nint parameter);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool DestroyWindow(nint window);

    [LibraryImport("user32.dll", EntryPoint = "DefWindowProcW")]
    public static partial nint DefaultWindowProcedure(nint window, uint message, nint wParam, nint lParam);

    [LibraryImport("user32.dll", EntryPoint = "RegisterWindowMessageW", StringMarshalling = StringMarshalling.Utf16)]
    public static partial uint RegisterWindowMessage(string name);

    [LibraryImport("user32.dll", EntryPoint = "LoadImageW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    public static partial nint LoadImage(nint instance, string name, uint type, int width, int height, uint flags);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool DestroyIcon(nint icon);

    [LibraryImport("user32.dll")]
    public static partial int GetSystemMetrics(int index);

    [LibraryImport("user32.dll")]
    public static partial uint GetDpiForWindow(nint window);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool SetForegroundWindow(nint window);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool GetCursorPos(out NativePoint point);

    [LibraryImport("gdi32.dll", EntryPoint = "CreateRectRgn")]
    public static partial nint CreateRectangleRegion(int left, int top, int right, int bottom);

    [LibraryImport("user32.dll", EntryPoint = "SetWindowRgn")]
    public static partial int SetWindowRegion(nint window, nint region, [MarshalAs(UnmanagedType.Bool)] bool redraw);

    [LibraryImport("kernel32.dll", EntryPoint = "GetModuleHandleW", StringMarshalling = StringMarshalling.Utf16)]
    public static partial nint GetModuleHandle(string? name);
}
