using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Globalization;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Music;
using AiVideoEditor.UI.Localization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AiVideoEditor.UI.ViewModels;

/// <summary>
/// D086: «Моменты ▾ → Подобрать музыку…» — the window's state. It asks for the segments (the footage analysed, cut by its energy),
/// then each segment's top tracks from the catalogue; the user listens (one track at a time, streamed), picks one per segment, or
/// replaces a segment's list by tracks similar to its picked one. Runs on the UI context.
/// </summary>
public sealed partial class MusicSuggestionsViewModel : ViewModelBase, IDisposable
{
    /// <summary>The segments of the footage: <c>progress</c> reports the files analysed of all.</summary>
    public delegate Task<IReadOnlyList<MusicSegment>> SegmentsSource(IProgress<(int Done, int Total)> progress, CancellationToken cancellationToken);

    private readonly SegmentsSource _segments;
    private readonly IMusicCatalog _catalog;
    private readonly IMusicPreviewPlayer _player;
    private readonly MusicLicences _licences;
    private readonly MusicPopularity _popularity;
    private readonly SynchronizationContext? _ui;
    private readonly CancellationTokenSource _closing = new();
    private CancellationTokenSource? _playing;

    public MusicSuggestionsViewModel(SegmentsSource segments, IMusicCatalog catalog, IMusicPreviewPlayer player, MusicLicences licences,
        MusicPopularity popularity, double volume = 0.7, Action<double>? volumeChanged = null, IEnumerable<string>? recent = null)
    {
        // D086 amendment 2: the tracks the earlier windows of this project offered are not offered again (the owner: «одни и те же 5
        // песен на любой клип»); the catalogue tops up from the next ones.
        if (recent is not null) _shown.UnionWith(recent);
        _volumeChanged = volumeChanged;
        _volume = Math.Clamp(volume * 100, 0, 100);
        player.Volume = _volume / 100;
        _segments = segments ?? throw new ArgumentNullException(nameof(segments));
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _player = player ?? throw new ArgumentNullException(nameof(player));
        _licences = licences;
        _popularity = popularity;
        _ui = SynchronizationContext.Current;
        _player.Stopped += OnPlayerStopped;
        CatalogNote = string.Format(CultureInfo.CurrentCulture, Strings.Music_Source, catalog.Name);
    }

    public ObservableCollection<MusicSegmentViewModel> Segments { get; } = new();

    /// <summary>What the window is doing / found, one line.</summary>
    [ObservableProperty] private string _status = Strings.Music_Analysing0;

    /// <summary>D086 amendment 2: why the pieces have no scenes (the suggestions follow the sound only), or empty.</summary>
    [ObservableProperty] private string _sceneNote = "";

