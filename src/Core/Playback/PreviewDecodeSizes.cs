using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Composition;

namespace AiVideoEditor.Core.Playback;

/// <summary>
/// D081 §3: the size the Preview decodes each video at — no larger than it is shown in the Preview's area. A 4K source shown a
/// third of its size in the window was decoded, converted (the HDR graph of D033 ≈ 200 ms of CPU per 4K frame), colour-corrected
/// and uploaded at 4K, and only the graphics card shrank it; decoded at the shown size it costs a fraction (measured 85 / 54 / 35
/// ms at 2560 / 1920 / 1280 px). The draw plan does not depend on the decoded size (D077 §2), so only the resampling changes.
/// <para>
/// The rule: the view's scale (device pixels per canvas pixel, the canvas letterboxed into the area) times a clip's largest
/// canvas pixels per source pixel over its span (its transform keyframes and samples of its span, a Follow camera's framing at
/// those times — <see cref="CompositionMath.Layout"/>'s transform, its largest singular value), the largest over the asset's
/// clips, rounded up to an eighth of the source, at least an eighth; at 0.95 or more the source's own size.
/// </para>
/// </summary>
public static class PreviewDecodeSizes
{
    /// <summary>The bound's step: an eighth of the source (a small change of the window or of a scale reopens nothing).</summary>
    public const int Steps = 8;

    /// <summary>D085 §7: while playing an HDR video is decoded no larger than this box (a 4K source at half its size, a 1080p one
    /// as it is).</summary>
    public static readonly FrameSize PlayingHdrBox = new(1920, 1080);

    /// <summary>The largest scale at which <paramref name="source"/> fits <see cref="PlayingHdrBox"/> (either orientation); 1 when it
    /// does already.</summary>
    public static double PlayingHdrScale(FrameSize source) =>
        Math.Min(1.0, Math.Min((double)PlayingHdrBox.Width / Math.Max(source.Width, source.Height),
            (double)PlayingHdrBox.Height / Math.Min(source.Width, source.Height)));

    /// <summary>At least this share of the source is decoded saved to be worth its own resampling (as D077's export).</summary>
    public const double MinimumReduction = 0.95;

    /// <summary>A span is sampled at most this many times (besides its keyframes) — every <see cref="MaxSampleGap"/> up to two
    /// minutes, sparser beyond (the eighths' rounding covers a short peak of a Follow zoom between two samples) …</summary>
    public const int MaxSamples = 240;

    /// <summary>… and every this long where the span is short enough.</summary>
    public static readonly MediaTime MaxSampleGap = new(TimeSpan.TicksPerSecond / 2);

    /// <summary>
    /// The view's scale: device pixels per canvas pixel of a Preview area of <paramref name="width"/> × <paramref name="height"/>
    /// units at <paramref name="renderScaling"/>, the canvas letterboxed into it; null when anything is unknown.
    /// </summary>
    public static double? ViewScale(double width, double height, double renderScaling, FrameSize canvas)
    {
        if (!(width > 0) || !(height > 0) || !(renderScaling > 0) || !canvas.IsValid) return null;
        return Math.Min(width / canvas.Width, height / canvas.Height) * renderScaling;
    }

    /// <summary>
    /// The decode bound per video asset of <paramref name="snapshot"/> shown at <paramref name="viewScale"/>: the asset's
    /// display size reduced to what its clips need (an asset none of whose clips has a known source size is left out — the
    /// caller keeps its own bound).
    /// </summary>
    /// <param name="playing">D081 §5: while playing, a Follow camera's framing (its crop camera, its dynamic and keyframed
    /// scale) is not counted — the clip's own transform is; on pause it is (the shown frame sharp).</param>
    public static IReadOnlyDictionary<Guid, FrameSize> For(PlaybackSnapshot snapshot, double viewScale, bool playing = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var needed = new Dictionary<Guid, (FrameSize Source, double Scale)>();
        if (!(viewScale > 0) || !double.IsFinite(viewScale)) return new Dictionary<Guid, FrameSize>();
        foreach (var layer in snapshot.VideoLayers)
            foreach (var span in layer.Spans)
            {
                if (span.Status != SpanStatus.Video || span.SourceSize is not { IsValid: true } source) continue;
                var scale = viewScale * LargestClipScale(span, snapshot.Canvas, snapshot.FrameRate, playing);
                needed[span.AssetId] = (source, Math.Max(needed.TryGetValue(span.AssetId, out var seen) ? seen.Scale : 0, scale));
            }

        var bounds = new Dictionary<Guid, FrameSize>();
        foreach (var (asset, (source, scale)) in needed)
        {
            // D085 §7: while playing an HDR video is decoded no larger than 1920 × 1080 — its HDR graph (zscale + lut3d) keeps
            // up there (4K HLG → 1920 × 1080: ≈ 217 fps on the processor; at 3360 × 1890, a clip zoomed ×2.24, only 56 — playing
            // stood on a still frame). Sharp on pause, as Follow's zoom (D081 §5).
            var limited = playing && snapshot.Assets.TryGetValue(asset, out var a) && a.Hdr is not null ? Math.Min(scale, PlayingHdrScale(source)) : scale;
            bounds[asset] = Bound(source, limited);
        }
        return bounds;
    }

