using System.Collections.Immutable;
using AiVideoEditor.Core.Color;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Composition;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Motion;
using AiVideoEditor.Core.Telemetry;

namespace AiVideoEditor.Core.Playback;

/// <summary>
/// Builds a <see cref="PlaybackSnapshot"/> from the live project. Must run on the thread that
/// owns the project model (the UI thread); the result is safe to share with any thread.
/// Rules (D010, D018, D022): every visible video track is a layer (hidden tracks contribute no
/// picture but still contribute audio); muted tracks contribute no audio; muted clips (video or
/// audio) are kept as silent spans (<see cref="AudioSpan.IsMuted"/>); spans carry the clip speed.
/// For composition (D018) picture spans carry their visual properties and source size, and text
/// clips become <see cref="TextSpan"/>s (they never produce a decoded picture). The export renders
/// the same snapshot (D023).
/// </summary>
public static class PlaybackSnapshotBuilder
{
    /// <param name="motion">The camera's motion per video clip (hold tracking), by clip id — derived from the video, not part
    /// of the project; null or a missing clip: its contours stay where they were marked, exactly as before.</param>
    /// <param name="heartRateDisplayOffset">D057 §3.8: the user's display offset of the heart rate (zero: none).</param>
    /// <param name="people">D061: the people analyses by asset (Follow, Occlusion); null or a missing asset — the clip keeps
    /// its own framing and its outlines are drawn over everything, exactly as before.</param>
    /// <param name="audioAnalyses">D064 §4–§5: the cleaned sounds ready so far and the speech found in the sources; null — every
    /// clip's original sound and no ducking.</param>
    /// <summary>D069 amendment 2: whether the file has <paramref name="extension"/> of timeline time (at the clip's speed, plus a
    /// frame of margin) before the clip's source start or after its source end; an unknown duration has nothing after.</summary>
    private static bool SourceCovers(MediaBackedClip clip, MediaAsset? asset, MediaTime extension, bool beforeStart, FrameRate rate)
    {
        if (clip is not VideoClip) return true;
        var speed = (double)clip.Speed.Numerator / clip.Speed.Denominator;
        var needed = (extension.Ticks + MediaTime.FromFrame(1, rate).Ticks) * speed;
        if (beforeStart) return clip.SourceIn.Ticks >= needed;
        return asset?.Metadata is { Duration: var duration } && duration > MediaTime.Zero && (duration - clip.SourceOut).Ticks >= needed;
    }

