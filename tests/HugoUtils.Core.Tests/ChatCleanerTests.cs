using System.Text;
using HugoUtils.Core.Chats;
using HugoUtils.Core.Data;

namespace HugoUtils.Core.Tests;

[TestClass]
public sealed class ChatCleanerTests
{
    private const string Deleted = "11111111-1111-4111-8111-111111111111";
    private const string Kept = "22222222-2222-4222-8222-222222222222";
    private const string Subagent = "33333333-3333-4333-8333-333333333333";

    [TestMethod]
    public async Task Claude_DeletesTheChatAndKeepsTheMemoryAndTheOtherChats()
    {
        using TemporaryFolder folder = new();
        string deleted = Write(folder, $@".claude\projects\p\{Deleted}.jsonl",
            """{"type":"user","cwd":"C:\\repo","message":{"content":"First question"}}""",
            """{"type":"ai-title","aiTitle":"Automatic"}""",
            """{"type":"custom-title","customTitle":"Mine"}""");
        string kept = Write(folder, $@".claude\projects\p\{Kept}.jsonl",
            """{"type":"user","isMeta":true,"message":{"content":"Hidden"}}""",
            """{"type":"user","message":{"content":"<command-name>/clear</command-name>"}}""",
            """{"type":"user","message":{"content":[{"type":"text","text":"Second\nquestion"}]}}""");
        string subagent = Write(folder, $@".claude\projects\p\{Deleted}\subagents\a.jsonl", "{}");
        string history = Write(folder, $@".claude\file-history\{Deleted}\file", "content");
        string memory = Write(folder, @".claude\projects\p\memory\MEMORY.md", "memory");
        string prompts = Write(folder, @".claude\history.jsonl", """{"sessionId":"<deleted>"}""", """{"sessionId":"<kept>"}""");

        IReadOnlyList<ChatSession> chats = await DeleteAsync(folder, ChatTool.Claude);

        ChatSession chat = chats.Single(found => found.Id == Deleted);
        Assert.AreEqual("Mine", chat.Title);
        Assert.AreEqual(@"C:\repo", chat.Folder);
        Assert.AreEqual("Second question", chats.Single(found => found.Id == Kept).Title);
        Assert.IsFalse(File.Exists(deleted));
        Assert.IsFalse(File.Exists(subagent));
        Assert.IsFalse(File.Exists(history));
        Assert.IsTrue(File.Exists(kept));
        Assert.IsTrue(File.Exists(memory));
        Assert.AreEqual(Fill("""{"sessionId":"<kept>"}"""), (await File.ReadAllTextAsync(prompts)).Trim());
    }

