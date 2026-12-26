using Windows.Foundation;
using Windows.Media.MediaProperties;
using Windows.Media.Transcoding;
using Windows.Storage.Streams;

namespace HugoUtils.Core.Audio;

/// <summary>
/// Converts audio to MP3 with the encoder included in Windows.
/// </summary>
internal static class Mp3Encoder
{
    private const uint Bitrate = 320_000;
    private const uint SampleRate = 44_100;
    private const uint Channels = 2;
    private const uint BitsPerSample = 16;

    /// <summary>
    /// Converts an audio file to a 320 kbps MP3.
    /// </summary>
    /// <param name="source">Path of the audio file.</param>
    /// <param name="output">Stream that receives the MP3.</param>
    /// <param name="progress">Receives the progress from 0 to 100.</param>
    /// <param name="cancellationToken">Token that cancels the conversion.</param>
    /// <returns>Task that ends with the conversion.</returns>
    /// <exception cref="InvalidDataException">Windows cannot read the audio.</exception>
    public static async Task EncodeAsync(
        string source, Stream output, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        MediaEncodingProfile profile = MediaEncodingProfile.CreateMp3(AudioEncodingQuality.High);
        profile.Audio = AudioEncodingProperties.CreateMp3(SampleRate, Channels, Bitrate);
        profile.Audio.BitsPerSample = BitsPerSample;

        await using FileStream file = File.OpenRead(source);
        using IRandomAccessStream input = file.AsRandomAccessStream();
        using IRandomAccessStream target = output.AsRandomAccessStream();
        PrepareTranscodeResult result = await new MediaTranscoder()
            .PrepareStreamTranscodeAsync(input, target, profile)
            .AsTask(cancellationToken);
        if (!result.CanTranscode)
        {
            throw new InvalidDataException($"Windows cannot convert this audio: {result.FailureReason}.");
        }

        IAsyncActionWithProgress<double> conversion = result.TranscodeAsync();
        await (progress is null
            ? conversion.AsTask(cancellationToken)
            : conversion.AsTask(cancellationToken, progress));
    }
}
