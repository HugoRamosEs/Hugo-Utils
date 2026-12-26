using HugoUtils.App.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;

namespace HugoUtils.App.Views;

/// <summary>
/// Page that converts images.
/// </summary>
public sealed partial class ImagesPage : Page
{
    /// <summary>
    /// Initializes the page.
    /// </summary>
    public ImagesPage() => InitializeComponent();

    /// <summary>
    /// Gets the view model.
    /// </summary>
    public ImagesViewModel ViewModel { get; } = App.GetService<ImagesViewModel>();

    private void OnDragOver(object sender, DragEventArgs e)
    {
        if (ViewModel.IsIdle && e.DataView.Contains(StandardDataFormats.StorageItems))
        {
            e.AcceptedOperation = DataPackageOperation.Copy;
        }
    }

    private async void OnDrop(object sender, DragEventArgs e)
    {
        IReadOnlyList<IStorageItem> items = await e.DataView.GetStorageItemsAsync();
        ViewModel.AddFiles(items.OfType<StorageFile>().Select(file => file.Path));
    }
}
