using System.Collections.Immutable;
using AiVideoEditor.Core.Color;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.Core.Motion;
using AiVideoEditor.Core.People;
using AiVideoEditor.Core.Playback;

namespace AiVideoEditor.Core.Highlights;

/// <summary>
/// D082 §3: the features of one video file — its <b>key frames only</b> (about one a second on a phone; the research measured them as
/// good as two frames a second for the people and 12 times cheaper) at <see cref="AnalysisLongSide"/> px with the asset's HDR rule,
/// the people model of D061 on each; and its sound (<see cref="SoundActivity"/>). A file without sound gets silence; a file whose
/// picture can't be decoded throws. Cancellable between frames.
/// </summary>
public sealed class HighlightAnalyzer(IVideoDecoder decoder, IAudioDecoder audio, IPeopleVision vision, Music.ISceneVision? scenes = null,
    Music.SceneCatalog? catalog = null)
{
    public const int AnalysisLongSide = 1024;

    /// <summary>A person counts from this detector score and this share of the frame's height (the research's filter: a person
    /// far in the background is no subject).</summary>
    public const float MinScore = 0.5f;
    public const double MinHeight = 0.08;

    /// <summary>D082 amendment 1: a climber is in the centre — the box's centre within this distance of the frame's middle (the
    /// middle half) — and not standing at the bottom edge (the box ends above <see cref="ClimbingMaxBottom"/> of the height).</summary>
    public const double ClimbingCentre = 0.25;
    public const double ClimbingMaxBottom = 0.95;

    /// <summary>A person who counts as climbing in the centre of the frame (the research's rule: 91 % of the owner's climbing).</summary>
    public static bool IsClimbingInCentre(NormalizedBox box) =>
        Math.Abs((box.X0 + box.X1) / 2 - 0.5) <= ClimbingCentre && box.Y1 <= ClimbingMaxBottom;

    /// <summary>The file: its path, start time (origin of source time), HDR rule, nominal rate and duration.</summary>
    public sealed record Source(string FilePath, MediaTime FileStart, HdrConversion? Hdr, FrameRate? NominalRate, MediaTime Duration);

    /// <summary>The features; <paramref name="progress"/> reports 0..1 (the picture 0..0.8, the sound 0.8..1).</summary>
    public async Task<HighlightFeatures> AnalyzeAsync(Source source, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        var seconds = HighlightFeatures.SecondsOf(source.Duration);
        SceneError = null;
        var (people, height, climbing, motion, sceneProbs) = await PeopleAsync(source, seconds, progress, cancellationToken);
        progress?.Report(0.8);
        var (level, flux) = await SoundAsync(source, seconds, cancellationToken);
        progress?.Report(1);
        return new HighlightFeatures(source.Duration, people, height, level.ToImmutableArray(), flux.ToImmutableArray(), vision.ModelId,
            climbing, motion, sceneProbs);
    }

    /// <summary>D086 amendment 7: why the scene model gave up on the file (its other features are whole, without scenes), or null.</summary>
    public Exception? SceneError { get; private set; }

    private Music.SceneCatalog Catalog => catalog ?? Music.SceneCatalog.Default;

    private async Task<(ImmutableArray<byte>, ImmutableArray<float>, ImmutableArray<byte>, ImmutableArray<float>, ImmutableArray<float>)> PeopleAsync(Source source, int seconds, IProgress<double>? progress,
        CancellationToken cancellationToken)
    {
        var count = new int?[seconds];
        var height = new float[seconds];
        var centre = new bool[seconds];
        var change = new float?[seconds];
        var scene = new float[seconds][];          // D086 amendment 1: the first key frame of each second
        (float[] Thumb, MediaTime Time)? previous = null;
        await using (var stream = await decoder.OpenAsync(new VideoDecodeRequest
        {
            FilePath = source.FilePath,
            Background = true,   // D084 §2 (A′): yields to the Preview
            StartTime = source.FileStart,
            FirstSamplePoint = new SourceSamplePoint(0, 1),
            NominalFrameRate = source.NominalRate,
            MaxWidth = AnalysisLongSide,
            MaxHeight = AnalysisLongSide,
            Hardware = HardwareDecoding.Auto,
            Hdr = source.Hdr,
            KeyframesOnly = true
        }, cancellationToken))
        {
            while (await stream.ReadFrameAsync(cancellationToken) is { } frame)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var time = CameraMotionMath.SourceTimeOf(frame.Timestamp, source.FileStart);
                var s = (int)Math.Floor(time.TotalSeconds);
                if (s < 0 || s >= seconds) continue;
                var thumb = FrameActivity.Thumb(frame);
                if (previous is { } last && time > last.Time)
                    change[s] = Math.Max(change[s] ?? 0, FrameActivity.Rate(last.Thumb, thumb, time - last.Time));
                previous = (thumb, time);
                if (scenes is not null && SceneError is null && scene[s] is null)
                {
                    try
                    {
                        scene[s] = Catalog.Probabilities(scenes.Embed(frame));
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        SceneError = ex;   // the highlights need no scenes
                    }
                }
                var found = vision.Detect(frame, cancellationToken)
                    .Where(p => p.Score >= MinScore && p.Box.Height >= MinHeight).ToList();
                count[s] = Math.Max(count[s] ?? 0, found.Count);
                if (found.Count > 0) height[s] = Math.Max(height[s], (float)found.Max(p => p.Box.Height));
                if (found.Any(p => IsClimbingInCentre(p.Box))) centre[s] = true;
                if (progress is not null && source.Duration > MediaTime.Zero)
                    progress.Report(0.8 * Math.Clamp(time.TotalSeconds / source.Duration.TotalSeconds, 0, 1));
            }
        }
        // A second without a key frame takes its nearest analysed neighbour's values (a later one on a tie).
        var people = new byte[seconds];
        var heights = new float[seconds];
        var climbing = new byte[seconds];
        var motion = new float[seconds];
        for (var s = 0; s < seconds; s++)
        {
            if (Nearest(change, s) is var m and >= 0) motion[s] = change[m]!.Value;
            var nearest = Nearest(count, s);
            if (nearest < 0) continue;
            people[s] = (byte)Math.Min(255, count[nearest]!.Value);
            heights[s] = height[nearest];
            climbing[s] = centre[nearest] ? (byte)1 : (byte)0;
        }
        var sceneValues = ImmutableArray<float>.Empty;
        if (scenes is not null && SceneError is null && scene.Any(p => p is not null))
        {
            var flat = new float[seconds * Catalog.Count];
            for (var s = 0; s < seconds; s++)
            {
                var nearest = NearestOf(scene, s);
                if (nearest >= 0) Array.Copy(scene[nearest], 0, flat, s * Catalog.Count, Catalog.Count);
            }
            sceneValues = flat.ToImmutableArray();
        }
        return (people.ToImmutableArray(), heights.ToImmutableArray(), climbing.ToImmutableArray(), motion.ToImmutableArray(),
            sceneValues.IsEmpty ? default : sceneValues);
    }

    private static int NearestOf(float[]?[] values, int at)
    {
        for (var d = 0; d < values.Length; d++)
        {
            if (at + d < values.Length && values[at + d] is not null) return at + d;
            if (at - d >= 0 && values[at - d] is not null) return at - d;
        }
        return -1;
    }

    private static int Nearest<T>(T?[] values, int at) where T : struct
    {
        for (var d = 0; d < values.Length; d++)
        {
            if (at + d < values.Length && values[at + d] is not null) return at + d;
            if (at - d >= 0 && values[at - d] is not null) return at - d;
        }
        return -1;
    }

    private async Task<(float[], float[])> SoundAsync(Source source, int seconds, CancellationToken cancellationToken)
    {
        var activity = new SoundActivity();
        IAudioSampleStream stream;
        try
        {
            stream = await audio.OpenAsync(new AudioDecodeRequest
            {
                FilePath = source.FilePath,
                Background = true,   // D084 §2 (A′): yields to the Preview
                StartTime = source.FileStart,
                SourcePosition = MediaTime.Zero,
                StrictEnd = true   // a decoder that dies midway fails the analysis (never a silent tail cached for good)
            }, cancellationToken);
        }
        catch (AudioDecodeException)
        {
            // No sound (or none decodable): the file's seconds are silent — the moments come from the picture alone.
            return activity.PerSecond(seconds);
        }
        await using (stream)
        {
            var buffer = new float[2 * 48_000];
            var skip = 0L;   // frames before source sample 0 (a stream starting early) are left out
            if (stream.FirstSampleIndex > 0)
            {
                var pad = new float[2 * stream.FirstSampleIndex];
                activity.Add(pad, 0, pad.Length);
            }
            else skip = -stream.FirstSampleIndex;
            int read;
            while ((read = await stream.ReadAsync(buffer, cancellationToken)) > 0)
            {
                var offset = 0;
                if (skip > 0)
                {
                    var drop = (int)Math.Min(skip, read / 2);
                    offset = 2 * drop;
                    skip -= drop;
                }
                activity.Add(buffer, offset, read - offset);
            }
        }
        return activity.PerSecond(seconds);
    }
}
