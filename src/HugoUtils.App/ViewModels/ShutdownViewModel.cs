using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HugoUtils.App.Services;
using HugoUtils.Core.Shutdown;

namespace HugoUtils.App.ViewModels;

/// <summary>
/// Schedules the PC shutdown and shows its countdown.
/// </summary>
public sealed partial class ShutdownViewModel : PageViewModel
{
    private readonly ShutdownScheduler _scheduler;

    /// <summary>
    /// Initializes the page.
    /// </summary>
    /// <param name="scheduler">Shutdown scheduler.</param>
    /// <param name="dispatcher">Access to the interface thread.</param>
    /// <param name="localizer">Translated texts.</param>
    public ShutdownViewModel(ShutdownScheduler scheduler, IUiDispatcher dispatcher, ILocalizer localizer)
        : base(localizer)
    {
        _scheduler = scheduler;
        _scheduler.Changed += (_, _) => dispatcher.Run(Refresh);
        Refresh();
    }

    /// <summary>
    /// Gets the quick options in minutes.
    /// </summary>
    public static IReadOnlyList<int> Presets { get; } = [15, 30, 60, 120];

    /// <summary>
    /// Gets or sets the hours of the custom time.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ScheduleCustomCommand))]
    public partial double Hours { get; set; }

    /// <summary>
    /// Gets or sets the minutes of the custom time.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ScheduleCustomCommand))]
    public partial double Minutes { get; set; } = 45;

    /// <summary>
    /// Gets or sets the exact time of the shutdown.
    /// </summary>
    [ObservableProperty]
    public partial TimeSpan Time { get; set; } = new(23, 30, 0);

    /// <summary>
    /// Gets or sets whether a shutdown is scheduled.
    /// </summary>
    [ObservableProperty]
    public partial bool IsScheduled { get; set; }

    /// <summary>
    /// Gets or sets the countdown.
    /// </summary>
    [ObservableProperty]
    public partial string Countdown { get; set; } = "";

    /// <summary>
    /// Gets or sets the text with the shutdown time.
    /// </summary>
    [ObservableProperty]
    public partial string DeadlineText { get; set; } = "";

    private TimeSpan CustomTime => double.IsNaN(Hours) || double.IsNaN(Minutes)
        ? TimeSpan.Zero
        : TimeSpan.FromMinutes((Hours * 60) + Minutes);

    private bool CanScheduleCustom => CustomTime > TimeSpan.Zero;

    /// <summary>
    /// Updates the countdown.
    /// </summary>
    public void Refresh()
    {
        TimeSpan? remaining = _scheduler.Remaining;
        IsScheduled = remaining is not null;
        if (remaining is { } time && _scheduler.Deadline is { } deadline)
        {
            Countdown = string.Create(CultureInfo.InvariantCulture, $"{(int)time.TotalHours:00}:{time:mm\\:ss}");
            DeadlineText = Localizer.Format("ShutdownAt", deadline.LocalDateTime);
        }
    }

    [RelayCommand]
    private Task SchedulePresetAsync(string minutes) =>
        ScheduleAsync(TimeSpan.FromMinutes(int.Parse(minutes, CultureInfo.InvariantCulture)));

    [RelayCommand(CanExecute = nameof(CanScheduleCustom))]
    private Task ScheduleCustomAsync() => ScheduleAsync(CustomTime);

    [RelayCommand]
    private Task ScheduleAtAsync() => RunAsync(() => _scheduler.ScheduleAtAsync(TimeOnly.FromTimeSpan(Time)));

    [RelayCommand]
    private Task PostponeAsync() => RunAsync(() => _scheduler.PostponeAsync(TimeSpan.FromMinutes(15)));

    [RelayCommand]
    private Task CancelAsync() => RunAsync(_scheduler.CancelAsync);

    private Task ScheduleAsync(TimeSpan delay) => RunAsync(() => _scheduler.ScheduleAsync(delay));
}
