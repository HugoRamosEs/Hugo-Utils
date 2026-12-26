namespace HugoUtils.Core.Imaging;

/// <summary>
/// Formats the converter can write.
/// </summary>
public enum ImageFormat
{
    /// <summary>
    /// Lossless, with transparency.
    /// </summary>
    Png,

    /// <summary>
    /// Lossy, without transparency.
    /// </summary>
    Jpeg,

    /// <summary>
    /// Lossy, with transparency.
    /// </summary>
    Webp,

    /// <summary>
    /// Windows icon with several sizes.
    /// </summary>
    Ico,
}