    public static PlaybackSnapshot Build(Project project, long version, IReadOnlyDictionary<RouteKey, CameraMotionTrack>? motion = null,
        MediaTime heartRateDisplayOffset = default, People.PeopleAnalyses? people = null, Audio.AudioAnalyses? audioAnalyses = null)
    {
        audioAnalyses ??= Audio.AudioAnalyses.None;
        // D064 §1 / §3: while any track is solo only the solo tracks sound; every span carries its track's and the master's volume.
        var anySolo = project.Timeline.VideoTracks.Concat(project.Timeline.AudioTracks).Any(t => t.IsSolo);
        bool Sounds(Track t) => !t.IsMuted && (!anySolo || t.IsSolo);
        var master = project.Timeline.MasterVolume;
        var spanTracks = new Dictionary<Guid, Guid>();   // clip → track, for the ducking
        var canvas = new FrameSize(project.Settings.FrameWidth, project.Settings.FrameHeight);
        var sequence = project.Timeline;
        var assets = project.MediaAssets.ToDictionary(a => a.Id);
        var used = new Dictionary<Guid, PlaybackAsset>();

        var layers = ImmutableArray.CreateBuilder<VideoLayer>();
        var audio = ImmutableArray.CreateBuilder<AudioSpan>();

        var videoTracks = sequence.VideoTracks
            .Select((track, index) => (track, index))
            .OrderByDescending(t => t.track.Order).ThenByDescending(t => t.index)
            .Select(t => t.track);

        var rate = project.Settings.FrameRate;
        // Phase 35.5: the training a heart-rate overlay reads (D049 §6) — only a usable one; resolved per video below.
        var training = project.Training is { IsUsable: true } usable ? usable : null;
        // D055 §4: the video clips a green route area may be anchored to (on any track).
        var videoClips = sequence.VideoTracks.SelectMany(t => t.Clips).OfType<VideoClip>().ToDictionary(c => c.Id);
        foreach (var track in videoTracks)
        {
            var spans = ImmutableArray.CreateBuilder<PictureSpan>();
            var texts = ImmutableArray.CreateBuilder<TextSpan>();
            var templates = ImmutableArray.CreateBuilder<TemplateSpan>();
            var dissolves = track.IsHidden ? ImmutableArray<DissolveZone>.Empty : Dissolves(track, rate);
            foreach (var clip in track.Clips.OrderBy(c => c.TimelineStart))
            {
                var (fadeIn, fadeOut) = Fades(clip, track, rate);
                if (clip is TextClip text)
                {
                    texts.Add(new TextSpan(text.Id, text.TimelineStart, text.TimelineEnd,
                        VisualProperties.Of(text)!.Value, TextProperties.Of(text)!.Value) { FadeInFrames = fadeIn, FadeOutFrames = fadeOut });
                    continue;
                }
                if (clip is TemplateClip template)
                {
                    // D045: a template draws over what is below its track; it has no sound and decodes nothing.
                    templates.Add(new TemplateSpan(template.Id, template.TimelineStart, template.TimelineEnd, template.Kind,
                        TemplateProperties.Of(template)!.Value, template.CounterStart)
                    {
                        FadeInFrames = fadeIn, FadeOutFrames = fadeOut,
                        // D055 §4: a green route area shows its anchored clip's heart rate while there is a training.
                        HeartRate = template is { Kind: TemplateKind.Boulder, ShowHeartRate: true, AnchorClipId: { } anchorId } &&
                                    project.Training is not null && videoClips.TryGetValue(anchorId, out var anchor)
                            ? new TemplateHeartRate(anchor.Id, anchor.MediaAssetId, anchor.TimelineStart, anchor.SourceIn, anchor.Speed,
                                assets.TryGetValue(anchor.MediaAssetId, out var anchorAsset) ? HeartRateOf(training, anchorAsset, heartRateDisplayOffset) : null)
                            : null,
                        // D073: «Итоги»'s rows from the routes before it (Preview = export: computed once, here).
                        Summary = template.Kind == TemplateKind.Summary
                            ? Composition.SummaryBoard.Of(sequence, template.TimelineStart, rate,
                                assetId => assets.TryGetValue(assetId, out var summaryAsset) ? HeartRateOf(training, summaryAsset, heartRateDisplayOffset) : null)
                            : null
                    });
                    continue;
                }
                if (clip is not MediaBackedClip media)
                    continue;

                assets.TryGetValue(media.MediaAssetId, out var asset);
                var (status, reason) = PictureStatus(media, asset);
                Remember(asset, used);
                if (!track.IsHidden)
                    spans.Add(new PictureSpan(clip.Id, media.MediaAssetId, status, clip.TimelineStart, clip.TimelineEnd, media.SourceIn, reason)
                    {
                        Visual = VisualProperties.Of(media) ?? VisualProperties.Default,
                        Background = media is VideoClip { Background: var background } ? background : ClipBackground.Black,
                        Color = media is VideoClip { Color: var color } ? color : Core.Color.ColorCorrection.Neutral,   // D069 §7
                        // D063: the clip's transform keyframes, evaluated per frame (the Preview and the export alike).
                        Keyframes = (media as VideoClip)?.Keyframes,
                        Speed = media.Speed,
                        // The decoder delivers display-oriented frames (automatic rotation), so the
                        // composition works with the display size, never the coded one.
                        SourceSize = DisplaySize(asset?.Metadata),
                        FadeInFrames = fadeIn,
                        FadeOutFrames = fadeOut,
                        // Only Dissolve and Push show the clips past the cut, from their handles (D044 §3).
                        ExtendedStart = dissolves.FirstOrDefault(z => z.RightClipId == clip.Id && z.ExtendsPictures)?.Start,
                        ExtendedEnd = dissolves.FirstOrDefault(z => z.LeftClipId == clip.Id && z.ExtendsPictures)?.End,
                        // D069 amendment 2: an extension the source cannot fill holds the clip's edge frame.
                        HoldsFirstFrame = dissolves.FirstOrDefault(z => z.RightClipId == clip.Id && z.ExtendsPictures) is { } before &&
                                          !SourceCovers(media, asset, clip.TimelineStart - before.Start, beforeStart: true, project.Settings.FrameRate),
                        HoldsLastFrame = dissolves.FirstOrDefault(z => z.LeftClipId == clip.Id && z.ExtendsPictures) is { } after &&
                                         !SourceCovers(media, asset, after.End - clip.TimelineEnd, beforeStart: false, project.Settings.FrameRate),
                        // D053: one outline per route with holds, each with its own animation and camera-motion track.
                        Outlines = media is VideoClip routed
                            ? routed.Routes.Select(route => WithMotion(HoldOutline.Of(route, clip.TimelineStart, media.SourceIn, media.Speed, rate),
                                    new RouteKey(clip.Id, route.Id), asset, motion))
                                .OfType<HoldOutline>().ToImmutableArray()
                            : ImmutableArray<HoldOutline>.Empty,
                        HeartRate = media is VideoClip && status == SpanStatus.Video ? HeartRateOf(training, asset!, heartRateDisplayOffset) : null,
                        SourceStartTime = asset?.Metadata?.StartTime ?? MediaTime.Zero,
                        Follow = FollowOf(media, asset, people, canvas),
                        PeopleMasks = media is VideoClip { HidesOutlinesBehindPeople: true } && people is not null &&
                                      people.Masks.TryGetValue(media.MediaAssetId, out var masks) ? masks : null
                    });

                // An unlinked video clip's sound is its audio clip's (D032 R10).
                if (media is VideoClip { IsAudioDetached: false } video && Sounds(track) && !AudioProperties.IsSilencedBySpeed(video) && asset?.Metadata?.AudioCodec is not null)
                {
                    var (audioStatus, audioReason) = AudioStatus(media, asset);
                    var frames = TransitionRules.ClipFrames(clip, rate);
                    audio.Add(new AudioSpan(clip.Id, media.MediaAssetId, audioStatus, clip.TimelineStart, clip.TimelineEnd,
                        media.SourceIn, video.Volume, audioReason, video.IsMuted)
                    {
                        Speed = media.Speed, FadeInFrames = fadeIn, FadeOutFrames = fadeOut,
                        TrackGain = track.Volume * master, Volumes = video.Volumes, Cleanup = video.Cleanup,
                        CleanedSource = CleanedSourceOf(video.MediaAssetId, video.Cleanup, audioAnalyses),
                        SoundFadeInFrames = Math.Clamp(TransitionRules.Frames(video.SoundFadeIn, rate), 0, frames),
                        SoundFadeOutFrames = Math.Clamp(TransitionRules.Frames(video.SoundFadeOut, rate), 0, frames)
                    });
                    spanTracks[clip.Id] = track.Id;
                }
            }
            if (!track.IsHidden)
                layers.Add(new VideoLayer(track.Id, spans.ToImmutable())
                {
                    Texts = texts.ToImmutable(), Templates = templates.ToImmutable(), Dissolves = dissolves
                });
        }

        foreach (var track in sequence.AudioTracks)
        {
            if (!Sounds(track)) continue;
            var crossfades = Dissolves(track, rate);   // the same zones on an audio track: crossfades (D032 R9)
            foreach (var clip in track.Clips.OfType<AudioClip>().Where(c => !AudioProperties.IsSilencedBySpeed(c)).OrderBy(c => c.TimelineStart))
            {
                assets.TryGetValue(clip.MediaAssetId, out var asset);
                Remember(asset, used);
                var (status, reason) = AudioStatus(clip, asset);
                var (fadeIn, fadeOut) = Fades(clip, track, rate);
                audio.Add(new AudioSpan(clip.Id, clip.MediaAssetId, status, clip.TimelineStart, clip.TimelineEnd, clip.SourceIn, clip.Volume, reason, clip.IsMuted)
                {
                    Speed = clip.Speed, FadeInFrames = fadeIn, FadeOutFrames = fadeOut,
                    CrossfadeIn = crossfades.FirstOrDefault(z => z.RightClipId == clip.Id) is { } zoneIn ? new CrossfadeZone(zoneIn.Start, zoneIn.End) : null,
                    CrossfadeOut = crossfades.FirstOrDefault(z => z.LeftClipId == clip.Id) is { } zoneOut ? new CrossfadeZone(zoneOut.Start, zoneOut.End) : null,
                    TrackGain = track.Volume * master, Volumes = clip.Volumes, Cleanup = clip.Cleanup,
                    CleanedSource = CleanedSourceOf(clip.MediaAssetId, clip.Cleanup, audioAnalyses)
                });
                spanTracks[clip.Id] = track.Id;
            }
        }

        // D064 §4: the ducked tracks' spans get the curve of the speech found on their speech track.
        foreach (var track in sequence.VideoTracks.Concat(sequence.AudioTracks))
        {
            if (track.Ducking is not { } ducking || FindTrack(sequence, ducking.SpeechTrackId) is not { } speechTrack) continue;
            var curve = DuckingCurveOf(speechTrack, ducking, audioAnalyses.Speech);
            if (curve.IsEmpty) continue;
            for (var i = 0; i < audio.Count; i++)
                if (spanTracks.TryGetValue(audio[i].ClipId, out var owner) && owner == track.Id)
                    audio[i] = audio[i] with { Ducking = curve };
        }

        return new PlaybackSnapshot(version, project.Settings.FrameRate, sequence.Duration(),
            layers.ToImmutable(), audio.ToImmutable(), used.ToImmutableDictionary(),
            new FrameSize(project.Settings.FrameWidth, project.Settings.FrameHeight));
    }

