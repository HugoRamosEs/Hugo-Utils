using System.Collections.ObjectModel;
using System.Drawing;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HugoUtils.App.Services;
using HugoUtils.Core.NoIdle;

namespace HugoUtils.App.ViewModels;

/// <summary>
/// Configures the mouse movement that keeps the PC active.
/// </summary>
public sealed partial class NoIdleViewModel : PageViewModel
{
    private readonly NoIdleService _service;
    private readonly IScreenService _screenService;
    private readonly IWindowService _windows;
    private IReadOnlyList<Rectangle> _screens = [];

    /// <summary>
    /// Initializes the page.
    /// </summary>
    /// <param name="service">No Idle service.</param>
    /// <param name="screenService">Service that lists the screens.</param>
    /// <param name="windows">Service that hides the main window.</param>
    /// <param name="dispatcher">Access to the interface thread.</param>
    /// <param name="localizer">Translated texts.</param>
    public NoIdleViewModel(
        NoIdleService service,
        IScreenService screenService,
        IWindowService windows,
        IUiDispatcher dispatcher,
        ILocalizer localizer)
        : base(localizer)
    {
        _service = service;
        _screenService = screenService;
        _windows = windows;
        service.StateChanged += (_, e) => dispatcher.Run(() => OnStateChanged(e.State));
    }

    /// <summary>
    /// Gets the names of the screens.
    /// </summary>
    public ObservableCollection<string> Screens { get; } = [];

    /// <summary>
    /// Gets or sets the selected screen.
    /// </summary>
    [ObservableProperty]
    public partial int ScreenIndex { get; set; }

    /// <summary>
    /// Gets or sets the selected mode, in the order of <see cref="NoIdleMode"/>.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsTimed), nameof(IsInterval))]
    public partial int ModeIndex { get; set; }

    /// <summary>
    /// Gets or sets the total minutes of the timed mode.
    /// </summary>
    [ObservableProperty]
    public partial double DurationMinutes { get; set; } = 60;

    /// <summary>
    /// Gets or sets the active minutes of the interval mode.
    /// </summary>
    [ObservableProperty]
    public partial double ActiveMinutes { get; set; } = 5;

    /// <summary>
    /// Gets or sets the pause minutes of the interval mode.
    /// </summary>
    [ObservableProperty]
    public partial double PauseMinutes { get; set; } = 5;

    /// <summary>
    /// Gets or sets whether the mouse is being moved.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsStopped))]
    public partial bool IsRunning { get; set; }

    /// <summary>
    /// Gets whether the mouse is not being moved.
    /// </summary>
    public bool IsStopped => !IsRunning;

    /// <summary>
    /// Gets whether the timed mode is selected.
    /// </summary>
    public bool IsTimed => (NoIdleMode)ModeIndex == NoIdleMode.Timed;

    /// <summary>
    /// Gets whether the interval mode is selected.
    /// </summary>
    public bool IsInterval => (NoIdleMode)ModeIndex == NoIdleMode.Interval;

    /// <summary>
    /// Reads the connected screens again.
    /// </summary>
    public void RefreshScreens()
    {
        int selected = ScreenIndex;
        _screens = _screenService.GetScreens();
        Screens.Clear();
        for (int index = 0; index < _screens.Count; index++)
        {
            Screens.Add(Localizer.Format(index == 0 ? "ScreenPrimary" : "ScreenOther", index + 1));
        }

        ScreenIndex = selected >= 0 && selected < _screens.Count ? selected : 0;
    }

    [RelayCommand]
    private void Start()
    {
        NoIdleMode mode = (NoIdleMode)ModeIndex;
        NoIdleOptions options = new(
            _screens[Math.Max(0, ScreenIndex)],
            mode,
            ToTime(mode == NoIdleMode.Timed ? DurationMinutes : ActiveMinutes),
            ToTime(PauseMinutes));
        if (options.IsValid)
        {
            IsMessageOpen = false;
            _service.Start(options);
            _windows.Hide();
        }
        else
        {
            ShowError(Localizer.GetString("NoIdleInvalid"));
        }
    }

    [RelayCommand]
    private void Stop() => _service.Stop();

    private static TimeSpan ToTime(double minutes) =>
        double.IsNaN(minutes) ? TimeSpan.Zero : TimeSpan.FromMinutes(minutes);

    private void OnStateChanged(NoIdleState state)
    {
        IsRunning = _service.IsRunning;
        if (state == NoIdleState.Failed)
        {
            ShowError(Localizer.GetString("NoIdleFailed"));
        }
    }
}
