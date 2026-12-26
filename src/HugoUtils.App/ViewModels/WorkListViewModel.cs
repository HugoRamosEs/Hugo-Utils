using System.Collections.ObjectModel;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HugoUtils.App.Services;

namespace HugoUtils.App.ViewModels;

/// <summary>
/// Base of the pages that convert a list of items.
/// </summary>
public abstract partial class WorkListViewModel : PageViewModel
{
    private readonly IPickerService _picker;
    private readonly INotificationService _notifications;
    private CancellationTokenSource? _cancellation;

    /// <summary>
    /// Initializes the page.
    /// </summary>
    /// <param name="localizer">Translated texts.</param>
    /// <param name="picker">Dialogs that choose files and folders.</param>
    /// <param name="notifications">Service that announces the end of the work.</param>
    protected WorkListViewModel(ILocalizer localizer, IPickerService picker, INotificationService notifications)
        : base(localizer)
    {
        _picker = picker;
        _notifications = notifications;
        Items.CollectionChanged += (_, _) => UpdateCommands();
    }

    /// <summary>
    /// Gets the items to convert.
    /// </summary>
    public ObservableCollection<WorkItem> Items { get; } = [];

    /// <summary>
    /// Gets or sets the folder where the results are saved.
    /// </summary>
    [ObservableProperty]
    public partial string OutputFolder { get; set; } = "";

    /// <summary>
    /// Gets whether the list has items.
    /// </summary>
    public bool HasItems => Items.Count > 0;

    /// <summary>
    /// Gets how many items are converted at the same time.
    /// </summary>
    protected abstract int Parallelism { get; }

    private bool CanStart => IsIdle && Items.Any(item => item.State != WorkState.Done);

    private bool CanClear => IsIdle && HasItems;

    /// <summary>
    /// Runs an operation that the user can cancel.
    /// </summary>
    /// <param name="operation">Operation to run.</param>
    /// <returns>Task that ends with the operation.</returns>
    protected async Task RunCancellableAsync(Func<CancellationToken, Task> operation)
    {
        using CancellationTokenSource cancellation = new();
        _cancellation = cancellation;
        try
        {
            await RunAsync(() => operation(cancellation.Token));
        }
        finally
        {
            _cancellation = null;
            UpdateCommands();
        }
    }

    /// <summary>
    /// Converts one item.
    /// </summary>
    /// <param name="item">Item to convert.</param>
    /// <param name="cancellationToken">Token that cancels the conversion.</param>
    /// <returns>Path of the new file.</returns>
    protected abstract Task<string> ConvertAsync(WorkItem item, CancellationToken cancellationToken);

    /// <summary>
    /// Checks whether an error affects only one item, so the rest can continue.
    /// </summary>
    /// <param name="exception">Error to check.</param>
    /// <returns>Whether the rest of the items can continue.</returns>
    protected virtual bool IsItemError(Exception exception) => IsExpected(exception);

    /// <summary>
    /// Removes an item from the list.
    /// </summary>
    /// <param name="item">Item to remove.</param>
    protected void RemoveItem(WorkItem item) => Items.Remove(item);

    [RelayCommand(CanExecute = nameof(CanStart))]
    private Task StartAsync() => RunCancellableAsync(async token =>
    {
        List<WorkItem> pending = [.. Items.Where(item => item.State != WorkState.Done)];
        using SemaphoreSlim slots = new(Parallelism);
        await Task.WhenAll(pending.Select(item => ProcessAsync(item, slots, token)));

        int done = pending.Count(item => item.State == WorkState.Done);
        string summary = Localizer.Format("WorkSummary", done, pending.Count);
        if (done == pending.Count)
        {
            ShowSuccess(summary);
        }
        else
        {
            ShowError(summary);
        }

        _notifications.Show("Hugo-Utils", summary);
    });

    [RelayCommand]
    private void Cancel() => _cancellation?.Cancel();

    [RelayCommand(CanExecute = nameof(CanClear))]
    private void Clear() => Items.Clear();

    [RelayCommand]
    private async Task ChooseFolderAsync() => OutputFolder = await _picker.PickFolderAsync() ?? OutputFolder;

    [RelayCommand]
    private void OpenFolder()
    {
        if (Directory.Exists(OutputFolder))
        {
            Process.Start(new ProcessStartInfo(OutputFolder) { UseShellExecute = true })?.Dispose();
        }
    }

    private async Task ProcessAsync(WorkItem item, SemaphoreSlim slots, CancellationToken cancellationToken)
    {
        await slots.WaitAsync(cancellationToken);
        try
        {
            item.Progress = 0;
            item.Detail = "";
            item.State = WorkState.Running;
            item.Detail = Path.GetFileName(await ConvertAsync(item, cancellationToken));
            item.State = WorkState.Done;
        }
        catch (OperationCanceledException)
        {
            item.State = WorkState.Pending;
            throw;
        }
        catch (Exception exception) when (IsItemError(exception))
        {
            item.Detail = Localizer.Describe(exception);
            item.State = WorkState.Failed;
        }
        finally
        {
            slots.Release();
        }
    }

    private void UpdateCommands()
    {
        OnPropertyChanged(nameof(HasItems));
        StartCommand.NotifyCanExecuteChanged();
        ClearCommand.NotifyCanExecuteChanged();
    }
}
