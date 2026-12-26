using HugoUtils.App.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace HugoUtils.App.Controls;

/// <summary>
/// List of conversions with its output folder, its buttons and its progress.
/// </summary>
public sealed partial class WorkList : UserControl
{
    /// <summary>
    /// Identifies the <see cref="ViewModel"/> property.
    /// </summary>
    public static readonly DependencyProperty ViewModelProperty = DependencyProperty.Register(
        nameof(ViewModel),
        typeof(WorkListViewModel),
        typeof(WorkList),
        new PropertyMetadata(null, (sender, _) => ((WorkList)sender).Bindings.Update()));

    /// <summary>
    /// Initializes the control.
    /// </summary>
    public WorkList() => InitializeComponent();

    /// <summary>
    /// Gets or sets the list of conversions.
    /// </summary>
    public WorkListViewModel? ViewModel
    {
        get => (WorkListViewModel?)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }
}
