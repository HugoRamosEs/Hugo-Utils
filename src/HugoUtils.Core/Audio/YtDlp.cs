using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Text;

namespace HugoUtils.Core.Audio;

/// <summary>
/// Runs yt-dlp, the open source tool that reads YouTube. The app includes it.
/// </summary>
/// <param name="folder">Folder with the tools.</param>
internal sealed class YtDlp(string folder)
{
    private readonly string _tool = Path.Combine(folder, "yt-dlp.exe");

    // Small JavaScript engine that some videos need.
    private readonly string _engine = Path.Combine(folder, "qjs.exe");

    /// <summary>
    /// Runs a command, repeating it with the JavaScript engine only if the fast attempt fails.
    /// </summary>
    /// <param name="arguments">Command-line arguments.</param>
    /// <param name="onOutput">Receives every line of the output.</param>
    /// <param name="cancellationToken">Token that stops the tool.</param>
    /// <returns>Task that ends when the command succeeds.</returns>
    /// <exception cref="HttpRequestException">There is no connection.</exception>
    /// <exception cref="YouTubeException">YouTube did not allow the command.</exception>
    public async Task ExecuteAsync(
        IReadOnlyList<string> arguments, Action<string> onOutput, CancellationToken cancellationToken)
    {
        // Without any network, the tool would keep trying for several seconds.
        if (!NetworkInterface.GetIsNetworkAvailable())
        {
            throw new HttpRequestException("There is no network.");
        }

        string[] common = ["--ignore-config", "--no-warnings", "--encoding", "utf-8", "--no-js-runtimes"];
        (int exitCode, string error) = await RunAsync([.. common, .. arguments], onOutput, cancellationToken);
        if (exitCode != 0 && !IsConnectionError(error))
        {
            (exitCode, error) = await RunAsync(
                [.. common, "--js-runtimes", $"quickjs:{_engine}", .. arguments], onOutput, cancellationToken);
        }

        if (exitCode != 0)
        {
            throw IsConnectionError(error) ? new HttpRequestException(error) : new YouTubeException(GetReason(error));
        }
    }

    /// <summary>
    /// Checks whether a command failed because there is no connection.
    /// </summary>
    /// <param name="error">Error output of the tool.</param>
    /// <returns>Whether the server could not be reached.</returns>
    internal static bool IsConnectionError(string error) =>
        error.Contains("getaddrinfo failed", StringComparison.Ordinal)
        || error.Contains("[WinError 100", StringComparison.Ordinal);

    /// <summary>
    /// Takes the reason from the error output, without the help for the developers of the tool.
    /// </summary>
    /// <param name="error">Error output of the tool.</param>
    /// <returns>Short reason.</returns>
    internal static string GetReason(string error)
    {
        const string prefix = "ERROR: ";
        int start = error.LastIndexOf(prefix, StringComparison.Ordinal);
        string reason = start < 0 ? error : error[(start + prefix.Length)..];
        int help = reason.IndexOf("; please report", StringComparison.Ordinal);
        return (help < 0 ? reason : reason[..help]).Trim();
    }

    private async Task<(int ExitCode, string Error)> RunAsync(
        IReadOnlyList<string> arguments, Action<string> onOutput, CancellationToken cancellationToken)
    {
        ProcessStartInfo start = new(_tool, arguments)
        {
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        using Process process = Process.Start(start)!;
        await using CancellationTokenRegistration registration =
            cancellationToken.Register(() => process.Kill(entireProcessTree: true));

        Task<string> error = process.StandardError.ReadToEndAsync(CancellationToken.None);
        while (await process.StandardOutput.ReadLineAsync(CancellationToken.None) is { } line)
        {
            onOutput(line);
        }

        await process.WaitForExitAsync(CancellationToken.None);
        cancellationToken.ThrowIfCancellationRequested();
        return (process.ExitCode, (await error).Trim());
    }
}
