using HugoUtils.Core.Maintenance;

namespace HugoUtils.Core.Tests;

[TestClass]
public sealed class TempCleanerTests
{
    [TestMethod]
    public void Clean_DeletesOnlyOldFilesThatAreNotInUse()
    {
        using TemporaryFolder folder = new();
        string old = Create(folder.File("old.tmp"), days: 3);
        string recent = Create(folder.File("recent.tmp"), days: 0);
        string locked = Create(folder.File("locked.tmp"), days: 3);
        string readOnly = Create(folder.File("readonly.tmp"), days: 3);
        File.SetAttributes(readOnly, FileAttributes.ReadOnly);

        using (File.Open(locked, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            TempCleaner.Clean(folder.Path);
        }

        Assert.IsFalse(File.Exists(old));
        Assert.IsFalse(File.Exists(readOnly));
        Assert.IsTrue(File.Exists(recent));
        Assert.IsTrue(File.Exists(locked));
    }

    [TestMethod]
    public void Clean_DeletesOldFoldersAndKeepsTheRoot()
    {
        using TemporaryFolder folder = new();
        string child = folder.File("child");
        Directory.CreateDirectory(child);
        Create(Path.Combine(child, "old.tmp"), days: 3);
        SetAge(new DirectoryInfo(child), days: 3);

        TempCleaner.Clean(folder.Path);

        Assert.IsFalse(Directory.Exists(child));
        Assert.IsTrue(Directory.Exists(folder.Path));
    }

    [TestMethod]
    public async Task Clean_NeverFollowsJunctions()
    {
        using TemporaryFolder outside = new();
        using TemporaryFolder folder = new();
        string important = Create(outside.File("important.txt"), days: 30);
        using (System.Diagnostics.Process process = System.Diagnostics.Process.Start(
            new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c mklink /J \"{folder.File("link")}\" \"{outside.Path}\"")
            {
                CreateNoWindow = true,
            })!)
        {
            await process.WaitForExitAsync();
        }

        Assert.IsTrue(File.Exists(folder.File(@"link\important.txt")));
        TempCleaner.Clean(folder.Path);
        Directory.Delete(folder.File("link"));
        Assert.IsTrue(File.Exists(important));
    }

    [TestMethod]
    [DataRow("--background")]
    [DataRow("--elevated-cleanup")]
    [DataRow("--elevated-cleanup", "invalid")]
    public void ElevatedCleanup_IgnoresOtherArguments(params string[] arguments)
    {
        Assert.IsFalse(ElevatedCleanup.TryRun(arguments, out _));
    }

    private static string Create(string path, int days)
    {
        File.WriteAllText(path, "content");
        SetAge(new FileInfo(path), days);
        return path;
    }

    private static void SetAge(FileSystemInfo item, int days)
    {
        item.CreationTimeUtc = DateTime.UtcNow.AddDays(-days);
        item.LastWriteTimeUtc = DateTime.UtcNow.AddDays(-days);
    }
}
