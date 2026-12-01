using System.Collections.Immutable;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Composition;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.Core.Motion;
using AiVideoEditor.Core.Playback;
using AiVideoEditor.UI.Common;
using AiVideoEditor.UI.Localization;
using AiVideoEditor.UI.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;

namespace AiVideoEditor.UI.ViewModels.Panels;

/// <summary>
/// Central preview transport over <see cref="IPlaybackService"/> (D011). The view calls
/// <see cref="Tick"/> from its UI timer; each tick polls <see cref="IPlaybackService.Update"/>
/// and publishes the picture, state and position — nothing is pushed from background threads.
/// The timeline stays the owner of the playhead: user playhead moves arrive via
/// <see cref="Seek"/>, and playback reports its position through
/// <see cref="PlaybackPositionChanged"/> (which must not be turned back into a seek).
/// A new immutable <see cref="PlaybackSnapshot"/> is built here, on the UI thread, whenever the
/// project, its timeline or its media change.
/// </summary>
public sealed partial class PreviewViewModel : ViewModelBase
{
    private readonly StatusService _status;
    private readonly IPlaybackService _playback;
    private readonly IProjectService _projectService;
    private readonly ILogger<PreviewViewModel> _logger;
    private readonly CameraMotionCoordinator? _cameraMotion;
    private readonly TrainingSessionService? _training;

    private long _snapshotVersion;
    private ImmutableDictionary<Guid, PlaybackSnapshotBuilder.AssetState> _assetStates =
        ImmutableDictionary<Guid, PlaybackSnapshotBuilder.AssetState>.Empty;
    private bool _needsTick = true;
    /// <summary>The ticks of the timeline position last reported to the playhead (−1: none) — D057 §3.14: a time, since
    /// the pipeline's grid may change.</summary>
    private long _lastReportedFrame = -1;
    private bool _reportedUnavailable;
    private bool _reportedNoAudio;
    private bool _released;

