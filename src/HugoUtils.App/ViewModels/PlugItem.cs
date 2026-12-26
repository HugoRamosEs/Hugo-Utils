using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HugoUtils.App.Services;
using HugoUtils.Core.Plugs;

namespace HugoUtils.App.ViewModels;

/// <summary>
/// Saved plug shown in the list.
/// </summary>
/// <param name="plug">Saved plug.</param>
/// <param name="service">Plug service.</param>
/// <param name="localizer">Translated texts.</param>
/// <param name="onError">Receives the errors to show.</param>
public sealed partial class PlugItem(
    SmartPlug plug, PlugService service, ILocalizer localizer, Action<string> onError) : ObservableObject
{
    /// <summary>
    /// Gets the MAC address of the plug.
    /// </summary>
    public string Mac => plug.Mac;

    /// <summary>
    /// Gets or sets the name of the plug.
    /// </summary>
    [ObservableProperty]
    public partial string Name { get; set; } = plug.Name;

    /// <summary>
    /// Gets or sets the text with the state and the address.
    /// </summary>
    [ObservableProperty]
    public partial string Status { get; set; } = localizer.GetString("PlugChecking");

    /// <summary>
    /// Gets or sets whether the plug is on.
    /// </summary>
    [ObservableProperty]
    public partial bool IsOn { get; set; }

    /// <summary>
    /// Reads the state of the plug.
    /// </summary>
    /// <returns>Task that ends when the plug answers.</returns>
    public async Task RefreshAsync()
    {
        PlugStatus? status = await service.GetStatusAsync(GetSaved());
        if (status is null)
        {
            ShowOffline();
        }
        else
        {
            SetState(status.IsOn);
        }
    }

    /// <summary>
    /// Saves the current name.
    /// </summary>
    /// <param name="name">New name.</param>
    public void Rename(string name)
    {
        if (!string.IsNullOrWhiteSpace(name))
        {
            Name = name.Trim();
            service.Rename(Mac, Name);
        }
    }

    [RelayCommand]
    private async Task ToggleAsync()
    {
        try
        {
            SetState(await service.ToggleAsync(GetSaved()));
        }
        catch (PlugException exception)
        {
            ShowOffline();
            onError(localizer.Describe(exception));

            // The switch has already moved, so return it to the real position.
            OnPropertyChanged(nameof(IsOn));
        }
    }

    // The address may have changed since the list was created.
    private SmartPlug GetSaved() => service.Plugs.FirstOrDefault(saved => saved.Mac == Mac) ?? plug;

    private void ShowOffline() => Status = localizer.GetString(service.HasNetwork ? "PlugOffline" : "PlugNoNetwork");

    private void SetState(bool isOn)
    {
        IsOn = isOn;
        Status = $"{localizer.GetString(isOn ? "PlugOn" : "PlugOff")} · {GetSaved().Host}";
        OnPropertyChanged(nameof(IsOn));
    }
}
