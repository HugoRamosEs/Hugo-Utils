using HugoUtils.Core.Audio;
using HugoUtils.Core.Plugs;

namespace HugoUtils.App.Services;

/// <summary>
/// Texts that explain the errors to the user.
/// </summary>
internal static class ErrorTexts
{
    /// <summary>
    /// Explains why an operation failed.
    /// </summary>
    /// <param name="localizer">Translated texts.</param>
    /// <param name="exception">Error to explain.</param>
    /// <returns>Translated reason, or the text of the error if it has no translation.</returns>
    public static string Describe(this ILocalizer localizer, Exception exception) => exception switch
    {
        PlugException plug => localizer.Format($"PlugError{plug.Error}", plug.PlugName),
        YouTubeException => localizer.Format("YouTubeError", exception.Message),

        // Without a status code, the server was never reached.
        HttpRequestException { StatusCode: null } => localizer.GetString("NoInternet"),
        _ => exception.Message,
    };
}