    [ObservableProperty] private string _currentTimeDisplay = "00:00:00:00";
    [ObservableProperty] private string _durationDisplay = "00:00:00:00";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PlayPauseLabel))]
    private bool _isPlaying;

    [ObservableProperty] private bool _isBuffering;

    /// <summary>Hold tracking (R2 → E, K2): what the Preview says when the hold outlines shown now do not get a correct
    /// camera-motion compensation — the clip's analysis failed, is mostly unreliable or still runs, or the outlines are
    /// hidden on this frame; null when nothing is to say.</summary>
    [ObservableProperty] private string? _trackingNotice;

    /// <summary>The AI hold markup (D034) drawn and clicked over the composition; set by the shell.</summary>
    [ObservableProperty] private HoldMarkupViewModel? _holdMarkup;

    /// <summary>The Move / Crop tools over the picture (D038); set by the shell.</summary>
    [ObservableProperty] private PreviewTransformViewModel? _transform;

    /// <summary>Loop (D024 Step 9.6, PO-H3): while on, playback that reaches the end of the sequence continues from the
    /// start (the whole sequence — there is no in / out range); off, the D011 end rule is unchanged (paused at the end).
    /// Session state only: not saved in the project, not an edit, not undoable, kept across New / Open.</summary>
    [ObservableProperty] private bool _isLooping;

    /// <summary>
    /// The composition to draw (D018/D019): visible layers bottom to top, each with its state.
    /// While a seek or a timeline change is buffering, the previous layers stay, so seeking never
    /// flashes an empty canvas.
    /// </summary>
    [ObservableProperty] private ImmutableArray<LayerPicture> _layers = ImmutableArray<LayerPicture>.Empty;

    /// <summary>The project canvas the layers are laid out on (composition coordinates).</summary>
    [ObservableProperty] private FrameSize _canvas;

    /// <summary>False while any layer is still pending or late (D012); the preview keeps polling
    /// until every layer has its picture (e.g. a layer uncovered by an opacity change while paused).</summary>
    [ObservableProperty] private bool _areLayersCurrent = true;

    public string PlayPauseLabel => IsPlaying ? Strings.Transport_Pause : Strings.Transport_Play;

    /// <summary>Requests a playhead step by this many frames (negative = back).</summary>
    public event EventHandler<long>? FrameStepRequested;

    /// <summary>Playback moved to the frame starting at this time (UI thread, from <see cref="Tick"/>).</summary>
    public event EventHandler<MediaTime>? PlaybackPositionChanged;

    private readonly IUserSettingsService? _settings;
    private readonly AudioProcessingCoordinator? _audio;

    private void OnAudioAnalysesChanged(object? sender, EventArgs e)
    {
        if (!_released && !IsSourceMode) RebuildSnapshot();
    }

    public PreviewViewModel(StatusService status, IPlaybackService playback, IProjectService projectService,
        ILogger<PreviewViewModel> logger, InOutRangeService? inOut = null, SourceViewerService? source = null,
        CameraMotionCoordinator? cameraMotion = null, TrainingSessionService? training = null, IUserSettingsService? settings = null,
        PeopleAnalysisCoordinator? people = null, AudioProcessingCoordinator? audio = null)
    {
        InitPeople(people);
        // D064 §5: a cleaned sound or a speech analysis that appears (or the comparison with the original sound) rebuilds the mix.
        _audio = audio;
        if (_audio is not null) _audio.AnalysesChanged += OnAudioAnalysesChanged;
        _inOut = inOut;
        // D057 §3.8: the heart rate's display offset; a change shows at once (the export takes the same value).
        _settings = settings;
        if (_settings is not null) _settings.Changed += (_, _) =>
        {
            ShowPeopleMasks = _settings.Current.ShowPeopleMasks;   // D061 amendment 1: a diagnostic setting
            OnPropertyChanged(nameof(QualityIndex));                // D071 §2
            OnPropertyChanged(nameof(QualityShort));
            if (!IsSourceMode && !_released) RebuildSnapshot();
        };
        ShowPeopleMasks = _settings?.Current.ShowPeopleMasks ?? false;
        _cameraMotion = cameraMotion;
        if (_cameraMotion is not null)
        {
            _cameraMotion.TracksChanged += OnCameraMotionChanged;
            _cameraMotion.StatusChanged += OnCameraMotionStatusChanged;
        }
        _training = training;
        if (_training is not null) _training.Changed += OnTrainingChanged;
        _source = source;
        _status = status;
        _playback = playback;
        _projectService = projectService;
        _logger = logger;

        _playback.StateChanged += (_, _) => { IsPlaying = _playback.State == PlaybackState.Playing; _needsTick = true; };
        _projectService.TimelineChanged += (_, _) => OnTimelineChanged();
        _projectService.TimelineChanged += (_, _) => OnPropertyChanged(nameof(ShowsEmptyHint));
        _projectService.ProjectChanged += (_, _) => OnPropertyChanged(nameof(ShowsEmptyHint));
        if (_inOut is not null) _inOut.RangeChanged += (_, _) => ApplyPlaybackRange();
        _projectService.MediaAssetsChanged += (_, _) => OnMediaAssetsChanged();
        _projectService.ProjectChanged += (_, _) => OnProjectChanged();
        if (_source is not null)
        {
            _source.SourceChanged += (_, _) => OnSourceChanged();
            _source.RangeChanged += (_, _) => { UpdateSourceRange(); if (IsSourceMode) ApplyPlaybackRange(); };
        }
        Canvas = ProjectCanvas();
        RebuildSnapshot();
    }

    /// <summary>The timeline playhead and duration to show (the Source mode shows the source's instead, D031 SQ2).</summary>
    public void SetPosition(MediaTime playhead, MediaTime duration, FrameRate rate)
    {
        _timelineDisplay = (playhead, duration, rate);
        if (IsSourceMode) return;
        CurrentTimeDisplay = TimeFormat.ToTimecode(playhead, rate);
        DurationDisplay = TimeFormat.ToTimecode(duration, rate);
    }

    /// <summary>User moved the playhead: seek there without changing Playing/Paused. While Source is shown the timeline
    /// playhead does not reach playback (D031 SQ2): Timeline mode seeks to it on the way back.</summary>
    public void Seek(MediaTime position)
    {
        if (IsSourceMode) return;
        // D040 §2 (FU-21.1): past the end playback is clamped to the end; that frame is not reported back, so the
        // playhead stays where the user put it (a marker past the end, a click on the ruler) — at the first seek as at
        // the next ones, which found the end already reported. Only for the user's seek: the resync after an edit
        // (OnTimelineChanged) reports the new end, which clamps the playhead there.
        if (position > _playback.Duration)
            _lastReportedFrame = MediaTime.FromFrame(_playback.Duration.ToFrameFloor(_projectService.Current.Settings.FrameRate),
                _projectService.Current.Settings.FrameRate).Ticks;
        SeekPlayback(position);
    }

    private void SeekPlayback(MediaTime position)
    {
        _ = _playback.SeekAsync(position);
        _needsTick = true;
    }

    /// <summary>
    /// One UI tick. Polls playback while playing, buffering, catching up after a late frame
    /// or right after a transport/seek/snapshot change; otherwise returns without touching
    /// the playback service (no work while paused and settled).
    /// </summary>
    public void Tick()
    {
        if (_released) return; // the window is closing: keep the last picture
        FollowTransportInDecoding();   // D081 §5: playing → the window's size without Follow's zoom; paused → sharp
        if (!_needsTick && !IsPlaying && !IsBuffering && AreLayersCurrent)
            return;

        var wasPlaying = _playback.State == PlaybackState.Playing;
        var frame = _playback.Update();
        if (IsLooping && wasPlaying && frame.State == PlaybackState.Paused && frame.Position >= _playback.PlaybackEnd)
        {
            // This update reached the end — of the sequence, or of the In / Out range (D030 §8) — and paused there (D011);
            // Play at the end starts again from 0, or from In.
            _playback.Play();
            frame = _playback.Update();
        }
        IsPlaying = frame.State == PlaybackState.Playing;
        IsBuffering = frame.IsBuffering;
        ShowLayers(frame);

        if (IsSourceMode)
        {
            ShowSourcePosition(frame.TimelineFrame);   // never the timeline playhead (D031 SQ2)
        }
        else
        {
            // D057 §3.14: the frame is counted on the pipeline's grid — the project's, or the navigation grid while paused
            // between the project's frames; the playhead is reported as that frame's time.
            var reported = MediaTime.FromFrame(frame.TimelineFrame, frame.Rate ?? _projectService.Current.Settings.FrameRate);
            if (reported.Ticks != _lastReportedFrame)
            {
                _lastReportedFrame = reported.Ticks;
                PlaybackPositionChanged?.Invoke(this, reported);
            }
        }

        if (!_playback.IsAvailable && !_reportedUnavailable)
        {
            _reportedUnavailable = true;
            _status.ReportError(Strings.Playback_NoFfmpeg);
        }

        if (IsPlaying && !_playback.IsAudioAvailable && !_reportedNoAudio)
        {
            _reportedNoAudio = true;
            _status.Report(NoSoundMessage);
        }
        else if (_reportedNoAudio && IsPlaying && _playback.IsAudioAvailable)
        {
            // The sound is back (D029 §3, D030 §9 / Q15): the stale message goes — unless something else was reported
            // since — and a later loss is reported again. Nothing in the project changes.
            _reportedNoAudio = false;
            if (_status.Message == NoSoundMessage) _status.Report(Strings.Status_Ready);
        }

        if (!IsPlaying && !IsBuffering && AreLayersCurrent)
            _needsTick = false;
    }

    /// <summary>
    /// The window is closing: stops polling and releases playback — decoders, their ffmpeg processes and the
    /// audio device — while the UI thread still runs its dispatcher. Its asynchronous disposal must not be left
    /// to the host's synchronous disposal after the dispatcher has stopped: continuations posted to the stopped
    /// dispatcher never run, and closing hung (D024 Step 9.3).
    /// </summary>
    public async Task ReleasePlaybackAsync()
    {
        _released = true;
        if (_audio is not null) _audio.AnalysesChanged -= OnAudioAnalysesChanged;
        // The coordinator is a singleton: stop it from reaching this view model (and its released playback).
        if (_cameraMotion is not null)
        {
            _cameraMotion.TracksChanged -= OnCameraMotionChanged;
            _cameraMotion.StatusChanged -= OnCameraMotionStatusChanged;
        }
        if (_training is not null) _training.Changed -= OnTrainingChanged;
        ReleasePeople();
        await _playback.DisposeAsync();
    }

    /// <summary>Hold tracking: a finished analysis moves the contours — a presentation-only change, no decoder restarts.</summary>
    private void OnCameraMotionChanged(object? sender, EventArgs e)
    {
        if (!_released && !IsSourceMode) RebuildSnapshot();
    }

    private void OnCameraMotionStatusChanged(object? sender, EventArgs e)
    {
        if (!_released) UpdateTrackingNotice();
    }

    /// <summary>
    /// The notice over the picture (K2): for every shown layer with hold outlines, its clip's tracking state and whether
    /// the outlines are hidden on the shown frame; the most serious one is said — a failed analysis (the outlines do not
    /// follow the camera), a mostly unreliable one, hidden on this frame, then a running analysis (shown as marked).
    /// </summary>
    private void UpdateTrackingNotice()
    {
        string? notice = null;
        var rank = 0;
        if (_cameraMotion is not null && !IsSourceMode)
        {
            foreach (var picture in Layers)
            {
                if (picture.Layer is not PictureLayer layer) continue;
                // D053: each shown route of the clip has its own tracking.
                for (var index = 0; index < layer.Span.Outlines.Length; index++)
                {
                    var outline = layer.Span.Outlines[index];
                    var opacities = !layer.RouteOpacities.IsDefault && index < layer.RouteOpacities.Length ? layer.RouteOpacities[index] : default;
                    if (!opacities.IsDefault && !opacities.Any(o => o > 0)) continue;
                    var status = _cameraMotion.StatusOf(new Core.Motion.RouteKey(layer.ClipId, outline.RouteId));
                var (r, text) = status.State switch
                {
                    CameraMotionState.Failed => (4, Strings.Preview_TrackingFailed),
                    CameraMotionState.Unreliable => (3, string.Format(System.Globalization.CultureInfo.CurrentCulture,
                        Strings.Preview_TrackingUnreliable, Math.Max(1, (int)Math.Round(status.HiddenFraction * 100)))),
                    CameraMotionState.Analysing => (1, Strings.Preview_TrackingAnalysing),
                    _ => (0, (string?)null)
                };
                if (r < 2 && outline.Motion is { } track && picture.Frame is { } frame &&
                    track.At(CameraMotionMath.SourceTimeOf(frame.Timestamp, outline.SourceStartTime)).Kind == CameraMotionLookupKind.Hidden)
                    (r, text) = (2, Strings.Preview_TrackingHiddenHere);
                if (r > rank) (rank, notice) = (r, text);
                }
            }
        }
        TrackingNotice = notice;
    }

    /// <summary>Phase 35.5: the training's FIT read, relinked, replaced or removed changes the heart-rate overlay's values —
    /// a presentation-only change (<see cref="HeartRateBinding"/>), no decoder restarts. A clock-correction or a recording-zero
    /// edit arrives as a timeline change.</summary>
    private void OnTrainingChanged(object? sender, EventArgs e)
    {
        if (!_released && !IsSourceMode) RebuildSnapshot();
    }

    private void ShowLayers(PlaybackFrame frame)
    {
        if (frame.Canvas.IsValid && frame.Canvas != Canvas)
            Canvas = frame.Canvas;
        if (frame.IsInterimPicture)
        {
            // Scrubbing: the previous seek's finished picture while the newest seek waits (it is not the playhead's yet).
            Layers = frame.Layers;
            AreLayersCurrent = false;
            return;
        }
        if (frame.IsBuffering)
        {
            AreLayersCurrent = false;
            return; // keep the previous composition until the new position is decoded
        }
        Layers = frame.Layers;
        AreLayersCurrent = frame.Layers.All(l => l.IsCurrent && l.State != LayerPictureState.Pending);
        UpdateTrackingNotice();
        if (_pickClipId is not null || ShowPeopleMasks) UpdatePeopleOverlay();
        else UpdatePeopleNotice();
    }

    private FrameSize ProjectCanvas()
    {
        var settings = _projectService.Current.Settings;
        return new FrameSize(settings.FrameWidth, settings.FrameHeight);
    }

    private void RebuildSnapshot()
    {
        _assetStates = PlaybackSnapshotBuilder.CaptureAssetStates(_projectService.Current);
        _playback.UpdateSnapshot(WithPreviewDecoding(PlaybackSnapshotBuilder.Build(_projectService.Current, ++_snapshotVersion, _cameraMotion?.Tracks,
            _settings?.Current.HeartRateDisplayOffsetFor(_projectService.Current.Training?.Activity.Manufacturer) ?? MediaTime.Zero,
            _people?.Analyses, _audio?.Analyses)));
        _needsTick = true;
    }

    /// <summary>
    /// The timeline owns the playhead (D011); playback keeps its position inside [0, Duration]. A seek past the end is
    /// clamped to the end, and when that frame was already reported (always in an empty project) nothing goes back to the
    /// timeline: the playhead stays parked past the end while playback sits at it. When an edit makes the sequence longer
    /// than that, playback seeks to the playhead — shown there if the new end reaches it, clamped to the new end (and
    /// reported, so the playhead follows) if not. Otherwise the resync stays where playback is (D010), so edits inside the
    /// sequence never seek and an extension never moves the playhead.
    /// </summary>
    /// <summary>D068 item 17: an empty timeline's Preview says what to do instead of showing a black frame.</summary>
    public bool ShowsEmptyHint => !IsSourceMode &&
        _projectService.Current.Timeline.VideoTracks.Concat(_projectService.Current.Timeline.AudioTracks).All(t => t.Clips.Count == 0);

    partial void OnIsSourceModeChanged(bool value) => OnPropertyChanged(nameof(ShowsEmptyHint));

    private void OnTimelineChanged()
    {
        if (IsSourceMode) return;  // applied when Timeline mode returns (D031 SQ2)
        var parkedAtEnd = _playback.State != PlaybackState.Playing && _playback.Position >= _playback.Duration;
        RebuildSnapshot();
        ApplyPlaybackRange();
        if (!parkedAtEnd) return;

        var rate = _projectService.Current.Settings.FrameRate;
        var playhead = _projectService.Current.Timeline.PlayheadPosition.SnapToFrame(rate);
        if (playhead.ToFrameFloor(rate) > _playback.Position.ToFrameFloor(rate) && _playback.Position < _playback.Duration)
            SeekPlayback(playhead);
    }

    /// <summary>Media changes (import, analysis, missing files) rebuild only if an asset the
    /// timeline uses changed in a way that affects playback — otherwise playback, and its
    /// decoders, are left alone.</summary>
    private void OnMediaAssetsChanged()
    {
        if (IsSourceMode) { OnSourceMediaChanged(); return; }
        var states = PlaybackSnapshotBuilder.CaptureAssetStates(_projectService.Current);
        if (PlaybackSnapshotBuilder.AssetStatesDiffer(states, _assetStates))
            RebuildSnapshot();
    }

    private void OnProjectChanged()
    {
        LeaveSourceModeForProject();
        Layers = ImmutableArray<LayerPicture>.Empty; // the old project's layers must not survive
        Canvas = ProjectCanvas();
        _playback.Pause();
        RebuildSnapshot();
        Seek(_projectService.Current.Timeline.PlayheadPosition);
    }

    [RelayCommand]
    private void PlayPause()
    {
        // D085 §5: Space during a drag that holds playing means «pause»: it stays paused when the drag ends.
        if (_resumeAfterScrub) { _resumeAfterScrub = false; return; }
        if (_playback.State == PlaybackState.Playing)
            _playback.Pause();
        else
            _playback.Play();
        _needsTick = true;
        _logger.LogDebug("Playback {State} at {Position}.", _playback.State, _playback.Position);
    }

    /// <summary>L (D024 Step 9.6, PO-H2): plays; nothing when already playing (no faster speeds). At the end of the
    /// sequence it starts again from 0, like Play (D011).</summary>
    [RelayCommand]
    private void Play()
    {
        _resumeAfterScrub = false;
        if (_playback.State == PlaybackState.Playing) return;
        _playback.Play();
        _needsTick = true;
    }

    /// <summary>K (D024 Step 9.6, PO-H2): pauses; nothing when already paused.</summary>
    [RelayCommand]
    private void Pause()
    {
        _resumeAfterScrub = false;
        if (_playback.State != PlaybackState.Playing) return;
        _playback.Pause();
        _needsTick = true;
    }

    private bool _resumeAfterScrub;

    /// <summary>D085 §5 (the owner on 1.18.0): the playhead dragged on the ruler while playing stays under the pointer — playing
    /// stops while the drag lasts and goes on from where it was dropped (<see cref="EndScrub"/>). Before the decoder inside the
    /// app the seeks were slow enough to hold the clock by themselves.</summary>
    public void BeginScrub()
    {
        if (_resumeAfterScrub || _playback.State != PlaybackState.Playing) return;
        _resumeAfterScrub = true;
        _playback.Pause();
        _needsTick = true;
    }

    /// <summary>The ruler released: playing again if <see cref="BeginScrub"/> stopped it.</summary>
    public void EndScrub()
    {
        if (!_resumeAfterScrub) return;
        _resumeAfterScrub = false;
        // Dropped at the end: stays there paused (Play there would start again from the beginning, D011).
        if (_released || _playback.State == PlaybackState.Playing || _playback.Position >= _playback.Duration) return;
        _playback.Play();
        _needsTick = true;
    }

    /// <summary>Ctrl+L and the Loop button (PO-H3).</summary>
    [RelayCommand]
    private void ToggleLoop() => IsLooping = !IsLooping;

    private static string NoSoundMessage => Strings.Playback_NoSound;

    private readonly InOutRangeService? _inOut;

    partial void OnIsLoopingChanged(bool value) => ApplyPlaybackRange();

    /// <summary>Loop with an In / Out range plays exactly the range (D030 §8, Q9): playback is confined to it; without
    /// Loop, or without a range, playback is free (the whole sequence, as before).</summary>
    private void ApplyPlaybackRange()
    {
        if (IsSourceMode) { ApplySourcePlaybackRange(); return; }
        var rate = _projectService.Current.Settings.FrameRate;
        _playback.SetPlaybackRange(IsLooping && _inOut?.Frames is { } f
            ? new PlaybackRange(MediaTime.FromFrame(f.First, rate), MediaTime.FromFrame(f.End, rate))
            : null);
        _needsTick = true;
    }

    [RelayCommand]
    private void Stop()
    {
        _playback.Stop();
        _needsTick = true;
    }

    [RelayCommand]
    private void PreviousFrame() { if (IsSourceMode) StepSource(-1); else FrameStepRequested?.Invoke(this, -1); }

    [RelayCommand]
    private void NextFrame() { if (IsSourceMode) StepSource(1); else FrameStepRequested?.Invoke(this, 1); }
}
