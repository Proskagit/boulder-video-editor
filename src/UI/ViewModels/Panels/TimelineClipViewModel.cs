using System.Collections.ObjectModel;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Composition;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.UI.Common;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AiVideoEditor.UI.ViewModels.Panels;

/// <summary>
/// One clip's rectangle on the timeline. Wraps the real <see cref="Core.Entities.Clip"/>
/// (reused across refreshes by Id, so selection and pointer capture survive model
/// changes). <see cref="Left"/>/<see cref="Width"/> come from the clip's timing and
/// the zoom level — or from a drag/trim preview, which never touches the model.
/// </summary>
public sealed partial class TimelineClipViewModel : ViewModelBase
{
    public const double MinWidthPixels = 2;

    public TimelineClipViewModel(Clip clip, string name)
    {
        Clip = clip;
        _name = name;
    }

    public Clip Clip { get; }
    public Guid Id => Clip.Id;

    /// <summary>The label on the rectangle; follows the model (file name, text of a text clip).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Label))]
    private string _name;

    /// <summary>The clip is linked to a clip of the other kind (D032 R12): marked on the rectangle.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Label))]
    private bool _isLinked;

    /// <summary>S1 / D066 (a Phase 45 leftover): the clip's own sound is cleaned up (noise reduction or voice enhancement, D064
    /// §5) — a badge on the rectangle.</summary>
    [ObservableProperty] private bool _hasCleanup;

    /// <summary>D083 amendment 1 (the owner: «Очистка» stayed after the processing was stopped): the badge's text by the job's state
    /// — «Очистка» (done, or no state known), «Очистка 45 %», «Очистка…» (waiting), «Очистка ✕» (failed); a stopped clean-up shows
    /// no badge (<see cref="HasCleanup"/> false).</summary>
    [ObservableProperty] private string _cleanupBadge = Localization.Strings.Timeline_CleanupBadge;

    /// <summary>What the rectangle shows: the name, with the link mark when linked.</summary>
    public string Label => IsLinked ? "🔗 " + Name : Name;

    /// <summary>D056 §5: a free «Боулдер» (no anchor — not a route area) is drawn in the route's green, like the green of a
    /// marked route; it still has no strip, no handles and no start mark <c>T</c>.</summary>
    public string ColorHex => Clip switch
    {
        VideoClip => "#3A5A78",
        AudioClip => "#3A784F",
        ImageClip => "#78703A",
        TemplateClip { Kind: TemplateKind.Boulder, AnchorClipId: null } => TimelineViewModel.RouteAreaHex,
        TemplateClip => TimelineViewModel.TemplateHex,
        _ => "#5A3A78"
    };

    [ObservableProperty] private double _left;
    [ObservableProperty] private double _width;
    [ObservableProperty] private bool _isSelected;

    /// <summary>True while a drag preview shows a position the edit would reject.</summary>
    [ObservableProperty] private bool _isInvalid;

    /// <summary>While the clip is slipped (D030 §7, Q12): its planned Source In / Out, shown on the clip; null otherwise.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSlipping))]
    private string? _slipText;

    public bool IsSlipping => SlipText is not null;

    /// <summary>What the clip's waveform shows (D024 Step 9.5), or null — a text or image clip, media without sound,
    /// offline media without a cached waveform, or not made yet.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWaveform))]
    private ClipWaveform? _waveform;

    public bool HasWaveform => Waveform is not null;

    /// <summary>D068 item 10: the video clip's strip of pictures; null until its filmstrip is ready (and for other clips).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFilmstrip))]
    private Rendering.ClipFilmstrip? _filmstrip;

    public bool HasFilmstrip => Filmstrip is not null;

