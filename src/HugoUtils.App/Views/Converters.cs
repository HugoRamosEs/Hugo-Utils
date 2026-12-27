using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace HugoUtils.App.Views;

/// <summary>
/// Functions used by the bindings of the pages.
/// </summary>
public static class Converters
{
    /// <summary>
    /// Hides an element when a value is true.
    /// </summary>
    /// <param name="value">Value to check.</param>
    /// <returns>Visibility of the element.</returns>
    public static Visibility Invert(bool value) => value ? Visibility.Collapsed : Visibility.Visible;

    /// <summary>
    /// Shows an element when at least one of two values is true.
    /// </summary>
    /// <param name="first">First value to check.</param>
    /// <param name="second">Second value to check.</param>
    /// <returns>Visibility of the element.</returns>
    public static Visibility IsAny(bool first, bool second) => first || second ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>
    /// Makes an element transparent but keeps its space.
    /// </summary>
    /// <param name="isVisible">Whether the element is visible.</param>
    /// <returns>Opacity of the element.</returns>
    public static double ToOpacity(bool isVisible) => isVisible ? 1 : 0;

    /// <summary>
    /// Gets the look of a result.
    /// </summary>
    /// <param name="isError">Whether the result is an error.</param>
    /// <returns>Severity of the message.</returns>
    public static InfoBarSeverity ToSeverity(bool isError) =>
        isError ? InfoBarSeverity.Error : InfoBarSeverity.Success;
}
