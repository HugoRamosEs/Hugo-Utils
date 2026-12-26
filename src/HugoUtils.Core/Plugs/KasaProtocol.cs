using System.Buffers.Binary;
using System.Text;
using System.Text.Json;

namespace HugoUtils.Core.Plugs;

/// <summary>
/// TP-Link Kasa local protocol: JSON messages obfuscated with a rolling XOR key.
/// </summary>
internal static class KasaProtocol
{
    /// <summary>
    /// Port where the plugs listen.
    /// </summary>
    public const int Port = 9999;
    /// <summary>
    /// Size of the length header used over TCP.
    /// </summary>
    public const int HeaderSize = 4;
    /// <summary>
    /// Command that asks for the device information.
    /// </summary>
    public const string GetInfoCommand = """{"system":{"get_sysinfo":{}}}""";

    private const byte InitialKey = 171;

    /// <summary>
    /// Creates the command that switches the relay.
    /// </summary>
    /// <param name="on">Whether the relay must be on.</param>
    /// <returns>JSON command.</returns>
    public static string SetRelayCommand(bool on) =>
        """{"system":{"set_relay_state":{"state":""" + (on ? "1" : "0") + "}}}";

    /// <summary>
    /// Obfuscates a message.
    /// </summary>
    /// <param name="message">JSON message.</param>
    /// <returns>Bytes to send.</returns>
    public static byte[] Encrypt(string message)
    {
        byte[] data = Encoding.UTF8.GetBytes(message);
        byte key = InitialKey;
        for (int i = 0; i < data.Length; i++)
        {
            key = data[i] ^= key;
        }

        return data;
    }

    /// <summary>
    /// Reads an obfuscated message.
    /// </summary>
    /// <param name="data">Received bytes, without header.</param>
    /// <returns>JSON message.</returns>
    public static string Decrypt(ReadOnlySpan<byte> data)
    {
        byte[] result = new byte[data.Length];
        byte key = InitialKey;
        for (int i = 0; i < data.Length; i++)
        {
            result[i] = (byte)(data[i] ^ key);
            key = data[i];
        }

        return Encoding.UTF8.GetString(result);
    }

    /// <summary>
    /// Encrypts a message and adds the length header required over TCP.
    /// </summary>
    /// <param name="message">JSON message.</param>
    /// <returns>Bytes to send.</returns>
    public static byte[] Frame(string message)
    {
        byte[] payload = Encrypt(message);
        byte[] frame = new byte[HeaderSize + payload.Length];
        BinaryPrimitives.WriteInt32BigEndian(frame, payload.Length);
        payload.CopyTo(frame, HeaderSize);
        return frame;
    }

    /// <summary>
    /// Reads the information of a device.
    /// </summary>
    /// <param name="json">Response of the device.</param>
    /// <param name="host">IP address of the device.</param>
    /// <returns>State of the plug, or null if the device is not supported.</returns>
    public static PlugStatus? ParseStatus(string json, string host)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement info = document.RootElement.GetProperty("system").GetProperty("get_sysinfo");
            if (!info.TryGetProperty("relay_state", out JsonElement relay))
            {
                return null;
            }

            string mac = info.TryGetProperty("mac", out JsonElement value) || info.TryGetProperty("mic_mac", out value)
                ? NormalizeMac(value.GetString())
                : "";
            string alias = info.TryGetProperty("alias", out value) ? value.GetString() ?? "" : "";
            return mac.Length == 0 ? null : new PlugStatus(mac, alias, host, relay.GetInt32() == 1);
        }
        catch (Exception exception) when (exception is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>
    /// Checks the result of a command that changes the relay.
    /// </summary>
    /// <param name="json">Response of the device.</param>
    /// <returns>Whether the device accepted the command.</returns>
    public static bool IsSuccess(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return document.RootElement.GetProperty("system").GetProperty("set_relay_state")
            .GetProperty("err_code").GetInt32() == 0;
    }

    /// <summary>
    /// Removes the separators of a MAC address.
    /// </summary>
    /// <param name="mac">MAC address in any format.</param>
    /// <returns>Uppercase MAC address without separators.</returns>
    public static string NormalizeMac(string? mac) =>
        (mac ?? "").Replace("-", "").Replace(":", "").Trim().ToUpperInvariant();
}
