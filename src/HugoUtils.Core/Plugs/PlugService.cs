using System.Net.Sockets;
using HugoUtils.Core.Settings;

namespace HugoUtils.Core.Plugs;

/// <summary>
/// Manages the saved plugs and follows them when their IP address changes.
/// </summary>
/// <param name="client">Communication with the plugs.</param>
/// <param name="settings">Store where the plugs are saved.</param>
public sealed class PlugService(IPlugClient client, ISettingsStore settings)
{
    /// <summary>
    /// Gets the saved plugs.
    /// </summary>
    public IReadOnlyList<SmartPlug> Plugs => settings.Current.Plugs;

    /// <summary>
    /// Gets whether the PC is connected to a local network.
    /// </summary>
    public bool HasNetwork => client.HasNetwork;

    /// <summary>
    /// Searches the network for plugs that are not saved yet.
    /// </summary>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    /// <returns>New plugs.</returns>
    /// <exception cref="PlugException">There is no network, or no plug answered.</exception>
    public async Task<IReadOnlyList<PlugStatus>> FindNewAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<PlugStatus> found = await DiscoverAsync(cancellationToken);
        if (found.Count == 0)
        {
            throw new PlugException(PlugError.NotFound);
        }

        return [.. found.Where(status => Plugs.All(plug => plug.Mac != status.Mac))];
    }

    /// <summary>
    /// Saves a plug.
    /// </summary>
    /// <param name="status">Plug found on the network.</param>
    public void Add(PlugStatus status)
    {
        string name = string.IsNullOrWhiteSpace(status.Alias) ? status.Mac : status.Alias;
        settings.Update(current => current.Plugs.Add(new SmartPlug(status.Mac, name, status.Host)));
    }

    /// <summary>
    /// Changes the name of a saved plug.
    /// </summary>
    /// <param name="mac">MAC address of the plug.</param>
    /// <param name="name">New name.</param>
    public void Rename(string mac, string name) => Replace(mac, plug => plug with { Name = name });

    /// <summary>
    /// Forgets a saved plug.
    /// </summary>
    /// <param name="mac">MAC address of the plug.</param>
    public void Remove(string mac) => settings.Update(current => current.Plugs.RemoveAll(plug => plug.Mac == mac));

    /// <summary>
    /// Reads the state of a saved plug at its last known address.
    /// </summary>
    /// <param name="plug">Saved plug.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    /// <returns>State of the plug, or null if it is not there.</returns>
    public async Task<PlugStatus?> GetStatusAsync(SmartPlug plug, CancellationToken cancellationToken = default)
    {
        PlugStatus? status = await client.GetStatusAsync(plug.Host, cancellationToken);
        return status?.Mac == plug.Mac ? status : null;
    }

    /// <summary>
    /// Switches a plug, searching the network if its address changed.
    /// </summary>
    /// <param name="plug">Saved plug.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    /// <returns>Whether the plug is now on.</returns>
    /// <exception cref="PlugException">There is no network, or the plug did not answer or rejected the command.</exception>
    public async Task<bool> ToggleAsync(SmartPlug plug, CancellationToken cancellationToken = default)
    {
        PlugStatus? status = await GetStatusAsync(plug, cancellationToken);
        if (status is null)
        {
            IReadOnlyList<PlugStatus> found = await DiscoverAsync(cancellationToken);
            status = found.FirstOrDefault(candidate => candidate.Mac == plug.Mac)
                ?? throw new PlugException(PlugError.NoResponse, plug.Name);
        }

        try
        {
            return await client.SetStateAsync(status.Host, !status.IsOn, cancellationToken)
                ? !status.IsOn
                : throw new PlugException(PlugError.Rejected, plug.Name);
        }
        catch (Exception exception) when (exception is IOException or SocketException or TimeoutException)
        {
            throw new PlugException(PlugError.NoResponse, plug.Name, exception);
        }
    }

    private async Task<IReadOnlyList<PlugStatus>> DiscoverAsync(CancellationToken cancellationToken)
    {
        if (!HasNetwork)
        {
            throw new PlugException(PlugError.NoNetwork);
        }

        IReadOnlyList<PlugStatus> found = await client.DiscoverAsync(cancellationToken);
        UpdateHosts(found);
        return found;
    }

    private void UpdateHosts(IReadOnlyList<PlugStatus> found)
    {
        List<PlugStatus> moved =
            [.. found.Where(status => Plugs.Any(plug => plug.Mac == status.Mac && plug.Host != status.Host))];
        foreach (PlugStatus status in moved)
        {
            Replace(status.Mac, plug => plug with { Host = status.Host });
        }
    }

    private void Replace(string mac, Func<SmartPlug, SmartPlug> change) => settings.Update(current =>
    {
        int index = current.Plugs.FindIndex(plug => plug.Mac == mac);
        if (index >= 0)
        {
            current.Plugs[index] = change(current.Plugs[index]);
        }
    });
}
