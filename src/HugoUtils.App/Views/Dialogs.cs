using HugoUtils.App.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace HugoUtils.App.Views;

/// <summary>
/// Shows confirmation dialogs.
/// </summary>
internal static class Dialogs
{
    /// <summary>
    /// Asks the user to confirm an action.
    /// </summary>
    /// <param name="owner">Element of the window that shows the dialog.</param>
    /// <param name="title">Title.</param>
    /// <param name="content">Text or control inside the dialog.</param>
    /// <param name="accept">Text of the button that confirms.</param>
    /// <returns>Whether the user confirmed.</returns>
    public static async Task<bool> ConfirmAsync(FrameworkElement owner, string title, object content, string accept)
    {
        ContentDialog dialog = new()
        {
            XamlRoot = owner.XamlRoot,
            RequestedTheme = owner.ActualTheme,
            Title = title,
            Content = content,
            PrimaryButtonText = accept,
            CloseButtonText = App.GetService<ILocalizer>().GetString("Cancel"),
            DefaultButton = ContentDialogButton.Primary,
        };
        return await dialog.ShowAsync() == ContentDialogResult.Primary;
    }
}