    /// <summary>
    /// The Source viewer's snapshot (D031 SQ2): one video or audio asset from its start, <paramref name="frames"/> whole
    /// frames of <paramref name="rate"/>, at 1× — built by <see cref="Build"/> from a transient one-clip project, so the
    /// source plays by exactly the timeline's rules (D009 frame selection, D013 sound). The canvas is the asset's display
    /// size, <paramref name="fallbackCanvas"/> for audio or an unknown size. Nothing here touches the user's project.
    /// </summary>
    public static PlaybackSnapshot BuildSource(MediaAsset asset, FrameRate rate, long frames, FrameSize fallbackCanvas, long version)
    {
        var canvas = asset.Kind == MediaKind.Video && DisplaySize(asset.Metadata) is { } size ? size : fallbackCanvas;
        var source = new Project
        {
            Settings = new ProjectSettings { FrameRate = rate, IsFrameRateLocked = true, FrameWidth = canvas.Width, FrameHeight = canvas.Height }
        };
        source.MediaAssets.Add(asset);

        var audioOnly = asset.Kind == MediaKind.Audio;
        var track = new Track { Type = audioOnly ? TrackType.Audio : TrackType.Video, Name = "Source" };
        MediaBackedClip clip = audioOnly ? new AudioClip { MediaAssetId = asset.Id } : new VideoClip { MediaAssetId = asset.Id };
        clip.TimelineStart = MediaTime.Zero;
        clip.Duration = MediaTime.FromFrame(Math.Max(0, frames), rate);
        clip.SourceIn = MediaTime.Zero;
        clip.SourceOut = clip.Duration;
        track.Clips.Add(clip);
        (audioOnly ? source.Timeline.AudioTracks : source.Timeline.VideoTracks).Add(track);

        return Build(source, version);
    }

