namespace HugoUtils.Core.Audio;

/// <summary>
/// Saves the audio of YouTube videos as MP3 files.
/// </summary>
public interface IAudioDownloader
{
    /// <summary>
    /// Lists the videos of a link.
    /// </summary>
    /// <param name="link">Link to a YouTube video or playlist.</param>
    /// <param name="includePlaylist">Whether a video link that belongs to a playlist returns the whole list.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    /// <returns>Available videos.</returns>
    /// <exception cref="ArgumentException">The link is not from YouTube.</exception>
    /// <exception cref="HttpRequestException">There is no connection.</exception>
    /// <exception cref="YouTubeException">The link is not available.</exception>
    Task<IReadOnlyList<AudioTrack>> GetTracksAsync(
        string link, bool includePlaylist, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves the audio of a video as a 320 kbps MP3 file.
    /// </summary>
    /// <param name="track">Video to download.</param>
    /// <param name="outputFolder">Folder where the file is saved.</param>
    /// <param name="progress">Receives the progress from 0 to 100.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    /// <returns>Path of the new file.</returns>
    /// <exception cref="HttpRequestException">There is no connection.</exception>
    /// <exception cref="YouTubeException">The video is not available.</exception>
    Task<string> DownloadAsync(
        AudioTrack track, string outputFolder, IProgress<double>? progress, CancellationToken cancellationToken = default);
}
