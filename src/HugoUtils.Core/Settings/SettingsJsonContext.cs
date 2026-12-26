using System.Text.Json.Serialization;

namespace HugoUtils.Core.Settings;

/// <summary>
/// Generates the settings serializer at compile time, as Native AOT requires.
/// </summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    UseStringEnumConverter = true,
    RespectNullableAnnotations = true)]
[JsonSerializable(typeof(AppSettings))]
internal sealed partial class SettingsJsonContext : JsonSerializerContext;
