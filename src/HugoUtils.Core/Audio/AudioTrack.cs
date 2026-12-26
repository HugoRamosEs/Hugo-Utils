namespace HugoUtils.Core.Audio;

/// <summary>
/// Video whose audio can be saved.
/// </summary>
/// <param name="Id">YouTube identifier of the video.</param>
/// <param name="Title">Title of the video.</param>
public sealed record AudioTrack(string Id, string Title);