    /// <summary>
    /// Everything about one asset that <see cref="Build"/> depends on. Two captures that are equal
    /// for every asset the timeline uses produce the same snapshot, so a media change that leaves
    /// them equal (e.g. an unused asset finished analysis) needs no rebuild.
    /// </summary>
    public readonly record struct AssetState(
        bool InProject, string? FilePath, MediaKind Kind, bool IsMissing, bool HasMetadata, bool HasAudio,
        MediaTime StartTime, FrameRate? NominalFrameRate, FrameSize? DisplaySize = null, HdrConversion? Hdr = null);

    /// <summary>The picture size composition uses: the display size of the metadata, or null when
    /// it is unknown (then the renderer lays the picture out from the decoded frame, D018).</summary>
    public static FrameSize? DisplaySize(MediaMetadata? metadata) =>
        metadata is { DisplayWidth: > 0 and var w, DisplayHeight: > 0 and var h } ? new FrameSize(w, h) : null;

    /// <summary>States of the assets referenced by media-backed clips on any track (hidden
    /// tracks included — their clips still contribute audio).</summary>
    public static ImmutableDictionary<Guid, AssetState> CaptureAssetStates(Project project)
    {
        var assets = project.MediaAssets.ToDictionary(a => a.Id);
        var states = ImmutableDictionary.CreateBuilder<Guid, AssetState>();
        foreach (var clip in project.Timeline.VideoTracks.Concat(project.Timeline.AudioTracks)
                     .SelectMany(t => t.Clips).OfType<MediaBackedClip>())
        {
            if (states.ContainsKey(clip.MediaAssetId)) continue;
            states[clip.MediaAssetId] = assets.TryGetValue(clip.MediaAssetId, out var a)
                ? new AssetState(true, a.FilePath, a.Kind, a.IsMissing, a.Metadata is not null, a.Metadata?.AudioCodec is not null,
                    a.Metadata?.StartTime ?? MediaTime.Zero, SourceFrameSelector.NominalRate(a.Metadata), DisplaySize(a.Metadata),
                    HdrColor.Classify(a.Kind, a.Metadata).Conversion)
                : new AssetState(false, null, default, false, false, false, MediaTime.Zero, null);
        }
        return states.ToImmutable();
    }

