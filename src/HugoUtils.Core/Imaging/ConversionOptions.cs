namespace HugoUtils.Core.Imaging;

/// <summary>
/// Conversion preferences.
/// </summary>
/// <param name="Format">Output format.</param>
/// <param name="Width">Output width, or null to calculate it.</param>
/// <param name="Height">Output height, or null to calculate it.</param>
/// <param name="KeepAspectRatio">Fits the image inside the given size without stretching it.</param>
/// <param name="Quality">Quality from 1 to 100 for JPEG and WebP.</param>
public sealed record ConversionOptions(
    ImageFormat Format, int? Width = null, int? Height = null, bool KeepAspectRatio = true, int Quality = 85);
