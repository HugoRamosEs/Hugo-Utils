namespace HugoUtils.Core.Plugs;

/// <summary>
/// Live data reported by a plug.
/// </summary>
/// <param name="Mac">MAC address without separators.</param>
/// <param name="Alias">Name stored in the plug.</param>
/// <param name="Host">Current IP address.</param>
/// <param name="IsOn">Whether the plug is switched on.</param>
public sealed record PlugStatus(string Mac, string Alias, string Host, bool IsOn);
