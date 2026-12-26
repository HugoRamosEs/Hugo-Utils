namespace HugoUtils.Core.Imaging;

/// <summary>
/// Resizes images and converts them to other formats.
/// </summary>
public interface IImageConverter
{
    /// <summary>
    /// Converts a file without overwriting any existing one.
    /// </summary>
    /// <param name="source">Path of the image to convert.</param>
    /// <param name="outputFolder">Folder where the new image is saved.</param>
    /// <param name="options">Format, size and quality.</param>
    /// <param name="cancellationToken">Token that cancels the conversion.</param>
    /// <returns>Path of the new image.</returns>
    Task<string> ConvertAsync(
        string source, string outputFolder, ConversionOptions options, CancellationToken cancellationToken = default);
}
