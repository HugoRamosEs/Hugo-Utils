using HugoUtils.App.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace HugoUtils.App.Controls;

/// <summary>
/// Row with an icon, a title, a description and a control, like the ones in Windows Settings.
/// </summary>
public sealed partial class SettingRow : ContentControl
{
    /// <summary>
    /// Identifies the <see cref="Header"/> property.
    /// </summary>
    public static readonly DependencyProperty HeaderProperty = Register(nameof(Header), OnHeaderChanged);

    /// <summary>
    /// Identifies the <see cref="Description"/> property.
    /// </summary>
    public static readonly DependencyProperty DescriptionProperty = Register(nameof(Description), OnDescriptionChanged);

    /// <summary>
    /// Identifies the <see cref="Glyph"/> property.
    /// </summary>
    public static readonly DependencyProperty GlyphProperty = Register(nameof(Glyph), null);

    /// <summary>
    /// Gets or sets the title.
    /// </summary>
    public string Header
    {
        get => (string)GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <summary>
    /// Gets or sets the secondary text. It takes no space when it is empty.
    /// </summary>
    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary>
    /// Gets or sets the icon, from the Segoe Fluent Icons font.
    /// </summary>
    public string Glyph
    {
        get => (string)GetValue(GlyphProperty);
        set => SetValue(GlyphProperty, value);
    }

    /// <inheritdoc />
    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateDescription();
        UpdateName();
        UpdateState();
    }

    /// <inheritdoc />
    protected override void OnContentChanged(object oldContent, object newContent)
    {
        base.OnContentChanged(oldContent, newContent);
        UpdateName();
        if (newContent is ToggleSwitch toggle)
        {
            toggle.Toggled += (_, _) => UpdateState();
        }
    }

    private static DependencyProperty Register(string name, PropertyChangedCallback? onChanged) =>
        DependencyProperty.Register(name, typeof(string), typeof(SettingRow), new PropertyMetadata("", onChanged));

    private static void OnHeaderChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e) =>
        ((SettingRow)sender).UpdateName();

    private static void OnDescriptionChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e) =>
        ((SettingRow)sender).UpdateDescription();

    private void UpdateDescription()
    {
        if (GetTemplateChild("DescriptionText") is TextBlock text)
        {
            text.Visibility = string.IsNullOrEmpty(Description) ? Visibility.Collapsed : Visibility.Visible;
        }
    }

    // Windows Settings shows the state of a switch on its left.
    private void UpdateState()
    {
        if (Content is ToggleSwitch toggle
            && GetTemplateChild("StatePanel") is Grid panel
            && GetTemplateChild("OnText") is TextBlock onText
            && GetTemplateChild("OffText") is TextBlock offText)
        {
            ILocalizer localizer = App.GetService<ILocalizer>();
            onText.Text = localizer.GetString("SwitchOn");
            offText.Text = localizer.GetString("SwitchOff");
            onText.Opacity = toggle.IsOn ? 1 : 0;
            offText.Opacity = toggle.IsOn ? 0 : 1;
            panel.Visibility = Visibility.Visible;
        }
    }

    // Screen readers announce the title of the row together with its control.
    private void UpdateName()
    {
        if (Content is Control control and not Button && string.IsNullOrEmpty(AutomationProperties.GetName(control)))
        {
            AutomationProperties.SetName(control, Header);
        }
    }
}
