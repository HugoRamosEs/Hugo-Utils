namespace HugoUtils.Core.Plugs;

/// <summary>
/// Communicates with smart plugs on the local network.
/// </summary>
public interface IPlugClient
{
    /// <summary>
    /// Gets whether the PC is connected to a local network. The plugs do not need Internet.
    /// </summary>
    bool HasNetwork { get; }

    /// <summary>
    /// Reads the state of the plug at an address.
    /// </summary>
    /// <param name="host">IP address of the plug.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    /// <returns>State of the plug, or null if there is none.</returns>
    Task<PlugStatus?> GetStatusAsync(string host, CancellationToken cancellationToken = default);

    /// <summary>
    /// Switches a plug on or off.
    /// </summary>
    /// <param name="host">IP address of the plug.</param>
    /// <param name="isOn">Whether the plug must be on.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    /// <returns>Whether the plug accepted the change.</returns>
    Task<bool> SetStateAsync(string host, bool isOn, CancellationToken cancellationToken = default);

    /// <summary>
    /// Searches the local network.
    /// </summary>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    /// <returns>Plugs that answered.</returns>
    Task<IReadOnlyList<PlugStatus>> DiscoverAsync(CancellationToken cancellationToken = default);
}
