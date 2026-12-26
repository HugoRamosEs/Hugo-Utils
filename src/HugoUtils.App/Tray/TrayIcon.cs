using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HugoUtils.App.Interop;
using HugoUtils.App.Services;
using Microsoft.Win32;

namespace HugoUtils.App.Tray;

/// <summary>
/// Icon in the notification area. Windows App SDK has no control for it, so it uses the Windows API.
/// </summary>
internal sealed partial class TrayIcon : IDisposable
{
    private const string ClassName = "HugoUtilsTrayIcon";
    private const string ThemeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    private const uint AddIcon = 0;
    private const uint ModifyIcon = 1;
    private const uint DeleteIcon = 2;
    private const uint SetVersion = 4;
    private const uint CurrentVersion = 4;

    // MESSAGE | ICON | TIP | SHOWTIP
    private const uint AllFields = 0x1 | 0x2 | 0x4 | 0x80;

    private const uint CallbackMessage = 0x8001;
    private const uint SettingsChanged = 0x001A;
    private const uint ContextMenu = 0x007B;
    private const uint Selected = 0x0400;
    private const uint KeySelected = 0x0401;

    private const uint IconImage = 1;
    private const uint LoadFromFile = 0x10;
    private const int SmallIconSize = 49;

    private readonly uint _taskbarCreated = NativeMethods.RegisterWindowMessage("TaskbarCreated");

    // Kept in a field so it lives as long as the native window that calls it.
    private readonly NativeMethods.WindowProcedure _procedure;
    private readonly nint _window;
    private nint _icon;
    private string _tip = "";

    /// <summary>
    /// Creates the hidden window that receives the events of the icon.
    /// </summary>
    public TrayIcon()
    {
        _procedure = OnMessage;
        nint instance = NativeMethods.GetModuleHandle(null);
        nint name = Marshal.StringToHGlobalUni(ClassName);
        NativeMethods.RegisterClass(new NativeMethods.WindowClass
        {
            Procedure = Marshal.GetFunctionPointerForDelegate(_procedure),
            Instance = instance,
            ClassName = name,
        });
        Marshal.FreeHGlobal(name);

        _window = NativeMethods.CreateWindow(0, ClassName, null, 0, 0, 0, 0, 0, 0, 0, instance, 0);
        if (_window == 0)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }
    }

    /// <summary>
    /// Raised when the user clicks the icon.
    /// </summary>
    public event EventHandler? Clicked;

    /// <summary>
    /// Raised when the user asks for the menu.
    /// </summary>
    public event EventHandler? MenuRequested;

    /// <summary>
    /// Shows the icon.
    /// </summary>
    /// <param name="tip">Text shown when the mouse is over the icon.</param>
    public void Show(string tip)
    {
        _tip = tip;
        LoadIcon();
        Add();
    }

    /// <summary>
    /// Changes the text of the icon.
    /// </summary>
    /// <param name="tip">New text.</param>
    public void SetTip(string tip)
    {
        if (_tip != tip)
        {
            _tip = tip;
            NativeMethods.ShellNotifyIcon(ModifyIcon, CreateData());
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        NativeMethods.ShellNotifyIcon(DeleteIcon, CreateData());
        NativeMethods.DestroyWindow(_window);
        NativeMethods.DestroyIcon(_icon);
    }

    private nint OnMessage(nint window, uint message, nint wParam, nint lParam)
    {
        if (message == CallbackMessage)
        {
            switch ((uint)(lParam & 0xFFFF))
            {
                case Selected or KeySelected:
                    Clicked?.Invoke(this, EventArgs.Empty);
                    break;
                case ContextMenu:
                    MenuRequested?.Invoke(this, EventArgs.Empty);
                    break;
                default:
                    break;
            }
        }
        else if (message == _taskbarCreated)
        {
            // Explorer was restarted and has lost every icon.
            Add();
        }
        else if (message == SettingsChanged && _icon != 0)
        {
            LoadIcon();
            NativeMethods.ShellNotifyIcon(ModifyIcon, CreateData());
        }

        return NativeMethods.DefaultWindowProcedure(window, message, wParam, lParam);
    }

    private void Add()
    {
        NativeMethods.NotifyIconData data = CreateData();
        NativeMethods.ShellNotifyIcon(AddIcon, data);
        NativeMethods.ShellNotifyIcon(SetVersion, data);
    }

    private NativeMethods.NotifyIconData CreateData()
    {
        NativeMethods.NotifyIconData data = new()
        {
            Size = (uint)Unsafe.SizeOf<NativeMethods.NotifyIconData>(),
            Window = _window,
            Id = 1,
            Flags = AllFields,
            CallbackMessage = CallbackMessage,
            Icon = _icon,
            Version = CurrentVersion,
        };

        // Leave room for the final null character.
        MemoryMarshal.Cast<char, ushort>(_tip.AsSpan(0, Math.Min(_tip.Length, 127))).CopyTo(data.Tip);
        return data;
    }

    // Use the dark or the light drawing depending on the taskbar colour.
    private void LoadIcon()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(ThemeKey);
        bool isLight = key?.GetValue("SystemUsesLightTheme") is 1;
        int size = NativeMethods.GetSystemMetrics(SmallIconSize);
        nint previous = _icon;
        _icon = NativeMethods.LoadImage(
            0, AppPaths.Asset(isLight ? "TrayLight.ico" : "TrayDark.ico"), IconImage, size, size, LoadFromFile);
        if (previous != 0)
        {
            NativeMethods.DestroyIcon(previous);
        }
    }
}
