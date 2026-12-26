using System.Diagnostics.CodeAnalysis;

namespace HugoUtils.Core.Audio;

/// <summary>
/// Validates YouTube links.
/// </summary>
public static class YouTubeLink
{
    private static readonly string[] s_hosts =
        ["youtube.com", "www.youtube.com", "m.youtube.com", "music.youtube.com", "youtu.be"];

    /// <summary>
    /// Reads a link and checks that it belongs to YouTube.
    /// </summary>
    /// <param name="text">Text written by the user.</param>
    /// <param name="link">Valid link, or null.</param>
    /// <returns>Whether the text is a YouTube link.</returns>
    public static bool TryParse(string? text, [NotNullWhen(true)] out Uri? link)
    {
        text = text?.Trim() ?? "";
        string address = text.Contains("://", StringComparison.Ordinal) ? text : $"https://{text}";
        return Uri.TryCreate(address, UriKind.Absolute, out link)
            && (link.Scheme == Uri.UriSchemeHttps || link.Scheme == Uri.UriSchemeHttp)
            && s_hosts.Contains(link.Host, StringComparer.OrdinalIgnoreCase)
            && link.PathAndQuery.Length > 1;
    }
}
