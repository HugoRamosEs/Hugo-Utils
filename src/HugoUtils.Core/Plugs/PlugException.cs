namespace HugoUtils.Core.Plugs;

/// <summary>
/// Error of the smart plugs with its reason.
/// </summary>
/// <param name="error">Reason of the error.</param>
/// <param name="plugName">Name of the plug, or empty if the error is not from a specific one.</param>
/// <param name="innerException">Original error.</param>
public sealed class PlugException(PlugError error, string plugName = "", Exception? innerException = null)
    : Exception($"Smart plug error: {error}.", innerException)
{
    /// <summary>
    /// Gets the reason of the error.
    /// </summary>
    public PlugError Error { get; } = error;

    /// <summary>
    /// Gets the name of the plug.
    /// </summary>
    public string PlugName { get; } = plugName;
}
