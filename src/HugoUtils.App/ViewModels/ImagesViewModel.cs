using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HugoUtils.App.Services;
using HugoUtils.Core.Imaging;

namespace HugoUtils.App.ViewModels;

/// <summary>
/// Converts and resizes several images at once.
/// </summary>
public sealed partial class ImagesViewModel : WorkListViewModel
{
    private readonly IImageConverter _converter;
    private readonly IPickerService _picker;

    /// <summary>
    /// Initializes the page.
    /// </summary>
    /// <param name="converter">Image converter.</param>
    /// <param name="picker">Dialogs that choose files and folders.</param>
    /// <param name="notifications">Service that announces the end of the work.</param>
    /// <param name="localizer">Translated texts.</param>
    public ImagesViewModel(
        IImageConverter converter, IPickerService picker, INotificationService notifications, ILocalizer localizer)
        : base(localizer, picker, notifications)
    {
        _converter = converter;
        _picker = picker;
        OutputFolder = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
    }

    /// <summary>
    /// Gets or sets the selected format, in the order of <see cref="ImageFormat"/>.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasQuality))]
    public partial int FormatIndex { get; set; }

    /// <summary>
    /// Gets or sets the output width, or NaN to calculate it.
    /// </summary>
    [ObservableProperty]
    public partial double Width { get; set; } = double.NaN;

    /// <summary>
    /// Gets or sets the output height, or NaN to calculate it.
    /// </summary>
    [ObservableProperty]
    public partial double Height { get; set; } = double.NaN;

    /// <summary>
    /// Gets or sets whether the image keeps its proportions.
    /// </summary>
    [ObservableProperty]
    public partial bool KeepAspectRatio { get; set; } = true;

    /// <summary>
    /// Gets or sets the quality from 1 to 100.
    /// </summary>
    [ObservableProperty]
    public partial double Quality { get; set; } = 85;

    /// <summary>
    /// Gets whether the selected format has a quality setting.
    /// </summary>
    public bool HasQuality => (ImageFormat)FormatIndex is ImageFormat.Jpeg or ImageFormat.Webp;

    /// <inheritdoc />
    protected override int Parallelism => Math.Max(1, Environment.ProcessorCount / 2);

    /// <summary>
    /// Adds the supported images and ignores the repeated ones.
    /// </summary>
    /// <param name="paths">Paths of the files.</param>
    public void AddFiles(IEnumerable<string> paths)
    {
        IEnumerable<string> images = paths.Where(path =>
            ImageConverter.InputExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase)
            && Items.All(item => !item.Key.Equals(path, StringComparison.OrdinalIgnoreCase)));
        foreach (string path in images.ToList())
        {
            Items.Add(new WorkItem(path, Path.GetFileName(path), RemoveItem));
        }
    }

    /// <inheritdoc />
    protected override Task<string> ConvertAsync(WorkItem item, CancellationToken cancellationToken)
    {
        ConversionOptions options = new(
            (ImageFormat)FormatIndex, ToPixels(Width), ToPixels(Height), KeepAspectRatio, (int)Quality);
        string folder = OutputFolder;
        return Task.Run(() => _converter.ConvertAsync(item.Key, folder, options, cancellationToken), cancellationToken);
    }

    /// <summary>
    /// Accepts any error, because the Windows decoders report damaged images in many different ways.
    /// </summary>
    /// <param name="exception">Error to check.</param>
    /// <returns>Always true.</returns>
    protected override bool IsItemError(Exception exception) => true;

    private static int? ToPixels(double value) => double.IsNaN(value) ? null : (int)value;

    [RelayCommand]
    private async Task AddAsync() => AddFiles(await _picker.PickFilesAsync(ImageConverter.InputExtensions));
}
