using System.Globalization;
using Microsoft.Windows.ApplicationModel.Resources;

namespace HugoUtils.App.Services;

/// <summary>
/// Reads the texts from the resource files.
/// </summary>
internal sealed class Localizer : ILocalizer
{
    // Created on first use, once the language is set.
    private readonly Lazy<ResourceLoader> _loader = new(() => new ResourceLoader());

    /// <inheritdoc />
    public string GetString(string key) => _loader.Value.GetString(key);

    /// <inheritdoc />
    public string Format(string key, params object[] values) =>
        string.Format(CultureInfo.CurrentCulture, GetString(key), values);
}
