using HugoUtils.Core.Imaging;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace HugoUtils.Core.Tests;

[TestClass]
public sealed class ImageConverterTests
{
    private static readonly ImageConverter s_converter = new();

    // Blue, green, red and alpha.
    private static readonly byte[] s_red = [0, 0, 255, 255];

    [TestMethod]
    [DataRow(ImageFormat.Png, 85, "89504E47", "photo.png")]
    [DataRow(ImageFormat.Jpeg, 85, "FFD8FF", "photo.jpg")]
    [DataRow(ImageFormat.Webp, 85, "52494646", "photo.webp")]
    [DataRow(ImageFormat.Webp, 100, "52494646", "photo.webp")]
    [DataRow(ImageFormat.Ico, 85, "00000100", "photo.ico")]
    public async Task Convert_WritesTheRequestedFormat(ImageFormat format, int quality, string signature, string name)
    {
        using TemporaryFolder folder = new();
        string source = await CreateImageAsync(folder.File("photo"), 300, 200, s_red);

        string output = await s_converter.ConvertAsync(
            source, folder.Path, new ConversionOptions(format, Quality: quality));

        Assert.AreEqual(folder.File(name), output);
        Assert.StartsWith(signature, Convert.ToHexString(await File.ReadAllBytesAsync(output)));
    }

    [TestMethod]
    public async Task Convert_ResizesAndNeverOverwrites()
    {
        using TemporaryFolder folder = new();
        string source = await CreateImageAsync(folder.File("photo.png"), 300, 200, s_red);
        long length = new FileInfo(source).Length;

        string output = await s_converter.ConvertAsync(
            source, folder.Path, new ConversionOptions(ImageFormat.Png, Width: 150));

        Assert.AreEqual(folder.File("photo (2).png"), output);
        Assert.AreEqual(length, new FileInfo(source).Length);
        (uint width, uint height, byte[] pixel) = await ReadImageAsync(output);
        Assert.AreEqual((150u, 100u), (width, height));
        CollectionAssert.AreEqual(s_red, pixel);
    }

    [TestMethod]
    public async Task Convert_UsesWhiteBackgroundForJpeg()
    {
        using TemporaryFolder folder = new();
        string source = await CreateImageAsync(folder.File("logo.png"), 32, 32, [0, 0, 0, 0]);

        string output = await s_converter.ConvertAsync(source, folder.Path, new ConversionOptions(ImageFormat.Jpeg));

        (_, _, byte[] pixel) = await ReadImageAsync(output);
        CollectionAssert.AreEqual(new byte[] { 255, 255, 255, 255 }, pixel);
    }

    [TestMethod]
    public async Task Convert_KeepsTheColorOfTransparentPixels()
    {
        using TemporaryFolder folder = new();
        byte[] color = [0, 0, 255, 128];
        string source = await CreateImageAsync(folder.File("logo.png"), 32, 32, color);

        string output = await s_converter.ConvertAsync(source, folder.Path, new ConversionOptions(ImageFormat.Png));

        (_, _, byte[] pixel) = await ReadImageAsync(output);
        CollectionAssert.AreEqual(color, pixel);
    }

    [TestMethod]
    public async Task Convert_WritesEveryIconSize()
    {
        using TemporaryFolder folder = new();
        string source = await CreateImageAsync(folder.File("logo.png"), 512, 256, s_red);

        byte[] icon = await File.ReadAllBytesAsync(
            await s_converter.ConvertAsync(source, folder.Path, new ConversionOptions(ImageFormat.Ico)));

        Assert.AreEqual(7, icon[4]);
        byte[] sizes = [.. Enumerable.Range(0, 7).Select(index => icon[6 + (index * 16)])];
        CollectionAssert.AreEqual(new byte[] { 16, 24, 32, 48, 64, 128, 0 }, sizes);
    }

    [TestMethod]
    public async Task Convert_FailsWithInvalidImages()
    {
        using TemporaryFolder folder = new();
        await File.WriteAllTextAsync(folder.File("text.png"), "not an image");
        await Assert.ThrowsAsync<Exception>(() => s_converter.ConvertAsync(
            folder.File("text.png"), folder.Path, new ConversionOptions(ImageFormat.Jpeg)));
        Assert.HasCount(1, Directory.GetFiles(folder.Path));
    }

    [TestMethod]
    [DataRow(null, null, true, 400, 200)]
    [DataRow(100, null, true, 100, 50)]
    [DataRow(null, 100, true, 200, 100)]
    [DataRow(100, 100, true, 100, 50)]
    [DataRow(100, 100, false, 100, 100)]
    [DataRow(100, null, false, 100, 200)]
    public void OutputSize_RespectsTheOptions(int? width, int? height, bool keep, int expectedWidth, int expectedHeight)
    {
        (int Width, int Height) size = ImageConverter.GetOutputSize(
            400, 200, new ConversionOptions(ImageFormat.Png, width, height, keep));
        Assert.AreEqual((expectedWidth, expectedHeight), size);
    }

    private static async Task<string> CreateImageAsync(string path, int width, int height, byte[] color)
    {
        await using FileStream file = File.Create(path);
        using IRandomAccessStream stream = file.AsRandomAccessStream();
        BitmapEncoder encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream);
        byte[] pixels = [.. Enumerable.Repeat(color, width * height).SelectMany(pixel => pixel)];
        encoder.SetPixelData(
            BitmapPixelFormat.Bgra8, BitmapAlphaMode.Straight, (uint)width, (uint)height, 96, 96, pixels);
        await encoder.FlushAsync();
        return path;
    }

    // Returns the size and the first pixel.
    private static async Task<(uint Width, uint Height, byte[] Pixel)> ReadImageAsync(string path)
    {
        await using FileStream file = File.OpenRead(path);
        using IRandomAccessStream stream = file.AsRandomAccessStream();
        BitmapDecoder decoder = await BitmapDecoder.CreateAsync(stream);
        PixelDataProvider pixels = await decoder.GetPixelDataAsync(
            BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Straight,
            new BitmapTransform(),
            ExifOrientationMode.IgnoreExifOrientation,
            ColorManagementMode.DoNotColorManage);
        return (decoder.PixelWidth, decoder.PixelHeight, pixels.DetachPixelData()[..4]);
    }
}
