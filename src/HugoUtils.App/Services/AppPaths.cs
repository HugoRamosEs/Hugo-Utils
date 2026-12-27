using System.Reflection;

namespace HugoUtils.App.Services;

/// <summary>
/// Locations of the application data.
/// </summary>
internal static class AppPaths
{
    // Only the portable version includes this folder.
    private static readonly string s_portableData = Path.Combine(AppContext.BaseDirectory, "Data");

    /// <summary>
    /// Gets whether this is the portable version.
    /// </summary>
    public static bool IsPortable { get; } = Directory.Exists(s_portableData);

    /// <summary>
    /// Gets whether the portable version is in a folder where it can save files.
    /// </summary>
    public static bool IsPortableWritable { get; } = IsPortable && CanWrite(s_portableData);

    private static readonly string s_data = IsPortableWritable
        ? s_portableData
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Hugo-Utils");

    /// <summary>
    /// Gets the version of the application.
    /// </summary>
    public static Version Version { get; } =
        Version.Parse(Assembly.GetExecutingAssembly().GetName().Version!.ToString(fieldCount: 3));

    /// <summary>
    /// Gets the path of the settings file.
    /// </summary>
    public static string Settings => Path.Combine(s_data, "settings.json");

    /// <summary>
    /// Gets the folder of the downloaded updates, which Windows can clean at any time.
    /// </summary>
    public static string Updates => Path.Combine(Path.GetTempPath(), "Hugo-Utils");

    /// <summary>
    /// Gets the path of the program that the installer creates to uninstall the app.
    /// </summary>
    public static string Uninstaller => Path.Combine(AppContext.BaseDirectory, "unins000.exe");

    /// <summary>
    /// Gets the path of the error log.
    /// </summary>
    public static string ErrorLog => Path.Combine(s_data, "error.log");

    /// <summary>
    /// Gets the path of a file in the assets folder.
    /// </summary>
    /// <param name="name">Name of the file.</param>
    /// <returns>Full path.</returns>
    public static string Asset(string name) => Path.Combine(AppContext.BaseDirectory, "Assets", name);

    private static bool CanWrite(string folder)
    {
        try
        {
            string path = Path.Combine(folder, Path.GetRandomFileName());
            using FileStream file = new(
                path, FileMode.CreateNew, FileAccess.Write, FileShare.None, bufferSize: 1, FileOptions.DeleteOnClose);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
