using System.Collections.Immutable;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Composition;
using AiVideoEditor.Core.Entities;

namespace AiVideoEditor.Core.People;

/// <summary>
/// D080 amendment 1: a cropped clip's Follow camera — per analysed frame the centre of the crop window in normalized source
/// coordinates (display-oriented, as the anchors) and its zoom (1 — the clip's own crop size; 1.2 — a crop a fifth smaller, drawn
/// at the same size). <see cref="At"/> interpolates linearly, holding the ends. Immutable, read from any thread.
/// </summary>
public sealed record FollowCropPath(ImmutableArray<MediaTime> Times, ImmutableArray<double> CenterX, ImmutableArray<double> CenterY,
    FollowZoomCurve? Zoom)
{
    /// <summary>D080 amendment 3: the part's keyframes (a keyframe's zoom, or 1 on a static one).</summary>
    public TransformKeyframes? Keys { get; init; }

    public (double X, double Y, double Zoom) At(MediaTime time)
    {
        var zoom = FollowZoom.ScaleAt(Keys, Zoom, Zoom is not null, time, 1, staticScale: 1);
        if (time <= Times[0]) return (CenterX[0], CenterY[0], zoom);
        if (time >= Times[^1]) return (CenterX[^1], CenterY[^1], zoom);
        int lo = 0, hi = Times.Length - 1;
        while (hi - lo > 1)
        {
            var mid = (lo + hi) / 2;
            if (Times[mid] <= time) lo = mid; else hi = mid;
        }
        var span = (Times[hi] - Times[lo]).Ticks;
        var f = span > 0 ? (time - Times[lo]).Ticks / (double)span : 0;
        return (CenterX[lo] + (CenterX[hi] - CenterX[lo]) * f, CenterY[lo] + (CenterY[hi] - CenterY[lo]) * f, zoom);
    }
}

/// <summary>
/// D080 amendment 1 (the owner: «Follow ignores the crop» — two clips side by side, each cropped to a square, each should keep its
/// climber in the middle of its own square): on a cropped clip Follow moves the <b>crop</b> over the source instead of the picture
/// over the canvas. The window — where the cropped picture stands on the canvas (its position, scale, rotation) — stays the clip's
/// own; inside it the climber stands at its centre moved by the part's offset (canvas pixels, as without a crop); the crop never
/// leaves the source (no black inside the window); with the dynamic scale the crop shrinks about its centre by the zoom (D018's
/// fit enlarges it back to the window's size). Losses and smoothing as the camera's (<see cref="FollowCamera"/>).
/// </summary>
public static class FollowCropCamera
{
    /// <summary>Whether the clip is cropped: its Follow is the crop camera.</summary>
    public static bool IsCropMode(VisualProperties visual) =>
        visual.Crop.Left > 1e-9 || visual.Crop.Top > 1e-9 || visual.Crop.Right > 1e-9 || visual.Crop.Bottom > 1e-9;

    /// <summary>The crop of the clip's own size divided by <paramref name="zoom"/>, centred on (<paramref name="cx"/>,
    /// <paramref name="cy"/>) and kept inside the source.</summary>
    public static CropRect CropAt(CropRect own, double cx, double cy, double zoom)
    {
        var w = Math.Max(1e-6, 1 - own.Left - own.Right) / Math.Max(1, zoom);
        var h = Math.Max(1e-6, 1 - own.Top - own.Bottom) / Math.Max(1, zoom);
        cx = Math.Clamp(cx, w / 2, 1 - w / 2);
        cy = Math.Clamp(cy, h / 2, 1 - h / 2);
        var (left, top) = (Math.Max(0, cx - w / 2), Math.Max(0, cy - h / 2));
        return new CropRect(left, top, Math.Max(0, 1 - left - w), Math.Max(0, 1 - top - h));
    }

    /// <summary>The centre of the clip's own crop.</summary>
    public static (double X, double Y) CenterOf(CropRect crop) => ((crop.Left + 1 - crop.Right) / 2, (crop.Top + 1 - crop.Bottom) / 2);

    /// <summary>The crop path, or null with the reason. <paramref name="framingAt"/>: the climber's place in the window (canvas
    /// pixels from its centre) per source time.</summary>
    public static (FollowCropPath? Path, FollowUnavailable Reason) Solve(FollowTrajectory trajectory, FrameSize canvas, FrameSize source,
        VisualProperties visual, FollowSmoothness smoothness, Func<MediaTime, (double X, double Y)> framingAt, FollowZoomCurve? zoom,
        TransformKeyframes? keys = null)
    {
        if (Affine2D.QuarterTurns(visual.RotationDegrees) is null) return (null, FollowUnavailable.Rotation);
        var points = trajectory.Points;
        if (points.IsDefaultOrEmpty || !points.Any(p => p.IsSeen)) return (null, FollowUnavailable.NoTarget);
        var anchors = FollowCamera.Filled(points);
        var times = points.Select(p => p.Time).ToImmutableArray();
        var (ownX, ownY) = CenterOf(visual.Crop);
        var xs = new double[anchors.Length];
        var ys = new double[anchors.Length];
        for (var i = 0; i < anchors.Length; i++)
        {
            var z = FollowZoom.ScaleAt(keys, zoom, zoom is not null, times[i], 1, staticScale: 1);
            var crop = CropAt(visual.Crop, ownX, ownY, z);
            // The climber's place in the window (canvas pixels) as a vector in normalized source coordinates at this crop.
            var g = CompositionMath.Layout(canvas, source, visual with { Crop = crop, PositionX = 0, PositionY = 0 });
            var (ox, oy) = framingAt(times[i]);
            var inverse = g.Transform.Invert();
            var origin = inverse.Apply(new PointD(0, 0));
            var v = inverse.Apply(new PointD(ox, oy));
            var (dx, dy) = ((v.X - origin.X) / source.Width, (v.Y - origin.Y) / source.Height);
            // The window's centre is the crop's centre: the climber there moved by the offset — then kept inside the source.
            var kept = CropAt(visual.Crop, anchors[i].X - dx, anchors[i].Y - dy, z);
            (xs[i], ys[i]) = CenterOf(kept);
        }
        var sigma = FollowSettings.SigmaOf(smoothness);
        return (new FollowCropPath(times, FollowCamera.Smooth(times, xs, sigma), FollowCamera.Smooth(times, ys, sigma), zoom) { Keys = keys }, FollowUnavailable.None);
    }
}
