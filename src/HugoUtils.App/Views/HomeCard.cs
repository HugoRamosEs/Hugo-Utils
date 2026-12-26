using HugoUtils.App.Services;
using Microsoft.UI.Xaml;

namespace HugoUtils.App.Views;

/// <summary>
/// Shortcut to a page.
/// </summary>
/// <param name="Page">Page to open.</param>
/// <param name="Title">Name of the page.</param>
/// <param name="Description">What the page does.</param>
/// <param name="Icon">Style with the icon and its color.</param>
public sealed partial record HomeCard(AppPage Page, string Title, string Description, Style Icon);
