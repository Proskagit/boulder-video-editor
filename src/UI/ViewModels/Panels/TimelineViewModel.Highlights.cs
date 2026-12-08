using System.Collections.Immutable;
using System.Globalization;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Highlights;
using AiVideoEditor.UI.Common;
using AiVideoEditor.UI.Localization;
using AiVideoEditor.UI.Services;
using CommunityToolkit.Mvvm.Input;

namespace AiVideoEditor.UI.ViewModels.Panels;

/// <summary>One moment of a clip on the timeline (D082 §4): pixels from the clip's left edge, its tooltip, whether a FIT attempt.</summary>
public sealed record HighlightStripSegment(double Left, double Width, string Tip, bool IsClimbing);

/// <summary>
/// D082 §4: the moments on the timeline — an amber strip along the top of a video clip for each of its moments (D082 amendment 1: in a gym
/// session the climbing in the centre of the frame, elsewhere the best pieces — both found by «Найти моменты»), and the «Моменты» menu: find them, keep only them, delete the clips
/// without them. The commands act on the selected video clips, else on every video clip of the timeline.
/// </summary>
public sealed partial class TimelineViewModel
{
    private HighlightsCoordinator? _highlights;

    /// <summary>The moments service (D082); null in tests that do without it — then no moments show.</summary>
    public HighlightsCoordinator? Highlights
    {
        get => _highlights;
        set
        {
            if (_highlights is not null) _highlights.MomentsChanged -= OnMomentsChanged;
            _highlights = value;
            if (value is not null) value.MomentsChanged += OnMomentsChanged;
            RefreshHighlightStrips();
            FindMomentsCommand.NotifyCanExecuteChanged();
        }
    }

    private void OnMomentsChanged(object? sender, EventArgs e)
    {
        RefreshHighlightStrips();
        OnPropertyChanged(nameof(IsGymMomentsMode));
    }

    /// <summary>D082 amendment 2: the gym mode — on by itself with a FIT; D084 §1 (d): the «Моменты» menu's item the user picked
    /// switches it (the session's choice).</summary>
    public bool IsGymMomentsMode
    {
        get => _highlights?.IsGymMode ?? ClipMoments.IsGym(_projectService.Current);
        set
        {
            if (_highlights is null || value == _highlights.IsGymMode) return;
            _highlights.IsGymMode = value;
            OnPropertyChanged();
        }
    }

    /// <summary>Every video clip's moments now (the found moments mapped into the clips).</summary>
    public IReadOnlyDictionary<Guid, ImmutableArray<ClipMoment>> CurrentMoments() =>
        ClipMoments.Of(_projectService.Current, _highlights?.Moments ?? new Dictionary<Guid, ImmutableArray<HighlightMoment>>());

    private void RefreshHighlightStrips()
    {
        var moments = CurrentMoments();
        foreach (var vm in _clipViewModels.Values)
        {
            var segments = new List<HighlightStripSegment>();
            if (vm.Clip is VideoClip clip && moments.TryGetValue(clip.Id, out var mine))
                foreach (var m in mine)
                {
                    var left = Math.Clamp(TimelineCoordinateMapper.TimeToX(m.TimelineStart - clip.TimelineStart, PixelsPerSecond), 0, vm.Width);
                    var right = Math.Min(TimelineCoordinateMapper.TimeToX(m.TimelineEnd - clip.TimelineStart, PixelsPerSecond), vm.Width);
                    segments.Add(new HighlightStripSegment(left, Math.Max(2, right - left), TipOf(m), m.Kind == HighlightKind.Climbing));
                }
            vm.HighlightSegments = segments;
        }
        OnPropertyChanged(nameof(IsGymMomentsMode));   // a FIT attached or removed changes the default mode (the timeline refresh)
    }

    private string TipOf(ClipMoment m)
    {
        var kind = m.Kind == HighlightKind.Climbing ? Strings.Moments_Climbing : Strings.Moments_Moment;
        var span = string.Format(CultureInfo.CurrentCulture, "{0} – {1}", TimeFormat.ToTimecode(m.TimelineStart, FrameRate),
            TimeFormat.ToTimecode(m.TimelineEnd, FrameRate));
        var reasons = new List<string>();
        if (m.Reasons.HasFlag(HighlightReason.People)) reasons.Add(Strings.Moments_ReasonPeople);
        if (m.Reasons.HasFlag(HighlightReason.Sound)) reasons.Add(Strings.Moments_ReasonSound);
        return reasons.Count == 0 ? $"{kind} · {span}" : $"{kind} · {span} · {string.Join(", ", reasons)}";
    }

