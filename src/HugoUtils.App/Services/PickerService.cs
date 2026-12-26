using Microsoft.Windows.Storage.Pickers;

namespace HugoUtils.App.Services;

/// <summary>
/// Opens the dialogs over the main window.
/// </summary>
/// <param name="windows">Service that knows the main window.</param>
internal sealed class PickerService(IWindowService windows) : IPickerService
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> PickFilesAsync(IEnumerable<string> extensions)
    {
        FileOpenPicker picker = new(windows.WindowId);
        foreach (string extension in extensions)
        {
            picker.FileTypeFilter.Add(extension);
        }

        IReadOnlyList<PickFileResult> files = await picker.PickMultipleFilesAsync();
        return [.. files.Select(file => file.Path)];
    }

    /// <inheritdoc />
    public async Task<string?> PickFolderAsync()
    {
        FolderPicker picker = new(windows.WindowId);
        return (await picker.PickSingleFolderAsync())?.Path;
    }
}
