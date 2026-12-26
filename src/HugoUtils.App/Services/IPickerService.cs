namespace HugoUtils.App.Services;

/// <summary>
/// Shows the Windows dialogs that choose files and folders.
/// </summary>
public interface IPickerService
{
    /// <summary>
    /// Asks for one or more files.
    /// </summary>
    /// <param name="extensions">Allowed extensions, with the dot.</param>
    /// <returns>Paths of the files, or an empty list if the user cancels.</returns>
    Task<IReadOnlyList<string>> PickFilesAsync(IEnumerable<string> extensions);

    /// <summary>
    /// Asks for a folder.
    /// </summary>
    /// <returns>Path of the folder, or null if the user cancels.</returns>
    Task<string?> PickFolderAsync();
}