    /// <summary>True while the footage is analysed or the tracks are asked for.</summary>
    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(ApplyCommand))] private bool _isBusy = true;

    /// <summary>The analysis's share 0 … 1 (indeterminate while searching).</summary>
    [ObservableProperty] private double _progress;

    private readonly Action<double>? _volumeChanged;

    /// <summary>D086 amendment 1: the listening's volume, 0 … 100 % (kept in the user's settings).</summary>
    [ObservableProperty] private double _volume;

    partial void OnVolumeChanged(double value)
    {
        var level = Math.Clamp(value, 0, 100) / 100;
        _player.Volume = level;
        _volumeChanged?.Invoke(level);
    }

    /// <summary>The catalogue the tracks come from.</summary>
    public string CatalogNote { get; }

    /// <summary>Asks the window to close.</summary>
    public event EventHandler? CloseRequested;

    /// <summary>D086 step 4: «Применить» with the picked track of every segment (the workflow downloads and places them).</summary>
    public event EventHandler<IReadOnlyList<(MusicSegment Segment, MusicTrack Track)>>? ApplyRequested;

    /// <summary>Analyses and asks the catalogue (once, when the window opens).</summary>
    public async Task LoadAsync()
    {
        var ct = _closing.Token;
        IReadOnlyList<MusicSegment> segments;
        try
        {
            if (_licences == MusicLicences.None)
            {
                Finish(Strings.Music_NoLicences);
                return;
            }
            var analysing = true;
            var progress = new Progress<(int Done, int Total)>(p =>
            {
                if (!analysing) return;   // a report posted after the analysis ended
                Progress = p.Total == 0 ? 0 : (double)p.Done / p.Total;
                Status = string.Format(CultureInfo.CurrentCulture, Strings.Music_Analysing, p.Done, p.Total);
            });
            try
            {
                segments = await _segments(progress, ct);
            }
            finally
            {
                analysing = false;
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return;
        }
        if (segments.Count == 0)
        {
            Finish(Strings.Music_NoClips);
            return;
        }

        Status = Strings.Music_Searching;
        Progress = 0;
        for (var i = 0; i < segments.Count; i++) Segments.Add(new MusicSegmentViewModel(this, i + 1, segments[i]));
        string? failure = null;
        foreach (var segment in Segments)
        {
            if (ct.IsCancellationRequested) return;
            failure ??= await segment.SearchAsync(ct);
        }
        Finish(failure ?? string.Format(CultureInfo.CurrentCulture, Strings.Music_Ready, Segments.Count));
    }

    private void Finish(string status)
    {
        Status = status;
        IsBusy = false;
        Progress = 1;
        ApplyCommand.NotifyCanExecuteChanged();
    }

    /// <summary>D086 amendment 1: the tracks the window shows (no segment is offered a track another segment shows).</summary>
    private readonly HashSet<string> _shown = new(StringComparer.Ordinal);

    internal MusicQuery QueryOf(MusicSegment segment, IEnumerable<string>? own = null)
    {
        var exclude = _shown.ToHashSet(StringComparer.Ordinal);
        if (own is not null) exclude.ExceptWith(own);
        return segment.Query(_licences, _popularity, exclude: exclude.ToImmutableHashSet(StringComparer.Ordinal));
    }

    /// <summary>The tracks this window offered (the workflow keeps them for the next windows).</summary>
    public IReadOnlyCollection<string> ShownKeys => _shown;

    internal void Shown(IEnumerable<MusicTrack> tracks, IEnumerable<string>? replaced = null)
    {
        if (replaced is not null) _shown.ExceptWith(replaced);
        foreach (var t in tracks) _shown.Add(t.Key);
    }

    internal IMusicCatalog Catalog => _catalog;

    /// <summary>The words of a catalogue's failure.</summary>
    internal static string Describe(MusicCatalogException e) => e.Failure switch
    {
        MusicCatalogFailure.Offline => Strings.Music_Offline,
        MusicCatalogFailure.RateLimited => Strings.Music_RateLimited,
        _ => string.Format(CultureInfo.CurrentCulture, Strings.Music_Refused, e.Message),
    };

    /// <summary>D086 amendment 2: the playing track's progress, refreshed a few times a second.</summary>
    private Timer? _ticker;

    /// <summary>The outline's resolution (bars).</summary>
    public const int PeakCount = 160;

    private void Tick(object? state)
    {
        void Update()
        {
            var length = _player.Length;
            var playing = AllTracks().FirstOrDefault(t => t.IsPlaying);
            if (playing is not null && length > TimeSpan.Zero) playing.Progress = _player.Position / length;
        }
        if (_ui is null) Update();
        else _ui.Post(_ => Update(), null);
    }

    /// <summary>D086 amendment 2: moves the playing track to <paramref name="fraction"/> of its length.</summary>
    internal void SeekTo(MusicTrackViewModel track, double fraction)
    {
        if (!track.IsPlaying) return;
        var length = _player.Length;
        if (length <= TimeSpan.Zero) return;
        fraction = Math.Clamp(fraction, 0, 1);
        _player.Seek(length * fraction);
        track.Progress = fraction;
    }

    private async Task LoadPeaksAsync(MusicTrackViewModel track, CancellationToken ct)
    {
        if (track.Peaks is not null) return;
        try
        {
            track.Peaks = await _player.PeaksAsync(track.Track.StreamUrl, PeakCount, ct);
        }
        catch (OperationCanceledException)
        {
        }
        catch (MusicCatalogException)
        {
            // no outline: the bar still shows the position
        }
    }

    /// <summary>Plays <paramref name="track"/>, or stops it when it plays.</summary>
    internal async Task TogglePlayAsync(MusicTrackViewModel track)
    {
        if (track.IsPlaying)
        {
            _player.Stop();
            return;
        }
        _playing?.Cancel();
        var cancel = _playing = CancellationTokenSource.CreateLinkedTokenSource(_closing.Token);
        foreach (var t in AllTracks()) t.IsPlaying = false;
        track.IsLoading = true;
        try
        {
            await _player.PlayAsync(track.Track.StreamUrl, cancel.Token);
            if (!cancel.IsCancellationRequested) track.IsPlaying = _player.Playing == track.Track.StreamUrl;
            if (track.IsPlaying)
            {
                track.Progress = 0;
                _ticker ??= new Timer(Tick, null, 250, 250);
                _ = LoadPeaksAsync(track, _closing.Token);
            }
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        {
        }
        catch (MusicCatalogException e)
        {
            Status = string.Format(CultureInfo.CurrentCulture, Strings.Music_PlayFailed, Describe(e));
        }
        finally
        {
            track.IsLoading = false;
        }
    }

    private IEnumerable<MusicTrackViewModel> AllTracks() => Segments.SelectMany(s => s.Tracks);

    private void OnPlayerStopped(object? sender, EventArgs e)
    {
        void Clear()
        {
            var playing = _player.Playing;
            foreach (var t in AllTracks()) t.IsPlaying = playing is not null && t.Track.StreamUrl == playing;
        }
        if (_ui is null || SynchronizationContext.Current == _ui) Clear();
        else _ui.Post(_ => Clear(), null);
    }

    private bool CanApply() => !IsBusy && Segments.Any(s => s.Picked is not null);

    [RelayCommand(CanExecute = nameof(CanApply))]
    private void Apply()
    {
        _player.Stop();
        var picked = Segments.Where(s => s.Picked is not null).Select(s => (s.Segment, s.Picked!.Track)).ToList();
        ApplyRequested?.Invoke(this, picked);
    }

    internal void PickedChanged() => ApplyCommand.NotifyCanExecuteChanged();

    [RelayCommand]
    private void Close() => CloseRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>The window closed: the analysis and the searches stop, the track stops.</summary>
    public void Dispose()
    {
        _player.Stopped -= OnPlayerStopped;
        _ticker?.Dispose();
        _closing.Cancel();
        _player.Stop();
    }
}

/// <summary>D086: one segment's row — its span and character, its tracks, the picked one.</summary>
public sealed partial class MusicSegmentViewModel : ObservableObject
{
    private readonly MusicSuggestionsViewModel _owner;

    internal MusicSegmentViewModel(MusicSuggestionsViewModel owner, int number, MusicSegment segment)
    {
        _owner = owner;
        Segment = segment;
        Header = string.Format(CultureInfo.CurrentCulture, Strings.Music_Segment, number, Clock(segment.Start), Clock(segment.End),
            LevelName(segment.Speed)) + (segment.Scene is { } scene ? " · " + scene.Name : "");
    }

    public MusicSegment Segment { get; }

    public string Header { get; }

    public ObservableCollection<MusicTrackViewModel> Tracks { get; } = new();

    /// <summary>The track chosen for this segment (the first found by default).</summary>
    [ObservableProperty] private MusicTrackViewModel? _picked;

    partial void OnPickedChanged(MusicTrackViewModel? value)
    {
        foreach (var t in Tracks) t.IsPicked = ReferenceEquals(t, value);
        SimilarCommand.NotifyCanExecuteChanged();
        _owner.PickedChanged();
    }

    /// <summary>The row's note: «searching…», «nothing found», a failure.</summary>
    [ObservableProperty] private string _note = Strings.Music_Searching;

    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(SimilarCommand), nameof(FindCommand))] private bool _isSearching;

    /// <summary>Asks the catalogue for this segment's top; returns a failure's words (null when it answered).</summary>
    internal Task<string?> SearchAsync(CancellationToken ct) =>
        FillAsync(c => c.SearchAsync(_owner.QueryOf(Segment, OwnKeys()), ct), ct);

    private List<string> OwnKeys() => Tracks.Select(t => t.Track.Key).ToList();

    /// <summary>D086 amendment 2: the user's words — a song they know (title, artist).</summary>
    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(FindCommand))] private string _searchText = "";

    private bool CanFind() => !IsSearching && !string.IsNullOrWhiteSpace(SearchText);

    /// <summary>D086 amendment 2: «Найти»: the list replaced by the tracks matching the words (the picked one kept first).</summary>
    [RelayCommand(CanExecute = nameof(CanFind))]
    private Task Find()
    {
        var text = SearchText.Trim();
        return FillAsync(c => c.FindAsync(text, _owner.QueryOf(Segment, OwnKeys()) with { Count = FoundCount }, CancellationToken.None),
            CancellationToken.None, keep: Picked, byWords: true);
    }

    /// <summary>How many tracks a search by the words shows.</summary>
    public const int FoundCount = 8;

    private bool CanSimilar() => Picked is not null && !IsSearching;

    /// <summary>«Похожие»: the list replaced by tracks similar to the picked one.</summary>
    [RelayCommand(CanExecute = nameof(CanSimilar))]
    private Task Similar()
    {
        var seed = Picked!.Track;
        return FillAsync(c => c.SimilarAsync(seed, _owner.QueryOf(Segment, OwnKeys()), CancellationToken.None), CancellationToken.None, keep: Picked);
    }

    private async Task<string?> FillAsync(Func<IMusicCatalog, Task<IReadOnlyList<MusicTrack>>> ask, CancellationToken ct,
        MusicTrackViewModel? keep = null, bool byWords = false)
    {
        IsSearching = true;
        Note = Strings.Music_Searching;
        try
        {
            var found = await ask(_owner.Catalog);
            if (ct.IsCancellationRequested) return null;
            if (keep is not null && found.Count == 0)
            {
                Note = Strings.Music_NoTracks;
                return null;
            }
            var replaced = OwnKeys();
            Tracks.Clear();
            if (keep is not null) Tracks.Add(keep);
            foreach (var t in found.Where(t => keep is null || t.Key != keep.Track.Key)) Tracks.Add(new MusicTrackViewModel(_owner, this, t));
            // A search by the words picks its best match (the user asked for it); «Похожие» keeps the picked one.
            Picked = byWords && Tracks.Count > (keep is null ? 0 : 1) ? Tracks[keep is null ? 0 : 1] : keep ?? Tracks.FirstOrDefault();
            _owner.Shown(Tracks.Select(t => t.Track), replaced);
            Note = Tracks.Count == 0 ? Strings.Music_NoTracks : "";
            return null;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return null;
        }
        catch (MusicCatalogException e)
        {
            Note = MusicSuggestionsViewModel.Describe(e);
            return Note;
        }
        finally
        {
            IsSearching = false;
        }
    }

    internal static string Clock(MediaTime t)
    {
        var s = (long)Math.Floor(t.TotalSeconds);
        return s >= 3600 ? $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}" : $"{s / 60}:{s % 60:00}";
    }

    internal static string LevelName(MusicSpeed level) => level switch
    {
        MusicSpeed.VeryLow => Strings.Music_Level1,
        MusicSpeed.Low => Strings.Music_Level2,
        MusicSpeed.Medium => Strings.Music_Level3,
        MusicSpeed.High => Strings.Music_Level4,
        _ => Strings.Music_Level5,
    };
}

