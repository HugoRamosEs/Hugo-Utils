using Microsoft.UI.Dispatching;

namespace HugoUtils.App.Services;

/// <summary>
/// Uses the dispatcher of the thread that creates it, which is the interface thread.
/// </summary>
internal sealed class UiDispatcher : IUiDispatcher
{
    private readonly DispatcherQueue _queue = DispatcherQueue.GetForCurrentThread();

    /// <inheritdoc />
    public void Run(Action action)
    {
        if (_queue.HasThreadAccess)
        {
            action();
        }
        else
        {
            _queue.TryEnqueue(() => action());
        }
    }
}
