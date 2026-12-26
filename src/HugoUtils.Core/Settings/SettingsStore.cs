using System.Text.Json;

namespace HugoUtils.Core.Settings;

/// <summary>
/// Loads and saves the user preferences as a JSON file.
/// </summary>
public sealed class SettingsStore : ISettingsStore
{
    private readonly string _path;

    /// <summary>
    /// Initializes the store and loads the saved preferences.
    /// </summary>
    /// <param name="path">Path of the JSON file.</param>
    public SettingsStore(string path)
    {
        _path = path;
        Current = Load();
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public AppSettings Current { get; private set; }

    /// <inheritdoc />
    public void Update(Action<AppSettings> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        change(Current);
        Save();
    }

    /// <inheritdoc />
    public void Reset()
    {
        Current = new AppSettings { Plugs = Current.Plugs };
        Save();
    }

    private AppSettings Load()
    {
        try
        {
            using FileStream stream = File.OpenRead(_path);
            return JsonSerializer.Deserialize(stream, SettingsJsonContext.Default.AppSettings) ?? new AppSettings();
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return new AppSettings();
        }
        catch (JsonException)
        {
            // Keep the damaged file so the user can recover it.
            File.Move(_path, _path + ".bak", overwrite: true);
            return new AppSettings();
        }
    }

    private void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);

        // Write to a temporary file first so a crash never leaves a half-written one.
        string temporary = _path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(Current, SettingsJsonContext.Default.AppSettings));
        File.Move(temporary, _path, overwrite: true);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
