using Microsoft.Win32;

namespace HugoUtils.Core.Settings;

/// <summary>
/// Controls whether the app starts with Windows for the current user.
/// </summary>
public static class StartupRegistration
{
    /// <summary>
    /// Argument that starts the app in the notification area, without a window.
    /// </summary>
    public const string BackgroundArgument = "--background";

    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "Hugo-Utils";

    private static string Command => $"\"{Environment.ProcessPath}\" {BackgroundArgument}";

    /// <summary>
    /// Gets or sets whether this copy of the app starts with Windows.
    /// </summary>
    public static bool IsEnabled
    {
        get => Command.Equals(GetRegisteredCommand(), StringComparison.OrdinalIgnoreCase);

        set
        {
            using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (value)
            {
                key.SetValue(ValueName, Command);
            }
            else if (IsEnabled)
            {
                key.DeleteValue(ValueName, throwOnMissingValue: false);
            }
        }
    }

    /// <summary>
    /// Registers the app again if its folder was moved after enabling the start with Windows.
    /// </summary>
    public static void Repair()
    {
        // The path is the text between the first two quotes.
        if (GetRegisteredCommand()?.Split('"') is [_, string path, ..] && !File.Exists(path))
        {
            IsEnabled = true;
        }
    }

    private static string? GetRegisteredCommand()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(ValueName) as string;
    }
}
