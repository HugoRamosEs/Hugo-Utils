using HugoUtils.Core.Plugs;

namespace HugoUtils.Core.Settings;

/// <summary>
/// User preferences persisted between sessions.
/// </summary>
public sealed class AppSettings
{
    /// <summary>
    /// Gets or sets the language tag, or empty to follow Windows.
    /// </summary>
    public string Language { get; set; } = "";

    /// <summary>
    /// Gets or sets the theme of the windows.
    /// </summary>
    public AppTheme Theme { get; set; }

    /// <summary>
    /// Gets or sets whether the tray menu shows the shutdown section.
    /// </summary>
    public bool ShowShutdown { get; set; } = true;

    /// <summary>
    /// Gets or sets whether the tray menu shows the tools section.
    /// </summary>
    public bool ShowTools { get; set; } = true;

    /// <summary>
    /// Gets or sets whether the tools section includes the image converter.
    /// </summary>
    public bool ShowImages { get; set; } = true;

    /// <summary>
    /// Gets or sets whether the tools section includes the YouTube to MP3 converter.
    /// </summary>
    public bool ShowAudio { get; set; } = true;

    /// <summary>
    /// Gets or sets whether the tools section includes the random picker.
    /// </summary>
    public bool ShowRandomizer { get; set; } = true;

    /// <summary>
    /// Gets or sets whether the tray menu shows the system section.
    /// </summary>
    public bool ShowSystem { get; set; } = true;

    /// <summary>
    /// Gets or sets whether the tray menu shows No Idle.
    /// </summary>
    public bool ShowNoIdle { get; set; } = true;

    /// <summary>
    /// Gets or sets whether the tray menu shows the plugs.
    /// </summary>
    public bool ShowPlugs { get; set; } = true;

    /// <summary>
    /// Gets or sets the saved plugs.
    /// </summary>
    public List<SmartPlug> Plugs { get; set; } = [];
}
