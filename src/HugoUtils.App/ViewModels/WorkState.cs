namespace HugoUtils.App.ViewModels;

/// <summary>
/// State of a file in a list of conversions.
/// </summary>
public enum WorkState
{
    /// <summary>
    /// Waiting to start.
    /// </summary>
    Pending,

    /// <summary>
    /// In progress.
    /// </summary>
    Running,

    /// <summary>
    /// Finished correctly.
    /// </summary>
    Done,

    /// <summary>
    /// Finished with an error.
    /// </summary>
    Failed,
}
