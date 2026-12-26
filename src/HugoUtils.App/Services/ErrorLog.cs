namespace HugoUtils.App.Services;

/// <summary>
/// Saves the last unexpected error so it can be reported.
/// </summary>
internal static class ErrorLog
{
    /// <summary>
    /// Writes an error, replacing the previous one.
    /// </summary>
    /// <param name="exception">Unexpected error.</param>
    public static void Write(Exception exception)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(AppPaths.ErrorLog)!);
            File.WriteAllText(AppPaths.ErrorLog, $"{DateTimeOffset.Now:O}{Environment.NewLine}{exception}");
        }
        catch (IOException)
        {
            // Logging must never cause a second error.
        }
    }
}
