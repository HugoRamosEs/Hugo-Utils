using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using HugoUtils.App.Services;
using HugoUtils.Core.Plugs;

namespace HugoUtils.App.ViewModels;

/// <summary>
/// Finds and controls the smart plugs.
/// </summary>
/// <param name="service">Plug service.</param>
/// <param name="localizer">Translated texts.</param>
public sealed partial class PlugsViewModel(PlugService service, ILocalizer localizer) : PageViewModel(localizer)
{
    /// <summary>
    /// Gets the saved plugs.
    /// </summary>
    public ObservableCollection<PlugItem> Plugs { get; } = [];

    /// <summary>
    /// Gets whether there are saved plugs.
    /// </summary>
    public bool HasPlugs => Plugs.Count > 0;

    /// <summary>
    /// Loads the saved plugs and reads their state.
    /// </summary>
    /// <returns>Task that ends when every plug answers.</returns>
    public Task RefreshAsync()
    {
        Plugs.Clear();
        foreach (SmartPlug plug in service.Plugs)
        {
            Plugs.Add(new PlugItem(plug, service, Localizer, ShowError));
        }

        OnPropertyChanged(nameof(HasPlugs));
        return Task.WhenAll(Plugs.Select(plug => plug.RefreshAsync()));
    }

    /// <summary>
    /// Forgets a plug.
    /// </summary>
    /// <param name="plug">Plug to forget.</param>
    public void Remove(PlugItem plug)
    {
        ArgumentNullException.ThrowIfNull(plug);
        service.Remove(plug.Mac);
        Plugs.Remove(plug);
        OnPropertyChanged(nameof(HasPlugs));
    }

    [RelayCommand]
    private Task SearchAsync() => RunAsync(async () =>
    {
        IReadOnlyList<PlugStatus> found = await Task.Run(() => service.FindNewAsync());
        foreach (PlugStatus plug in found)
        {
            service.Add(plug);
        }

        await RefreshAsync();
        ShowSuccess(found.Count == 0 ? Localizer.GetString("PlugsNone") : Localizer.Format("PlugsFound", found.Count));
    });
}
