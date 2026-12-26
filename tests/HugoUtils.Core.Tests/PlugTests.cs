using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using HugoUtils.Core.Plugs;
using HugoUtils.Core.Settings;

namespace HugoUtils.Core.Tests;

[TestClass]
public sealed class PlugTests
{
    [TestMethod]
    public void Encryption_MatchesTheKnownKasaBytes()
    {
        byte[] encrypted = KasaProtocol.Encrypt(KasaProtocol.GetInfoCommand);

        // First bytes of the well-known get_sysinfo request.
        CollectionAssert.AreEqual(Convert.FromHexString("D0F281F88BFF9AF7D5EF94B6"), encrypted[..12]);
        Assert.AreEqual(KasaProtocol.GetInfoCommand, KasaProtocol.Decrypt(encrypted));
    }

    [TestMethod]
    public void SetRelayCommand_IsValidJson()
    {
        Assert.AreEqual("""{"system":{"set_relay_state":{"state":1}}}""", KasaProtocol.SetRelayCommand(true));
        Assert.AreEqual("""{"system":{"set_relay_state":{"state":0}}}""", KasaProtocol.SetRelayCommand(false));
    }

    [TestMethod]
    [DataRow("not json")]
    [DataRow("{}")]
    [DataRow("""{"system":{"get_sysinfo":{"alias":"Bulb","mac":"AA:BB"}}}""")]
    public void ParseStatus_IgnoresUnsupportedDevices(string json)
    {
        Assert.IsNull(KasaProtocol.ParseStatus(json, "192.168.1.2"));
    }

    [TestMethod]
    public void NetworkAddresses_AreCalculatedFromTheMask()
    {
        IPAddress address = IPAddress.Parse("192.168.5.20");
        Assert.AreEqual(
            IPAddress.Parse("192.168.7.255"),
            KasaClient.GetBroadcastAddress(address, IPAddress.Parse("255.255.252.0")));

        List<IPAddress> neighbours = [.. KasaClient.GetNeighbours(address)];
        Assert.HasCount(253, neighbours);
        Assert.DoesNotContain(address, neighbours);
    }

    [TestMethod]
    public async Task Client_ReadsAndSwitchesARealSocket()
    {
        using FakePlug plug = new();
        KasaClient client = new(plug.Port);

        PlugStatus? status = await client.GetStatusAsync("127.0.0.1");
        Assert.AreEqual(new PlugStatus("AABBCCDDEEFF", "Air", "127.0.0.1", false), status);

        Assert.IsTrue(await client.SetStateAsync("127.0.0.1", true));
        Assert.IsTrue(plug.IsOn);
    }

    [TestMethod]
    public async Task Client_ReturnsNullWhenNothingAnswers()
    {
        int port;
        using (FakePlug plug = new())
        {
            port = plug.Port;
        }

        KasaClient client = new(port);
        Assert.IsNull(await client.GetStatusAsync("127.0.0.1"));
    }

    [TestMethod]
    public async Task Toggle_FollowsAPlugThatChangedItsAddress()
    {
        using TemporaryFolder folder = new();
        SettingsStore settings = new(folder.File("settings.json"));
        settings.Update(current => current.Plugs.Add(new SmartPlug("AA", "Air", "10.0.0.1")));
        FakeClient client = new();
        PlugService service = new(client, settings);

        Assert.IsTrue(await service.ToggleAsync(service.Plugs[0]));
        Assert.AreEqual("10.0.0.9", service.Plugs[0].Host);
        Assert.AreEqual(("10.0.0.9", true), client.LastCommand);
    }

    [TestMethod]
    public async Task FindNew_ExcludesSavedPlugs()
    {
        using TemporaryFolder folder = new();
        PlugService service = new(new FakeClient(), new SettingsStore(folder.File("settings.json")));

        IReadOnlyList<PlugStatus> found = await service.FindNewAsync();
        Assert.HasCount(1, found);
        service.Add(found[0]);
        Assert.AreEqual("Air", service.Plugs[0].Name);
        Assert.IsEmpty(await service.FindNewAsync());
    }

