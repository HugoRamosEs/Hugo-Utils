using System.Runtime.InteropServices;

namespace HugoUtils.Core.Interop;

/// <summary>
/// Functions of libwebp, the WebP library included with the app.
/// </summary>
internal static partial class WebpMethods
{
    /// <summary>
    /// Version of the structures below. The library checks it.
    /// </summary>
    public const int Version = 0x0210;

    private const string Library = "libwebp.dll";

    /// <summary>
    /// Receives each piece of the encoded file.
    /// </summary>
    /// <param name="data">Address of the bytes.</param>
    /// <param name="length">Number of bytes.</param>
    /// <param name="picture">Address of the picture.</param>
    /// <returns>1 to continue or 0 to stop.</returns>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate int Writer(nint data, nuint length, nint picture);

    [LibraryImport(Library, EntryPoint = "WebPConfigInitInternal")]
    public static partial int InitializeConfig(ref Config config, int preset, float quality, int version);

    [LibraryImport(Library, EntryPoint = "WebPPictureInitInternal")]
    public static partial int InitializePicture(ref Picture picture, int version);

    [LibraryImport(Library, EntryPoint = "WebPPictureImportBGRA")]
    public static partial int ImportPixels(ref Picture picture, ReadOnlySpan<byte> pixels, int stride);

    [LibraryImport(Library, EntryPoint = "WebPEncode")]
    public static partial int Encode(in Config config, ref Picture picture);

    [LibraryImport(Library, EntryPoint = "WebPPictureFree")]
    public static partial void FreePicture(ref Picture picture);

    // Only the fields that the app changes. The library fills in the rest.
    [StructLayout(LayoutKind.Sequential, Size = 116)]
    public struct Config
    {
        public int Lossless;
        public float Quality;
        public int Method;
    }

    [StructLayout(LayoutKind.Explicit, Size = 256)]
    public struct Picture
    {
        [FieldOffset(0)]
        public int UseArgb;

        [FieldOffset(8)]
        public int Width;

        [FieldOffset(12)]
        public int Height;

        [FieldOffset(96)]
        public nint Writer;
    }
}
