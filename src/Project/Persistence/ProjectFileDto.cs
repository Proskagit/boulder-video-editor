using System.Text.Json;
using System.Text.Json.Serialization;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Composition;

namespace AiVideoEditor.Project.Persistence;

// On-disk shape of project.json (format version 3; 1 and 2 are still read). Kept separate from the runtime
// entities so the file format only changes deliberately. Conventions:
// - every MediaTime is a long of 100 ns ticks (never seconds);
// - every FrameRate is an exact { numerator, denominator } pair;
// - runtime/UI state (IsSelected, IsDirty, IsMissing, analysis progress) is not stored, nor is session state
//   such as LastExportSettings (D023; a "lastExportSettings" of older files is ignored like any unknown property);
// - the export settings saved with the project are "settings.export" (D028, optional in v3, see ProjectSettingsDto);
// - track type is implied by the list a track is in (videoTracks / audioTracks).

internal sealed class ProjectFileDto
{
    /// <summary>Identifies the file as a Boulder Video Editor project.</summary>
    public string? Format { get; set; }
    public int FormatVersion { get; set; }

    public Guid Id { get; set; }
    public string? Name { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ModifiedAt { get; set; }

    public ProjectSettingsDto? Settings { get; set; }
    public List<MediaAssetDto>? MediaAssets { get; set; }
    public SequenceDto? Timeline { get; set; }

    /// <summary>Format v11 (D049 §7): the project's COROS training; written only when set. Ignored in older files.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public TrainingDto? Training { get; set; }
}

/// <summary>Format v11 (D049 §7): a reference to the training's FIT file — never its telemetry. Every member is required.</summary>
internal sealed class TrainingDto
{
    public Guid Id { get; set; }

    /// <summary>Absolute path at the time of saving.</summary>
    public string? FilePath { get; set; }

    /// <summary>Path relative to the project folder, or null when the file is on another volume (as for media).</summary>
    public string? RelativePath { get; set; }

    public long FileSizeBytes { get; set; }

    /// <summary>SHA-256 of the file, 64 lower-case hex digits.</summary>
    public string? Sha256 { get; set; }

    public TrainingActivityDto? Activity { get; set; }

    /// <summary>W − C in 100 ns ticks (D049 §2).</summary>
    public long ClockCorrectionTicks { get; set; }

    /// <summary>Format v12 (D051 §5.3): the active FIT marks; written only when there are any. Ignored in older files.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<FitMarkDto>? FitMarks { get; set; }

