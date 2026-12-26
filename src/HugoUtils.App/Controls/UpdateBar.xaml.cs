using HugoUtils.App.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace HugoUtils.App.Controls;

/// <summary>
/// Message that announces a new version, with a button to install it.
/// </summary>
public sealed partial class UpdateBar : UserControl
{
    /// <summary>
    /// Initializes the control.
    /// </summary>
    public UpdateBar() => InitializeComponent();

    /// <summary>
    /// Gets the view model.
    /// </summary>
    public UpdateViewModel ViewModel { get; } = App.GetService<UpdateViewModel>();
}