    /// <summary>Width in pixels of the fade in / fade out ramp drawn on the clip (D025 §2): the effective fade — clamped to
    /// the clip, none on an edge with a dissolve (PO-8) —, 0 without one.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFadeIn))]
    private double _fadeInWidth;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFadeOut))]
    private double _fadeOutWidth;

    public bool HasFadeIn => FadeInWidth > 0;
    public bool HasFadeOut => FadeOutWidth > 0;

    /// <summary>«Боулдер» with a status (D045 §17): the pixel offset from the clip's left edge of the moment its status
    /// appears, or null — no status, or the moment outside this clip (before it the status already shows, after it never).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStatusMark))]
    [NotifyPropertyChangedFor(nameof(StatusMarkLeft))]
    private double? _statusMarkX;

    public bool HasStatusMark => StatusMarkX is not null;
    public double StatusMarkLeft => StatusMarkX ?? 0;


    /// <summary>The mark's colour: TOP's yellow or ПОПЫТКА's blue, lightened to show on the clip.</summary>
    public string StatusMarkColorHex => Clip is TemplateClip { Status: BoulderStatus.Top or BoulderStatus.Flash } ? TemplateRules.TopHex : "#9DB8DC";

    /// <summary>D048 §4.1, the overlay strip of a video clip (a view of its anchored «Боулдер» and Duration animation):
    /// green, orange over it, lilac on top, in pixels from the clip's left edge; empty without one.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStrip), nameof(ShowsStripLane))]
    private IReadOnlyList<StripSegment> _stripSegments = Array.Empty<StripSegment>();

    public bool HasStrip => StripSegments.Count > 0;

    /// <summary>D053: on a video clip, the route its lane shows; on a «Боулдер», the route it is the green of.</summary>
    public Guid? StripRouteId { get; set; }

    /// <summary>D053, on a «Боулдер» in variant B: its route's strip in pixels from the anchored clip's left edge — what its
    /// handles are measured on (<see cref="TemplateSegments"/> is the same strip drawn from the plate's edge).</summary>
    public IReadOnlyList<StripSegment> RouteSegments { get; set; } = Array.Empty<StripSegment>();
    /// <summary>D056 §4: the start marks <c>T</c> of the route areas anchored to this video clip.</summary>
    [ObservableProperty] private IReadOnlyList<RouteStartGlyph> _routeStartMarks = Array.Empty<RouteStartGlyph>();

    /// <summary>The strip is drawn on the lane above this video clip (not inside its «Боулдер» — the Debug prototype).</summary>
    public bool ShowsStripLane => HasStrip && !StripInTemplate;

    /// <summary>Debug prototype (D048 §4, owner's UX question 2026-10-27): the segments are drawn inside the anchored
    /// «Боулдер» instead of the lane.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsStripLane))]
    private bool _stripInTemplate;

    /// <summary>On a «Боулдер» in the prototype: its anchored video clip's segments, in pixels from this clip's left edge
    /// (the same strip, only drawn here); empty otherwise.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTemplateSegments))]
    private IReadOnlyList<StripSegment> _templateSegments = Array.Empty<StripSegment>();

    public bool HasTemplateSegments => TemplateSegments.Count > 0;

    /// <summary>Variant B: the parts of the anchored clip's segments outside this plate (an orange before <c>Ps</c> or after
    /// <c>Pe</c>), in pixels from the plate's left edge — drawn beside it, translucent.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTemplateOverflow))]
    private IReadOnlyList<StripSegment> _templateOverflow = Array.Empty<StripSegment>();

    public bool HasTemplateOverflow => TemplateOverflow.Count > 0;

    /// <summary>The video clip whose strip <see cref="TemplateSegments"/> show (the anchor), or null.</summary>
    public TimelineClipViewModel? StripOwner { get; set; }

    /// <summary>While a strip handle is dragged: the changed interval (and why the release would be refused); null otherwise.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsStripDragging))]
    private string? _stripText;

    public bool IsStripDragging => StripText is not null;

    /// <summary>The strip drag's release would be refused (D048 §4.2: an overlap of the lilac).</summary>
    [ObservableProperty] private bool _isStripInvalid;

    /// <summary>D061 amendment 1: the followed parts of a video clip with Follow — strips along the clip's bottom, in pixels
    /// from its left edge; their edges drag (<see cref="TimelineViewModel.BeginFollowDrag"/>).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFollowStrip))]
    private IReadOnlyList<FollowStripSegment> _followSegments = Array.Empty<FollowStripSegment>();

    public bool HasFollowStrip => FollowSegments.Count > 0;

    /// <summary>D082 §4: the clip's moments — amber strips along its top, in pixels from its left edge.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasHighlights))]
    private IReadOnlyList<HighlightStripSegment> _highlightSegments = Array.Empty<HighlightStripSegment>();

    public bool HasHighlights => HighlightSegments.Count > 0;

    /// <summary>D063 §2: the clip's keyframe diamonds (its own on the clip, a followed part's on its strip), in pixels from its
    /// left edge.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasKeyframes))]
    private IReadOnlyList<KeyframeMarker> _keyframeMarkers = Array.Empty<KeyframeMarker>();

    public bool HasKeyframes => KeyframeMarkers.Count > 0;

    /// <summary>D064 §2: the clip's volume line (its volume × its points, the sound fades), or null — no sound.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasVolumeLine))]
    private ClipVolumeShape? _volumeShape;

    public bool HasVolumeLine => VolumeShape is not null;

    /// <summary>The selected clip shows its points and fade handles.</summary>
    partial void OnIsSelectedChanged(bool value)
    {
        if (VolumeShape is { } shape && shape.IsActive != value) VolumeShape = shape with { IsActive = value };
    }

    /// <summary>The template's status may have changed: the mark's colour follows it.</summary>
    public void OnStatusChanged() => OnPropertyChanged(nameof(StatusMarkColorHex));

    public void Layout(double pixelsPerSecond) => Layout(pixelsPerSecond, Clip.TimelineStart, Clip.TimelineEnd);

    public void Layout(double pixelsPerSecond, MediaTime start, MediaTime end)
    {
        Left = TimelineCoordinateMapper.TimeToX(start, pixelsPerSecond);
        Width = Math.Max(MinWidthPixels, TimelineCoordinateMapper.TimeToX(end - start, pixelsPerSecond));
    }
}

