namespace HugoUtils.Core.Updates;

/// <summary>
/// Finds and downloads new versions of the application.
/// </summary>
public interface IUpdateService
{
    /// <summary>
    /// Checks whether there is a newer version.
    /// </summary>
    /// <param name="cancellationToken">Token that cancels the request.</param>
    /// <returns>New version, or null if the current one is the latest.</returns>
    /// <exception cref="HttpRequestException">The server cannot be reached.</exception>
    Task<AppUpdate?> CheckAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Downloads the installer and checks that it is complete and has not been modified.
    /// </summary>
    /// <param name="update">Version to download.</param>
    /// <param name="progress">Receives the progress from 0 to 100.</param>
    /// <param name="cancellationToken">Token that cancels the download.</param>
    /// <returns>Path of the installer.</returns>
    /// <exception cref="InvalidDataException">The file does not match the published one.</exception>
    Task<string> DownloadAsync(
        AppUpdate update, IProgress<double>? progress = null, CancellationToken cancellationToken = default);
}