/// <summary>D086: one suggested track — what the row shows, listening, picking.</summary>
public sealed partial class MusicTrackViewModel : ObservableObject
{
    private readonly MusicSuggestionsViewModel _owner;
    private readonly MusicSegmentViewModel _segment;

    internal MusicTrackViewModel(MusicSuggestionsViewModel owner, MusicSegmentViewModel segment, MusicTrack track)
    {
        _owner = owner;
        _segment = segment;
        Track = track;
        var notes = new List<string>();
        if (MusicLicence.NonCommercial(track.Licence)) notes.Add(Strings.Music_NonCommercial);
        if (MusicLicence.ShareAlike(track.Licence)) notes.Add(Strings.Music_ShareAlike);
        LicenceNote = string.Join("; ", notes);
    }

    public MusicTrack Track { get; }

    public string Title => Track.Title;

    public string Artist => Track.Artist;

    public string Length => MusicSegmentViewModel.Clock(Track.Duration);

    public string Licence => Track.LicenceName;

    /// <summary>What the licence asks of the video (NC, SA), or empty.</summary>
    public string LicenceNote { get; }

    public bool HasLicenceNote => LicenceNote.Length > 0;

    [ObservableProperty] private bool _isPlaying;

    [ObservableProperty] private bool _isLoading;

    [ObservableProperty] private bool _isPicked;

    /// <summary>D086 amendment 2: the track's loudness outline (0 … 1 per bar), once read; null before.</summary>
    [ObservableProperty] private float[]? _peaks;

    /// <summary>D086 amendment 2: where the playing track is, 0 … 1.</summary>
    [ObservableProperty] private double _progress;

    [RelayCommand]
    private void Seek(double fraction) => _owner.SeekTo(this, fraction);

    [RelayCommand]
    private Task Play() => _owner.TogglePlayAsync(this);

    [RelayCommand]
    private void Pick() => _segment.Picked = this;
}
