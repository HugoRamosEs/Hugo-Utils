using System.Text.Json;
using System.Text.Json.Nodes;

namespace HugoUtils.Core.Chats;

/// <summary>
/// Reads the files where the assistants save the chats.
/// </summary>
internal static class ChatFiles
{
    private const int MaximumTitle = 120;
    private const int EdgeLength = 128 * 1024;
    private const int StartLines = 50;

    /// <summary>
    /// Gets the files and folders whose name has a chat identifier.
    /// </summary>
    /// <param name="folders">Folders to check. The ones that do not exist are ignored.</param>
    /// <returns>Paths grouped by chat.</returns>
    public static ILookup<string, string> GroupById(params IEnumerable<string> folders) => folders
        .SelectMany(folder => GetEntries(folder))
        .Select(path => (Id: ChatId.Find(Path.GetFileName(path)), Path: path))
        .Where(entry => entry.Id is not null)
        .ToLookup(entry => entry.Id!, entry => entry.Path);

    /// <summary>
    /// Gets the content of a folder.
    /// </summary>
    /// <param name="folder">Folder to read.</param>
    /// <param name="pattern">Pattern of the names.</param>
    /// <param name="recursive">Whether the subfolders are included.</param>
    /// <returns>Paths of the files and folders, or nothing if the folder does not exist.</returns>
    public static IEnumerable<string> GetEntries(string folder, string pattern = "*", bool recursive = false) =>
        Directory.Exists(folder)
            ? Directory.EnumerateFileSystemEntries(folder, pattern, new EnumerationOptions
            {
                IgnoreInaccessible = true,
                RecurseSubdirectories = recursive,
            })
            : [];

    /// <summary>
    /// Reads the first and the last lines of a log. A chat can take hundreds of megabytes and its title is there.
    /// </summary>
    /// <param name="path">Path of a file with a JSON object per line.</param>
    /// <returns>Objects read, in order.</returns>
    public static List<JsonNode> ReadEdges(string path)
    {
        try
        {
            using FileStream stream = OpenShared(path);
            string text = ReadBlock(stream, 0);
            if (stream.Length > EdgeLength)
            {
                text += '\n' + ReadBlock(stream, Math.Max(EdgeLength, stream.Length - EdgeLength));
            }

            return [.. text.Split('\n').Select(Parse).OfType<JsonNode>()];
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    /// <summary>
    /// Finds a property in the first lines of a log, which can be very long if they have images.
    /// </summary>
    /// <param name="path">Path of a file with a JSON object per line.</param>
    /// <param name="name">Name of the property.</param>
    /// <returns>Objects that mention the property.</returns>
    public static List<JsonNode> ReadStart(string path, string name)
    {
        try
        {
            using StreamReader reader = new(OpenShared(path));
            List<JsonNode> found = [];
            for (int line = 0; line < StartLines && reader.ReadLine() is { } text; line++)
            {
                if (text.Contains(name, StringComparison.Ordinal) && Parse(text) is { } node)
                {
                    found.Add(node);
                }
            }

            return found;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    /// <summary>
    /// Parses a JSON text.
    /// </summary>
    /// <param name="json">Text to parse.</param>
    /// <returns>Object or array, or null if the text is not valid.</returns>
    public static JsonNode? Parse(string json)
    {
        try
        {
            return JsonNode.Parse(json) is JsonNode node and (JsonObject or JsonArray) ? node : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Reads a value inside nested objects.
    /// </summary>
    /// <param name="node">Object to read.</param>
    /// <param name="path">Name of each property.</param>
    /// <returns>Value as text, or an empty text if it does not exist.</returns>
    public static string GetText(JsonNode? node, params ReadOnlySpan<string> path)
    {
        foreach (string name in path)
        {
            node = (node as JsonObject)?[name];
        }

        return node is JsonValue value ? value.ToString() : "";
    }

    /// <summary>
    /// Converts a message into a title of one line.
    /// </summary>
    /// <param name="message">Text of the message.</param>
    /// <returns>Title, or an empty text if the assistant wrote the message by itself.</returns>
    public static string ToTitle(string message)
    {
        string title = string.Join(' ', message.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (title.StartsWith('<'))
        {
            return "";
        }

        return title.Length > MaximumTitle ? string.Concat(title.AsSpan(0, MaximumTitle), "…") : title;
    }

    /// <summary>
    /// Converts a Unix time, in seconds or in milliseconds.
    /// </summary>
    /// <param name="value">Time as text.</param>
    /// <returns>Date, or the minimum value if the text is not valid.</returns>
    public static DateTimeOffset ToDate(string value)
    {
        const long FirstMillisecondValue = 100_000_000_000;
        if (!long.TryParse(value, out long time) || time <= 0)
        {
            return DateTimeOffset.MinValue;
        }

        return time < FirstMillisecondValue
            ? DateTimeOffset.FromUnixTimeSeconds(time)
            : DateTimeOffset.FromUnixTimeMilliseconds(time);
    }

    // The assistant can be writing the file at the same time.
    private static FileStream OpenShared(string path) =>
        new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    private static string ReadBlock(FileStream stream, long position)
    {
        byte[] buffer = new byte[EdgeLength];
        stream.Position = position;
        int length = stream.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false);
        return System.Text.Encoding.UTF8.GetString(buffer, 0, length);
    }
}
