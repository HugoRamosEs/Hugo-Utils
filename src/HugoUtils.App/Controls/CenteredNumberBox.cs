using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace HugoUtils.App.Controls;

/// <summary>
/// Number box with its value in the center, like the time picker.
/// </summary>
public sealed partial class CenteredNumberBox : NumberBox
{
    // Space that the arrows take on the right. The same on the left keeps the value in the center.
    private const double ArrowsWidth = 20;

    /// <inheritdoc />
    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // NumberBox has no property for the alignment, so it is set on its text box.
        if (GetTemplateChild("InputBox") is TextBox input)
        {
            input.TextAlignment = TextAlignment.Center;
            input.Padding = new Thickness(Padding.Right + ArrowsWidth, Padding.Top, Padding.Right, Padding.Bottom);

            // A text box that wraps has no clear button, which would move the value when it gets the focus.
            input.TextWrapping = TextWrapping.Wrap;
        }
    }
}