    /// <summary>True when the two captures differ for any asset.</summary>
    public static bool AssetStatesDiffer(ImmutableDictionary<Guid, AssetState> a, ImmutableDictionary<Guid, AssetState> b) =>
        a.Count != b.Count || a.Any(pair => !b.TryGetValue(pair.Key, out var other) || other != pair.Value);

    /// <summary>The track's dissolve zones (D025 §3) in timeline order: <c>[c − ⌊F/2⌋, c + ⌈F/2⌉)</c> frames around each
    /// cut <c>c</c>. A transition that doesn't sit on a cut of two clips of the track (never so after validation) is
    /// left out rather than drawn wrongly.</summary>
    private static ImmutableArray<DissolveZone> Dissolves(Track track, FrameRate rate)
    {
        if (track.Transitions.Count == 0) return ImmutableArray<DissolveZone>.Empty;
        var zones = new List<DissolveZone>();
        foreach (var transition in track.Transitions)
        {
            var left = track.Clips.FirstOrDefault(c => c.Id == transition.LeftClipId);
            var right = track.Clips.FirstOrDefault(c => c.Id == transition.RightClipId);
            var frames = TransitionRules.Frames(transition.Duration, rate);
            if (left is null || right is null || left.TimelineEnd != right.TimelineStart || frames < TransitionRules.MinFrames)
                continue;
            var (beforeCut, afterCut) = TransitionRules.Zone(frames);
            var cut = right.TimelineStart.ToFrameFloor(rate);
            zones.Add(new DissolveZone(left.Id, right.Id, MediaTime.FromFrame(cut - beforeCut, rate), right.TimelineStart,
                MediaTime.FromFrame(cut + afterCut, rate), frames)
            {
                TypeId = transition.TransitionTypeId, Direction = transition.Direction
            });
        }
        return zones.OrderBy(z => z.Start).ToImmutableArray();
    }

    /// <summary>D064 §5: the cleaned sound of <paramref name="assetId"/> with <paramref name="cleanup"/> when it is ready (and the
    /// Preview is not comparing with the original sound); null — the source's own sound.</summary>
    private static PlaybackAsset? CleanedSourceOf(Guid assetId, Audio.AudioCleanup? cleanup, Audio.AudioAnalyses analyses) =>
        !analyses.OriginalSound && Audio.AudioCleanup.Normalize(cleanup) is { } on && analyses.Cleaned.Files.TryGetValue((assetId, on), out var file)
            ? new PlaybackAsset(assetId, file, MediaKind.Audio, MediaTime.Zero, null)
            : null;

    private static Track? FindTrack(Sequence sequence, Guid id) =>
        sequence.VideoTracks.Concat(sequence.AudioTracks).FirstOrDefault(t => t.Id == id);

    /// <summary>
    /// D064 §4: the ducking curve from the speech of <paramref name="speechTrack"/>'s clips — every clip with sound that is not
    /// muted itself (the track's own mute and solo don't matter: they change what is heard, not where the speech is), its source's
    /// speech (of its cleaned sound when it has a clean-up) mapped to the timeline by the clip's placement and cut to the clip.
    /// </summary>
    public static Audio.DuckingCurve DuckingCurveOf(Track speechTrack, Audio.DuckingSettings ducking, Audio.SpeechAnalyses speech)
    {
        var intervals = new List<(long Start, long End)>();
        foreach (var clip in speechTrack.Clips.OfType<MediaBackedClip>())
        {
            if (clip is VideoClip { IsAudioDetached: true } || AudioProperties.IsSilencedBySpeed(clip) || AudioProperties.Of(clip) is not { IsMuted: false } sound) continue;
            var key = (clip.MediaAssetId, Audio.AudioCleanup.Normalize(sound.Cleanup) ?? Audio.AudioCleanup.None);
            if (!speech.ByAsset.TryGetValue(key, out var activity)) continue;
            var placement = AudioPlacement.Of(clip.TimelineStart, clip.TimelineEnd, clip.SourceIn, clip.Speed);
            foreach (var (start, end) in activity.Intervals(ducking.SpeechThreshold))
            {
                var a = Math.Max(placement.FirstSample, placement.TimelineSampleOfStream(start));
                var b = Math.Min(placement.EndSample, placement.TimelineSampleOfStream(end));
                if (b > a) intervals.Add((a, b));
            }
        }
        return new Audio.DuckingCurve(intervals, ducking.DepthDb,
            (long)ducking.AttackMs * AudioFormat.SampleRate / 1000, (long)ducking.ReleaseMs * AudioFormat.SampleRate / 1000);
    }

