namespace HugoUtils.Core.Audio;

/// <summary>
/// YouTube did not allow reading or downloading a video.
/// </summary>
/// <param name="message">Reason given by yt-dlp.</param>
public sealed class YouTubeException(string message) : IOException(message);