/// <summary>The three segments of the overlay strip (D048 §4.1).</summary>
public enum StripSegmentKind { Green, Orange, Lilac }

/// <summary>One segment of a clip's overlay strip (D048 §4.1): where it lies on the clip (pixels), its colour and tooltip,
/// its timeline frames <c>[Start, End)</c>, whether it is the selected orange (§3.9), and the lilac's written status (D073
/// amendment 2: the word its «Боулдер» draws — «TOP», «ПОПЫТКА», «Flash»; empty otherwise).</summary>
public sealed record StripSegment(double Left, double Width, string ColorHex, string Tip, StripSegmentKind Kind, long Start, long End,
    bool IsSelected = false, string Label = "")
{
    public bool HasLabel => Label.Length > 0;
}

/// <summary>One horizontal track lane.</summary>
public sealed partial class TimelineTrackViewModel : ViewModelBase
{
    public const double Height = 44;

    public TimelineTrackViewModel(Track track)
    {
        Track = track;
        SyncState();
    }

    public Track Track { get; }
    public string Label => Track.Name;
    public TrackType Type => Track.Type;

    /// <summary>Only a video track has a picture to hide (D030 §4): an audio track's header shows no hide control.</summary>
    public bool CanHide => Track.Type == TrackType.Video;

    /// <summary>The track's state flags as the header shows them (D030 §4); the model is the truth —
    /// <see cref="SyncState"/> copies it after every timeline change, Undo and Redo included.</summary>
    [ObservableProperty] private bool _isMuted;
    [ObservableProperty] private bool _isHidden;
    [ObservableProperty] private bool _isLocked;

    /// <summary>D064: the track's mix (volume, solo, ducking) for its header's S button and flyout.</summary>
    [ObservableProperty] private TrackMixViewModel? _mix;

    /// <summary>The owner's acceptance of 2026-11-10: the ghost of a drag from the Media Browser over this track — where the
    /// dropped files would lie (their width at the timeline's scale), marked when the drop would move other clips.
    /// Information only: it never refuses or changes the drop.</summary>
    [ObservableProperty] private bool _hasDropGhost;
    [ObservableProperty] private double _dropGhostLeft;
    [ObservableProperty] private double _dropGhostWidth;
    [ObservableProperty] private bool _dropGhostMovesOthers;

    /// <summary>D071 amendment 2: a clip dragged from another track can't be put here (the ghost red).</summary>
    [ObservableProperty] private bool _dropGhostInvalid;

    public void SyncState()
    {
        IsMuted = Track.IsMuted;
        IsHidden = Track.IsHidden;
        IsLocked = Track.IsLocked;
    }

    public ObservableCollection<TimelineClipViewModel> Clips { get; } = new();

    /// <summary>The track's dissolves, drawn over the clips at their zones (D025 §3).</summary>
    public ObservableCollection<TimelineTransitionViewModel> Transitions { get; } = new();

    /// <summary>Highlighted while a drag/drop would land on this track.</summary>
    [ObservableProperty] private bool _isDropTarget;

    /// <summary>A track of the same kind is drawn above / below this one in the timeline (D027 §3) — where the header's
    /// arrows can move it. Whether the move is allowed (locks) is the edit service's call.</summary>
    [ObservableProperty] private bool _hasTrackAbove;
    [ObservableProperty] private bool _hasTrackBelow;
}

/// <summary>One dissolve's zone on the timeline (D025 §3): <c>[c − ⌊F/2⌋, c + ⌈F/2⌉)</c> in pixels at the current zoom.
/// Selecting it shows it in the Inspector; Delete removes it.</summary>
public sealed partial class TimelineTransitionViewModel(Transition transition, Track track) : ViewModelBase
{
    public Transition Transition { get; } = transition;
    public Track Track { get; } = track;
    public Guid Id => Transition.Id;

    [ObservableProperty] private double _left;
    [ObservableProperty] private double _width;
    [ObservableProperty] private bool _isSelected;

    /// <summary>The type's mark in the zone (D044 §6), kept up to date by <see cref="Layout"/>.</summary>
    [ObservableProperty] private string _glyph = TransitionNames.Glyph(transition.TransitionTypeId);

    /// <summary>The type's name, the mark's tooltip.</summary>
    [ObservableProperty] private string _typeName = TransitionNames.Name(transition.TransitionTypeId);

