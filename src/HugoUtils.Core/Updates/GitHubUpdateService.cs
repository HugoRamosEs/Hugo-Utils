using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace HugoUtils.Core.Updates;

/// <summary>
/// Gets the new versions from the releases of the GitHub repository.
/// </summary>
/// <param name="http">Client used for the requests.</param>
/// <param name="current">Version of the running application.</param>
/// <param name="folder">Folder where the installer is saved.</param>
public sealed partial class GitHubUpdateService(HttpClient http, Version current, string folder) : IUpdateService
{
    private const string InstallerName = "Hugo-Utils-Setup.exe";
    private const string HashPrefix = "sha256:";
    private const int BufferSize = 128 * 1024;

    // This address ignores drafts and previews.
    private static readonly Uri s_latest = new("https://api.github.com/repos/HugoRamosEs/Hugo-Utils/releases/latest");

    /// <inheritdoc />
    public async Task<AppUpdate?> CheckAsync(CancellationToken cancellationToken = default)
    {
        // GitHub rejects the requests without a user agent.
        using HttpRequestMessage request = new(HttpMethod.Get, s_latest);
        request.Headers.UserAgent.ParseAdd("Hugo-Utils");
        using HttpResponseMessage response = await http.SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            // Nothing has been published yet.
            return null;
        }

        response.EnsureSuccessStatusCode();
        await using Stream content = await response.Content.ReadAsStreamAsync(cancellationToken);
        Release? release = await JsonSerializer.DeserializeAsync(content, ReleaseContext.Default.Release, cancellationToken);
        Asset? installer = release?.Assets.FirstOrDefault(asset => asset.Name == InstallerName);
        return Version.TryParse(release?.TagName.TrimStart('v'), out Version? version)
            && version > current
            && installer?.Digest?.StartsWith(HashPrefix, StringComparison.Ordinal) == true
                ? new AppUpdate(version, installer.Address, installer.Digest[HashPrefix.Length..])
                : null;
    }

    /// <inheritdoc />
    public async Task<string> DownloadAsync(
        AppUpdate update, IProgress<double>? progress = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(update);
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, InstallerName);
        string hash = await SaveAsync(update.Installer, path, progress, cancellationToken);
        if (!hash.Equals(update.Sha256, StringComparison.OrdinalIgnoreCase))
        {
            File.Delete(path);
            throw new InvalidDataException("The downloaded installer does not match the published one.");
        }

        return path;
    }

    // Calculates the hash while it downloads, so the file is not read twice.
    private async Task<string> SaveAsync(
        Uri address, string path, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response =
            await http.GetAsync(address, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        long? total = response.Content.Headers.ContentLength;

        using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        await using Stream source = await response.Content.ReadAsStreamAsync(cancellationToken);
        await using FileStream target = File.Create(path);
        byte[] buffer = new byte[BufferSize];
        int length;
        while ((length = await source.ReadAsync(buffer, cancellationToken)) > 0)
        {
            hash.AppendData(buffer, 0, length);
            await target.WriteAsync(buffer.AsMemory(0, length), cancellationToken);
            if (total > 0)
            {
                progress?.Report(target.Position * 100d / total.Value);
            }
        }

        return Convert.ToHexString(hash.GetHashAndReset());
    }

    /// <summary>
    /// Release published on GitHub.
    /// </summary>
    /// <param name="TagName">Name of the tag, such as "v2.1.0".</param>
    /// <param name="Assets">Published files.</param>
    internal sealed record Release(
        [property: JsonPropertyName("tag_name")] string TagName,
        [property: JsonPropertyName("assets")] IReadOnlyList<Asset> Assets);

    /// <summary>
    /// File of a release.
    /// </summary>
    /// <param name="Name">Name of the file.</param>
    /// <param name="Address">Address of the file.</param>
    /// <param name="Digest">Hash calculated by GitHub, such as "sha256:…".</param>
    internal sealed record Asset(
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("browser_download_url")] Uri Address,
        [property: JsonPropertyName("digest")] string? Digest);

    [JsonSerializable(typeof(Release))]
    private sealed partial class ReleaseContext : JsonSerializerContext;
}
