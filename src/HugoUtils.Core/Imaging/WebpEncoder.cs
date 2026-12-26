using System.Runtime.InteropServices;
using HugoUtils.Core.Interop;

namespace HugoUtils.Core.Imaging;

/// <summary>
/// Writes WebP images, the only format of the converter that Windows cannot write.
/// </summary>
internal static class WebpEncoder
{
    private const int LosslessQuality = 100;

    /// <summary>
    /// Encodes an image.
    /// </summary>
    /// <param name="pixels">Pixels with 4 bytes each: blue, green, red and alpha.</param>
    /// <param name="width">Width in pixels.</param>
    /// <param name="height">Height in pixels.</param>
    /// <param name="quality">Quality from 1 to 100, where 100 is lossless.</param>
    /// <returns>Content of the WebP file.</returns>
    /// <exception cref="InvalidDataException">The image could not be encoded.</exception>
    public static byte[] Encode(ReadOnlySpan<byte> pixels, int width, int height, int quality)
    {
        // The method sets the balance between speed and size. These values are the ones that Chrome uses.
        bool isLossless = quality == LosslessQuality;
        WebpMethods.Config config = default;
        Check(WebpMethods.InitializeConfig(ref config, preset: 0, isLossless ? 75 : quality, WebpMethods.Version));
        config.Lossless = isLossless ? 1 : 0;
        config.Method = isLossless ? 0 : 3;

        using MemoryStream output = new();
        WebpMethods.Writer writer = (data, length, _) =>
        {
            byte[] piece = new byte[(int)length];
            Marshal.Copy(data, piece, 0, piece.Length);
            output.Write(piece);
            return 1;
        };

        WebpMethods.Picture picture = default;
        Check(WebpMethods.InitializePicture(ref picture, WebpMethods.Version));
        picture.UseArgb = config.Lossless;
        picture.Width = width;
        picture.Height = height;
        picture.Writer = Marshal.GetFunctionPointerForDelegate(writer);
        try
        {
            Check(WebpMethods.ImportPixels(ref picture, pixels, width * 4));
            Check(WebpMethods.Encode(in config, ref picture));
            return output.ToArray();
        }
        finally
        {
            WebpMethods.FreePicture(ref picture);
            GC.KeepAlive(writer);
        }
    }

    private static void Check(int result)
    {
        if (result == 0)
        {
            throw new InvalidDataException("The image could not be encoded.");
        }
    }
}
