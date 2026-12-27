using System.Diagnostics;

namespace HugoUtils.Core.Chats;

/// <summary>
/// Finds and deletes the chats of Claude Code, Codex and GitHub Copilot.
/// </summary>
/// <param name="folders">Folders of the assistants and VS Code.</param>
public sealed class ChatCleaner(ChatFolders folders) : IChatCleaner
{
    private static readonly (string Process, string Name)[] s_applications =
    [
        ("Code", "VS Code"),
        ("Code - Insiders", "VS Code Insiders"),
        ("claude", "Claude"),
        ("codex", "Codex"),
        ("copilot", "GitHub Copilot"),
        ("copilot-runtime", "GitHub Copilot"),
    ];

    private readonly IChatSource[] _sources =
        [new ClaudeChats(folders), new CodexChats(folders), new CopilotChats(folders)];

    /// <inheritdoc />
    public IReadOnlyList<string> GetRunningApps() => [.. s_applications
        .Where(application => IsRunning(application.Process))
        .Select(application => application.Name)
        .Distinct()];

    /// <inheritdoc />
    public Task<IReadOnlyList<ChatSession>> FindAsync(CancellationToken cancellationToken = default) =>
        Task.Run<IReadOnlyList<ChatSession>>(
            () => [.. _sources
                .SelectMany(source => source.Find().GroupBy(chat => chat.Id).Select(Merge))
                .OrderByDescending(chat => chat.Updated)],
            cancellationToken);

    /// <inheritdoc />
    public Task<int> DeleteAsync(
        IReadOnlyCollection<ChatSession> chats, CancellationToken cancellationToken = default) => Task.Run(
        () =>
        {
            // The subagents have their own identifier, which is in the name of their files.
            HashSet<string> ids = [.. chats.Select(chat => chat.Id), .. chats
                .SelectMany(chat => chat.Paths)
                .Select(path => ChatId.Find(Path.GetFileName(path)))
                .OfType<string>()];
            if (ids.Count == 0)
            {
                return 0;
            }

            // The files go last: if a list is in use, the chat is still found and the user can try again.
            RemoveReferences(ids);
            return chats.Count(chat =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                return DeleteFiles(chat);
            });
        },
        cancellationToken);

    // Each source gives its best data first, so the first title found is the good one.
    private static ChatSession Merge(IEnumerable<ChatSession> parts)
    {
        List<ChatSession> all = [.. parts];
        return all[0] with
        {
            Title = all.Select(part => part.Title).FirstOrDefault(title => title.Length > 0) ?? "",
            Folder = all.Select(part => part.Folder).FirstOrDefault(folder => folder.Length > 0) ?? "",
            Updated = all.Max(part => part.Updated),
            Paths = [.. all.SelectMany(part => part.Paths).Distinct(StringComparer.OrdinalIgnoreCase)],
        };
    }

    private static bool DeleteFiles(ChatSession chat)
    {
        try
        {
            foreach (string path in chat.Paths)
            {
                if (Directory.Exists(path))
                {
                    AllowDeletion(path);
                    Directory.Delete(path, recursive: true);
                }
                else
                {
                    File.Delete(path);
                }
            }

            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    // Windows does not delete the read-only files, such as the ones of a Git repository. The links are never followed.
    private static void AllowDeletion(string folder)
    {
        EnumerationOptions options = new() { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint };
        foreach (FileInfo file in new DirectoryInfo(folder).EnumerateFiles("*", options).Where(file => file.IsReadOnly))
        {
            file.IsReadOnly = false;
        }
    }

    private static void RemoveLines(string path, HashSet<string> ids)
    {
        string[] lines = File.ReadAllLines(path);
        string[] remaining = [.. lines.Where(line => !ChatId.IsMentioned(line, ids))];
        if (remaining.Length < lines.Length)
        {
            File.WriteAllLines(path, remaining);
        }
    }

    private static bool IsRunning(string name)
    {
        Process[] processes = Process.GetProcessesByName(name);
        Array.ForEach(processes, process => process.Dispose());
        return processes.Length > 0;
    }

    private void RemoveReferences(HashSet<string> ids)
    {
        foreach (string user in folders.VsCode)
        {
            VsCodeState.Clean(user, ids);
        }

        foreach (IChatSource source in _sources)
        {
            foreach (string path in source.GetDatabases())
            {
                ChatDatabase.Delete(path, ids);
            }

            foreach (string path in source.GetLogs())
            {
                RemoveLines(path, ids);
            }
        }
    }
}
