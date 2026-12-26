namespace HugoUtils.App.Services;

/// <summary>
/// Gives access to the translated texts.
/// </summary>
public interface ILocalizer
{
    /// <summary>
    /// Gets a text.
    /// </summary>
    /// <param name="key">Name of the text.</param>
    /// <returns>Text in the current language.</returns>
    string GetString(string key);

    /// <summary>
    /// Gets a text and fills its placeholders.
    /// </summary>
    /// <param name="key">Name of the text.</param>
    /// <param name="values">Values of the placeholders.</param>
    /// <returns>Text in the current language.</returns>
    string Format(string key, params object[] values);
}