    /// <summary>The clip's effective fades in frames (D025 §2): clamped to the clip; none on an edge that has a
    /// dissolve (PO-8) — the same for its picture and its sound.</summary>
    private static (long In, long Out) Fades(Clip clip, Track track, FrameRate rate)
    {
        if (clip.FadeIn == MediaTime.Zero && clip.FadeOut == MediaTime.Zero) return (0, 0);
        var dissolveIn = track.Transitions.Any(t => t.RightClipId == clip.Id);
        var dissolveOut = track.Transitions.Any(t => t.LeftClipId == clip.Id);
        return FadeRule.EffectiveFrames(clip, rate, dissolveIn, dissolveOut);
    }

    /// <summary>The heart rate of a video's pictures (D055 §1): the usable training and the time of the video file
    /// (<see cref="FitRouteBinding.FileTimeOf"/> — its tag, else its name; never the recording zero <c>Z</c>); null without
    /// either.</summary>
    private static HeartRateBinding? HeartRateOf(TrainingReference? training, MediaAsset asset, MediaTime displayOffset) =>
        training?.Workout is { } workout && FitRouteBinding.FileTimeOf(asset, workout) is { Zero: var start }
            ? new HeartRateBinding(workout, start, training.ClockCorrection) { DisplayOffset = displayOffset }
            : null;

    /// <summary>D061: the camera path of a video clip with Follow, its video's people known and its source size known; null
    /// otherwise (or while Follow cannot move the picture).</summary>
    private static People.FollowFraming? FollowOf(MediaBackedClip clip, MediaAsset? asset, People.PeopleAnalyses? people, FrameSize canvas) =>
        clip is VideoClip { Follow: { } follow } video && people is not null && people.Tracks.TryGetValue(clip.MediaAssetId, out var tracks) &&
        DisplaySize(asset?.Metadata) is { } source
            ? People.FollowResolution.For(video, follow, tracks, canvas, source).Framing
            : null;

    private static HoldOutline? WithMotion(HoldOutline? outline, RouteKey key, MediaAsset? asset, IReadOnlyDictionary<RouteKey, CameraMotionTrack>? motion) =>
        outline is not null && motion is not null && motion.TryGetValue(key, out var track)
            ? outline with { Motion = track, SourceStartTime = asset?.Metadata?.StartTime ?? MediaTime.Zero }
            : outline;

    private static (SpanStatus, string?) PictureStatus(MediaBackedClip clip, MediaAsset? asset)
    {
        if (Unavailable(asset) is { } offline) return (SpanStatus.Offline, offline);
        return (clip, asset!.Kind) switch
        {
            (VideoClip, MediaKind.Video) when asset.Metadata is null => (SpanStatus.Offline, "Media information is not available."),
            (VideoClip, MediaKind.Video) => (SpanStatus.Video, null),
            (ImageClip, MediaKind.Image) => (SpanStatus.StillImage, null),
            _ => (SpanStatus.Unsupported, $"A {clip.GetType().Name} cannot play {asset.Kind} media.")
        };
    }

    private static (SpanStatus, string?) AudioStatus(MediaBackedClip clip, MediaAsset? asset)
    {
        if (Unavailable(asset) is { } offline) return (SpanStatus.Offline, offline);
        if (asset!.Metadata is null) return (SpanStatus.Offline, "Media information is not available.");
        return asset.Kind is MediaKind.Audio or MediaKind.Video
            ? (SpanStatus.Audio, null)
            : (SpanStatus.Unsupported, $"{asset.Kind} media has no audio.");
    }

    private static string? Unavailable(MediaAsset? asset) =>
        asset is null ? "The media is not in the project."
        : asset.IsMissing ? "The media file is missing."
        : null;

    private static void Remember(MediaAsset? asset, Dictionary<Guid, PlaybackAsset> used)
    {
        if (asset is null || used.ContainsKey(asset.Id)) return;
        used[asset.Id] = new PlaybackAsset(asset.Id, asset.FilePath, asset.Kind,
            asset.Metadata?.StartTime ?? MediaTime.Zero, SourceFrameSelector.NominalRate(asset.Metadata))
        {
            Hdr = HdrColor.Classify(asset.Kind, asset.Metadata).Conversion
        };
    }
}
