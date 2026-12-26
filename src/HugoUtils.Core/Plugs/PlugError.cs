namespace HugoUtils.Core.Plugs;

/// <summary>
/// Reasons why a plug cannot be used.
/// </summary>
public enum PlugError
{
    /// <summary>
    /// The PC is not connected to any network.
    /// </summary>
    NoNetwork,

    /// <summary>
    /// No plug answered on the network.
    /// </summary>
    NotFound,

    /// <summary>
    /// A saved plug does not answer.
    /// </summary>
    NoResponse,

    /// <summary>
    /// The plug answered but did not accept the command.
    /// </summary>
    Rejected,
}
