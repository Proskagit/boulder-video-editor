using System.Collections.Immutable;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Composition;
using AiVideoEditor.Core.Entities;

namespace AiVideoEditor.Core.People;

/// <summary>
/// D080 §3: a followed part's dynamic scale — the picture's <see cref="VisualProperties.Scale"/> per analysed frame of the
/// trajectory, at <see cref="Zoom"/> over the starting frame on average (amendment 1). <see cref="At"/> interpolates linearly between
/// the analysed frames (values never below the fill stay above it between them), holding the first / last value outside them.
/// Immutable, read from any thread (the export's parallel rasterizers).
/// </summary>
public sealed record FollowZoomCurve(ImmutableArray<MediaTime> Times, ImmutableArray<double> Scales, double Zoom, bool IsAuto)
{
    public double At(MediaTime time)
    {
        if (time <= Times[0]) return Scales[0];
        if (time >= Times[^1]) return Scales[^1];
        int lo = 0, hi = Times.Length - 1;
        while (hi - lo > 1)
        {
            var mid = (lo + hi) / 2;
            if (Times[mid] <= time) lo = mid; else hi = mid;
        }
        var span = (Times[hi] - Times[lo]).Ticks;
        var f = span > 0 ? (time - Times[lo]).Ticks / (double)span : 0;
        return Scales[lo] + (Scales[hi] - Scales[lo]) * f;
    }
}

/// <summary>
/// D080 §3, amendment 1 (the owner) — Follow keeps the climber at a scale. Pure:
/// <list type="number">
/// <item><b>The climber's height</b> on the canvas at scale 1 per analysed frame (his box through the clip's own D018 geometry,
/// any quarter turn); a loss is filled like the camera's anchor (<see cref="Cleaned"/>), then a running median over
/// <see cref="MedianWindow"/> takes out the pose (arms up, a leg out, a crouch).</item>
/// <item><b>The zoom</b> «Масштаб, %» (<see cref="FollowPart.Zoom"/>, the owner's amendment 1): how much the part crops the
/// starting frame — 100 % is the starting frame (the clip's own scale at the part's start, at least «Заполнить»), 120 % a
/// fifth closer. It is the zoom on average over the part: around it the scale follows the climber's height — closer while he
/// is small (far, high on the wall), back while he is big — by <see cref="Compensation"/> of the change in his height only, so
/// the camera does not pump with every crouch.</item>
/// <item><b>Limits</b>: never below «Заполнить» (no black borders), never above <see cref="ClipPropertyLimits.MaxScale"/> —
/// clamped before the smoothing.</item>
/// <item><b>Smoothing</b>: a Gaussian over the logarithm of the scale, <see cref="SmoothingFactor"/> times the Follow camera's
/// σ («Плавность») — slow against the whole climb; a weighted mean of clamped values stays clamped.</item>
/// </list>
/// The automatic default is <see cref="AutoZoom"/> (always a visible zoom over the starting frame).
/// </summary>
public static class FollowZoom
{
    /// <summary>The owner (Q2, amendment 1): the default zoom — always a little closer than the starting frame.</summary>
    public const double AutoZoom = 1.2;

    /// <summary>The user's zoom's limits (100 % — the starting frame).</summary>
    public const double MinZoom = 1.0;
    public const double MaxZoom = 3.0;

    /// <summary>Amendment 1 (the owner: «too strong, like a wheel turned back and forth»): the share of the change in the
    /// climber's height the scale compensates.</summary>
    public const double Compensation = 0.6;

    /// <summary>Amendment 1: the scale's smoothing against the camera's (Normal: σ 2 s instead of 0.5 s).</summary>
    public const double SmoothingFactor = 4;

    public static readonly MediaTime MedianWindow = MediaTime.FromSeconds(3);

    /// <summary>The dynamic scale of a part <c>[from, to]</c>; null when the climber is never seen. <paramref name="baseScale"/>:
    /// the clip's own scale at the part's start; <paramref name="zoom"/>: the user's zoom over the starting frame, null —
    /// automatic. <paramref name="floor"/>: the lowest value (null — «Заполнить»; the crop camera's zoom: 1).</summary>
    public static FollowZoomCurve? Solve(FollowTrajectory trajectory, MediaTime from, MediaTime to, FrameSize canvas, FrameSize source,
        VisualProperties visual, double baseScale, double? zoom, FollowSmoothness smoothness, double? floor = null)
    {
        var points = trajectory.Points;
        if (points.IsDefaultOrEmpty || !points.Any(p => p.IsSeen && p.Box is not null)) return null;
        var heights = Cleaned(points, Heights(points, canvas, source, visual));
        if (heights is null) return null;
        var times = points.Select(p => p.Time).ToImmutableArray();

        var fill = floor ?? CompositionMath.FillScale(canvas, source, visual);
        var start = Math.Max(baseScale, fill);
        var isAuto = zoom is null;
        var used = Math.Clamp(zoom ?? AutoZoom, MinZoom, MaxZoom);
        // The climber's mean (log) height over the part: there the scale is the asked zoom of the starting frame.
        var inPart = Enumerable.Range(0, heights.Length).Where(i => times[i] >= from && times[i] <= to).ToList();
        if (inPart.Count == 0) inPart = Enumerable.Range(0, heights.Length).ToList();
        var reference = inPart.Average(i => Math.Log(heights[i]));
        var (lo, hi) = (Math.Log(fill), Math.Log(Math.Max(fill, ClipPropertyLimits.MaxScale)));
        var logs = new double[heights.Length];
        for (var i = 0; i < heights.Length; i++)
            logs[i] = Math.Clamp(Math.Log(start * used) + Compensation * (reference - Math.Log(heights[i])), lo, hi);
        var sigma = new MediaTime((long)(FollowSettings.SigmaOf(smoothness).Ticks * SmoothingFactor));
        var smoothed = FollowCamera.Smooth(times, logs, sigma);
        // Only rounding is corrected here: the mean of clamped logarithms is already within the limits.
        var scales = smoothed.Select(l => Math.Clamp(Math.Exp(l), fill, Math.Max(fill, ClipPropertyLimits.MaxScale))).ToImmutableArray();
        return new FollowZoomCurve(times, scales, used, isAuto);
    }

