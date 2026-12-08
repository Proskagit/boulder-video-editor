using System.Collections.ObjectModel;
using AiVideoEditor.Core.Color;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.Core.Localization;
using AiVideoEditor.UI.Common;
using AiVideoEditor.UI.Localization;
using AiVideoEditor.UI.Rendering;
using AiVideoEditor.UI.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Avalonia.Threading;

namespace AiVideoEditor.UI.ViewModels.Panels;

/// <summary>What the Inspector is currently showing. Kept as an explicit enum
/// (rather than e.g. two nullable "selected thing" properties) so the view can
/// switch sections with simple IsVisible bindings and so a future third kind of
/// selection doesn't require restructuring.</summary>
public enum InspectorSelectionKind
{
    None,
    Media,
    TimelineClip,

    /// <summary>A dissolve on the timeline (D025).</summary>
    Transition
}

/// <summary>
/// Right-hand Inspector. Phase 2 wired up real Media Browser selection; Phase 3
/// adds real technical metadata (Duration/Resolution/Codec/etc.), populated only
/// once analysis actually completes — never fake values. Phase 4 adds timeline clip
/// selection: read-only clip timing as non-drop-frame timecode. Phase 7 makes clip
/// properties editable: audio (volume, mute), transform, opacity and crop.
/// <para>
/// Editing: the fields show the model (<see cref="ShowClip"/>, called again after every timeline
/// change, undo and redo included). A value the user changes is sent to
/// <see cref="ITimelineEditService.SetClipProperties"/> — the model is never written here — and
/// the resulting refresh writes the fields back from the model while <c>_syncing</c> is set, so
/// showing a value never produces another edit (no Inspector ↔ TimelineChanged loop).
/// </para>
/// </summary>
public sealed partial class InspectorViewModel : ViewModelBase
{
    private readonly ITimelineEditService _edit;
    private readonly StatusService _status;
    private readonly IReadOnlyList<string> _systemFonts;

    /// <summary>The timeline clip shown, if any (the primary selection).</summary>
    private Clip? _clip;

    /// <summary>True while fields are being filled from the model.</summary>
    private bool _syncing;

    private readonly EditingLock _editingLock;

