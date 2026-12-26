namespace HugoUtils.Core.Maintenance;

/// <summary>
/// Deletes old temporary files and skips the ones in use.
/// </summary>
internal static class TempCleaner
{
    // Recent files may belong to a running program or installer.
    private static readonly TimeSpan s_minimumAge = TimeSpan.FromDays(1);

    // Never follow links: they could lead outside the temporary folder.
    private static readonly EnumerationOptions s_options = new()
    {
        IgnoreInaccessible = true,
        AttributesToSkip = FileAttributes.ReparsePoint,
    };

    /// <summary>
    /// Cleans a folder and its subfolders.
    /// </summary>
    /// <param name="folder">Path of the folder.</param>
    public static void Clean(string folder)
    {
        DirectoryInfo directory = new(folder);
        if (directory.Exists)
        {
            Clean(directory, DateTime.UtcNow - s_minimumAge);
        }
    }

    private static void Clean(DirectoryInfo directory, DateTime limit)
    {
        foreach (FileInfo file in directory.EnumerateFiles("*", s_options))
        {
            if (file.LastWriteTimeUtc < limit && file.CreationTimeUtc < limit)
            {
                TryDelete(file);
            }
        }

        foreach (DirectoryInfo child in directory.EnumerateDirectories("*", s_options))
        {
            // Read the date first because deleting its files updates it.
            bool isOld = child.LastWriteTimeUtc < limit && child.CreationTimeUtc < limit;
            Clean(child, limit);
            if (isOld)
            {
                TryDelete(child);
            }
        }
    }

    private static void TryDelete(FileSystemInfo item)
    {
        try
        {
            item.Attributes = FileAttributes.Normal;
            item.Delete();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // In use, protected or not empty.
        }
    }
}
