using HugoUtils.Core.Plugs;
using HugoUtils.Core.Settings;

namespace HugoUtils.Core.Tests;

[TestClass]
public sealed class SettingsStoreTests
{
    [TestMethod]
    public void Update_PersistsEveryValue()
    {
        using TemporaryFolder folder = new();
        string path = folder.File(@"new\settings.json");
        new SettingsStore(path).Update(settings =>
        {
            settings.Theme = AppTheme.Dark;
            settings.ShowTools = false;
            settings.ShowAudio = false;
            settings.Plugs.Add(new SmartPlug("AA", "Air", "10.0.0.1"));
        });

        AppSettings loaded = new SettingsStore(path).Current;
        Assert.AreEqual(AppTheme.Dark, loaded.Theme);
        Assert.IsFalse(loaded.ShowTools);
        Assert.IsFalse(loaded.ShowAudio);
        Assert.IsTrue(loaded.ShowImages);
        Assert.IsTrue(loaded.ShowSystem);
        Assert.AreEqual(new SmartPlug("AA", "Air", "10.0.0.1"), loaded.Plugs.Single());
    }

    [TestMethod]
    [DataRow("{ broken")]
    [DataRow("""{ "Plugs": null }""")]
    public void DamagedFile_FallsBackToDefaultsAndKeepsACopy(string content)
    {
        using TemporaryFolder folder = new();
        string path = folder.File("settings.json");
        File.WriteAllText(path, content);

        Assert.IsEmpty(new SettingsStore(path).Current.Plugs);
        Assert.IsTrue(File.Exists(path + ".bak"));
    }

    [TestMethod]
    public void Reset_KeepsPlugs()
    {
        using TemporaryFolder folder = new();
        SettingsStore store = new(folder.File("settings.json"));
        store.Update(settings =>
        {
            settings.Theme = AppTheme.Dark;
            settings.Plugs.Add(new SmartPlug("AA", "Air", "10.0.0.1"));
        });
        store.Reset();

        Assert.AreEqual(AppTheme.System, store.Current.Theme);
        Assert.HasCount(1, store.Current.Plugs);
    }
}
