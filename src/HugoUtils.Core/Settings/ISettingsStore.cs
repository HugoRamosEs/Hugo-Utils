namespace HugoUtils.Core.Settings;

/// <summary>
/// Gives access to the user preferences and saves their changes.
/// </summary>
public interface ISettingsStore
{
    /// <summary>
    /// Raised after the preferences are saved.
    /// </summary>
    event EventHandler? Changed;

    /// <summary>
    /// Gets the current preferences.
    /// </summary>
    AppSettings Current { get; }

    /// <summary>
    /// Applies a change and saves it.
    /// </summary>
    /// <param name="change">Action that modifies the preferences.</param>
    void Update(Action<AppSettings> change);

    /// <summary>
    /// Restores the defaults but keeps the saved plugs.
    /// </summary>
    void Reset();
}
