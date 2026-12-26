using HugoUtils.Core.IO;
using Windows.Foundation;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace HugoUtils.Core.Imaging;

/// <summary>
/// Resizes images and converts them to other formats.
/// </summary>
public sealed class ImageConverter : IImageConverter
{
    private const int MaxDimension = 16383;
    private const int BytesPerPixel = 4;
    private const double Dpi = 96;

    private static readonly int[] s_iconSizes = [16, 24, 32, 48, 64, 128, 256];

    /// <summary>
    /// Gets the file types offered when choosing images.
    /// </summary>
    public static IReadOnlyList<string> InputExtensions { get; } =
        [".png", ".jpg", ".jpeg", ".webp", ".gif", ".bmp", ".ico", ".tif", ".tiff", ".heic", ".avif", ".jxl"];

    /// <inheritdoc />
    public async Task<string> ConvertAsync(
        string source, string outputFolder, ConversionOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        byte[] content = await File.ReadAllBytesAsync(source, cancellationToken);
        using IRandomAccessStream stream = new MemoryStream(content).AsRandomAccessStream();
        BitmapDecoder decoder = await BitmapDecoder.CreateAsync(stream).AsTask(cancellationToken);
        (int width, int height) = GetOutputSize(
            (int)decoder.OrientedPixelWidth, (int)decoder.OrientedPixelHeight, options);

        byte[] output = options.Format == ImageFormat.Ico
            ? await EncodeIconAsync(decoder, width, height, cancellationToken)
            : await EncodeAsync(decoder, width, height, options, cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();
        string extension = options.Format == ImageFormat.Jpeg ? "jpg" : options.Format.ToString().ToLowerInvariant();
        await using FileStream file = OutputFile.Create(
            outputFolder, Path.GetFileNameWithoutExtension(source), extension);
        await file.WriteAsync(output, cancellationToken);
        return file.Name;
    }

    /// <summary>
    /// Calculates the size of the new image.
    /// </summary>
    /// <param name="width">Original width.</param>
    /// <param name="height">Original height.</param>
    /// <param name="options">Requested size.</param>
    /// <returns>Width and height in pixels.</returns>
    internal static (int Width, int Height) GetOutputSize(int width, int height, ConversionOptions options)
    {
        double scaleX = (double)(options.Width ?? width) / width;
        double scaleY = (double)(options.Height ?? height) / height;
        if (options.KeepAspectRatio)
        {
            // With a single value the other side follows it. With both, the image fits inside.
            double scale = (options.Width, options.Height) switch
            {
                (not null, null) => scaleX,
                (null, not null) => scaleY,
                _ => Math.Min(scaleX, scaleY),
            };
            (scaleX, scaleY) = (scale, scale);
        }

        return (Scale(width, scaleX), Scale(height, scaleY));

        static int Scale(int size, double scale) => (int)Math.Clamp(Math.Round(size * scale), 1, MaxDimension);
    }

    private static async Task<byte[]> EncodeAsync(
        BitmapDecoder decoder, int width, int height, ConversionOptions options, CancellationToken cancellationToken)
    {
        byte[] pixels = await DecodeAsync(decoder, width, height, cancellationToken);
        switch (options.Format)
        {
            case ImageFormat.Jpeg:
                AddWhiteBackground(pixels);
                return await EncodeJpegAsync(pixels, width, height, options.Quality, cancellationToken);
            case ImageFormat.Webp:
                RemovePremultiplication(pixels);
                return WebpEncoder.Encode(pixels, width, height, options.Quality);
            default:
                return await EncodePngAsync(pixels, width, height, cancellationToken);
        }
    }

    // Decode, rotate according to the camera orientation and resize in a single step.
    // The colors are multiplied by their transparency, so resizing does not create dark borders.
    private static async Task<byte[]> DecodeAsync(
        BitmapDecoder decoder, int width, int height, CancellationToken cancellationToken)
    {
        bool isRotated = decoder.PixelWidth != decoder.OrientedPixelWidth;
        BitmapTransform transform = new()
        {
            ScaledWidth = (uint)(isRotated ? height : width),
            ScaledHeight = (uint)(isRotated ? width : height),
            InterpolationMode = BitmapInterpolationMode.Fant,
        };
        PixelDataProvider pixels = await decoder.GetPixelDataAsync(
            BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Premultiplied,
            transform,
            ExifOrientationMode.RespectExifOrientation,
            ColorManagementMode.ColorManageToSRgb).AsTask(cancellationToken);
        return pixels.DetachPixelData();
    }

    private static Task<byte[]> EncodePngAsync(
        byte[] pixels, int width, int height, CancellationToken cancellationToken)
    {
        RemovePremultiplication(pixels);
        return EncodeWithWindowsAsync(
            BitmapEncoder.PngEncoderId, [], pixels, BitmapAlphaMode.Straight, width, height, cancellationToken);
    }

    private static Task<byte[]> EncodeJpegAsync(
        byte[] pixels, int width, int height, int quality, CancellationToken cancellationToken)
    {
        BitmapPropertySet options = new() { ["ImageQuality"] = new BitmapTypedValue(quality / 100f, PropertyType.Single) };
        return EncodeWithWindowsAsync(
            BitmapEncoder.JpegEncoderId, options, pixels, BitmapAlphaMode.Ignore, width, height, cancellationToken);
    }

    private static async Task<byte[]> EncodeWithWindowsAsync(
        Guid format,
        BitmapPropertySet options,
        byte[] pixels,
        BitmapAlphaMode alpha,
        int width,
        int height,
        CancellationToken cancellationToken)
    {
        using MemoryStream output = new();
        using IRandomAccessStream stream = output.AsRandomAccessStream();
        BitmapEncoder encoder = await BitmapEncoder.CreateAsync(format, stream, options).AsTask(cancellationToken);
        encoder.SetPixelData(BitmapPixelFormat.Bgra8, alpha, (uint)width, (uint)height, Dpi, Dpi, pixels);
        await encoder.FlushAsync().AsTask(cancellationToken);
        return output.ToArray();
    }

    // The files store the original colors, without multiplying them by their transparency.
    private static void RemovePremultiplication(Span<byte> pixels)
    {
        for (int i = 0; i < pixels.Length; i += BytesPerPixel)
        {
            int alpha = pixels[i + 3];
            if (alpha is 0 or byte.MaxValue)
            {
                continue;
            }

            for (int channel = i; channel < i + 3; channel++)
            {
                pixels[channel] = (byte)Math.Min(byte.MaxValue, ((pixels[channel] * byte.MaxValue) + (alpha / 2)) / alpha);
            }
        }
    }

    // JPEG has no transparency, so use a white background instead of black.
    private static void AddWhiteBackground(Span<byte> pixels)
    {
        for (int i = 0; i < pixels.Length; i += BytesPerPixel)
        {
            int white = byte.MaxValue - pixels[i + 3];
            if (white > 0)
            {
                pixels[i] += (byte)white;
                pixels[i + 1] += (byte)white;
                pixels[i + 2] += (byte)white;
            }
        }
    }

    private static async Task<byte[]> EncodeIconAsync(
        BitmapDecoder decoder, int width, int height, CancellationToken cancellationToken)
    {
        int largest = Math.Max(width, height);
        List<(int Size, byte[] Png)> images = [];
        foreach (int size in s_iconSizes.Where(size => size <= largest || size == s_iconSizes[0]))
        {
            double scale = (double)size / largest;
            int imageWidth = Math.Max(1, (int)Math.Round(width * scale));
            int imageHeight = Math.Max(1, (int)Math.Round(height * scale));
            byte[] image = await DecodeAsync(decoder, imageWidth, imageHeight, cancellationToken);
            byte[] square = CenterInSquare(image, imageWidth, imageHeight, size);
            images.Add((size, await EncodePngAsync(square, size, size, cancellationToken)));
        }

        return WriteIcon(images);
    }

    // The rest of the square stays transparent.
    private static byte[] CenterInSquare(ReadOnlySpan<byte> image, int width, int height, int size)
    {
        byte[] square = new byte[size * size * BytesPerPixel];
        int rowLength = width * BytesPerPixel;
        int left = (size - width) / 2 * BytesPerPixel;
        int top = (size - height) / 2;
        for (int row = 0; row < height; row++)
        {
            image.Slice(row * rowLength, rowLength)
                .CopyTo(square.AsSpan(((top + row) * size * BytesPerPixel) + left));
        }

        return square;
    }

    // ICO layout: a 6-byte header, a 16-byte entry per image and then the PNG data.
    private static byte[] WriteIcon(List<(int Size, byte[] Png)> images)
    {
        using MemoryStream stream = new();
        using BinaryWriter writer = new(stream);
        writer.Write((ushort)0);
        writer.Write((ushort)1);
        writer.Write((ushort)images.Count);

        int offset = 6 + (16 * images.Count);
        foreach ((int size, byte[] png) in images)
        {
            // A size of 256 is stored as 0.
            writer.Write((byte)size);
            writer.Write((byte)size);
            writer.Write((ushort)0);
            writer.Write((ushort)1);
            writer.Write((ushort)32);
            writer.Write(png.Length);
            writer.Write(offset);
            offset += png.Length;
        }

        foreach ((_, byte[] png) in images)
        {
            writer.Write(png);
        }

        return stream.ToArray();
    }
}