    /// <summary><paramref name="source"/> at <paramref name="scale"/> (device pixels per source pixel), rounded up to an eighth,
    /// at least an eighth; the source itself at <see cref="MinimumReduction"/> or more (or an unusable scale).</summary>
    public static FrameSize Bound(FrameSize source, double scale)
    {
        if (!double.IsFinite(scale) || scale <= 0) return source;
        var step = Math.Max(1, Math.Ceiling(scale * Steps));
        var share = step / Steps;
        if (share >= MinimumReduction || scale >= MinimumReduction) return source;
        return new FrameSize(Math.Max(2, (int)Math.Ceiling(source.Width * share)), Math.Max(2, (int)Math.Ceiling(source.Height * share)));
    }

    /// <summary>The largest canvas pixels per source pixel <paramref name="span"/>'s picture is drawn at over its shown span.</summary>
    /// <param name="withoutFollow">The clip's own transform even under a Follow camera (D081 §5, while playing).</param>
    public static double LargestClipScale(PictureSpan span, FrameSize canvas, FrameRate rate, bool withoutFollow = false)
    {
        if (span.SourceSize is not { IsValid: true } source || !canvas.IsValid) return 1;
        var first = span.ShownStart.ToFrameCeiling(rate);
        var last = Math.Max(first, span.ShownEnd.ToFrameCeiling(rate) - 1);
        var largest = 0.0;

        // The samples: the span's frames, evenly, at most MaxSamples, at least every MaxSampleGap.
        var gapFrames = Math.Max(1, MaxSampleGap.ToFrameFloor(rate));
        var count = Math.Clamp((last - first) / gapFrames + 2, 2, MaxSamples);
        var sourceFrom = SourceTime(span, first, rate);
        var sourceTo = SourceTime(span, last, rate);
        for (var i = 0; i < count; i++)
        {
            var frame = first + (long)Math.Round((last - first) * (double)i / (count - 1));
            largest = Math.Max(largest, ScaleOf(span, canvas, source, SourceTime(span, frame, rate), withoutFollow));
        }

        // The keyframes inside the span (a linear or eased transform is largest at a key).
        var (low, high) = sourceFrom <= sourceTo ? (sourceFrom, sourceTo) : (sourceTo, sourceFrom);
        foreach (var keys in new[] { span.Keyframes, span.Follow?.ClipKeyframes })
            if (keys is not null)
                foreach (var key in keys.Keys)
                    if (key.Time >= low && key.Time <= high) largest = Math.Max(largest, ScaleOf(span, canvas, source, key.Time, withoutFollow));
        if (span.Follow is { } follow && !withoutFollow)
            foreach (var part in follow.Parts)
                if (part.Keyframes is { } partKeys)
                    foreach (var key in partKeys.Keys)
                        if (key.Time >= low && key.Time <= high) largest = Math.Max(largest, ScaleOf(span, canvas, source, key.Time, false));
        return largest > 0 ? largest : double.PositiveInfinity;
    }

    private static MediaTime SourceTime(PictureSpan span, long frame, FrameRate rate) =>
        HoldAnimationRule.SourceTimeAt(span.TimelineStart, span.SourceIn, span.Speed, span.SourceFrameOf(frame, rate), rate);

    private static double ScaleOf(PictureSpan span, FrameSize canvas, FrameSize source, MediaTime sourceTime, bool withoutFollow)
    {
        var visual = span.Follow is { } follow ? withoutFollow ? follow.OwnAt(sourceTime) : follow.At(sourceTime)
            : span.Keyframes is null ? span.Visual : TransformKeyframes.Apply(span.Visual, span.Keyframes, sourceTime);
        try
        {
            return LargestScale(CompositionMath.Layout(canvas, source, visual).Transform);
        }
        catch (ArgumentException)
        {
            return double.PositiveInfinity;   // a picture the layout refuses: decoded at the source's own size (Bound)
        }
    }

    /// <summary>The largest factor <paramref name="t"/> stretches a length by (its largest singular value).</summary>
    public static double LargestScale(Affine2D t)
    {
        var s = t.A * t.A + t.B * t.B + t.C * t.C + t.D * t.D;
        var det = t.A * t.D - t.B * t.C;
        return Math.Sqrt((s + Math.Sqrt(Math.Max(0, s * s - 4 * det * det))) / 2);
    }
}
