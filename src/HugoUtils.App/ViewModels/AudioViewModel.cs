using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HugoUtils.App.Services;
using HugoUtils.Core.Audio;

namespace HugoUtils.App.ViewModels;

/// <summary>
/// Saves the audio of YouTube videos and playlists as MP3.
/// </summary>
public sealed partial class AudioViewModel : WorkListViewModel
{
    private readonly IAudioDownloader _downloader;

    /// <summary>
    /// Initializes the page.
    /// </summary>
    /// <param name="downloader">Audio downloader.</param>
    /// <param name="picker">Dialogs that choose files and folders.</param>
    /// <param name="notifications">Service that announces the end of the work.</param>
    /// <param name="localizer">Translated texts.</param>
    public AudioViewModel(
        IAudioDownloader downloader, IPickerService picker, INotificationService notifications, ILocalizer localizer)
        : base(localizer, picker, notifications)
    {
        _downloader = downloader;
        OutputFolder = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
    }

    /// <summary>
    /// Gets or sets the link written by the user.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SearchCommand))]
    public partial string Link { get; set; } = "";

    /// <summary>
    /// Gets or sets whether a video that belongs to a playlist adds the whole list.
    /// </summary>
    [ObservableProperty]
    public partial bool IncludePlaylist { get; set; } = true;

    /// <inheritdoc />
    protected override int Parallelism => 3;

    private bool CanSearch => YouTubeLink.TryParse(Link, out _);

    /// <inheritdoc />
    protected override async Task<string> ConvertAsync(WorkItem item, CancellationToken cancellationToken)
    {
        Progress<double> progress = new(value => item.Progress = value);
        string folder = OutputFolder;
        AudioTrack track = new(item.Key, item.Title);
        return await Task.Run(
            () => _downloader.DownloadAsync(track, folder, progress, cancellationToken), cancellationToken);
    }

    [RelayCommand(CanExecute = nameof(CanSearch))]
    private Task SearchAsync() => RunCancellableAsync(async token =>
    {
        IReadOnlyList<AudioTrack> tracks = await _downloader.GetTracksAsync(Link, IncludePlaylist, token);
        foreach (AudioTrack track in tracks.Where(track => Items.All(item => item.Key != track.Id)).ToList())
        {
            Items.Add(new WorkItem(track.Id, track.Title, RemoveItem));
        }

        Link = "";
    });
}
