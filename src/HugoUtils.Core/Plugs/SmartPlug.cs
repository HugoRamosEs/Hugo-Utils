namespace HugoUtils.Core.Plugs;

/// <summary>
/// Saved plug. The MAC identifies it because its IP address can change.
/// </summary>
/// <param name="Mac">MAC address without separators.</param>
/// <param name="Name">Name chosen by the user.</param>
/// <param name="Host">Last known IP address.</param>
public sealed record SmartPlug(string Mac, string Name, string Host);