    /// <summary>Format v12 (D051 §5.3): the declined climbs; written only when there are any.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<DeclinedClimbDto>? DeclinedClimbs { get; set; }
}

/// <summary>The activity's identity in watch time (UTC, written with offset +00:00).</summary>
internal sealed class TrainingActivityDto
{
    public DateTimeOffset StartUtc { get; set; }
    public DateTimeOffset EndUtc { get; set; }
    public int Manufacturer { get; set; }
    public int? Product { get; set; }
}

/// <summary>A FIT climb's full identity (D050 B8): split index, number and start (UTC).</summary>
internal sealed class ClimbIdentityDto
{
    public int Key { get; set; }
    public int Number { get; set; }
    public DateTimeOffset StartUtc { get; set; }
}

/// <summary>Format v12 (D051 §5.3): one FIT mark. <c>position</c> is "proposed", "clamped" or "moved"; the source time
/// in ticks is written exactly for the last two; the link only when there is one.</summary>
internal sealed class FitMarkDto
{
    public ClimbIdentityDto? Climb { get; set; }
    public DateTimeOffset AutoStartUtc { get; set; }
    public long StartCorrectionTicks { get; set; }
    public int CalibrationVersion { get; set; }
    public Guid MediaAssetId { get; set; }
    public string? Position { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? SourceTimeTicks { get; set; }

    public DateTimeOffset PositionChangedAt { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? LinkedClipId { get; set; }

    /// <summary>Format v15 (D053): the route of <see cref="LinkedClipId"/> the link names; written only when set.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? LinkedRouteId { get; set; }
}

/// <summary>Format v12 (D051 §5.3): a declined climb and, if a mark existed, the mark as it was (never linked).</summary>
internal sealed class DeclinedClimbDto
{
    public ClimbIdentityDto? Climb { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public FitMarkDto? FormerMark { get; set; }
}

internal sealed class FrameRateDto
{
    public int Numerator { get; set; }
    public int Denominator { get; set; }
}

internal sealed class ProjectSettingsDto
{
    public int FrameWidth { get; set; }
    public int FrameHeight { get; set; }
    public FrameRateDto? FrameRate { get; set; }
    public bool IsFrameRateLocked { get; set; }
    public int AudioSampleRate { get; set; }

    /// <summary>Added in Phase 13 (D028, Step 13.3) without a format version change (optional): how the project is
    /// encoded on export. Written only when it differs from <see cref="ExportEncoding.Default"/>, so a project with the
    /// default settings is saved exactly as before; absent (or null) reads as the default. Not to be confused with the
    /// ignored top-level <c>lastExportSettings</c> of Phases 6–8.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ExportEncodingDto? Export { get; set; }
}

/// <summary>Every field is required when the object is present. <see cref="Quality"/> and <see cref="Preset"/> are the
/// exact names of <see cref="ExportQuality"/> / <see cref="ExportSpeedPreset"/> (e.g. "High", "Medium"): kept as strings
/// so that only those names are accepted — no numbers, other spellings or combinations.</summary>
internal sealed class ExportEncodingDto
{
    public string? Quality { get; set; }
    public string? Preset { get; set; }
    public int? AudioBitrateKbps { get; set; }

    /// <summary>D059 (optional, no format version change): the profile, the encoder, the rate control and the video bitrate
    /// of «Пользовательский». Absent = a D028 file: «Пользовательский», libx264, constant quality — exactly its old output.
    /// Exact enum names like <see cref="Quality"/>. A version before D059 ignores them and reads the D028 fields.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Profile { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Encoder { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? RateControl { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? VideoBitrateMbps { get; set; }

    /// <summary>D060 §3 (optional, no format version change): the export resolution preset — an exact
    /// <see cref="ExportResolution"/> name. Absent = the canvas, the output of every earlier version (which ignores it).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Resolution { get; set; }

    /// <summary>D076 (format v29): the video codec — an exact <see cref="ExportVideoCodec"/> name; absent = H.264.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Codec { get; set; }

    /// <summary>D076 (format v29): the file container — an exact <see cref="ExportContainer"/> name; absent = MP4.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Container { get; set; }
}

internal sealed class MediaAssetDto
{
    public Guid Id { get; set; }

    /// <summary>Absolute path at the time of saving.</summary>
    public string? FilePath { get; set; }

    /// <summary>Path relative to the project folder, or null when the file is on another
    /// volume. Used when the absolute path no longer exists (project moved with its media).</summary>
    public string? RelativePath { get; set; }

    public long FileSizeBytes { get; set; }
    public MediaKind Kind { get; set; }
    public DateTimeOffset ImportedAt { get; set; }
    public string? ThumbnailPath { get; set; }

    /// <summary>ffprobe result; null if analysis hadn't completed successfully.</summary>
    public MediaMetadataDto? Metadata { get; set; }

    /// <summary>Format v11 (D049 §2): a video's recording-zero override in camera time C (UTC, offset +00:00); written only
    /// when set. Ignored in older files.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateTimeOffset? RecordingZeroOverrideUtc { get; set; }
}

internal sealed class MediaMetadataDto
{
    public long DurationTicks { get; set; }

    /// <summary>Coded picture size.</summary>
    public int? Width { get; set; }
    public int? Height { get; set; }

    /// <summary>Added in Phase 7 without a format version change (optional): display orientation
    /// (clockwise 0/90/180/270, null = not a right-angle rotation) and the size of the frames the
    /// decoder delivers. Metadata written before them has a coded size but no display size; it is
    /// kept, and the media is probed again when it is available.</summary>
    public int? DisplayRotation { get; set; }
    public int? DisplayWidth { get; set; }
    public int? DisplayHeight { get; set; }
    public FrameRateDto? FrameRate { get; set; }
    public FrameRateDto? AvgFrameRate { get; set; }
    public long? StartTimeTicks { get; set; }
    public string? VideoCodec { get; set; }
    public string? AudioCodec { get; set; }
    public int? AudioChannels { get; set; }
    public int? AudioSampleRate { get; set; }
    public long? BitrateBps { get; set; }

    /// <summary>Added in Phase 18 (D033 HQ2, T2) without a format version change (optional, written only when known):
    /// the stream's colour as ffprobe names it. A video analysed since Phase 18 always has <see cref="PixelFormat"/>;
    /// metadata without it was saved before and is probed again in the background (not dirty). The bit depth is not
    /// stored: it follows from the pixel format.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? PixelFormat { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ColorTransfer { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ColorPrimaries { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ColorMatrix { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ColorRange { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? MasteringMaxLuminance { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? MaxContentLightLevel { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? DolbyVisionProfile { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? DolbyVisionCompatibility { get; set; }

    /// <summary>Written only when true.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? HasHdrVivid { get; set; }

    /// <summary>Format v11 (D049 §4, §7): the recording-time probe of a video — absent = not probed (probed again in the
    /// background, M2); present = probed. Ignored in older files.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public RecordingTimeProbeDto? RecordingTimeProbe { get; set; }
}

/// <summary>Format v11: <see cref="Status"/> is "found" (with the raw <see cref="Tag"/> and its <see cref="Origin"/>,
/// "format" or "videoStream") or "absent" (neither).</summary>
internal sealed class RecordingTimeProbeDto
{
    public string? Status { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Tag { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Origin { get; set; }
}

internal sealed class SequenceDto
{
    public Guid Id { get; set; }
    public string? Name { get; set; }
    public List<TrackDto>? VideoTracks { get; set; }
    public List<TrackDto>? AudioTracks { get; set; }
    public List<MarkerDto>? Markers { get; set; }
    public long PlayheadTicks { get; set; }
    public double ZoomPixelsPerSecond { get; set; }
    public bool SnappingEnabled { get; set; }

    /// <summary>Format v26 (D069 §6): the main track's magnet; absent in an older file — off.</summary>
    public bool? MagneticMainTrack { get; set; }

    /// <summary>Format v25 (D064 §1): the master volume; written only when not 1.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? MasterVolume { get; set; }
}

internal sealed class TrackDto
{
    public Guid Id { get; set; }
    public string? Name { get; set; }
    public int Order { get; set; }
    public bool IsMuted { get; set; }
    public bool IsHidden { get; set; }
    public bool IsLocked { get; set; }

    /// <summary>Format v25 (D064 §1): the track's volume (written only when not 1), solo (only when on), ducking (only when on).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Volume { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? IsSolo { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DuckingDto? Ducking { get; set; }

    public List<ClipDto>? Clips { get; set; }
    public List<TransitionDto>? Transitions { get; set; }
}

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(VideoClipDto), "video")]
[JsonDerivedType(typeof(AudioClipDto), "audio")]
[JsonDerivedType(typeof(ImageClipDto), "image")]
[JsonDerivedType(typeof(TextClipDto), "text")]
[JsonDerivedType(typeof(TemplateClipDto), "template")]
internal abstract class ClipDto
{
    public Guid Id { get; set; }
    public long TimelineStartTicks { get; set; }
    public long DurationTicks { get; set; }

    /// <summary>Format v3 (D025): the fades. Ignored in v1 / v2 files, which have none.</summary>
    public long FadeInTicks { get; set; }
    public long FadeOutTicks { get; set; }

    public List<EffectDto>? Effects { get; set; }
}

internal abstract class MediaBackedClipDto : ClipDto
{
    public Guid MediaAssetId { get; set; }
    public long SourceInTicks { get; set; }
    public long SourceOutTicks { get; set; }

    /// <summary>Format v1 only: the speed as a number, always 1 in files the editor could write.
    /// Not written from v2 on (see <see cref="SpeedRatio"/>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Speed { get; set; }

    /// <summary>Format v2: the exact speed as a reduced fraction (D022).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public SpeedDto? SpeedRatio { get; set; }

    /// <summary>Format v4 (D032 R2): the link of a video and an audio clip; written only when set. Ignored in older
    /// files, which have none.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? LinkId { get; set; }
}

internal sealed class SpeedDto
{
    public long Numerator { get; set; }
    public long Denominator { get; set; }
}

internal sealed class VideoClipDto : MediaBackedClipDto
{
    public double PositionX { get; set; }
    public double PositionY { get; set; }
    public double Scale { get; set; }
    public double RotationDegrees { get; set; }
    public double Opacity { get; set; }
    public double Volume { get; set; }

    /// <summary>Added in Phase 7 without a format version change: absent in older v1 files,
    /// which then load unmuted.</summary>
    public bool IsMuted { get; set; }

    /// <summary>Format v33 (D089): the sound plays above 4× too; written only when true.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool FastSound { get; set; }

    public CropDto? Crop { get; set; }

    /// <summary>Format v19 (D057 §3.7): «blur» — the canvas around the picture is the picture blurred; written only then
    /// (absent: black).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Background { get; set; }

    /// <summary>Format v26 (D069 §7): the colour correction (eight values −100…+100); written only when not neutral.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ColorDto? Color { get; set; }

    /// <summary>Format v30 (D080 amendment 4): the values «Автоулучшение» last set (absent: never enhanced).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ColorDto? ColorAuto { get; set; }

    /// <summary>Format v20 (D061): the clip's automatic Follow; written only when on.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public FollowDto? Follow { get; set; }

    /// <summary>Format v24 (D063): the clip's transform keyframes, sorted; written only when it has some.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<KeyframeDto>? Keyframes { get; set; }

    /// <summary>Format v25 (D064 §1): the volume points of the clip's own sound, its sound-only fades and its clean-up; each
    /// written only when set.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<VolumePointDto>? VolumePoints { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? SoundFadeInTicks { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? SoundFadeOutTicks { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CleanupDto? Cleanup { get; set; }

    /// <summary>Format v20 (D061): the hold outlines hidden behind people; written only when true.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool HidesOutlinesBehindPeople { get; set; }

    /// <summary>Format v4 (D032 R2): the clip's sound was unlinked into an audio clip; written only when true.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool IsAudioDetached { get; set; }

    /// <summary>Format v5–v14 (D034): the clip's single hold markup. Read from those files as the clip's one route; never
    /// written since v15 (<see cref="Routes"/>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public HoldMarkupDto? HoldMarkup { get; set; }

    /// <summary>Format v15 (D053): the clip's routes, each a hold markup with its id; written only when there is one.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<HoldMarkupDto?>? Routes { get; set; }
}

/// <summary>Format v5 (D034 §6): a video clip's hold markup. Every member is required when the markup is present.</summary>
internal sealed class HoldMarkupDto
{
    public double? StrokeWidth1080 { get; set; }
    public HoldColorMode? ColorMode { get; set; }
    public string? ColorHex { get; set; }
    public KeylineMode? Keyline { get; set; }
    public bool? KeylineActive { get; set; }
    public string? ModelId { get; set; }
    public List<HoldDto?>? Holds { get; set; }

    /// <summary>Format v6 (D036): the outline animation; written only when on. Ignored in older files, which have none.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public HoldAnimationDto? Animation { get; set; }

    /// <summary>Format v14 (R2 → E, K3): <c>false</c> when the contours stay where they were marked; written only then
    /// (absent: they follow the camera, as in every older file).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? FollowsCamera { get; set; }

    /// <summary>Format v15 (D053): the route's id on its clip; required in <see cref="VideoClipDto.Routes"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? Id { get; set; }
}

/// <summary>Format v6 (D036 §2): the appear / disappear animation; times in ticks — the start a source time, the rest
/// timeline durations. Every member is required when the animation is present.</summary>
internal sealed class HoldAnimationDto
{
    public HoldAnimationOrder? Order { get; set; }
    public long? StartSourceTimeTicks { get; set; }
    public long? IntervalTicks { get; set; }
    public long? AppearFadeTicks { get; set; }
    public long? StayAfterLastTicks { get; set; }
    public bool? StayUntilClipEnd { get; set; }
    public long? DisappearFadeTicks { get; set; }

    /// <summary>Format v10 (D048 §3.7): the duration mode and its length; written only for <c>Duration</c> (absent:
    /// the interval mode, as every older file).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public HoldAnimationMode? Mode { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? DurationTicks { get; set; }
}

/// <summary>One hold: the contour as a flat list <c>[x0, y0, x1, y1, …]</c> of normalized source coordinates, the colour
/// samples (OKLab) and the markup frame's source time in ticks.</summary>
internal sealed class HoldDto
{
    public Guid Id { get; set; }
    public List<double>? Points { get; set; }
    public OkLabDto? SurfaceLab { get; set; }
    public OkLabDto? WallLab { get; set; }
    public long? SourceTimeTicks { get; set; }
}

internal sealed class OkLabDto
{
    public double? L { get; set; }
    public double? A { get; set; }
    public double? B { get; set; }
}

internal sealed class AudioClipDto : MediaBackedClipDto
{
    public double Volume { get; set; }
    public bool IsMuted { get; set; }

    /// <summary>Format v33 (D089): the sound plays above 4× too; written only when true.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool FastSound { get; set; }

    /// <summary>Format v25 (D064 §1): the volume points and the clean-up; written only when set.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<VolumePointDto>? VolumePoints { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CleanupDto? Cleanup { get; set; }
}

/// <summary>Format v25 (D064 §1): one volume point — its id, its source time (100 ns ticks) and its linear gain.</summary>
internal sealed class VolumePointDto
{
    public Guid Id { get; set; }
    public long TimeTicks { get; set; }
    public double Gain { get; set; }
}

/// <summary>Format v25 (D064 §5): the clean-up's two strengths (0–100).</summary>
internal sealed class CleanupDto
{
    public int NoiseReduction { get; set; }
    public int VoiceEnhancement { get; set; }
}

/// <summary>Format v25 (D064 §4): a track's ducking.</summary>
internal sealed class DuckingDto
{
    public Guid SpeechTrackId { get; set; }
    public double DepthDb { get; set; }
    public int AttackMs { get; set; }
    public int ReleaseMs { get; set; }
    public int Sensitivity { get; set; }
}

internal sealed class ImageClipDto : MediaBackedClipDto
{
    public double PositionX { get; set; }
    public double PositionY { get; set; }
    public double Scale { get; set; }
    public double RotationDegrees { get; set; }
    public double Opacity { get; set; }
    public CropDto? Crop { get; set; }
}

/// <summary>Format v17 (D056 §2): a FIT area's laid-out bounds — source ticks of its anchored clip — and status moment.</summary>
internal sealed class FitAreaLayoutDto
{
    public long SourceStartTicks { get; set; }
    public long SourceEndTicks { get; set; }
    public long StatusAtTicks { get; set; }

    /// <summary>D083 amendment 2: the start T the area was laid out with — optional, so a v30 file of 1.15.1 or older reads as before
    /// (and an older build ignores it).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? RouteStartTicks { get; set; }
}

/// <summary>Format v9 (D045): a template — its kind, the counter's start and every field (each kind keeps the others).
/// Every member is required.</summary>
internal sealed class TemplateClipDto : ClipDto
{
    public TemplateKind? Template { get; set; }
    public long CounterStartTicks { get; set; }
    public string? Date { get; set; }
    public string? Route { get; set; }
    public string? Grade { get; set; }
    public BoulderStatus? Status { get; set; }
    public string? AccentHex { get; set; }
    public string? Title { get; set; }
    public string? Subtitle { get; set; }

    /// <summary>«Боулдер»'s status moment on the template's clock (D045 §17).</summary>
    public long? StatusAtTicks { get; set; }

    /// <summary>Format v10 (D048 §3.5): the video clip the template is anchored to; written only when set.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? AnchorClipId { get; set; }

    /// <summary>Format v15 (D053): the route of <see cref="AnchorClipId"/> the template belongs to; written only when set.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? AnchorRouteId { get; set; }

    /// <summary>Format v15 (D053 §6): the FIT climb the route's green was created for; written only when set.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ClimbIdentityDto? FitClimb { get; set; }

    /// <summary>Format v17 (D056 §2): the bounds the FIT's area was laid out with; written only with <see cref="FitClimb"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public FitAreaLayoutDto? FitLayout { get; set; }

    /// <summary>Format v18 (D056 §4): the route's computed start <c>T</c>, source ticks of the anchored clip; written only
    /// on an anchored template that has one.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? RouteStartTicks { get; set; }

    /// <summary>Format v27 (D073): «Боулдер»'s stated attempts; written only when set.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Attempts { get; set; }

    /// <summary>Format v27 (D073): the drawn words' language of a «Боулдер» or an «Итоги»; absent — Russian (an older file).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public TemplateLanguage? Language { get; set; }

    /// <summary>Format v27 (D073): «Итоги» on its own background; written only when on.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? OwnBackground { get; set; }

    /// <summary>Format v13 (Phase 35.5): the heart-rate overlay's look and corner; written (and required) only on it.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public HeartRateLook? Look { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public OverlayCorner? Corner { get; set; }

    /// <summary>Format v24 (D063 §C): «Боулдер»'s route plate corner; written only when not bottom left.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public OverlayCorner? PlateCorner { get; set; }

    /// <summary>Format v32 (D088 §3): the plate's and the heart rate's shifts; written only when not zero.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? PlateOffsetX { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? PlateOffsetY { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? HeartOffsetX { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? HeartOffsetY { get; set; }

    /// <summary>Format v16 (D055 §5): a «Боулдер»'s heart rate shown or not and its heart's colour (with its look and
    /// corner above); written (and required) only on it.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? ShowHeartRate { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? HeartColorHex { get; set; }
}

internal sealed class TextClipDto : ClipDto
{
    public string? Text { get; set; }
    public string? FontFamily { get; set; }
    public double FontSize { get; set; }
    public string? ColorHex { get; set; }
    public TextAlignment Alignment { get; set; }
    public double PositionX { get; set; }
    public double PositionY { get; set; }
    public double Scale { get; set; }
    public double RotationDegrees { get; set; }
    public double Opacity { get; set; }

    // Format v7 (D043 §5): optional, written only when the text has them (a text like an older version's is saved as
    // before apart from formatVersion). Every member of an object is required when the object is present.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Bold { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public TextOutlineDto? Outline { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public TextBackgroundDto? Background { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public TextMotionDto? MotionIn { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public TextMotionDto? MotionOut { get; set; }

    // Format v28 (D075 amendment 1): optional, written only when set.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Italic { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public TextShadowDto? Shadow { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? LineSpacing { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? BoxWidth { get; set; }

    // Format v31 (D087): written only on a subtitle.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Subtitle { get; set; }
}

/// <summary>Format v28: «Тень» — on / off, the colour, the opacity, the softness and the offset (× the font size).</summary>
internal sealed class TextShadowDto
{
    public bool? Enabled { get; set; }
    public string? ColorHex { get; set; }
    public double? Opacity { get; set; }
    public double? Blur { get; set; }
    public double? OffsetX { get; set; }
    public double? OffsetY { get; set; }
}

/// <summary>Format v7: «Обводка» — on / off, the colour, the thickness (× the font size).</summary>
internal sealed class TextOutlineDto
{
    public bool? Enabled { get; set; }
    public string? ColorHex { get; set; }
    public double? Thickness { get; set; }
}

/// <summary>D069 §7: a video clip's colour correction.</summary>
internal sealed class ColorDto
{
    public int Exposure { get; set; }
    public int Brightness { get; set; }
    public int Contrast { get; set; }
    public int Highlights { get; set; }
    public int Shadows { get; set; }
    public int Saturation { get; set; }
    public int Temperature { get; set; }
    public int Tint { get; set; }
}

/// <summary>Format v7: «Подложка» — on / off, the colour, the opacity.</summary>
internal sealed class TextBackgroundDto
{
    public bool? Enabled { get; set; }
    public string? ColorHex { get; set; }
    public double? Opacity { get; set; }

    /// <summary>Format v32 (D088): «Скругление»; absent — the default.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Corner { get; set; }

    /// <summary>Format v32 (D088): «По строкам»; absent — off.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? PerLine { get; set; }
}

/// <summary>Format v7: an appearance / disappearance motion; its duration is the clip's fade.</summary>
internal sealed class TextMotionDto
{
    public TextMotionKind? Kind { get; set; }
    public TextMotionSide? Side { get; set; }
}

internal sealed class CropDto
{
    public double Left { get; set; }
    public double Top { get; set; }
    public double Right { get; set; }
    public double Bottom { get; set; }
}

internal sealed class EffectDto
{
    public Guid Id { get; set; }
    public string? EffectTypeId { get; set; }
    public string? DisplayName { get; set; }
    public bool IsEnabled { get; set; }
    public Dictionary<string, JsonElement>? Parameters { get; set; }
}

internal sealed class TransitionDto
{
    public Guid Id { get; set; }
    public string? TransitionTypeId { get; set; }
    public long DurationTicks { get; set; }

    /// <summary>Format v3 (D025): the clips left and right of the cut. v1 / v2 transitions had no anchor; they are
    /// dropped on load.</summary>
    public Guid LeftClipId { get; set; }
    public Guid RightClipId { get; set; }

    /// <summary>Format v8 (D044 §9): the side a push's incoming clip comes from — <c>fromRight</c>, <c>fromLeft</c>,
    /// <c>fromTop</c> or <c>fromBottom</c>; written for a push only, ignored in a file older than v8.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Direction { get; set; }
}

internal sealed class MarkerDto
{
    public Guid Id { get; set; }
    public long PositionTicks { get; set; }
    public string? Label { get; set; }
    public string? ColorHex { get; set; }
}

/// <summary>Autosave recovery file: the project exactly as it was at autosave time, plus
/// where it belongs and which process wrote it.</summary>
internal sealed class RecoveryFileDto
{
    public string? Format { get; set; }
    public int FormatVersion { get; set; }

    /// <summary>Folder of the project the recovery belongs to; null if it had never been saved.</summary>
    public string? ProjectFolderPath { get; set; }
    public DateTimeOffset AutosavedAt { get; set; }
    public int ProcessId { get; set; }
    public DateTimeOffset? ProcessStartTime { get; set; }
    public ProjectFileDto? Project { get; set; }
}

/// <summary>Format v20 (D061): a video clip's Follow — where the user picked the person (a source time in 100 ns ticks and a
/// point in normalized coordinates of the display-oriented frame; all three or none) and the smoothness.</summary>
internal sealed class FollowDto
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? TargetTicks { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? TargetX { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? TargetY { get; set; }

    /// <summary>«soft», «normal» or «fast».</summary>
    public string? Smoothness { get; set; }

    /// <summary>Format v21 (D061 amendment 1): the followed part's start / end in source time (100 ns ticks); absent — the
    /// clip's start / end.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? FromTicks { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? ToTicks { get; set; }

    /// <summary>Format v22 (D061 amendment 1): the followed parts, sorted, never overlapping (the members above are then not
    /// written).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<FollowPartDto>? Parts { get; set; }
}

/// <summary>Format v22: one followed part — its range in source time (absent: the clip's start / end) and its picked person
/// (all three or none).</summary>
internal sealed class FollowPartDto
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? FromTicks { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? ToTicks { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? TargetTicks { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? TargetX { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? TargetY { get; set; }

    /// <summary>Format v23: where the person stands in the frame, canvas pixels from its centre (absent: 0).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? OffsetX { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? OffsetY { get; set; }

    /// <summary>Format v24 (D063 §4): the part's framing keyframes (the offset and the scale); written only when it has some.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<KeyframeDto>? Keyframes { get; set; }

    /// <summary>Format v30 (D080): «Динамический масштаб» (written only when on) and the user's share of the frame's height
    /// (absent: automatic; kept while the scale is off, so turning it on again brings the user's share back).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? DynamicScale { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Zoom { get; set; }
}

/// <summary>Format v24 (D063): one transform keyframe — its id, its source time (100 ns ticks), its values and the easing of
/// its outgoing segment (absent: linear).</summary>
internal sealed class KeyframeDto
{
    public Guid Id { get; set; }
    public long TimeTicks { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public double Scale { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public KeyframeEasing? Easing { get; set; }

    /// <summary>Format v30 (D080 amendment 3): a followed part's keyframe with «Динамический масштаб» — its zoom (absent: static).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Zoom { get; set; }
}
