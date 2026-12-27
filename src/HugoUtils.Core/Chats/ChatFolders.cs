namespace HugoUtils.Core.Chats;

/// <summary>
/// Folders where the assistants and VS Code save their data.
/// </summary>
/// <param name="Claude">Folder of Claude Code.</param>
/// <param name="ClaudeTemp">Temporary folder of Claude Code.</param>
/// <param name="Codex">Folder of Codex.</param>
/// <param name="Copilot">Folder of the Copilot command line.</param>
/// <param name="VsCode">User folder of each VS Code edition.</param>
public sealed record ChatFolders(
    string Claude, string ClaudeTemp, string Codex, string Copilot, IReadOnlyList<string> VsCode)
{
    /// <summary>
    /// Gets the folders of the current user.
    /// </summary>
    /// <returns>Folders of the current user.</returns>
    public static ChatFolders GetDefault()
    {
        string settings = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return new ChatFolders(
            GetFolder("CLAUDE_CONFIG_DIR", ".claude"),
            Path.Combine(Path.GetTempPath(), "claude"),
            GetFolder("CODEX_HOME", ".codex"),
            GetFolder("COPILOT_HOME", ".copilot"),
            [Path.Combine(settings, "Code", "User"), Path.Combine(settings, "Code - Insiders", "User")]);
    }

    // Each tool lets the user move its folder with an environment variable.
    private static string GetFolder(string variable, string name) =>
        Environment.GetEnvironmentVariable(variable) is { Length: > 0 } folder
            ? folder
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), name);
}