    /// <summary>Whether the user has scaled the clip by hand (D080, the owner's answer to Q3): its own scale is neither «Вписать»
    /// nor «Заполнить», or its keyframes change the scale — then a new followed part keeps that scale and only centres the
    /// climber (the dynamic scale off); otherwise it is on.</summary>
    public static bool IsHandScaled(VideoClip clip, FrameSize canvas, FrameSize? source)
    {
        const double tolerance = 1e-4;
        if (clip.Keyframes is { } keys && keys.Keys.Any(k => Math.Abs(k.Scale - keys.Keys[0].Scale) > tolerance)) return true;
        var visual = VisualProperties.Of(clip) ?? VisualProperties.Default;
        var scale = clip.Keyframes is { } k0 ? k0.Keys[0].Scale : visual.Scale;
        if (Math.Abs(scale - 1) <= tolerance) return false;
        if (source is not { } size || !canvas.IsValid || !size.IsValid) return true;
        if (Affine2D.QuarterTurns(visual.RotationDegrees) is null) return true;
        var fit = CompositionMath.FitScale(canvas, size, visual);
        var fill = CompositionMath.FillScale(canvas, size, visual);
        return Math.Abs(scale - fit) > tolerance * fit && Math.Abs(scale - fill) > tolerance * fill;
    }

    /// <summary>The climber's height on the canvas at scale 1 per point (NaN where he is not seen).</summary>
    internal static double[] Heights(ImmutableArray<FollowPoint> points, FrameSize canvas, FrameSize source, VisualProperties visual)
    {
        var g = CompositionMath.Layout(canvas, source, visual with { PositionX = 0, PositionY = 0 });
        var crop = g.SourceRect;
        var result = new double[points.Length];
        for (var i = 0; i < points.Length; i++)
        {
            if (points[i] is not { IsSeen: true, Box: { } box }) { result[i] = double.NaN; continue; }
            double lo = double.PositiveInfinity, hi = double.NegativeInfinity;
            foreach (var (x, y) in new[] { (box.X0, box.Y0), (box.X1, box.Y0), (box.X0, box.Y1), (box.X1, box.Y1) })
            {
                var q = g.Transform.Apply(new PointD(x * source.Width - crop.X, y * source.Height - crop.Y));
                lo = Math.Min(lo, q.Y);
                hi = Math.Max(hi, q.Y);
            }
            var h = (hi - lo) / visual.Scale;
            result[i] = h > 0 ? h : double.NaN;
        }
        return result;
    }

    /// <summary>Losses filled like the Follow camera's anchor (<see cref="FollowCamera.Filled"/>: a glide through a loss up to
    /// <see cref="FollowCamera.GlideGap"/>, a longer one holds the last height and eases to the next over the last
    /// <see cref="FollowCamera.EaseTime"/>; held at the ends) — so the scale never moves on its own while the position holds —
    /// then the running median; null when no height.</summary>
    internal static double[]? Cleaned(ImmutableArray<FollowPoint> points, double[] heights)
    {
        var seen = Enumerable.Range(0, heights.Length).Where(i => !double.IsNaN(heights[i])).ToArray();
        if (seen.Length == 0) return null;
        var filled = new double[heights.Length];
        var next = 0;
        for (var i = 0; i < heights.Length; i++)
        {
            if (!double.IsNaN(heights[i])) { filled[i] = heights[i]; continue; }
            while (next < seen.Length && seen[next] < i) next++;
            var after = next < seen.Length ? seen[next] : -1;
            var before = next > 0 ? seen[next - 1] : -1;
            if (before < 0) { filled[i] = heights[after]; continue; }
            if (after < 0) { filled[i] = heights[before]; continue; }
            var (ta, tb, t) = (points[before].Time, points[after].Time, points[i].Time);
            double f;
            if (tb - ta <= FollowCamera.GlideGap) f = (t - ta).Ticks / (double)(tb - ta).Ticks;
            else
            {
                var easeStart = tb - FollowCamera.EaseTime;
                f = t <= easeStart ? 0 : FollowCamera.SmoothStep((t - easeStart).Ticks / (double)FollowCamera.EaseTime.Ticks);
            }
            filled[i] = heights[before] + (heights[after] - heights[before]) * f;
        }
        var half = MedianWindow.Ticks / 2;
        var result = new double[filled.Length];
        int lo = 0, hi = 0;
        var window = new List<double>();
        for (var i = 0; i < filled.Length; i++)
        {
            var t = points[i].Time.Ticks;
            while (points[lo].Time.Ticks < t - half) lo++;
            while (hi + 1 < filled.Length && points[hi + 1].Time.Ticks <= t + half) hi++;
            window.Clear();
            for (var j = lo; j <= hi; j++) window.Add(filled[j]);
            window.Sort();
            var n = window.Count;
            result[i] = n % 2 == 1 ? window[n / 2] : (window[n / 2 - 1] + window[n / 2]) / 2;
        }
        return result;
    }
}