    [TestMethod]
    [DataRow(false, true, true, PlugError.NoNetwork, "")]
    [DataRow(true, false, true, PlugError.NoResponse, "Air")]
    [DataRow(true, true, false, PlugError.Rejected, "Air")]
    public async Task Toggle_ExplainsWhyItFails(bool network, bool found, bool accepts, PlugError expected, string name)
    {
        using TemporaryFolder folder = new();
        SettingsStore settings = new(folder.File("settings.json"));
        settings.Update(current => current.Plugs.Add(new SmartPlug("AA", "Air", "10.0.0.1")));
        FakeClient client = new() { HasNetwork = network, HasPlugs = found, Accepts = accepts };
        PlugService service = new(client, settings);

        PlugException exception =
            await Assert.ThrowsExactlyAsync<PlugException>(() => service.ToggleAsync(service.Plugs[0]));

        Assert.AreEqual(expected, exception.Error);
        Assert.AreEqual(name, exception.PlugName);
    }

    [TestMethod]
    [DataRow(false, PlugError.NoNetwork)]
    [DataRow(true, PlugError.NotFound)]
    public async Task FindNew_ExplainsWhyNothingWasFound(bool network, PlugError expected)
    {
        using TemporaryFolder folder = new();
        FakeClient client = new() { HasNetwork = network, HasPlugs = false };
        PlugService service = new(client, new SettingsStore(folder.File("settings.json")));

        PlugException exception = await Assert.ThrowsExactlyAsync<PlugException>(() => service.FindNewAsync());

        Assert.AreEqual(expected, exception.Error);
    }

    /// <summary>
    /// Another device answers at the old address, so only the MAC can identify the plug.
    /// </summary>
    private sealed class FakeClient : IPlugClient
    {
        public bool HasNetwork { get; init; } = true;

        public bool HasPlugs { get; init; } = true;

        public bool Accepts { get; init; } = true;

        public (string Host, bool On)? LastCommand { get; private set; }

        public Task<PlugStatus?> GetStatusAsync(string host, CancellationToken cancellationToken = default) =>
            Task.FromResult<PlugStatus?>(new PlugStatus("ZZ", "Other", host, true));

        public Task<bool> SetStateAsync(string host, bool isOn, CancellationToken cancellationToken = default)
        {
            LastCommand = (host, isOn);
            return Task.FromResult(Accepts);
        }

        public Task<IReadOnlyList<PlugStatus>> DiscoverAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PlugStatus>>(
                HasPlugs ? [new PlugStatus("AA", "Air", "10.0.0.9", false)] : []);
    }

    /// <summary>
    /// Minimal Kasa plug listening on this PC.
    /// </summary>
    private sealed class FakePlug : IDisposable
    {
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
        private readonly CancellationTokenSource _stop = new();

        public FakePlug()
        {
            _listener.Start();
            _ = ListenAsync(_stop.Token);
        }

        public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

        public bool IsOn { get; private set; }

        public void Dispose()
        {
            _stop.Cancel();
            _listener.Dispose();
            _stop.Dispose();
        }

        private async Task ListenAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                using TcpClient client = await _listener.AcceptTcpClientAsync(cancellationToken);
                NetworkStream stream = client.GetStream();
                byte[] header = new byte[4];
                await stream.ReadExactlyAsync(header, cancellationToken);
                byte[] payload = new byte[BinaryPrimitives.ReadInt32BigEndian(header)];
                await stream.ReadExactlyAsync(payload, cancellationToken);

                string command = KasaProtocol.Decrypt(payload);
                string response = """{"system":{"set_relay_state":{"err_code":0}}}""";
                if (command == KasaProtocol.GetInfoCommand)
                {
                    response = """{"system":{"get_sysinfo":{"alias":"Air","mac":"AA:BB:CC:DD:EE:FF","relay_state":0}}}""";
                }
                else
                {
                    IsOn = command == KasaProtocol.SetRelayCommand(true);
                }

                await stream.WriteAsync(KasaProtocol.Frame(response), cancellationToken);
            }
        }
    }
}
