using System.Globalization;
using HugoUtils.Core.IO;

namespace HugoUtils.Core.Audio;

/// <summary>
/// Downloads the original audio with yt-dlp and converts it with the Windows MP3 encoder.
/// </summary>
/// <param name="toolsFolder">Folder with the tools.</param>
public sealed class YouTubeAudioDownloader(string toolsFolder) : IAudioDownloader
{
    private const char Separator = '\t';

    // The download takes most of the time, so it fills most of the progress bar.
    private const double DownloadShare = 0.8;

    private readonly YtDlp _tool = new(toolsFolder);

    /// <inheritdoc />
    public async Task<IReadOnlyList<AudioTrack>> GetTracksAsync(
        string link, bool includePlaylist, CancellationToken cancellationToken = default)
    {
        if (!YouTubeLink.TryParse(link, out Uri? address))
        {
            throw new ArgumentException("The link is not from YouTube.", nameof(link));
        }

        List<AudioTrack> tracks = [];
        await _tool.ExecuteAsync(
            [
                "--flat-playlist",
                includePlaylist ? "--yes-playlist" : "--no-playlist",
                "--print", $"%(id)s{Separator}%(title)s",
                "--", address.AbsoluteUri,
            ],
            line => AddTrack(tracks, line),
            cancellationToken);
        return tracks;
    }

    /// <inheritdoc />
    public async Task<string> DownloadAsync(
        AudioTrack track, string outputFolder, IProgress<double>? progress, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(track);
        DirectoryInfo workFolder = Directory.CreateTempSubdirectory("hugo-utils-");
        try
        {
            string audio = Path.Combine(workFolder.FullName, "audio.m4a");
            await _tool.ExecuteAsync(
                [
                    "--no-playlist",
                    "--format", "ba[ext=m4a][audio_channels<=?2]/ba[ext=m4a]",
                    "--fixup", "never",
                    "--newline",
                    "--progress-template", "%(progress.downloaded_bytes)s/%(progress.total_bytes)s",
                    "--output", audio,
                    "--", $"https://www.youtube.com/watch?v={track.Id}",
                ],
                line => progress?.Report(ParseProgress(line) * DownloadShare),
                cancellationToken);
            return await SaveAsync(track, audio, outputFolder, progress, cancellationToken);
        }
        finally
        {
            workFolder.Delete(recursive: true);
        }
    }

    /// <summary>
    /// Adds the video described by an output line, ignoring any other line.
    /// </summary>
    /// <param name="tracks">List that receives the video.</param>
    /// <param name="line">Output line of the tool.</param>
    internal static void AddTrack(List<AudioTrack> tracks, string line)
    {
        // A second attempt repeats the videos that the first one had already listed.
        if (line.Split(Separator, 2) is [{ Length: > 0 } id, string title] && tracks.All(track => track.Id != id))
        {
            tracks.Add(new AudioTrack(id, title));
        }
    }

    /// <summary>
    /// Reads a progress line with the format "downloaded/total".
    /// </summary>
    /// <param name="line">Output line of the tool.</param>
    /// <returns>Progress from 0 to 100, or 0 when it is unknown.</returns>
    internal static double ParseProgress(string line) =>
        line.Split('/') is [string downloaded, string total]
            && double.TryParse(downloaded, NumberStyles.Float, CultureInfo.InvariantCulture, out double done)
            && double.TryParse(total, NumberStyles.Float, CultureInfo.InvariantCulture, out double all)
            && all > 0
                ? Math.Clamp(done / all * 100, 0, 100)
                : 0;

    private static async Task<string> SaveAsync(
        AudioTrack track, string audio, string folder, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        string name = OutputFile.GetSafeName(track.Title, track.Id);
        FileStream output = OutputFile.Create(folder, name, "mp3");
        try
        {
            await using (output)
            {
                IProgress<double>? conversion = progress is null
                    ? null
                    : new Progress<double>(value => progress.Report((DownloadShare * 100) + (value * (1 - DownloadShare))));
                await Mp3Encoder.EncodeAsync(audio, output, conversion, cancellationToken);
            }

            return output.Name;
        }
        catch
        {
            // Do not leave incomplete files behind.
            File.Delete(output.Name);
            throw;
        }
    }
}
