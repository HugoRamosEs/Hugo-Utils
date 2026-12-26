using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace HugoUtils.Core.Plugs;

/// <summary>
/// Finds and controls TP-Link Kasa plugs on the local network, without cloud or account.
/// </summary>
/// <param name="port">Port where the plugs listen.</param>
public sealed class KasaClient(int port = KasaProtocol.Port) : IPlugClient
{
    private const int MaxResponseBytes = 64 * 1024;
    private const int MaxParallelProbes = 64;

    private static readonly TimeSpan s_requestTimeout = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan s_probeTimeout = TimeSpan.FromMilliseconds(600);
    private static readonly TimeSpan s_listenTime = TimeSpan.FromSeconds(2);

    /// <inheritdoc />
    public bool HasNetwork => GetLocalNetworks().Count > 0;

    /// <inheritdoc />
    public Task<PlugStatus?> GetStatusAsync(string host, CancellationToken cancellationToken = default) =>
        GetStatusAsync(host, s_requestTimeout, cancellationToken);

    /// <inheritdoc />
    public async Task<bool> SetStateAsync(string host, bool isOn, CancellationToken cancellationToken = default)
    {
        string response = await SendAsync(host, KasaProtocol.SetRelayCommand(isOn), s_requestTimeout, cancellationToken);
        return KasaProtocol.IsSuccess(response);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PlugStatus>> DiscoverAsync(CancellationToken cancellationToken = default)
    {
        List<UnicastIPAddressInformation> networks = GetLocalNetworks();
        ConcurrentDictionary<string, PlugStatus> found = new();

        await Task.WhenAll(networks.Select(network => BroadcastAsync(network, found, cancellationToken)));
        if (found.IsEmpty)
        {
            // Some routers block broadcasts between Wi-Fi devices, so ask every address directly.
            await ProbeAsync(networks.SelectMany(network => GetNeighbours(network.Address)).Distinct(), found, cancellationToken);
        }

        return [.. found.Values.OrderBy(plug => plug.Alias, StringComparer.CurrentCultureIgnoreCase)];
    }

    /// <summary>
    /// Lists the addresses in the same /24 block as the PC.
    /// </summary>
    /// <param name="address">Address of the PC.</param>
    /// <returns>Every other host address of the block.</returns>
    internal static IEnumerable<IPAddress> GetNeighbours(IPAddress address)
    {
        byte[] bytes = address.GetAddressBytes();
        for (int last = 1; last < 255; last++)
        {
            if (last != bytes[3])
            {
                yield return new IPAddress([bytes[0], bytes[1], bytes[2], (byte)last]);
            }
        }
    }

    /// <summary>
    /// Calculates the broadcast address of a network.
    /// </summary>
    /// <param name="address">Address of the PC.</param>
    /// <param name="mask">Network mask.</param>
    /// <returns>Broadcast address.</returns>
    internal static IPAddress GetBroadcastAddress(IPAddress address, IPAddress mask)
    {
        byte[] addressBytes = address.GetAddressBytes();
        byte[] maskBytes = mask.GetAddressBytes();
        return new IPAddress([.. addressBytes.Zip(maskBytes, (a, m) => (byte)(a | ~m))]);
    }

    private static List<UnicastIPAddressInformation> GetLocalNetworks() =>
    [
        .. NetworkInterface.GetAllNetworkInterfaces()
            .Where(adapter => adapter.OperationalStatus == OperationalStatus.Up
                && adapter.NetworkInterfaceType != NetworkInterfaceType.Loopback
                && adapter.GetIPProperties().GatewayAddresses.Count > 0)
            .SelectMany(adapter => adapter.GetIPProperties().UnicastAddresses)
            .Where(address => address.Address.AddressFamily == AddressFamily.InterNetwork),
    ];

    private async Task BroadcastAsync(
        UnicastIPAddressInformation network,
        ConcurrentDictionary<string, PlugStatus> found,
        CancellationToken cancellationToken)
    {
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(s_listenTime);
        try
        {
            using UdpClient client = new(new IPEndPoint(network.Address, 0)) { EnableBroadcast = true };
            IPEndPoint target = new(GetBroadcastAddress(network.Address, network.IPv4Mask), port);
            await client.SendAsync(KasaProtocol.Encrypt(KasaProtocol.GetInfoCommand), target, timeout.Token);

            while (true)
            {
                UdpReceiveResult result = await client.ReceiveAsync(timeout.Token);
                string host = result.RemoteEndPoint.Address.ToString();
                if (KasaProtocol.ParseStatus(KasaProtocol.Decrypt(result.Buffer), host) is { } plug)
                {
                    found[plug.Mac] = plug;
                }
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // The listening time is over.
        }
        catch (SocketException)
        {
            // This network does not allow broadcasts.
        }
    }

    private async Task ProbeAsync(
        IEnumerable<IPAddress> addresses,
        ConcurrentDictionary<string, PlugStatus> found,
        CancellationToken cancellationToken)
    {
        ParallelOptions options = new()
        {
            MaxDegreeOfParallelism = MaxParallelProbes,
            CancellationToken = cancellationToken,
        };
        await Parallel.ForEachAsync(addresses, options, async (address, token) =>
        {
            if (await GetStatusAsync(address.ToString(), s_probeTimeout, token) is { } plug)
            {
                found[plug.Mac] = plug;
            }
        });
    }

    private async Task<PlugStatus?> GetStatusAsync(string host, TimeSpan timeout, CancellationToken cancellationToken)
    {
        try
        {
            string response = await SendAsync(host, KasaProtocol.GetInfoCommand, timeout, cancellationToken);
            return KasaProtocol.ParseStatus(response, host);
        }
        catch (Exception exception) when (exception is IOException or SocketException or TimeoutException)
        {
            return null;
        }
    }

    private async Task<string> SendAsync(
        string host, string command, TimeSpan timeout, CancellationToken cancellationToken)
    {
        using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(timeout);
        try
        {
            using TcpClient client = new();
            await client.ConnectAsync(host, port, limit.Token);
            NetworkStream stream = client.GetStream();
            await stream.WriteAsync(KasaProtocol.Frame(command), limit.Token);

            byte[] header = new byte[KasaProtocol.HeaderSize];
            await stream.ReadExactlyAsync(header, limit.Token);
            int length = BinaryPrimitives.ReadInt32BigEndian(header);
            if (length is <= 0 or > MaxResponseBytes)
            {
                throw new IOException("The device sent an unexpected response.");
            }

            byte[] payload = new byte[length];
            await stream.ReadExactlyAsync(payload, limit.Token);
            return KasaProtocol.Decrypt(payload);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException("The device did not respond.");
        }
    }
}