    [TestMethod]
    public async Task Claude_DeletesOnlyTheTemporaryFilesOfTheChat()
    {
        using TemporaryFolder folder = new();
        string deletedTests = Write(folder, @"temp\s\111\scratchpad\.git\object", "content");
        File.SetAttributes(deletedTests, FileAttributes.ReadOnly);
        string keptTests = Write(folder, @"temp\s\222\scratchpad\file", "content");
        string sharedTests = Write(folder, @"temp\s\333\scratchpad\file", "content");
        string ownFolder = Write(folder, @"repo\444\scratchpad\file", "content");
        string unknown = Write(folder, @"temp\s\555\scratchpad\file", "content");
        string deletedImage = Write(folder, $@"temp\project\{Deleted}\images\1.png", "content");
        string deletedState = Write(folder, $@"temp\state-{Deleted}.json", "content");
        string keptImage = Write(folder, $@"temp\project\{Kept}\images\1.png", "content");
        string longLine = """{"message":{"content":"<text>"}}""".Replace("<text>", new string('a', 300_000), StringComparison.Ordinal);
        Write(folder, $@".claude\projects\p\{Deleted}.jsonl",
            longLine, Snapshot(@"temp\s\111"), Snapshot(@"temp\s\333"), Snapshot(@"repo\444"), Mention(@"temp\s\222"), longLine);
        Write(folder, $@".claude\projects\p\{Kept}.jsonl", Snapshot(@"temp\s\222"), Snapshot(@"temp\s\333"));

        await DeleteAsync(folder, ChatTool.Claude);

        Assert.IsFalse(Directory.Exists(folder.File(@"temp\s\111")));
        Assert.IsFalse(File.Exists(deletedImage));
        Assert.IsFalse(File.Exists(deletedState));
        Assert.IsTrue(File.Exists(keptTests));
        Assert.IsTrue(File.Exists(keptImage));
        Assert.IsTrue(File.Exists(sharedTests));
        Assert.IsTrue(File.Exists(ownFolder));
        Assert.IsTrue(File.Exists(unknown));

        string Snapshot(string name) => AddPath("""{"attachment":{"snapshot":{"scratchpadDirectory":"<path>"}}}""", name);
        string Mention(string name) => AddPath("""{"message":{"content":"scratchpadDirectory <path>"}}""", name);
        string AddPath(string json, string name) => json.Replace(
            "<path>", folder.File(name + @"\scratchpad").Replace(@"\", @"\\", StringComparison.Ordinal), StringComparison.Ordinal);
    }

    [TestMethod]
    public async Task Codex_DeletesTheChatItsSubagentsAndItsRows()
    {
        using TemporaryFolder folder = new();
        string deleted = Write(folder, $@".codex\sessions\2026\12\25\rollout-2026-12-25T10-00-00-{Deleted}.jsonl",
            """{"type":"session_meta","payload":{"cwd":"C:\\repo","source":"vscode"}}""",
            """{"type":"event_msg","payload":{"type":"user_message","message":"Question"}}""");
        string subagent = Write(folder, $@".codex\sessions\2026\12\25\rollout-2026-12-25T10-01-00-{Subagent}.jsonl",
            """{"type":"session_meta","payload":{"source":{"subagent":{"thread_spawn":{"parent_thread_id":"<deleted>"}}}}}""");
        string archived = Write(folder, $@".codex\archived_sessions\rollout-2026-12-24T10-00-00-{Kept}.jsonl", "{}");
        string names = Write(folder, @".codex\session_index.jsonl", """{"id":"<kept>","thread_name":"Named"}""");
        string credentials = Write(folder, @".codex\auth.json", "secret");
        string state = CreateDatabase(folder, @".codex\state_5.sqlite",
            "CREATE TABLE threads (id TEXT PRIMARY KEY, title TEXT, cwd TEXT, updated_at INTEGER)",
            "CREATE TABLE tools (thread_id TEXT NOT NULL REFERENCES threads(id))",
            $"INSERT INTO threads VALUES ('{Deleted}', 'From database', '', 1790000000), ('{Subagent}', '', '', 1), ('{Kept}', '', '', 1)",
            $"INSERT INTO tools VALUES ('{Deleted}'), ('{Kept}')");
        string memories = CreateDatabase(folder, @".codex\memories_1.sqlite",
            "CREATE TABLE memories (thread_id TEXT)", $"INSERT INTO memories VALUES ('{Deleted}')");

        IReadOnlyList<ChatSession> chats = await DeleteAsync(folder, ChatTool.Codex);

        ChatSession chat = chats.Single(found => found.Id == Deleted);
        Assert.AreEqual("Question", chat.Title);
        Assert.HasCount(2, chat.Paths);
        Assert.AreEqual("Named", chats.Single(found => found.Id == Kept).Title);
        Assert.IsFalse(File.Exists(deleted));
        Assert.IsFalse(File.Exists(subagent));
        Assert.IsTrue(File.Exists(archived));
        Assert.IsTrue(File.Exists(names));
        Assert.IsTrue(File.Exists(credentials));
        Assert.AreSequenceEqual(new[] { Kept }, ReadColumn(state, "SELECT id FROM threads"));
        Assert.AreSequenceEqual(new[] { Kept }, ReadColumn(state, "SELECT thread_id FROM tools"));
        Assert.AreSequenceEqual(new[] { Deleted }, ReadColumn(memories, "SELECT thread_id FROM memories"));
    }

    [TestMethod]
    public async Task Copilot_DeletesTheChatsOfVsCodeAndTheCommandLine()
    {
        using TemporaryFolder folder = new();
        string deleted = Write(folder, $@"Code\User\workspaceStorage\hash\chatSessions\{Deleted}.jsonl", "{}");
        string kept = Write(folder, $@"Code\User\globalStorage\emptyWindowChatSessions\{Kept}.json", "{}");
        string edits = Write(folder, $@"Code\User\workspaceStorage\hash\chatEditingSessions\{Deleted}\state.json", "{}");
        string memory = Write(folder, @"Code\User\workspaceStorage\hash\GitHub.copilot-chat\memory-tool\a.md", "memory");
        Write(folder, @"Code\User\workspaceStorage\hash\workspace.json", """{"folder":"file:///c%3A/repo"}""");
        string state = CreateState(folder, @"Code\User\workspaceStorage\hash\state.vscdb",
            ("chat.ChatSessionStore.index", """{"version":1,"entries":{"<deleted>":{"title":"Indexed"}}}"""));
        string session = Write(folder, $@".copilot\session-state\{Subagent}\workspace.yaml", "name: From console", @"cwd: C:\repo");
        string desktop = CreateDatabase(folder, @".copilot\data.db",
            "CREATE TABLE sessions (id TEXT PRIMARY KEY, title TEXT, updated_at TEXT)",
            $"INSERT INTO sessions VALUES ('{Deleted}', 'Desktop', '2026-12-25T10:00:00.000Z')");

        IReadOnlyList<ChatSession> chats = await DeleteAsync(folder, ChatTool.Copilot);

        ChatSession chat = chats.Single(found => found.Id == Deleted);
        Assert.AreEqual("Indexed", chat.Title);
        Assert.AreEqual(@"c:\repo", chat.Folder);
        Assert.AreEqual("From console", chats.Single(found => found.Id == Subagent).Title);
        Assert.IsFalse(File.Exists(deleted));
        Assert.IsFalse(File.Exists(edits));
        Assert.IsTrue(File.Exists(kept));
        Assert.IsTrue(File.Exists(memory));
        Assert.IsTrue(File.Exists(session));
        Assert.HasCount(1, ReadColumn(desktop, "SELECT id FROM sessions"));
        Assert.AreEqual("""{"version":1,"entries":{}}""", ReadColumn(state, "SELECT value FROM ItemTable").Single());
    }

    [TestMethod]
    public async Task VsCode_ForgetsTheDeletedChatsAndKeepsTheRest()
    {
        string local = Convert.ToBase64String(Encoding.ASCII.GetBytes(Deleted));
        using TemporaryFolder folder = new();
        string state = CreateState(folder, @"Code\User\globalStorage\state.vscdb",
            ("openai.chatgpt", """{"persisted-atom-state":{"lastThread":"<deleted>","theme":"ñ","remote-thread-summaries-v3:local":[{"conversationId":"<deleted>","title":"Old","updatedAt":1790000000000},{"conversationId":"<kept>"}],"prompt-history":{"<deleted>":["text"],"<kept>":["text"]}}}"""),
            ("agentSessions.model.cache", $$"""[{"resource":"vscode-chat-session://local/{{local}}"},{"resource":"claude-code:/<kept>"}]"""),
            ("other", "not json"));

        IReadOnlyList<ChatSession> chats = await DeleteAsync(folder, ChatTool.Codex);

        Assert.AreEqual("Old", chats.Single(found => found.Id == Deleted).Title);
        Assert.AreSequenceEqual(
            new[]
            {
                Fill("""{"persisted-atom-state":{"theme":"ñ","remote-thread-summaries-v3:local":[{"conversationId":"<kept>"}],"prompt-history":{"<kept>":["text"]}}}"""),
                Fill("""[{"resource":"claude-code:/<kept>"}]"""),
                "not json",
            },
            ReadColumn(state, "SELECT value FROM ItemTable ORDER BY rowid"));
    }

    [TestMethod]
    public async Task Delete_KeepsTheFilesIfADatabaseIsInUse()
    {
        using TemporaryFolder folder = new();
        string chat = Write(folder, $@".codex\sessions\rollout-{Deleted}.jsonl", "{}");
        string path = CreateDatabase(folder, @".codex\state_5.sqlite",
            "CREATE TABLE threads (id TEXT PRIMARY KEY, title TEXT, cwd TEXT, updated_at INTEGER)");
        using SqliteDatabase locked = new(path);
        locked.Query("BEGIN EXCLUSIVE");

        await Assert.ThrowsExactlyAsync<IOException>(() => DeleteAsync(folder, ChatTool.Codex));

        Assert.IsTrue(File.Exists(chat));
    }

    [TestMethod]
    public async Task Find_ReturnsNothingIfNoAssistantIsInstalled()
    {
        using TemporaryFolder folder = new();

        Assert.IsEmpty(await CreateCleaner(folder).FindAsync());
    }

    private static ChatCleaner CreateCleaner(TemporaryFolder folder) => new(new ChatFolders(
        folder.File(".claude"), folder.File("temp"), folder.File(".codex"), folder.File(".copilot"), [folder.File(@"Code\User")]));

    // Deletes only the first test chat and returns the chats found before.
    private static async Task<IReadOnlyList<ChatSession>> DeleteAsync(TemporaryFolder folder, ChatTool tool)
    {
        ChatCleaner cleaner = CreateCleaner(folder);
        IReadOnlyList<ChatSession> chats = [.. (await cleaner.FindAsync()).Where(chat => chat.Tool == tool)];
        Assert.AreEqual(1, await cleaner.DeleteAsync([.. chats.Where(chat => chat.Id == Deleted)]));
        Assert.DoesNotContain(chat => chat.Tool == tool && chat.Id == Deleted, await cleaner.FindAsync());
        return chats;
    }

    private static string Fill(string text) => text
        .Replace("<deleted>", Deleted, StringComparison.Ordinal)
        .Replace("<kept>", Kept, StringComparison.Ordinal);

    private static string Write(TemporaryFolder folder, string name, params string[] lines)
    {
        string path = folder.File(name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllLines(path, lines.Select(Fill));
        return path;
    }

    private static string CreateState(TemporaryFolder folder, string name, params (string Key, string Value)[] items)
    {
        string path = CreateDatabase(folder, name, "CREATE TABLE ItemTable (key TEXT UNIQUE ON CONFLICT REPLACE, value BLOB)");
        using SqliteDatabase database = new(path);
        foreach ((string key, string value) in items)
        {
            database.Query("INSERT INTO ItemTable VALUES (?, ?)", key, Fill(value));
        }

        return path;
    }

    private static string CreateDatabase(TemporaryFolder folder, string name, params string[] statements)
    {
        string path = folder.File(name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using SqliteDatabase database = new(path, create: true);
        foreach (string statement in statements)
        {
            database.Query(statement);
        }

        return path;
    }

    private static string[] ReadColumn(string path, string sql)
    {
        using SqliteDatabase database = new(path);
        return [.. database.Query(sql).Select(row => row[0])];
    }
}
