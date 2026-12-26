using System.Text.Json;
using System.Text.Json.Nodes;

namespace HugoUtils.Core.Chats;

/// <summary>
/// Removes the references to the deleted chats from JSON data.
/// </summary>
internal static class ChatReferences
{
    // Properties that identify the chat an object belongs to.
    private static readonly string[] s_ownerNames =
        ["id", "sessionId", "threadId", "conversationId", "session", "resource", "sessionResource"];

    private static readonly JsonSerializerOptions s_options = new()
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>
    /// Removes the references from a JSON text.
    /// </summary>
    /// <param name="json">Original text.</param>
    /// <param name="ids">Identifiers of the deleted chats.</param>
    /// <returns>New text, or null if there is nothing to remove.</returns>
    public static string? Remove(string json, IReadOnlySet<string> ids)
    {
        if (!ChatId.IsMentioned(json, ids) || ChatFiles.Parse(json) is not { } root)
        {
            return null;
        }

        Clean(root, ids);
        return root.ToJsonString(s_options);
    }

    private static void Clean(JsonNode? node, IReadOnlySet<string> ids)
    {
        if (node is JsonObject properties)
        {
            foreach ((string name, JsonNode? value) in properties.ToList())
            {
                if (ChatId.IsMentioned(name, ids) || BelongsToChat(value, ids))
                {
                    properties.Remove(name);
                }
                else
                {
                    Clean(value, ids);
                }
            }
        }
        else if (node is JsonArray items)
        {
            items.RemoveAll(item => BelongsToChat(item, ids));
            foreach (JsonNode? item in items)
            {
                Clean(item, ids);
            }
        }
    }

    private static bool BelongsToChat(JsonNode? node, IReadOnlySet<string> ids) => node switch
    {
        JsonValue value => ChatId.IsMentioned(value.ToString(), ids),
        JsonObject properties => s_ownerNames.Any(name =>
            properties[name] is { } owner && ChatId.IsMentioned(owner.ToJsonString(), ids)),
        _ => false,
    };
}
