namespace HugoUtils.Core.IO;

/// <summary>
/// Creates output files without overwriting the existing ones.
/// </summary>
internal static class OutputFile
{
    private const int MaxNameLength = 120;

    /// <summary>
    /// Creates a file, adding a number to its name if it is taken.
    /// </summary>
    /// <param name="folder">Folder of the new file.</param>
    /// <param name="name">Name without extension.</param>
    /// <param name="extension">Extension without the dot.</param>
    /// <returns>Open stream of the new file.</returns>
    public static FileStream Create(string folder, string name, string extension)
    {
        int copy = 1;
        while (true)
        {
            string path = Path.Combine(folder, copy == 1 ? $"{name}.{extension}" : $"{name} ({copy}).{extension}");
            try
            {
                return new FileStream(
                    path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 4096, FileOptions.Asynchronous);
            }
            catch (IOException) when (File.Exists(path))
            {
                // The name is taken: try the next one.
                copy++;
            }
        }
    }

    /// <summary>
    /// Turns any text into a valid file name.
    /// </summary>
    /// <param name="text">Text to convert, such as a video title.</param>
    /// <param name="fallback">Name used when the text has no valid characters.</param>
    /// <returns>File name without extension.</returns>
    public static string GetSafeName(string text, string fallback)
    {
        char[] invalid = Path.GetInvalidFileNameChars();
        string name = string.Concat(text.Select(character => invalid.Contains(character) ? '_' : character));
        name = name[..Math.Min(name.Length, MaxNameLength)].Trim(' ', '.');
        return name.Length == 0 ? fallback : name;
    }
}
