using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using HugoUtils.App.Services;
using HugoUtils.Core.Plugs;

namespace HugoUtils.App.ViewModels;

/// <summary>
/// Base of the pages that run operations and report their result.
/// </summary>
/// <param name="localizer">Translated texts.</param>
public abstract partial class PageViewModel(ILocalizer localizer) : ObservableObject
{
    /// <summary>
    /// Gets or sets the result shown to the user.
    /// </summary>
    [ObservableProperty]
    public partial string Message { get; set; } = "";

    /// <summary>
    /// Gets or sets whether the result is visible.
    /// </summary>
    [ObservableProperty]
    public partial bool IsMessageOpen { get; set; }

    /// <summary>
    /// Gets or sets whether the result is an error.
    /// </summary>
    [ObservableProperty]
    public partial bool IsError { get; set; }

    /// <summary>
    /// Gets or sets whether an operation is running.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    public partial bool IsBusy { get; set; }

    /// <summary>
    /// Gets whether no operation is running.
    /// </summary>
    public bool IsIdle => !IsBusy;

    /// <summary>
    /// Gets the translated texts.
    /// </summary>
    protected ILocalizer Localizer { get; } = localizer;

    /// <summary>
    /// Shows a successful result.
    /// </summary>
    /// <param name="message">Text to show.</param>
    protected void ShowSuccess(string message) => ShowMessage(message, isError: false);

    /// <summary>
    /// Shows an error.
    /// </summary>
    /// <param name="message">Text to show.</param>
    protected void ShowError(string message) => ShowMessage(message, isError: true);

    /// <summary>
    /// Runs an operation, showing its progress and any expected error.
    /// </summary>
    /// <param name="operation">Operation to run.</param>
    /// <returns>Task that ends with the operation.</returns>
    protected async Task RunAsync(Func<Task> operation)
    {
        IsMessageOpen = false;
        IsBusy = true;
        try
        {
            await operation();
        }
        catch (OperationCanceledException)
        {
            ShowError(Localizer.GetString("Cancelled"));
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            ShowError(Localizer.Describe(exception));
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Checks whether an error comes from the network, the files or Windows, and not from a bug.
    /// </summary>
    /// <param name="exception">Error to check.</param>
    /// <returns>Whether the error can be shown to the user.</returns>
    protected static bool IsExpected(Exception exception) => exception is IOException
        or HttpRequestException
        or InvalidDataException
        or TimeoutException
        or UnauthorizedAccessException
        or Win32Exception
        or PlugException;

    private void ShowMessage(string message, bool isError)
    {
        Message = message;
        IsError = isError;
        IsMessageOpen = true;
    }
}
