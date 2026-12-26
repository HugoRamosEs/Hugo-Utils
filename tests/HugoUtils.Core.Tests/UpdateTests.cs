using System.Net;
using System.Security.Cryptography;
using HugoUtils.Core.Updates;

namespace HugoUtils.Core.Tests;

[TestClass]
public sealed class UpdateTests
{
    private static readonly byte[] s_installer = [1, 2, 3, 4];

    [TestMethod]
    [DataRow("v2.0.1", true)]
    [DataRow("v2.10.0", true)]
    [DataRow("v2.0.0", false)]
    [DataRow("v1.9.9", false)]
    [DataRow("nightly", false)]
    public async Task Check_FindsOnlyNewerVersions(string tag, bool isNewer)
    {
        using TemporaryFolder folder = new();
        using HttpClient http = CreateClient(tag, GetHash());

        AppUpdate? update = await CreateService(http, folder).CheckAsync();

        Assert.AreEqual(isNewer, update is not null);
    }

    [TestMethod]
    public async Task Check_ReturnsNothingIfThereAreNoReleases()
    {
        using TemporaryFolder folder = new();
        using HttpClient http = new(new FakeServer(_ => new HttpResponseMessage(HttpStatusCode.NotFound)));

        Assert.IsNull(await CreateService(http, folder).CheckAsync());
    }

    [TestMethod]
    public async Task Check_IgnoresAReleaseWithoutHash()
    {
        using TemporaryFolder folder = new();
        using HttpClient http = CreateClient("v3.0.0", "");

        Assert.IsNull(await CreateService(http, folder).CheckAsync());
    }

    [TestMethod]
    public async Task Download_SavesTheInstaller()
    {
        using TemporaryFolder folder = new();
        using HttpClient http = CreateClient("v3.0.0", GetHash());
        GitHubUpdateService service = CreateService(http, folder);

        string path = await service.DownloadAsync((await service.CheckAsync())!);

        CollectionAssert.AreEqual(s_installer, await File.ReadAllBytesAsync(path));
    }

    [TestMethod]
    public async Task Download_DeletesAModifiedInstaller()
    {
        using TemporaryFolder folder = new();
        using HttpClient http = CreateClient("v3.0.0", "sha256:" + new string('0', 64));
        GitHubUpdateService service = CreateService(http, folder);
        AppUpdate update = (await service.CheckAsync())!;

        await Assert.ThrowsExactlyAsync<InvalidDataException>(() => service.DownloadAsync(update));

        Assert.IsEmpty(Directory.GetFiles(folder.Path));
    }

    private static string GetHash() => "sha256:" + Convert.ToHexStringLower(SHA256.HashData(s_installer));

    private static GitHubUpdateService CreateService(HttpClient http, TemporaryFolder folder) =>
        new(http, new Version(2, 0, 0), folder.Path);

    private static HttpClient CreateClient(string tag, string digest) => new(new FakeServer(request =>
        new HttpResponseMessage
        {
            Content = request.RequestUri!.Host == "api.github.com"
                ? new StringContent($$"""
                    {"tag_name":"{{tag}}","assets":[{"name":"Hugo-Utils-Setup.exe",
                    "browser_download_url":"https://github.com/setup.exe","digest":"{{digest}}"}]}
                    """)
                : new ByteArrayContent(s_installer),
        }));

    /// <summary>
    /// Answers the requests without using the network.
    /// </summary>
    /// <param name="answer">Creates the answer of each request.</param>
    private sealed class FakeServer(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) => Task.FromResult(answer(request));
    }
}