    /// <summary>False while a drag or trim preview would open the dissolve's cut (it is removed on release) —
    /// shown again when the gesture ends.</summary>
    [ObservableProperty] private bool _isVisible = true;

    /// <summary>True when <paramref name="contentX"/> lies in the zone as drawn.</summary>
    public bool Contains(double contentX) => IsVisible && contentX >= Left && contentX < Left + Width;

    /// <summary>Lays the zone out around the cut, moved by <paramref name="frameDelta"/> frames (a drag preview of both
    /// clips).</summary>
    public void Layout(double pixelsPerSecond, FrameRate rate, long frameDelta = 0) =>
        LayoutWithFrames(pixelsPerSecond, rate, TransitionRules.Frames(Transition.Duration, rate), frameDelta);

    /// <summary>D069 amendment 2: the zone drawn at <paramref name="frames"/> (its length dragged on the timeline).</summary>
    public void LayoutWithFrames(double pixelsPerSecond, FrameRate rate, long frames, long frameDelta = 0)
    {
        Glyph = TransitionNames.Glyph(Transition.TransitionTypeId);
        TypeName = TransitionNames.Name(Transition.TransitionTypeId);
        var right = Track.Clips.FirstOrDefault(c => c.Id == Transition.RightClipId);
        if (right is null) return;
        var (beforeCut, afterCut) = TransitionRules.Zone(frames);
        var cut = right.TimelineStart.ToFrameFloor(rate) + frameDelta;
        var start = MediaTime.FromFrame(cut - beforeCut, rate);
        Left = TimelineCoordinateMapper.TimeToX(start, pixelsPerSecond);
        Width = Math.Max(TimelineClipViewModel.MinWidthPixels,
            TimelineCoordinateMapper.TimeToX(MediaTime.FromFrame(cut + afterCut, rate) - start, pixelsPerSecond));
    }
}

/// <summary>The selected dissolve, as passed to the Inspector: its track, the names of A and B, the rate and the
/// longest it could be now (from the edit service; null when its cut is gone).</summary>
public sealed record TimelineTransitionSelection(Transition Transition, Track Track, string LeftName, string RightName, FrameRate Rate,
    long? MaxFrames);

/// <summary>A single labeled tick on the time ruler.</summary>
public sealed class TimelineRulerTickViewModel : ViewModelBase
{
    public required string Label { get; init; }
    public required double Left { get; init; }
}

/// <summary>A marker drawn on the ruler (D027 §6) at its position in pixels at the current zoom.</summary>
public sealed class TimelineMarkerViewModel : ViewModelBase
{
    public required Guid Id { get; init; }
    public required double Left { get; init; }
    public required string Color { get; init; }

    /// <summary>D058 §4: the label shown beside the flag (empty: none).</summary>
    public string Label { get; init; } = "";

    public bool HasLabel => Label.Length > 0;
}

/// <summary>The primary selected timeline clip, as passed to the Inspector. <paramref name="DissolveAtStart"/> /
/// <paramref name="DissolveAtEnd"/>: a dissolve sits on that edge, so the clip's fade there is not applied (D025 PO-8).
/// <paramref name="SelectedCount"/>: how many clips are selected with it, partners included (D037 §1).</summary>
public sealed record TimelineClipSelection(Clip Clip, string Name, MediaAsset? Asset, FrameRate Rate,
    bool DissolveAtStart = false, bool DissolveAtEnd = false, int SelectedCount = 1, FrameSize Canvas = default)
{
    /// <summary>D058 §3: every selected clip (partners included), the primary last; null — the primary alone.</summary>
    public IReadOnlyList<Clip>? Selected { get; init; }

    /// <summary>The project's asset of a media id (the group's sound rule), or null.</summary>
    public Func<Guid, MediaAsset?>? FindAsset { get; init; }

    /// <summary>D062 amendment 1: the selection is a route's orange on <see cref="Clip"/> (the clips themselves are not selected,
    /// so Delete means the markup, D048 §3.9): the Inspector shows the video with its holds on this route.</summary>
    public Guid? OrangeRouteId { get; init; }

    /// <summary>D074 §5: a «Боулдер» anchored to a video clip is selected — that clip (its «Люди» and «Зацепки» are shown and
    /// edited from the plate) and the plate's route; null otherwise.</summary>
    public VideoClip? Anchor { get; init; }

    public Guid? AnchorRouteId { get; init; }

    /// <summary>D074 amendment 1: the sequence the selection is in (the routes «Итоги» lists in its Inspector).</summary>
    public Sequence? Sequence { get; init; }

    /// <summary>The orange of a route is selected, not a clip.</summary>
    public bool IsOrange => OrangeRouteId is not null;
}