    /// <param name="fonts">Installed font families for the text font list; without it the list
    /// holds only the shown clip's font.</param>
    /// <param name="editingLock">The app's shared lock (while an export runs no clip property is edited);
    /// a private one when not given.</param>
    /// <param name="dialogs">Asks before a frame is matched to a climb other than the one at the playhead (D056 §1);
    /// without it the match is done without asking.</param>
    public InspectorViewModel(ITimelineEditService edit, StatusService status, IFontCatalog? fonts = null, EditingLock? editingLock = null,
        ITextBoxMeasurer? textBoxes = null, IDialogService? dialogs = null, IClipFrameSampler? colorFrames = null,
        IUserSettingsService? settings = null)
    {
        Settings = settings;   // D075 amendment 1: the saved text styles
        ColorFrames = colorFrames;   // D069 §7: «Автоулучшение»
        Group = new ClipGroupViewModel(edit, status, () => editingLock?.IsLocked == true, id => _findAsset?.Invoke(id));
        Group.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ClipGroupViewModel.IsActive)) OnPropertyChanged(nameof(IsSingleClipSelected));
            // D069 amendment 2: what the group has decides the rail's buttons.
            if (e.PropertyName is { } name && (name == nameof(ClipGroupViewModel.IsActive) || name.StartsWith("Has", StringComparison.Ordinal)))
                RefreshCategories();
        };
        _edit = edit;
        Group.FramingTimeOf = KeyframeTimeForFraming;   // D063 §5: Fill / Fit of a group writes each keyframed clip's playhead keyframe
        _dialogs = dialogs;
        _textBoxes = textBoxes;
        _status = status;
        _systemFonts = fonts?.FamilyNames ?? Array.Empty<string>();
        _editingLock = editingLock ?? new EditingLock();
        _editingLock.PropertyChanged += (_, _) => OnPropertyChanged(nameof(IsEditingAllowed));
        Group.ColorFrames = colorFrames;   // D069 amendment 1: the group's «Автоулучшение»
    }

    /// <summary>False while an export runs: the clip fields are disabled and no edit is sent.</summary>
    public bool IsEditingAllowed => !_editingLock.IsLocked;

    /// <summary>A field changed while editing is locked: nothing is edited, the field shows the model again.</summary>
    /// <summary>D058 §3: the Inspector of several selected clips (five groups of properties); active with two items or more.</summary>
    public ClipGroupViewModel Group { get; }

    private Func<Guid, MediaAsset?>? _findAsset;

    /// <summary>A single clip's (or a linked pair's) Inspector: a timeline clip selected and no group.</summary>
    public bool IsSingleClipSelected => IsTimelineClipSelected && !Group.IsActive;

    private bool RejectWhileLocked()
    {
        if (!_editingLock.IsLocked) return false;
        ShowModelAfterRejection();
        return true;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsMediaSelected))]
    [NotifyPropertyChangedFor(nameof(IsTimelineClipSelected))]
    [NotifyPropertyChangedFor(nameof(IsSingleClipSelected))]
    [NotifyPropertyChangedFor(nameof(IsNothingSelected))]
    [NotifyPropertyChangedFor(nameof(IsTransitionSelected))]
    [NotifyPropertyChangedFor(nameof(IsVideoTransitionSelected))]
    [NotifyPropertyChangedFor(nameof(IsAudioTransitionSelected))]
    private InspectorSelectionKind _selectionKind = InspectorSelectionKind.None;

    /// <summary>D057 §3.1: raised whenever the Inspector shows a selection (also the same kind again), so the view keeps the
    /// scroll position of that kind of item.</summary>
    public event EventHandler? Shown;

    /// <summary>D057 §3.1: the kind of item shown, as the key of its scroll position — «media», «transition», «none» or the
    /// clip's kind («VideoClip», «AudioClip», «TextClip», «TemplateClip», …).</summary>
    public string ScrollKey => SelectionKind switch
    {
        InspectorSelectionKind.Media => "media",
        InspectorSelectionKind.Transition => "transition",
        InspectorSelectionKind.TimelineClip => _clip?.GetType().Name ?? "clip",
        _ => "none"
    };

    /// <summary>The "Holds" section of a video clip (D034); set by the shell, which tells it the selected clip.</summary>
    [ObservableProperty] private HoldMarkupViewModel? _holdMarkup;

    public bool IsMediaSelected => SelectionKind == InspectorSelectionKind.Media;
    public bool IsTimelineClipSelected => SelectionKind == InspectorSelectionKind.TimelineClip;
    public bool IsNothingSelected => SelectionKind == InspectorSelectionKind.None;
    public bool IsTransitionSelected => SelectionKind == InspectorSelectionKind.Transition;

    // --- Media selection: basic info (Phase 2) ------------------------------
    [ObservableProperty] private string _mediaFileName = "";
    [ObservableProperty] private string _mediaTypeLabel = "";
    [ObservableProperty] private string _mediaFormatLabel = "";
    [ObservableProperty] private string _mediaFileSizeDisplay = "";
    [ObservableProperty] private string _mediaFilePath = "";

    // --- Media selection: technical info (Phase 3) --------------------------
    /// <summary>An analysis of the shown media runs now (not merely queued for later or impossible).</summary>
    [ObservableProperty] private bool _isAnalyzing;

    /// <summary>The media's state line above its technical rows, as the Media Browser says it: "Media offline",
    /// "Analyzing…" (an analysis runs) or "Not analysed yet" (none has run — e.g. relinked without ffprobe, Phase 11
    /// Step 11.6); null otherwise (a failed analysis shows its error instead).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAnalysisStatusText))]
    private string? _analysisStatusText;

    public bool HasAnalysisStatusText => AnalysisStatusText is not null;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAnalysisError))]
    private string? _analysisErrorMessage;

    public bool HasAnalysisError => !string.IsNullOrEmpty(AnalysisErrorMessage);

    public ObservableCollection<TechnicalInfoRow> TechnicalRows { get; } = new();

    public bool HasTechnicalInfo => TechnicalRows.Count > 0;

    // --- Timeline clip selection (Phase 4) -----------------------------------
    [ObservableProperty] private string _clipName = "";
    [ObservableProperty] private string _clipTypeLabel = "";
    [ObservableProperty] private string _startTimeDisplay = "";
    [ObservableProperty] private string _endTimeDisplay = "";
    [ObservableProperty] private string _durationDisplay = "";
    [ObservableProperty] private string _clipFrameRateDisplay = "";

    // --- Audio (Phase 7): video clips with sound and audio clips -----------------
    [ObservableProperty] private bool _hasAudioProperties;

    /// <summary>Volume in percent (0–200, linear). Independent of <see cref="IsMuted"/>.</summary>
    [ObservableProperty] private decimal? _volumePercent = 100;

    [ObservableProperty] private bool _isMuted;

    partial void OnVolumePercentChanged(decimal? value)
    {
        if (_syncing || value is not { } volume) return;
        var whole = WholePercent(volume);
        if (EditVolumeAtPlayhead((double)(whole / 100m))) return;   // D064 amendment 1: with points, the segment at the playhead
        EditAudio(a => a with { Volume = (double)(whole / 100m) });
        if (whole != volume) ShowModelAfterRejection();   // the field shows the whole value that was applied
    }

    /// <summary>FU-25.2: Opacity and Volume take whole percent — a typed fraction is rounded, a half up (the slider under
    /// the field moves by whole steps too). A fraction already in the model (typed before) is shown as it is until the value
    /// is changed.</summary>
    internal static decimal WholePercent(decimal value) => Math.Round(value, MidpointRounding.AwayFromZero);

    partial void OnIsMutedChanged(bool value)
    {
        if (!_syncing) EditAudio(a => a with { IsMuted = value });
    }

    private void EditAudio(Func<AudioProperties, AudioProperties> change)
    {
        if (_clip is null || AudioProperties.Of(_clip) is not { } current || RejectWhileLocked()) return;

        var result = _edit.SetClipProperties(_clip.Id, new ClipPropertyChange { Audio = change(current) });
        if (!result.Success)
        {
            _status.ReportWarning(result.Message ?? Strings.Inspector_ClipNotChanged);
            ShowModelAfterRejection(); // the fields show what the model really has
        }
    }

    // --- Transform, opacity, crop (Phase 7): video, image and text clips -----------
    // Values are shown in UI units (canvas pixels, degrees, percent) and sent to
    // SetClipProperties one field at a time, so consecutive changes of one field merge into
    // one undo step (D017). The rest of the group is taken from the model at that moment.
    // A numeric field (volume included) is null while it is empty: never an edit; it shows the
    // model again when it loses focus (ShowModelValues). Text rules: NumericInput.

    [ObservableProperty] private bool _hasVisualProperties;

    /// <summary>Crop applies to pictures only (video, image), not to text.</summary>
    [ObservableProperty] private bool _hasCrop;

    /// <summary>Centre offset from the canvas centre, canvas pixels, +X right (D018).</summary>
    [ObservableProperty] private decimal? _positionX;

    /// <summary>Centre offset from the canvas centre, canvas pixels, +Y down (D018).</summary>
    [ObservableProperty] private decimal? _positionY;

    /// <summary>Uniform scale after fitting, in percent (100 = fitted).</summary>
    [ObservableProperty] private decimal? _scalePercent = 100;

    /// <summary>Degrees, clockwise.</summary>
    [ObservableProperty] private decimal? _rotation;

    [ObservableProperty] private decimal? _opacityPercent = 100;

    [ObservableProperty] private decimal? _cropLeftPercent;
    [ObservableProperty] private decimal? _cropTopPercent;
    [ObservableProperty] private decimal? _cropRightPercent;
    [ObservableProperty] private decimal? _cropBottomPercent;

    // Input limits for the view (ClipPropertyLimits in UI units).
    public decimal MaxPosition => (decimal)ClipPropertyLimits.MaxPositionMagnitude;
    public decimal MinPosition => -(decimal)ClipPropertyLimits.MaxPositionMagnitude;
    public decimal MinScalePercent => (decimal)ClipPropertyLimits.MinScale * 100;
    public decimal MaxScalePercent => (decimal)ClipPropertyLimits.MaxScale * 100;
    public decimal MinRotation => (decimal)ClipPropertyLimits.MinRotationDegrees;
    public decimal MaxRotation => (decimal)ClipPropertyLimits.MaxRotationDegrees;
    public decimal MinOpacityPercent => (decimal)ClipPropertyLimits.MinOpacity * 100;
    public decimal MaxOpacityPercent => (decimal)ClipPropertyLimits.MaxOpacity * 100;

    /// <summary>Each crop edge is below 100 %; opposite edges together must stay below 100 %
    /// too — that is checked by the edit service, which rejects the change and the field shows the
    /// model value again.</summary>
    public decimal MaxCropPercent => 99.9m;
    public decimal MinCropPercent => 0;

    partial void OnPositionXChanged(decimal? value) => EditVisual(value, (v, x) => v with { PositionX = (double)x });
    partial void OnPositionYChanged(decimal? value) => EditVisual(value, (v, x) => v with { PositionY = (double)x });
    partial void OnScalePercentChanged(decimal? value) => EditVisual(value, (v, x) => v with { Scale = (double)(x / 100m) });
    partial void OnRotationChanged(decimal? value) => EditVisual(value, (v, x) => v with { RotationDegrees = (double)x });
    partial void OnOpacityPercentChanged(decimal? value)
    {
        if (_syncing || value is not { } opacity) return;
        var whole = WholePercent(opacity);
        EditVisual(whole, (v, x) => v with { Opacity = (double)(x / 100m) });
        if (whole != opacity) ShowModelAfterRejection();   // the field shows the whole value that was applied
    }
    partial void OnCropLeftPercentChanged(decimal? value) => EditVisual(value, (v, x) => v with { Crop = v.Crop with { Left = (double)(x / 100m) } });
    partial void OnCropTopPercentChanged(decimal? value) => EditVisual(value, (v, x) => v with { Crop = v.Crop with { Top = (double)(x / 100m) } });
    partial void OnCropRightPercentChanged(decimal? value) => EditVisual(value, (v, x) => v with { Crop = v.Crop with { Right = (double)(x / 100m) } });
    partial void OnCropBottomPercentChanged(decimal? value) => EditVisual(value, (v, x) => v with { Crop = v.Crop with { Bottom = (double)(x / 100m) } });

    private void EditVisual(decimal? value, Func<VisualProperties, decimal, VisualProperties> change)
    {
        if (_syncing || value is not { } x || _clip is null || ShownVisual() is not { } current || RejectWhileLocked()) return;

        // D063 §2: a keyframed clip's position / scale is its keyframe's on the playhead's frame.
        if (EditKeyframedVisual(current, change(current, x))) return;
        if (VisualProperties.Of(_clip) is { } stored && stored != current) current = stored;
        var result = _edit.SetClipProperties(_clip.Id, new ClipPropertyChange { Visual = change(current, x) });
        if (!result.Success)
        {
            _status.ReportWarning(result.Message ?? Strings.Inspector_ClipNotChanged);
            ShowModelAfterRejection(); // the fields show what the model really has
        }
    }

    // --- Fill frame / Fit in frame (Phase 26, D041 §2): video and image clips -----------------------------------------
    // One-off: the service computes the Scale from the canvas and the picture and writes it as one undo step; the Scale
    // field then shows the new value (the timeline change re-syncs the Inspector).

    [RelayCommand] private void FillFrame() => FrameClip(ClipFraming.Fill);

    [RelayCommand] private void FitFrame() => FrameClip(ClipFraming.Fit);

    // --- Background (D057 §3.7): video clips — black or the picture blurred; one undo step -------------------------------

    [ObservableProperty] private bool _hasBackground;

    /// <summary>0 black, 1 blurred.</summary>
    [ObservableProperty] private int _backgroundIndex;

    public IReadOnlyList<string> Backgrounds { get; } = new[] { Strings.Background_Black, Strings.Background_Blur };

    partial void OnBackgroundIndexChanged(int value)
    {
        if (_syncing || _clip is not VideoClip clip || RejectWhileLocked()) return;
        var result = _edit.SetClipBackground(clip.Id, value == 1 ? ClipBackground.Blur : ClipBackground.Black);
        if (!result.Success)
        {
            _status.ReportWarning(result.Message ?? "");
            ShowModelAfterRejection();
        }
    }

    private void FrameClip(ClipFraming framing)
    {
        if (_clip is not { } clip || RejectWhileLocked()) return;
        var result = _edit.FrameClip(clip.Id, framing, KeyframeTimeForFraming(clip));
        _status.Report(ClipFramingStatus.Text(result, framing, clip));
        if (!result.Success) ShowModelAfterRejection();
    }

    // --- Speed (Phase 7 Step 9, D022): video and audio clips ----------------------------------
    // Sent live to SetClipSpeed (a timing edit, not a property); consecutive changes merge into one
    // undo step. The value must be a multiple of 0.05× from 0.25× to 32×; anything else is reported
    // and the field shows the model again. Null while the field is empty (never an edit).

    [ObservableProperty] private bool _hasSpeed;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SpeedIncrement))]
    private decimal? _speedValue = 1m;

    public decimal MinSpeed => ClipSpeed.Min.ToDecimal();
    public decimal MaxSpeed => ClipSpeed.Max.ToDecimal();

    /// <summary>D089: the arrows' step — 0.05× below 4×, 0.5× from 4×, 1× from 8×. Any multiple of 0.05× can be typed.</summary>
    public decimal SpeedIncrement => SpeedValue switch { >= 8m => 1m, >= 4m => 0.5m, _ => 1m / ClipSpeed.StepsPerUnit };

    /// <summary>D089: the speeds under the field.</summary>
    public IReadOnlyList<decimal> SpeedPresets { get; } = [0.5m, 1m, 2m, 4m, 8m, 16m, 32m];

    [RelayCommand]
    private void SetSpeed(decimal speed) => SpeedValue = speed;

    /// <summary>D089: above 4× a clip with sound is silent unless <see cref="FastSound"/> is on; the box is shown only then.</summary>
    [ObservableProperty] private bool _hasFastSound;

    [ObservableProperty] private bool _fastSound;

    partial void OnFastSoundChanged(bool value)
    {
        if (!_syncing) EditAudio(a => a with { FastSound = value });
    }

    partial void OnSpeedValueChanged(decimal? value)
    {
        if (_syncing || value is not { } entered || _clip is null || RejectWhileLocked()) return;

        if (!ClipSpeed.TryFromDecimal(entered, out var speed))
        {
            _status.ReportWarning(string.Format(Strings.Inspector_SpeedStep, ClipSpeed.Min, ClipSpeed.Max));
            ShowModelAfterRejection(); // the fields show what the model really has
            return;
        }

        var result = _edit.SetClipSpeed(_clip.Id, speed);
        if (!result.Success)
        {
            _status.ReportWarning(result.Message ?? Strings.Inspector_SpeedNotChanged);
            ShowModelAfterRejection(); // the fields show what the model really has
        }
        else if (result.Message is not null)
        {
            _status.Report(result.Message); // e.g. a dissolve removed because the clip's end moved (D025 §5)
        }
    }

    // --- Fades (Phase 10, D025 §2): every clip kind --------------------------------------------
    // In whole frames of the project rate (the time is shown next to them), each sent on its own to
    // SetClipProperties so consecutive changes of one fade merge into one undo step. A stored fade may exceed a clip
    // trimmed shorter since (it is clamped when rendered): the field still shows it, and its maximum allows it so the
    // control never coerces it into an edit. On an edge with a dissolve the fade is kept but not applied (PO-8).

    [ObservableProperty] private bool _hasFades;

    [ObservableProperty] private decimal? _fadeInFrames;
    [ObservableProperty] private decimal? _fadeOutFrames;

    [ObservableProperty] private decimal _maxFadeInFrames;
    [ObservableProperty] private decimal _maxFadeOutFrames;

    /// <summary>The fade's length as time (non-drop-frame timecode at the project rate).</summary>
    [ObservableProperty] private string _fadeInTimeDisplay = "";
    [ObservableProperty] private string _fadeOutTimeDisplay = "";

    /// <summary>A dissolve sits on this edge: the fade is kept but not applied (PO-8).</summary>
    [ObservableProperty] private bool _isFadeInInactive;
    [ObservableProperty] private bool _isFadeOutInactive;

    private FrameRate _rate = FrameRate.Default;

    partial void OnFadeInFramesChanged(decimal? value) => EditFade(value, (f, t) => f with { FadeIn = t });
    partial void OnFadeOutFramesChanged(decimal? value) => EditFade(value, (f, t) => f with { FadeOut = t });

    private void EditFade(decimal? value, Func<FadeProperties, MediaTime, FadeProperties> change)
    {
        if (_syncing || value is not { } frames || _clip is null || RejectWhileLocked()) return;

        if (frames < 0 || frames != decimal.Truncate(frames))
        {
            _status.ReportWarning(Strings.Inspector_FadeWholeFrames);
            ShowModelAfterRejection(); // the fields show what the model really has
            return;
        }

        var length = MediaTime.FromFrame((long)frames, _rate);
        var result = _edit.SetClipProperties(_clip.Id, new ClipPropertyChange { Fade = change(FadeProperties.Of(_clip), length) });
        if (!result.Success)
        {
            _status.ReportWarning(result.Message ?? Strings.Inspector_FadeNotChanged);
            ShowModelAfterRejection(); // the fields show what the model really has
        }
    }

    // --- Dissolve (Phase 10, D025 §3–§5) --------------------------------------------------------
    // The selected dissolve's length in whole frames (the time shown next to it), sent to SetTransitionDuration;
    // consecutive changes merge into one undo step. The field's range is 2 … the longest the edit service says fits (never
    // below the current length), so input outside it is not applied — like every numeric field — and the longest that
    // fits is shown under it. Remove deletes the dissolve (one undo step).

    private TimelineTransitionSelection? _transition;

    [ObservableProperty] private decimal? _dissolveFrames;
    [ObservableProperty] private decimal _maxDissolveFrames = TransitionRules.MinFrames;
    public decimal MinDissolveFrames => TransitionRules.MinFrames;
    [ObservableProperty] private string _dissolveTimeDisplay = "";
    [ObservableProperty] private string _dissolveLimitDisplay = "";
    [ObservableProperty] private string _dissolveClipsDisplay = "";

    /// <summary>"Dissolve" on a video track, "Crossfade" on an audio track (D032 R9).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TransitionHeader))]
    [NotifyPropertyChangedFor(nameof(RemoveTransitionLabel))]
    private string _transitionTitle = Strings.Transition_Dissolve;

    public string TransitionHeader => TransitionTitle.ToUpperInvariant();
    public string RemoveTransitionLabel => TransitionTitle == Strings.Transition_Crossfade ? Strings.Transition_RemoveCrossfade : Strings.Transition_Remove;

    /// <summary>Shows a dissolve selected on the timeline. Called again after every timeline change (undo / redo too).</summary>
    public void ShowTransition(TimelineTransitionSelection selection)
    {
        IsHoldsOnly = false;
        Group.Show(Array.Empty<Clip>());
        ForgetClip();
        _transition = selection;
        SyncTransition();
        TechnicalRows.Clear();
        SelectionKind = InspectorSelectionKind.Transition;
        Shown?.Invoke(this, EventArgs.Empty);
        OnPropertyChanged(nameof(IsVideoTransitionSelected));
        OnPropertyChanged(nameof(IsAudioTransitionSelected));
        OnPropertyChanged(nameof(HasTechnicalInfo));
    }

    private void SyncTransition()
    {
        if (_transition is not { } s) return;
        _syncing = true;
        try
        {
            var frames = TransitionRules.Frames(s.Transition.Duration, s.Rate);
            MaxDissolveFrames = Math.Max(frames, s.MaxFrames ?? frames);
            DissolveFrames = frames;
            DissolveTimeDisplay = TimeFormat.ToTimecode(MediaTime.FromFrame(frames, s.Rate), s.Rate);
            // A longest shorter than the stored duration (the source unknown or shorter since) is not shown as a limit.
            DissolveLimitDisplay = s.MaxFrames is not { } max ? ""
                : max < frames ? Strings.Transition_NoLonger
                : string.Format(Strings.Transition_Longest, Plural.Format(max, Strings.Plural_Frames));
            DissolveClipsDisplay = $"{s.LeftName} → {s.RightName} ({s.Track.Name})";
            TransitionTitle = s.Track.Type == TrackType.Audio ? Strings.Transition_Crossfade : Strings.Transition_Heading;
            if (s.Track.Type == TrackType.Video) SyncLibrary(s);
        }
        finally
        {
            _syncing = false;
        }
    }

    partial void OnDissolveFramesChanged(decimal? value)
    {
        if (_syncing || value is not { } frames || _transition is not { } s || RejectWhileLocked()) return;

        if (frames != decimal.Truncate(frames))
        {
            _status.ReportWarning(Strings.Transition_WholeFrames);
            ShowModelAfterRejection(); // the fields show what the model really has
            return;
        }

        var result = _edit.SetTransitionDuration(s.Transition.Id, MediaTime.FromFrame((long)frames, s.Rate));
        if (!result.Success)
        {
            _status.ReportWarning(result.Message ?? Strings.Transition_NotChanged);
            ShowModelAfterRejection(); // the fields show what the model really has
        }
    }

    [RelayCommand]
    private void RemoveDissolve()
    {
        if (_transition is not { } s || RejectWhileLocked()) return;
        var library = s.Track.Type == TrackType.Video && s.Transition.TransitionTypeId != TransitionRules.CrossDissolve;
        var result = _edit.RemoveTransition(s.Transition.Id);
        if (result.Success) _status.Report(library ? Strings.Transition_Removed : Strings.Dissolve_Removed);
        else _status.ReportWarning(result.Message ?? Strings.Transition_NotRemoved);
    }

    // --- Text (Phase 7 Step 8): text clips ---------------------------------------------------
    // Same pattern as the visual fields: each field is sent to SetClipProperties on its own and live,
    // consecutive changes of one field merge into one undo step (D017), the fields are filled from the
    // model under the sync guard. Empty or whitespace text is a valid value (it just draws nothing).

    [ObservableProperty] private bool _hasTextProperties;

    /// <summary>The clip's text; may span several lines.</summary>
    [ObservableProperty] private string _textContent = "";

    /// <summary>Installed font families, plus the clip's font when it isn't installed here.</summary>
    [ObservableProperty] private IReadOnlyList<string> _fontFamilies = Array.Empty<string>();

    /// <summary>Null while the font list has no selection (e.g. while it is being replaced).</summary>
    [ObservableProperty] private string? _fontFamilyName;

    /// <summary>Font size in canvas pixels; null while the field is empty.</summary>
    [ObservableProperty] private decimal? _fontSize;

    /// <summary>What the color field holds. Only a complete <c>#RRGGBB</c> is applied, so typing
    /// never gets reverted halfway; other text shows the model again when the field loses focus.</summary>
    [ObservableProperty] private string _textColorHex = "";

    /// <summary>The clip's color as stored (the swatch next to the field).</summary>
    [ObservableProperty] private string _textColorSwatch = "#FFFFFF";

    [ObservableProperty] private TextAlignment _alignment = TextAlignment.Center;

    public IReadOnlyList<TextAlignment> Alignments { get; } = Enum.GetValues<TextAlignment>();

    public decimal MinFontSize => (decimal)ClipPropertyLimits.MinFontSize;
    public decimal MaxFontSize => (decimal)ClipPropertyLimits.MaxFontSize;

    partial void OnTextContentChanged(string value) => EditText(t => t with { Text = value });

    partial void OnFontFamilyNameChanged(string? value)
    {
        if (!string.IsNullOrEmpty(value)) EditText(t => t with { FontFamily = value });
    }

    partial void OnFontSizeChanged(decimal? value)
    {
        if (value is { } size) EditText(t => t with { FontSize = (double)size });
    }

    partial void OnTextColorHexChanged(string value)
    {
        if (ClipPropertyValidator.IsHexColor(value)) EditText(t => t with { ColorHex = value });
    }

    partial void OnAlignmentChanged(TextAlignment value) => EditText(t => t with { Alignment = value });

    private void EditText(Func<TextProperties, TextProperties> change)
    {
        if (_syncing || _clip is null || TextProperties.Of(_clip) is not { } current || RejectWhileLocked()) return;

        var result = _edit.SetClipProperties(_clip.Id, new ClipPropertyChange { Text = change(current) });
        if (!result.Success)
        {
            _status.ReportWarning(result.Message ?? Strings.Inspector_ClipNotChanged);
            ShowModelAfterRejection(); // the fields show what the model really has
        }
    }

    /// <summary>The installed fonts, with <paramref name="current"/> first when it isn't one of them
    /// (a project from another machine), so the list can always show the clip's font.</summary>
    private IReadOnlyList<string> FontListFor(string current) =>
        _systemFonts.Contains(current, StringComparer.OrdinalIgnoreCase)
            ? _systemFonts
            : new[] { current }.Concat(_systemFonts).ToList();

    /// <summary>Shows the primary selected timeline clip. Called by MainWindowViewModel
    /// on TimelineViewModel.SelectionChanged — which also fires after every timeline
    /// change, so the timing shown here follows moves/trims/undo.</summary>
    public void ShowClip(TimelineClipSelection selection)
    {
        // D062 amendment 1: a route's orange is its holds alone — the Inspector shows the «Зацепки» section only.
        IsHoldsOnly = selection.IsOrange;
        _findAsset = selection.FindAsset;
        _clipAsset = selection.Asset;   // D069 §7: «Автоулучшение» decodes the clip's file
        _clipRate = selection.Rate;
        Group.Rate = selection.Rate;   // D069 amendment 1: the group's fades in whole frames
        Group.Show(selection.Selected ?? new[] { selection.Clip });
        var clip = selection.Clip;
        _clip = clip;
        _anchor = selection.Anchor;
        _transition = null;
        RefreshSummaryAttempts(selection);
        // A video file without an audio stream has nothing to mix; unknown metadata still shows it.
        // D032 R12: a video clip whose sound was unlinked has no sound of its own.
        HasAudioProperties = clip is AudioClip
            || (clip is VideoClip { IsAudioDetached: false } && selection.Asset?.Metadata is not { AudioCodec: null });
        HasVisualProperties = VisualProperties.Of(clip) is not null;
        HasCrop = clip is VideoClip or ImageClip;
        HasBackground = clip is VideoClip;
        HasTextProperties = clip is TextClip;
        HasSpeed = clip is VideoClip or AudioClip;
        HasFades = true;
        // A text's fades are its «Анимация» durations (D043 Q2); a template's its fixed appearance / disappearance (D045).
        ShowsFades = clip is not (TextClip or TemplateClip);
        _rate = selection.Rate;
        _canvas = selection.Canvas;
        IsFadeInInactive = selection.DissolveAtStart;
        IsFadeOutInactive = selection.DissolveAtEnd;
        SyncFromModel();

        // D037 §1 (Q7): the properties shown are the primary's; the line says it is one of several.
        ClipName = selection.SelectedCount > 1 ? string.Format(Strings.Inspector_PrimaryOfMany, selection.Name, selection.SelectedCount) : selection.Name;
        ClipTypeLabel = clip switch
        {
            VideoClip => Strings.ClipType_Video,
            AudioClip => Strings.ClipType_Audio,
            ImageClip => Strings.ClipType_Image,
            TextClip => Strings.ClipType_Text,
            TemplateClip template => string.Format(Strings.ClipType_Template, TimelineViewModel.TemplateTypeName(template.Kind)),
            _ => Strings.Clip_Generic
        };
        StartTimeDisplay = TimeFormat.ToTimecode(clip.TimelineStart, selection.Rate);
        EndTimeDisplay = TimeFormat.ToTimecode(clip.TimelineEnd, selection.Rate);
        DurationDisplay = TimeFormat.ToTimecode(clip.Duration, selection.Rate);
        ClipFrameRateDisplay = selection.Rate.Denominator == 1
            ? string.Format(Strings.Rate_Fps, selection.Rate.Numerator)
            : string.Format(Strings.Rate_FpsExact, Math.Round(selection.Rate.ToDouble(), 3), selection.Rate);

        TechnicalRows.Clear();
        SelectionKind = InspectorSelectionKind.TimelineClip;
        Shown?.Invoke(this, EventArgs.Empty);
        OnPropertyChanged(nameof(HasTechnicalInfo));
        ShowTraining(clip is VideoClip ? selection.Asset : null);
        RefreshPeople();
        RefreshCategories();    // D068 item 8
    }

    /// <summary>Shows a Media Browser item's real properties, including whatever
    /// technical metadata analysis has produced so far. Called by
    /// MainWindowViewModel in response to MediaBrowserViewModel.SelectionChanged,
    /// and again whenever that same asset's analysis completes (the Media Browser
    /// reload re-fires selection for the still-selected item).</summary>
    public void ShowMedia(MediaAsset asset)
    {
        IsHoldsOnly = false;
        Group.Show(Array.Empty<Clip>());
        ForgetClip();
        MediaFileName = asset.FileName;
        MediaTypeLabel = asset.Kind is MediaKind.Video or MediaKind.Audio or MediaKind.Image
            ? MediaKindText.Name(asset.Kind)
            : Strings.MediaKind_Unknown;
        MediaFormatLabel = asset.FileExtension.TrimStart('.').ToUpperInvariant();
        MediaFileSizeDisplay = FileSizeFormat.ToShortString(asset.FileSizeBytes);
        MediaFilePath = asset.FilePath;

        // The same order as the Media Browser's row: offline first, then what the analysis actually does.
        IsAnalyzing = !asset.IsMissing && asset.AnalysisStatus == MediaAnalysisStatus.Analyzing;
        AnalysisStatusText = asset.IsMissing ? Strings.Analysis_Offline : asset.AnalysisStatus switch
        {
            MediaAnalysisStatus.Analyzing => Strings.Analysis_Analyzing,
            MediaAnalysisStatus.Pending => Strings.Analysis_Pending,
            _ => null
        };
        AnalysisErrorMessage = !asset.IsMissing && asset.AnalysisStatus == MediaAnalysisStatus.Failed ? asset.AnalysisError : null;

        TechnicalRows.Clear();
        if (asset.AnalysisStatus == MediaAnalysisStatus.Completed && asset.Metadata is { } metadata)
            BuildTechnicalRows(asset.Kind, metadata);

        SelectionKind = InspectorSelectionKind.Media;
        Shown?.Invoke(this, EventArgs.Empty);
        OnPropertyChanged(nameof(HasTechnicalInfo));
    }

    /// <summary>D062 amendment 1: the selection is a route's orange — only the «Зацепки» section is shown.</summary>
    [ObservableProperty] private bool _isHoldsOnly;

    public void ClearSelection()
    {
        IsHoldsOnly = false;
        Group.Show(Array.Empty<Clip>());
        ForgetClip();
        SelectionKind = InspectorSelectionKind.None;
        Shown?.Invoke(this, EventArgs.Empty);
        TechnicalRows.Clear();
        IsAnalyzing = false;
        AnalysisStatusText = null;
        AnalysisErrorMessage = null;
        OnPropertyChanged(nameof(HasTechnicalInfo));
    }

    /// <summary>Fills the property fields from the shown clip without producing edits.</summary>
    private void SyncFromModel()
    {
        if (_clip is null) return;
        _syncing = true;
        try
        {
            BackgroundIndex = _clip is VideoClip { Background: ClipBackground.Blur } ? 1 : 0;
            if (AudioProperties.Of(_clip) is { } audio)
            {
                VolumePercent = (decimal)audio.Volume * 100m;
                IsMuted = audio.IsMuted;
                FastSound = audio.FastSound;
            }
            HasFastSound = HasAudioProperties && _clip is MediaBackedClip { Speed.IsFast: true };
            SyncAudioExtras(_clip);   // D064
            SyncColor();              // D069 §7
            if (VisualProperties.Of(_clip) is { } visual)
            {
                PositionX = (decimal)visual.PositionX;
                PositionY = (decimal)visual.PositionY;
                ScalePercent = (decimal)visual.Scale * 100m;
                Rotation = (decimal)visual.RotationDegrees;
                OpacityPercent = (decimal)visual.Opacity * 100m;
                CropLeftPercent = (decimal)visual.Crop.Left * 100m;
                CropTopPercent = (decimal)visual.Crop.Top * 100m;
                CropRightPercent = (decimal)visual.Crop.Right * 100m;
                CropBottomPercent = (decimal)visual.Crop.Bottom * 100m;
            }
            if (_clip is MediaBackedClip { } media)
                SpeedValue = media.Speed.ToDecimal();
            RefreshKeyframes();

            var clipFrames = TransitionRules.ClipFrames(_clip, _rate);
            var fadeIn = TransitionRules.Frames(_clip.FadeIn, _rate);
            var fadeOut = TransitionRules.Frames(_clip.FadeOut, _rate);
            MaxFadeInFrames = Math.Max(clipFrames, fadeIn);
            MaxFadeOutFrames = Math.Max(clipFrames, fadeOut);
            FadeInFrames = fadeIn;
            FadeOutFrames = fadeOut;
            FadeInTimeDisplay = TimeFormat.ToTimecode(MediaTime.FromFrame(fadeIn, _rate), _rate);
            FadeOutTimeDisplay = TimeFormat.ToTimecode(MediaTime.FromFrame(fadeOut, _rate), _rate);
            if (TextProperties.Of(_clip) is { } text)
            {
                TextContent = text.Text;
                var fonts = FontListFor(text.FontFamily);
                if (!fonts.SequenceEqual(FontFamilies)) FontFamilies = fonts; // may clear the selection first
                // Exactly the listed spelling, so the list selects it.
                FontFamilyName = fonts.First(f => string.Equals(f, text.FontFamily, StringComparison.OrdinalIgnoreCase));
                FontSize = (decimal)text.FontSize;
                TextColorHex = text.ColorHex;
                TextColorSwatch = text.ColorHex;
                Alignment = text.Alignment;
                SyncTextStyle((TextClip)_clip);
            }
            SyncTemplate();
        }
        finally
        {
            _syncing = false;
        }
    }

    /// <summary>Shows the model's values in the fields again. Called when a field loses focus: an
    /// empty numeric field (null here) or an incomplete color was never an edit; fields that already
    /// show the model don't change.</summary>
    public void ShowModelValues()
    {
        SyncFromModel();
        SyncTransition();
        AnnounceFields();
    }

    /// <summary>
    /// A value the Inspector or the edit service rejected: the fields show the model again. The field that sent the value
    /// is still inside its own update and ignores a change raised now, so the fields are announced once more right after
    /// it — otherwise it would keep showing the rejected value, and even losing the focus wouldn't help (the view model
    /// already holds the model's value, nothing changes; found with Speed 4× in the Phase 10 manual run).
    /// </summary>
    private void ShowModelAfterRejection()
    {
        SyncFromModel();
        RefreshPeople();
        SyncTransition();
        Dispatcher.UIThread.Post(AnnounceFields);
    }

    /// <summary>
    /// Makes every numeric field show its current value again. Raising a change with the same value is not enough: the
    /// binding compares with the value it last sent and skips it, while the control still shows the rejected text. Each
    /// field therefore goes through "no value" and back (under the sync guard: never an edit).
    /// </summary>
    private void AnnounceFields()
    {
        _syncing = true;
        try
        {
            var values = (VolumePercent, PositionX, PositionY, ScalePercent, Rotation, OpacityPercent, CropLeftPercent, CropTopPercent,
                CropRightPercent, CropBottomPercent, SpeedValue, FontSize, FadeInFrames, FadeOutFrames, DissolveFrames);
            var style = (AppearSeconds, DisappearSeconds, OutlineThicknessPercent, BackgroundOpacityPercent, TransitionSeconds, BackgroundCornerPercent);
            (AppearSeconds, DisappearSeconds, OutlineThicknessPercent, BackgroundOpacityPercent, TransitionSeconds, BackgroundCornerPercent) = (null, null, null, null, null, null);
            (AppearSeconds, DisappearSeconds, OutlineThicknessPercent, BackgroundOpacityPercent, TransitionSeconds, BackgroundCornerPercent) = style;
            var shifts = (PlateOffsetX, PlateOffsetY, HeartOffsetX, HeartOffsetY);
            (PlateOffsetX, PlateOffsetY, HeartOffsetX, HeartOffsetY) = (null, null, null, null);
            (PlateOffsetX, PlateOffsetY, HeartOffsetX, HeartOffsetY) = shifts;
            (VolumePercent, PositionX, PositionY, ScalePercent, Rotation, OpacityPercent, CropLeftPercent, CropTopPercent) =
                (null, null, null, null, null, null, null, null);
            (CropRightPercent, CropBottomPercent, SpeedValue, FontSize, FadeInFrames, FadeOutFrames, DissolveFrames) =
                (null, null, null, null, null, null, null);
            (VolumePercent, PositionX, PositionY, ScalePercent, Rotation, OpacityPercent, CropLeftPercent, CropTopPercent,
                CropRightPercent, CropBottomPercent, SpeedValue, FontSize, FadeInFrames, FadeOutFrames, DissolveFrames) = values;
        }
        finally
        {
            _syncing = false;
        }
    }

    private void ForgetClip()
    {
        _clip = null;
        _anchor = null;
        SummaryAttempts.Clear();
        HasSummaryAttempts = false;
        HideTraining();
        RefreshPeople();
        _transition = null;
        HasAudioProperties = false;
        HasFastSound = false;
        HasVisualProperties = false;
        HasCrop = false;
        HasTextProperties = false;
        TemplateKind = null;
        HasSpeed = false;
        HasFades = false;
        ShowsFades = false;
        IsFadeInInactive = false;
        IsFadeOutInactive = false;
    }

    private void BuildTechnicalRows(MediaKind kind, MediaMetadata m)
    {
        switch (kind)
        {
            case MediaKind.Video:
                AddRow(Strings.Tech_Duration, m.Duration.Ticks > 0 ? TimeFormat.ToShortString(m.Duration) : null);
                AddRow(Strings.Tech_Resolution, ResolutionFormat.Display(m));
                AddRow(Strings.Tech_Orientation, ResolutionFormat.Orientation(m));
                AddRow(Strings.Tech_FrameRate, m.FrameRate.HasValue ? string.Format(Strings.Rate_Fps, Math.Round(m.FrameRate.Value.ToDouble(), 2)) : null);
                AddRow(Strings.Tech_VideoCodec, m.VideoCodec?.ToUpperInvariant());
                AddRow(Strings.Tech_Color, HdrColor.Describe(kind, m));   // D033: HDR kind, bit depth, dynamic metadata not applied
                AddRow(Strings.Tech_AudioCodec, m.AudioCodec?.ToUpperInvariant());
                AddRow(Strings.Tech_Bitrate, m.BitrateBps.HasValue ? FormatBitrate(m.BitrateBps.Value) : null);
                break;

            case MediaKind.Audio:
                AddRow(Strings.Tech_Duration, m.Duration.Ticks > 0 ? TimeFormat.ToShortString(m.Duration) : null);
                AddRow(Strings.Tech_AudioCodec, m.AudioCodec?.ToUpperInvariant());
                AddRow(Strings.Tech_SampleRate, m.AudioSampleRate.HasValue ? string.Format(Strings.Unit_KHz, m.AudioSampleRate / 1000) : null);
                AddRow(Strings.Tech_Channels, DescribeChannels(m.AudioChannels));
                AddRow(Strings.Tech_Bitrate, m.BitrateBps.HasValue ? FormatBitrate(m.BitrateBps.Value) : null);
                break;

            case MediaKind.Image:
                AddRow(Strings.Tech_Width, (m.DisplayWidth ?? m.Width) is { } w ? string.Format(Strings.Unit_PxValue, w) : null);
                AddRow(Strings.Tech_Height, (m.DisplayHeight ?? m.Height) is { } h ? string.Format(Strings.Unit_PxValue, h) : null);
                AddRow(Strings.Tech_Orientation, ResolutionFormat.Orientation(m));
                break;
        }
    }

    private void AddRow(string label, string? value)
    {
        if (!string.IsNullOrEmpty(value))
            TechnicalRows.Add(new TechnicalInfoRow { Label = label, Value = value });
    }

    private static string FormatBitrate(long bitsPerSecond)
    {
        var kbps = bitsPerSecond / 1000.0;
        return kbps >= 1000 ? string.Format(Strings.Unit_Mbps, (kbps / 1000).ToString("0.#")) : string.Format(Strings.Unit_Kbps, kbps.ToString("0"));
    }

    private static string? DescribeChannels(int? channels) => channels switch
    {
        1 => Strings.Channels_Mono,
        2 => Strings.Channels_Stereo,
        > 2 => Plural.Format(channels.Value, Strings.Channels_Many),
        _ => null
    };
}
