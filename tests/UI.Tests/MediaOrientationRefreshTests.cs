using System.Collections.Immutable;
using System.Collections.Concurrent;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.Project;
using AiVideoEditor.Project.Persistence;
using AiVideoEditor.UI.Common;
using AiVideoEditor.UI.Services;
using AiVideoEditor.UI.ViewModels.Panels;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AiVideoEditor.UI.Tests;

/// <summary>
/// Phase 7 Step 6: metadata saved before orientation was probed (coded size, no display size) is
/// refreshed in the background after Open — the asset stays Completed and usable, the project stays
/// clean, missing files are not probed, a failed probe keeps the saved metadata. Users see the
/// display size.
/// </summary>
public sealed class MediaOrientationRefreshTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "AiVideoEditorTests", Guid.NewGuid().ToString("N"));
    private readonly UndoRedoService _undo = new();
    private readonly ProjectService _projects;
    private readonly ScriptedAnalysis _analysis = new();
    private readonly StatusService _status = new();
    private readonly ProjectFileWorkflow _workflow;
    private readonly List<MediaAnalysisStatus> _statusesSeen = new();
    private readonly MediaAnalysisCoordinator _coordinator;

    public MediaOrientationRefreshTests()
    {
        Directory.CreateDirectory(_root);
        _projects = new ProjectService(_undo, NullLogger<ProjectService>.Instance);
        var coordinator = _coordinator = new MediaAnalysisCoordinator(_analysis, _projects, NullLogger<MediaAnalysisCoordinator>.Instance);
        _workflow = new ProjectFileWorkflow(_projects, coordinator, new NullAutosave(), new ScriptedDialogs(), new ScriptedPicker(), _status,
            NullLogger<ProjectFileWorkflow>.Instance);
        _projects.MediaAssetsChanged += (_, _) => _statusesSeen.AddRange(_projects.Current.MediaAssets.Select(a => a.AnalysisStatus));
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); } catch (IOException) { }
    }

    private sealed class ScriptedAnalysis : IMediaAnalysisService
    {
        public ConcurrentQueue<string> Calls { get; } = new();
        public Func<string, MediaAnalysisResult> Result { get; set; } = _ => MediaAnalysisResult.Success(Portrait());

        public Task<MediaAnalysisResult> AnalyzeAsync(string filePath, CancellationToken ct = default)
        {
            Calls.Enqueue(filePath);
            return Task.FromResult(Result(filePath));
        }
    }

    /// <summary>A phone video as probed now: coded landscape, displayed portrait (with its pixel format, as every probe
    /// since Phase 18 — D033 T2).</summary>
    private static MediaMetadata Portrait() => new()
    {
        Duration = MediaTime.FromSeconds(10), Width = 1920, Height = 1080,
        DisplayRotation = 90, DisplayWidth = 1080, DisplayHeight = 1920, VideoCodec = "h264", PixelFormat = "yuv420p", BitDepth = 8
    };

    /// <summary>The same video as saved by Phase 6: coded size only.</summary>
    private static MediaAsset SavedBeforeOrientation(string path) => new()
    {
        FilePath = path,
        Kind = MediaKind.Video,
        AnalysisStatus = MediaAnalysisStatus.Completed,
        Metadata = new MediaMetadata { Duration = MediaTime.FromSeconds(10), Width = 1920, Height = 1080, VideoCodec = "h264" }
    };

    private string File_(string name)
    {
        var path = Path.Combine(_root, "media", name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "x");
        return path;
    }

    private string WriteProject(params MediaAsset[] assets)
    {
        var folder = Path.Combine(_root, "Film");
        var project = new Core.Entities.Project { Name = "Film" };
        project.Timeline.VideoTracks.Add(new Track { Type = TrackType.Video, Name = "V1" });
        project.Timeline.AudioTracks.Add(new Track { Type = TrackType.Audio, Name = "A1" });
        project.MediaAssets.AddRange(assets);
        Directory.CreateDirectory(folder);
        File.WriteAllText(ProjectFileStore.ProjectFilePath(folder), ProjectSerializer.Serialize(project, folder));
        return folder;
    }

    [Fact]
    public async Task Stale_metadata_of_available_media_is_refreshed_silently_and_the_project_stays_clean()
    {
        var path = File_("phone.mp4");
        var folder = WriteProject(SavedBeforeOrientation(path));
        var projectFile = File.ReadAllText(ProjectFileStore.ProjectFilePath(folder));

        Assert.True(await _workflow.OpenAsync(folder));

        Assert.Equal(new[] { path }, _analysis.Calls);
        var asset = Assert.Single(_projects.Current.MediaAssets);
        Assert.Equal(MediaAnalysisStatus.Completed, asset.AnalysisStatus);
        Assert.DoesNotContain(MediaAnalysisStatus.Analyzing, _statusesSeen);   // no "Analyzing…" flicker
        Assert.Equal((90, 1080, 1920), (asset.Metadata!.DisplayRotation!.Value, asset.Metadata.DisplayWidth!.Value, asset.Metadata.DisplayHeight!.Value));
        Assert.Equal((1920, 1080), (asset.Metadata.Width!.Value, asset.Metadata.Height!.Value)); // coded size unchanged
        Assert.False(_projects.Current.IsDirty);
        Assert.Equal(projectFile, File.ReadAllText(ProjectFileStore.ProjectFilePath(folder))); // nothing rewritten
    }

    [Fact]
    public async Task Missing_media_with_stale_metadata_is_not_probed_and_stays_offline()
    {
        var folder = WriteProject(SavedBeforeOrientation(Path.Combine(_root, "media", "gone.mp4")));

        Assert.True(await _workflow.OpenAsync(folder));

        Assert.Empty(_analysis.Calls);
        var asset = Assert.Single(_projects.Current.MediaAssets);
        Assert.True(asset.IsMissing);
        Assert.Equal(MediaAnalysisStatus.Completed, asset.AnalysisStatus);
        Assert.Equal(MediaTime.FromSeconds(10), asset.Metadata!.Duration); // saved metadata kept
        Assert.True(asset.Metadata.NeedsDisplaySizeProbe);
        Assert.False(_projects.Current.IsDirty);
    }

    [Fact]
    public async Task Failed_refresh_keeps_the_saved_metadata()
    {
        var path = File_("broken.mp4");
        var folder = WriteProject(SavedBeforeOrientation(path));
        _analysis.Result = _ => MediaAnalysisResult.Failure(MediaAnalysisOutcome.ProbeProcessFailed, "boom");

        Assert.True(await _workflow.OpenAsync(folder));

        var asset = Assert.Single(_projects.Current.MediaAssets);
        Assert.Equal(MediaAnalysisStatus.Completed, asset.AnalysisStatus);
        Assert.Null(asset.AnalysisError);
        Assert.Equal((1920, 1080), (asset.Metadata!.Width!.Value, asset.Metadata.Height!.Value));
        Assert.False(_projects.Current.IsDirty);
    }

    [Fact]
    public async Task Current_metadata_is_not_probed_again()
    {
        // Current metadata needs no orientation (or colour) refresh. Since Phase 35 Step 35.3 a video is probed once per
        // session for its recording time (D049 §4) — runtime only until Step 35.4, so an opened project's videos get that
        // one probe; it leaves the orientation as it was, keeps the project clean and is not repeated in the session.
        var path = File_("new.mp4");
        var asset = SavedBeforeOrientation(path);
        asset.Metadata = Portrait();
        var folder = WriteProject(asset);
        _analysis.Result = _ => MediaAnalysisResult.Success(WithRecordingTime(Portrait()));

        Assert.True(await _workflow.OpenAsync(folder));
        var opened = Assert.Single(_projects.Current.MediaAssets);
        Assert.False(opened.Metadata!.NeedsDisplaySizeProbe);            // no orientation refresh is due
        Assert.False(opened.Metadata.NeedsColorProbe);                   // no colour refresh either
        await _coordinator.IdleAsync();

        Assert.Equal(new[] { path }, _analysis.Calls);                   // exactly one probe: the recording time
        Assert.Same(RecordingTimeProbe.Absent, opened.Metadata!.RecordingTimeProbe);
        Assert.Equal((90, 1080, 1920), (opened.Metadata.DisplayRotation, opened.Metadata.DisplayWidth, opened.Metadata.DisplayHeight));
        Assert.Equal(MediaAnalysisStatus.Completed, opened.AnalysisStatus);
        Assert.False(_projects.Current.IsDirty);

        await _projects.RecheckMediaAsync();                             // same session: not probed again
        await _coordinator.IdleAsync();
        Assert.Single(_analysis.Calls);
    }

    private static MediaMetadata WithRecordingTime(MediaMetadata metadata)
    {
        metadata.RecordingTimeProbe = RecordingTimeProbe.Absent;
        return metadata;
    }

    // --- What the user sees -------------------------------------------------------------------

    [Fact]
    public void Resolution_is_the_display_size_with_the_coded_size_as_fallback()
    {
        Assert.Equal("1080×1920", ResolutionFormat.Display(Portrait()));
        Assert.Equal("Rotated 90°", ResolutionFormat.Orientation(Portrait()));
        Assert.Equal("1920×1080", ResolutionFormat.Display(SavedBeforeOrientation("x").Metadata!));
        Assert.Null(ResolutionFormat.Orientation(new MediaMetadata { DisplayRotation = 0 }));
        Assert.Null(ResolutionFormat.Orientation(new MediaMetadata { DisplayRotation = null, DisplayWidth = 5, DisplayHeight = 5 }));
        Assert.Null(ResolutionFormat.Display(new MediaMetadata()));
    }

    [Fact]
    public void Inspector_and_media_browser_show_the_display_size()
    {
        var asset = new MediaAsset
        {
            FilePath = Path.Combine(_root, "phone.mp4"), Kind = MediaKind.Video,
            AnalysisStatus = MediaAnalysisStatus.Completed, Metadata = Portrait()
        };
        var inspector = new InspectorViewModel(new TimelineEditServiceStub(), _status);

        inspector.ShowMedia(asset);

        Assert.Contains(inspector.TechnicalRows, r => r.Label == "Resolution" && r.Value == "1080×1920");
        Assert.Contains(inspector.TechnicalRows, r => r.Label == "Orientation" && r.Value == "Rotated 90°");
        Assert.Contains("1080×1920", new MediaBrowserItemViewModel(asset).TechnicalSummary);
    }

    private sealed class TimelineEditServiceStub : ITimelineEditService
    {
        private static readonly TimelineEditResult No = TimelineEditResult.Fail("stub");
        public FrameRate FrameRate => FrameRate.Default;
        public string? GetAddBlockReason(MediaAsset asset) => null;
        public TimelineEditResult AddClip(Guid mediaAssetId, Guid? trackId = null, MediaTime? start = null, bool insertOnDrop = false) => No;
        public TimelineEditResult AddClips(IReadOnlyList<Guid> mediaAssetIds) => No;
        public TimelineEditResult AddClips(IReadOnlyList<Guid> mediaAssetIds, Guid? trackId, MediaTime? start, bool insertOnDrop) => No;
        public DropPreview? PreviewAddClips(IReadOnlyList<Guid> mediaAssetIds, Guid trackId, MediaTime start, bool insertOnDrop) => null;
        public TimelineEditResult SetClipBackground(Guid clipId, ClipBackground background) => No;
        public TimelineEditResult SetClipFollow(Guid clipId, FollowSettings? follow, bool? hideOutlinesBehindPeople = null, ClipPropertyGesture? gesture = null) => No;
        public TimelineEditResult SetClipHidesOutlinesBehindPeople(Guid clipId, bool hides) => No;
        public TimelineEditResult EditAsOneStep(string description, string? mergeKey, Func<IReadOnlyList<TimelineEditResult>> edits) => No;
        public TimelineEditResult SetMarkerLabel(Guid markerId, string label) => No;
        public MediaTime? AddedClipDuration(Guid mediaAssetId) => null;
        public TimelineEditResult AddTextClip(MediaTime start, Func<TextProperties, (double Width, double Height)>? measureBox = null) => No;
        public TimelineEditResult SetSubtitles(IReadOnlyList<AiVideoEditor.Core.Subtitles.SubtitleCue> cues, IReadOnlyList<(MediaTime From, MediaTime To)> covered,
            Func<TextProperties, (double Width, double Height)> measureBox) => No;
        public TimelineEditResult AddTemplateClip(TemplateKind kind, MediaTime start) => No;
        public TimelineEditResult SetClipSpeed(Guid clipId, ClipSpeed speed) => No;
        public TimelineEditResult LayOutIntroAndFinal(Guid videoClipId, MediaTime t, Guid? routeId = null) => No;
        public TimelineEditResult LayOutIntroAndFinalFrom(Guid videoClipId, MediaTime animationStart, Guid? routeId = null) => No;
        public OverlayStripState? OverlayStripOf(Guid videoClipId, Guid? routeId = null) => null;
        public TimelineEditResult EditOverlayStrip(Guid videoClipId, OverlayStripHandle handle, long frameDelta, Guid? routeId = null) => No;
        public TimelineEditResult MoveRouteStart(Guid videoClipId, Guid templateId, MediaTime t) => No;
        public OverlayStripPreview? PreviewOverlayStrip(Guid videoClipId, OverlayStripHandle handle, long frameDelta, Guid? routeId = null) => null;
        public TimelineEditResult DeleteHoldMarkup(Guid videoClipId, Guid? routeId = null) => No;
        public TimelineEditResult AddTransition(Guid leftClipId, Guid rightClipId, MediaTime duration) => No;
        public TimelineEditResult RemoveTransition(Guid transitionId) => No;
        public TimelineEditResult SetTransitionDuration(Guid transitionId, MediaTime duration) => No;
        public long? MaxTransitionFrames(Guid leftClipId, Guid rightClipId) => null;
        public TimelineEditResult AddTransition(Guid leftClipId, Guid rightClipId, string typeId) => No;
        public TimelineEditResult SetTransitionType(Guid transitionId, string typeId) => No;
        public TimelineEditResult SetTransitionDirection(Guid transitionId, TransitionDirection direction) => No;
        public long? MaxTransitionFrames(Guid leftClipId, Guid rightClipId, string typeId) => null;
        public TimelineEditResult MoveClips(IReadOnlyCollection<Guid> clipIds, long frameDelta, Guid? targetTrackId = null, bool insertOnDrop = false) => No;
        public string? CanMoveClips(IReadOnlyCollection<Guid> clipIds, long frameDelta, Guid? targetTrackId = null, bool insertOnDrop = false) => null;
        public MovePreview? PreviewMove(IReadOnlyCollection<Guid> clipIds, long frameDelta, Guid? targetTrackId = null, bool insertOnDrop = false) => null;
        public TimelineEditResult TrimClip(Guid clipId, ClipEdge edge, MediaTime edgeTime, bool alone = false) => No;
        public (MediaTime Start, MediaTime End)? PreviewTrim(Guid clipId, ClipEdge edge, MediaTime edgeTime, bool alone = false) => null;
        public TimelineEditResult Split(MediaTime at, IReadOnlyCollection<Guid>? clipIds = null) => No;
        public TimelineEditResult DeleteClips(IReadOnlyCollection<Guid> clipIds) => No;
        public TimelineEditResult RippleDeleteClips(IReadOnlyCollection<Guid> clipIds) => No;
        public TimelineEditResult CloseGap(Guid trackId, MediaTime at) => No;
        public TimelineEditResult CloseGapBefore(Guid clipId) => No;
        public TimelineClipboard? CopyClips(IReadOnlyCollection<Guid> clipIds) => null;
        public TimelineEditResult PasteClips(TimelineClipboard clipboard, MediaTime at) => No;
        public TimelineEditResult DuplicateClips(IReadOnlyCollection<Guid> clipIds) => No;
        public TimelineEditResult AddMarker(MediaTime at) => No;
        public TimelineEditResult RemoveMarkerAt(MediaTime at) => No;
        public MediaTime? NextMarker(MediaTime from) => null;
        public MediaTime? PreviousMarker(MediaTime from) => null;
        public TimelineEditResult AddTrack(TrackType type) => No;
        public TimelineEditResult DeleteTrack(Guid trackId) => No;
        public string? GetDeleteTrackBlockReason(Guid trackId) => null;
        public TimelineEditResult MoveTrack(Guid trackId, int direction) => No;
        public TimelineEditResult TrimToPlayhead(IReadOnlyCollection<Guid> clipIds, ClipEdge edge, MediaTime playhead, bool ripple) => No;
        public TimelineEditResult RippleTrimClip(Guid clipId, ClipEdge edge, MediaTime edgeTime) => No;
        public TimelineEditResult SlipClip(Guid clipId, long frames) => No;
        public SlipPreview? PreviewSlip(Guid clipId, long frames) => null;
        public TimelineEditResult InsertClip(Guid mediaAssetId, MediaTime? sourceIn, MediaTime? sourceOut, MediaTime at, Guid? trackId = null, bool soundOnly = false) => No;
        public TimelineEditResult OverwriteClip(Guid mediaAssetId, MediaTime? sourceIn, MediaTime? sourceOut, MediaTime at, Guid? trackId = null, bool soundOnly = false) => No;
        public SourceGrid? GetSourceGrid(MediaAsset asset, out string? reason) { reason = null; return null; }
        public TimelineEditResult UnlinkAudio(Guid videoClipId) => No;
        public string? GetUnlinkAudioBlockReason(Guid clipId) => null;
        public TimelineEditResult LinkClips(IReadOnlyCollection<Guid> clipIds) => No;
        public TimelineEditResult UnlinkClips(IReadOnlyCollection<Guid> clipIds) => No;
        public RippleTrimPreview? PreviewRippleTrim(Guid clipId, ClipEdge edge, MediaTime edgeTime) => null;
        public TimelineEditResult SetTrackMuted(Guid trackId, bool muted) => No;
        public TimelineEditResult SetTrackHidden(Guid trackId, bool hidden) => No;
        public TimelineEditResult SetTrackLocked(Guid trackId, bool locked) => No;
        public TimelineEditResult SetTrackSolo(Guid trackId, bool solo) => No;
        public TimelineEditResult SetTrackVolume(Guid trackId, double volume, object? gesture = null) => No;
        public TimelineEditResult SetTrackDucking(Guid trackId, Core.Audio.DuckingSettings? ducking, object? gesture = null) => No;
        public TimelineEditResult SetMasterVolume(double volume, object? gesture = null) => No;
        public TimelineEditResult SetMagneticMainTrack(bool on) => No;
        public TimelineEditResult SetClipColor(Guid clipId, AiVideoEditor.Core.Color.ColorCorrection color, object? gesture = null) => No;
        public TimelineEditResult SetClipColorWithAuto(Guid clipId, AiVideoEditor.Core.Color.ColorCorrection color, AiVideoEditor.Core.Color.ColorCorrection? auto) => No;
        public TimelineEditResult BakeDucking(Guid trackId, Core.Audio.DuckingCurve curve) => No;
        public int CountClipsUsing(Guid mediaAssetId) => 0;
        public string? GetRemoveMediaBlockReason(Guid mediaAssetId) => null;
        public TimelineEditResult RemoveMedia(Guid mediaAssetId) => No;
        public TimelineEditResult RemoveMediaMany(IReadOnlyList<Guid> mediaAssetIds) => No;
        public TimelineEditResult SetClipProperties(Guid clipId, ClipPropertyChange change) => No;
        public TimelineEditResult SetRouteAttempts(IReadOnlyList<Guid> plateIds, int? attempts) => No;
        public TimelineEditResult AddHold(Guid clipId, Hold hold, Guid? routeId = null) => No;
        public TimelineEditResult AddHolds(Guid clipId, IEnumerable<Hold> holds, Guid? routeId = null) => No;
        public TimelineEditResult RemoveHold(Guid clipId, Guid holdId, Guid? routeId = null) => No;
        public TimelineEditResult ReplaceHoldContour(Guid clipId, Guid holdId, ImmutableArray<NormalizedPoint> points, Guid? routeId = null) => No;
        public TimelineEditResult SetHoldStyle(Guid clipId, HoldStyle style, Guid? routeId = null) => No;
        public TimelineEditResult SetHoldAnimation(Guid clipId, HoldAnimation? animation, Guid? routeId = null) => No;
        public TimelineEditResult SetHoldFollowsCamera(Guid clipId, bool follows, Guid? routeId = null) => No;
        public TimelineEditResult FrameClip(Guid clipId, ClipFraming framing, MediaTime? at = null) => No;
        public TimelineEditResult SetCanvasSize(int width, int height) => No;
        public TimelineEditResult SetFrameRate(FrameRate rate) => No;
        public TimelineEditResult SetProjectSettings(int width, int height, FrameRate? rate, ExportEncoding? export = null) => No;
        public TimelineEditResult SetTrainingClockCorrection(MediaTime correction) => No;
        public TimelineEditResult SetRecordingZeroOverride(Guid mediaAssetId, DateTimeOffset? zero) => No;
        public TimelineEditResult SetExportSettings(ExportEncoding export) => No;
        public SnapResult Snap(IReadOnlyList<MediaTime> candidates, MediaTime tolerance, IReadOnlyCollection<Guid> excludedClipIds,
            Func<SnapResult, bool>? accept = null) => SnapResult.None;
    }
}
