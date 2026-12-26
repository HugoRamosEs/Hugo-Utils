using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HugoUtils.App.Services;
using HugoUtils.Core.Settings;
using Microsoft.Windows.AppLifecycle;

namespace HugoUtils.App.ViewModels;

/// <summary>
/// Edits the preferences. Every change is saved immediately, as in Windows Settings.
/// </summary>
/// <param name="store">Store of the preferences.</param>
/// <param name="localizer">Translated texts.</param>
public sealed partial class SettingsViewModel(ISettingsStore store, ILocalizer localizer) : ObservableObject
{
    private static readonly string[] s_languages = ["", "es", "en"];

    private readonly string _initialLanguage = store.Current.Language;

    /// <summary>
    /// Gets the text with the version of the application.
    /// </summary>
    public string VersionText { get; } = localizer.Format("AboutVersion", AppPaths.Version);

    /// <summary>
    /// Gets or sets the language: Windows, Spanish or English.
    /// </summary>
    public int LanguageIndex
    {
        get => Math.Max(0, Array.IndexOf(s_languages, store.Current.Language));
        set => Save(value >= 0 && value != LanguageIndex, settings => settings.Language = s_languages[value]);
    }

    /// <summary>
    /// Gets or sets the theme, in the order of <see cref="AppTheme"/>.
    /// </summary>
    public int ThemeIndex
    {
        get => (int)store.Current.Theme;
        set => Save(value >= 0 && value != ThemeIndex, settings => settings.Theme = (AppTheme)value);
    }

    /// <summary>
    /// Gets or sets whether the app starts with Windows.
    /// </summary>
    public bool RunAtStartup
    {
        get => StartupRegistration.IsEnabled;
        set
        {
            if (value != RunAtStartup)
            {
                StartupRegistration.IsEnabled = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// Gets or sets whether the tray menu shows the shutdown section.
    /// </summary>
    public bool ShowShutdown
    {
        get => store.Current.ShowShutdown;
        set => Save(value != ShowShutdown, settings => settings.ShowShutdown = value);
    }

    /// <summary>
    /// Gets or sets whether the tray menu shows No Idle.
    /// </summary>
    public bool ShowNoIdle
    {
        get => store.Current.ShowNoIdle;
        set => Save(value != ShowNoIdle, settings => settings.ShowNoIdle = value);
    }

    /// <summary>
    /// Gets or sets whether the tray menu shows the tools section.
    /// </summary>
    public bool ShowTools
    {
        get => store.Current.ShowTools;
        set => Save(value != ShowTools, settings => settings.ShowTools = value);
    }

    /// <summary>
    /// Gets or sets whether the tools section includes the image converter.
    /// </summary>
    public bool ShowImages
    {
        get => store.Current.ShowImages;
        set => Save(value != ShowImages, settings => settings.ShowImages = value);
    }

    /// <summary>
    /// Gets or sets whether the tools section includes the YouTube to MP3 converter.
    /// </summary>
    public bool ShowAudio
    {
        get => store.Current.ShowAudio;
        set => Save(value != ShowAudio, settings => settings.ShowAudio = value);
    }

    /// <summary>
    /// Gets or sets whether the tools section includes the random picker.
    /// </summary>
    public bool ShowRandomizer
    {
        get => store.Current.ShowRandomizer;
        set => Save(value != ShowRandomizer, settings => settings.ShowRandomizer = value);
    }

    /// <summary>
    /// Gets or sets whether the tray menu shows the system section.
    /// </summary>
    public bool ShowSystem
    {
        get => store.Current.ShowSystem;
        set => Save(value != ShowSystem, settings => settings.ShowSystem = value);
    }

    /// <summary>
    /// Gets or sets whether the tray menu shows the plugs.
    /// </summary>
    public bool ShowPlugs
    {
        get => store.Current.ShowPlugs;
        set => Save(value != ShowPlugs, settings => settings.ShowPlugs = value);
    }

    /// <summary>
    /// Gets whether the language change needs a restart.
    /// </summary>
    public bool NeedsRestart => store.Current.Language != _initialLanguage;

    /// <summary>
    /// Reads again whether the app starts with Windows, which can be changed from outside.
    /// </summary>
    public void RefreshStartup() => OnPropertyChanged(nameof(RunAtStartup));

    /// <summary>
    /// Restores the default preferences.
    /// </summary>
    public void Reset()
    {
        store.Reset();
        OnPropertyChanged(string.Empty);
    }

    [RelayCommand]
    private static void Restart() => AppInstance.Restart("");

    private void Save(bool hasChanged, Action<AppSettings> change)
    {
        if (hasChanged)
        {
            store.Update(change);

            // An empty name refreshes every property.
            OnPropertyChanged(string.Empty);
        }
    }
}
