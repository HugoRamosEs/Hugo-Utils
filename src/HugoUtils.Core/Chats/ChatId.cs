using System.Text;
using System.Text.RegularExpressions;

namespace HugoUtils.Core.Chats;

/// <summary>
/// Finds chat identifiers inside names and texts. Every assistant uses GUIDs.
/// </summary>
internal static partial class ChatId
{
    /// <summary>
    /// Gets the last identifier of a file or folder name.
    /// </summary>
    /// <param name="name">Name or path.</param>
    /// <returns>Identifier in lower case, or null if there is none.</returns>
    public static string? Find(string name) =>
        GuidPattern().Matches(name).LastOrDefault()?.Value.ToLowerInvariant();

    /// <summary>
    /// Checks whether a text mentions one of the identifiers.
    /// </summary>
    /// <param name="text">Text to check.</param>
    /// <param name="ids">Identifiers in lower case.</param>
    /// <returns>Whether the text mentions any of them.</returns>
    public static bool IsMentioned(string text, IReadOnlySet<string> ids) =>
        GuidPattern().Matches(text).Any(match => ids.Contains(match.Value.ToLowerInvariant()))
        || EncodedPattern().Matches(text).Any(match => ids.Contains(Decode(match.Value)));

    // VS Code writes the identifier of its own chats in Base64, which always takes 48 characters.
    private static string Decode(string value)
    {
        Span<byte> bytes = stackalloc byte[36];
        return Convert.TryFromBase64String(value, bytes, out int length)
            ? Encoding.ASCII.GetString(bytes[..length]).ToLowerInvariant()
            : "";
    }

    [GeneratedRegex("[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}", RegexOptions.IgnoreCase)]
    private static partial Regex GuidPattern();

    [GeneratedRegex("(?<![A-Za-z0-9])[A-Za-z0-9]{48}(?![A-Za-z0-9])")]
    private static partial Regex EncodedPattern();
}