    /// <summary>The selected video clips, else every video clip of the timeline.</summary>
    private IReadOnlyCollection<Guid> MomentTargets()
    {
        var videos = _projectService.Current.Timeline.VideoTracks.SelectMany(t => t.Clips).OfType<VideoClip>().Select(c => c.Id).ToList();
        var selected = _selection.Where(videos.Contains).ToList();
        return selected.Count > 0 ? selected : videos;
    }

    private bool CanFindMoments() => _highlights is not null;

    /// <summary>D086: the music suggestions' window, or null (not wired: the menu item is disabled).</summary>
    public MusicSuggestionsWorkflow? Music
    {
        get => _music;
        set
        {
            _music = value;
            SuggestMusicCommand.NotifyCanExecuteChanged();
        }
    }

    private MusicSuggestionsWorkflow? _music;

    private bool CanSuggestMusic() => CanEdit() && _music is not null && _highlights is not null;

    /// <summary>D086: «Подобрать музыку…» — the selected video clips, else the whole timeline (never the moments).</summary>
    [RelayCommand(CanExecute = nameof(CanSuggestMusic))]
    private Task SuggestMusic()
    {
        var videos = _projectService.Current.Timeline.VideoTracks.SelectMany(t => t.Clips).OfType<VideoClip>().Select(c => c.Id).ToHashSet();
        var selected = _selection.Where(videos.Contains).ToList();
        return _music!.ShowAsync(selected);
    }

    private readonly SubtitlesViewModel? _subtitles;
    private readonly ISubtitlesWindow? _subtitlesWindow;

    private bool CanShowSubtitles() => _subtitles is not null && _subtitlesWindow is not null;

    /// <summary>D087: «Субтитры…» — the window; its recognition takes the clips selected when it starts.</summary>
    [RelayCommand(CanExecute = nameof(CanShowSubtitles))]
    private void ShowSubtitles() => _subtitlesWindow!.Show(_subtitles!);

    /// <summary>The «Моменты» menu's two items (D084 §1 (d)): «Найти моменты (обычное видео)» — <see cref="MomentsNormal"/>, and
    /// «Найти моменты на скалодроме» — <see cref="MomentsGym"/>.</summary>
    public const string MomentsNormal = "Normal", MomentsGym = "Gym";

    /// <summary>«Найти моменты» (D082 §3): the files of the target clips are analysed in the background. D084 §1 (d): the item says
    /// which moments — <see cref="MomentsGym"/> the climbing in the centre of the frame, <see cref="MomentsNormal"/> the best pieces
    /// (the session's choice, as the check item of D082 amendment 2 was); null keeps the mode shown.</summary>
    [RelayCommand(CanExecute = nameof(CanFindMoments))]
    private void FindMoments(string? kind)
    {
        if (_highlights is null) return;
        if (kind is MomentsGym or MomentsNormal) IsGymMomentsMode = kind == MomentsGym;
        var (queued, analysed) = _highlights.Find(MomentTargets());
        _status.Report(queued > 0
            ? string.Format(CultureInfo.CurrentCulture, Strings.Moments_Queued, queued)
            : analysed > 0 ? Strings.Moments_AlreadyThere : Strings.Moments_NoVideo);
    }

    /// <summary>«Оставить только моменты» (D082 §4): one Undo step.</summary>
    [RelayCommand(CanExecute = nameof(CanEdit))]
    private void KeepOnlyMoments() =>
        ReportMoments(MomentEdits.KeepOnlyMoments(_edit, _projectService, MomentTargets(), CurrentMoments()),
            Strings.Moments_NothingToKeep, Strings.Moments_Kept);

    /// <summary>«Удалить клипы без моментов» (D082 §4): one Undo step; a clip not looked at is never deleted.</summary>
    [RelayCommand(CanExecute = nameof(CanEdit))]
    private void DeleteClipsWithoutMoments()
    {
        var project = _projectService.Current;
        ReportMoments(MomentEdits.DeleteClipsWithoutMoments(_edit, project, MomentTargets(), CurrentMoments(),
            c => _highlights?.IsAnalysed(c.MediaAssetId) == true), Strings.Moments_NothingToDelete, Strings.Moments_Deleted);
    }

    private void ReportMoments(MomentEditOutcome outcome, string nothing, string done)
    {
        var locked = outcome.Locked > 0 ? " " + string.Format(CultureInfo.CurrentCulture, Strings.Moments_LockedSkipped, outcome.Locked) : "";
        if (!outcome.Result.Success) _status.ReportWarning(outcome.Result.Message ?? Strings.Timeline_EditNotPossible);
        else if (outcome.Result.NoChange) _status.Report(nothing + locked);
        else _status.Report(string.Format(CultureInfo.CurrentCulture, done, outcome.Clips) + locked);
    }
}
