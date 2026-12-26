namespace HugoUtils.App.Services;

/// <summary>
/// Runs code on the interface thread.
/// </summary>
public interface IUiDispatcher
{
    /// <summary>
    /// Runs an action on the interface thread, now if it is already there.
    /// </summary>
    /// <param name="action">Action to run.</param>
    void Run(Action action);
}
