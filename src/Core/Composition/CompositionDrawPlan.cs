using System.Collections.Immutable;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Motion;
using AiVideoEditor.Core.Playback;

namespace AiVideoEditor.Core.Composition;

/// <summary>
/// A layer of <see cref="PlaybackSnapshot.LayersAt"/> with what is drawn for it: the decoded source frame
/// of a <see cref="PictureLayer"/> (required), nothing for a <see cref="TextLayer"/>.
/// </summary>
public readonly record struct ResolvedLayer(CompositionLayer Layer, DecodedFrame? Frame);

/// <summary>
/// One thing to draw (D018/D023). The renderer pushes <see cref="Transform"/> (layer-local → target) and
/// <see cref="Opacity"/>, then draws the operation in local coordinates. Renderers add their own kinds on
/// top of these two (the Preview's placeholders); the shared composition contract is only
/// <see cref="FrameDraw"/> and <see cref="TextDraw"/>.
/// </summary>
public abstract record DrawOperation(Guid ClipId, Affine2D Transform, double Opacity)
{
    /// <summary>D069 §8: the part of the target the operation is drawn in (target pixels); null — all of it.</summary>
    public RevealShape? Reveal { get; init; }
}

/// <summary>
/// Part of a decoded frame: <see cref="FrameSourceRect"/> (in the frame's own pixels — the layer's
/// <c>NormalizedSourceRect</c>, i.e. the crop) drawn into <see cref="LocalRect"/> = the crop-local rectangle
/// <c>[0, cropW] × [0, cropH]</c> in source pixels. The frame's pixels are BGRA with straight (not
/// premultiplied) alpha — video is opaque, images may carry alpha. <see cref="IsBackground"/>: the clip's blurred
/// background (<see cref="CompositionDrawPlan.BlurredBackground"/>) — another picture of the same clip, so a painter keeps
/// its own bitmap for it apart from the clip's frame.
/// </summary>
public sealed record FrameDraw(Guid ClipId, Affine2D Transform, double Opacity, RectD LocalRect, DecodedFrame Frame, RectD FrameSourceRect,
    bool IsBackground = false)
    : DrawOperation(ClipId, Transform, Opacity)
{
    /// <summary>D069 §7: the colour correction a painter applies to <see cref="Frame"/>'s pixels when it uploads them (the
    /// Preview and the export alike); neutral: none.</summary>
    public Color.ColorCorrection Color { get; init; } = AiVideoEditor.Core.Color.ColorCorrection.Neutral;

    /// <summary>D069 §8: a transition's effect a painter applies to the uploaded pixels (after the colour); none outside a zone.</summary>
    public LayerEffect Effect { get; init; } = LayerEffect.None;
}

/// <summary>
/// A text layer. Text box geometry (the rule every renderer follows, D018/D021): the text is laid out at
/// <see cref="TextProperties.FontSize"/> local units without wrapping, one line per line break; the box is
/// as wide as its widest line (trailing spaces included) and as high as the laid-out lines; each line is
/// aligned inside the box by <see cref="TextProperties.Alignment"/>; the box is centred on the local origin.
/// Glyph shapes, line height and font fallback (a family that isn't installed) belong to the text engine.
/// </summary>
public sealed record TextDraw(Guid ClipId, Affine2D Transform, double Opacity, TextProperties Text)
    : DrawOperation(ClipId, Transform, Opacity);

/// <summary>A fill transition's colour (D044 §2, <see cref="SolidLayer"/>): <see cref="LocalRect"/> — the canvas in canvas
/// pixels — filled with <see cref="ColorHex"/> through <see cref="DrawOperation.Transform"/> at the opacity.</summary>
public sealed record SolidDraw(Guid ClipId, Affine2D Transform, double Opacity, RectD LocalRect, string ColorHex)
    : DrawOperation(ClipId, Transform, Opacity);

/// <summary>
/// A template (D045): drawn by the renderer from its kind, fields and clock in canvas pixels through
/// <see cref="DrawOperation.Transform"/> (canvas → target). A kind with a treatment (<see cref="TemplateRules.HasTreatment"/>,
/// VHS) first treats everything drawn before it (<see cref="TemplateTreatment"/>), then draws its graphics.
/// </summary>
public sealed record TemplateDraw(Guid ClipId, Affine2D Transform, double Opacity, FrameSize Canvas, TemplateKind Kind,
    TemplateProperties Fields, TemplateClock Clock) : DrawOperation(ClipId, Transform, Opacity)
{
    public bool HasTreatment => TemplateRules.HasTreatment(Kind);

    /// <summary>The heart-rate overlay's BPM (Phase 35.5); null — nothing drawn.</summary>
    public int? HeartRate { get; init; }

    /// <summary>D063 §C: the corner of a «Боулдер» route plate shown in the heart-rate overlay's corner on this frame (the
    /// overlay stands beside it); null otherwise. A «Боулдер»'s own heart rate uses its <see cref="TemplateProperties.PlateCorner"/>.</summary>
    public OverlayCorner? PlateCorner { get; init; }

    /// <summary>D088 §3: that plate's shift.</summary>
    public PointD PlateOffset { get; init; }

    /// <summary>D073: «Итоги»'s board (null for the other kinds).</summary>
    public SummaryBoard? Summary { get; init; }
}

/// <summary>
/// The route outline of a picture layer's hold markup (D034 §4–§6), drawn right above the layer's frame with the layer's
/// opacity. Like <see cref="FrameDraw"/> it lives in the layer's crop-local coordinates (source pixels):
/// <see cref="Polygons"/> are the contours there, <see cref="LocalRect"/> is the crop (the outline is clipped to it) and
/// <see cref="Transform"/> maps them to the target. The stroke is <see cref="StrokeWidth"/> canvas pixels —
/// <c>StrokeWidth1080 × short side / 1080</c>, so it does not depend on the clip's scale — i.e.
/// <c>StrokeWidth × CanvasScale</c> target pixels (<see cref="CanvasScale"/>: target pixels per canvas pixel), at least
/// <see cref="MinTargetStroke"/> (0 for the export; the Preview alone keeps a line visible at one screen pixel); centred on
/// each contour, round joins. With a keyline (<see cref="KeylineHex"/> not null) the width is shared: the keyline colour
/// across the whole width, the core colour over its middle half — a keyline of a quarter on each side.
/// <para>
/// <see cref="PolygonOpacities"/> (D036): each contour's own opacity on this frame, by index into <see cref="Polygons"/>,
/// on top of <see cref="DrawOperation.Opacity"/>; empty — every contour at 1. The contours of one opacity are drawn as a
/// group with that opacity (keyline and core together, so a fading hold's keyline never shows through its core and its
/// overlapping segments never darken); contours at 0 are left out of <see cref="Polygons"/> altogether.
/// </para>
/// </summary>
public sealed record OutlineDraw(Guid ClipId, Affine2D Transform, double Opacity, ImmutableArray<ImmutableArray<PointD>> Polygons,
    RectD LocalRect, double StrokeWidth, double CanvasScale, string CoreHex, string? KeylineHex, double MinTargetStroke = 0)
    : DrawOperation(ClipId, Transform, Opacity)
{
    /// <summary>The core's share of the stroke when there is a keyline.</summary>
    public const double CoreShare = 0.5;

    public ImmutableArray<double> PolygonOpacities { get; init; } = ImmutableArray<double>.Empty;

    /// <summary>D061 (Occlusion): the people's coverage on this frame — the outline is hidden where it is high (a person in
    /// front of the hold), kept where it is 0; null — no people's masks, every contour drawn as before. The mask spans the
    /// whole source frame: <see cref="OcclusionRect"/> in the layer's crop-local coordinates (the same transform as the
    /// frame), so it lands on the picture exactly.</summary>
    public People.OcclusionMask? Occlusion { get; init; }

    /// <summary>Where <see cref="Occlusion"/> lies in crop-local coordinates: the source frame, <c>(−crop.X, −crop.Y, w, h)</c>.</summary>
    public RectD OcclusionRect { get; init; }

    /// <summary>The opacity of contour <paramref name="index"/>.</summary>
    public double PolygonOpacity(int index) => PolygonOpacities.IsDefaultOrEmpty ? 1.0 : PolygonOpacities[index];

    /// <summary>The contours grouped by their opacity (D036), in order of each group's first contour; one group at 1
    /// without animation.</summary>
    public IEnumerable<(double Opacity, ImmutableArray<ImmutableArray<PointD>> Polygons)> OpacityGroups()
    {
        if (PolygonOpacities.IsDefaultOrEmpty)
        {
            yield return (1.0, Polygons);
            yield break;
        }
        var order = new List<double>();
        var groups = new Dictionary<double, ImmutableArray<ImmutableArray<PointD>>.Builder>();
        for (var i = 0; i < Polygons.Length; i++)
        {
            var opacity = PolygonOpacities[i];
            if (!groups.TryGetValue(opacity, out var group))
            {
                groups[opacity] = group = ImmutableArray.CreateBuilder<ImmutableArray<PointD>>();
                order.Add(opacity);
            }
            group.Add(Polygons[i]);
        }
        foreach (var opacity in order) yield return (opacity, groups[opacity].ToImmutable());
    }
}

/// <summary>
/// What is drawn for one composition — shared by the Preview and the export (D018, D023). The target
/// is first filled with <see cref="Background"/> inside <see cref="CanvasBounds"/> (the canvas mapped by
/// <see cref="CanvasToTarget"/>); every operation is then drawn bottom to top, clipped to
/// <see cref="CanvasBounds"/>. The Preview maps the canvas into its control ("contain" viewport); the export
/// draws at the canvas size (<see cref="Affine2D.Identity"/>), or at a chosen resolution (D060 §3) through
/// <see cref="Stretch"/> onto <see cref="TargetSize"/>.
/// </summary>
public sealed record CompositionDrawPlan(FrameSize Canvas, Affine2D CanvasToTarget, RectD CanvasBounds, ImmutableArray<DrawOperation> Operations)
{
    /// <summary>The pixel size of the target the export draws into (D060 §3); null = the canvas size. The Preview leaves it
    /// null (its target is its control).</summary>
    public FrameSize? TargetSize { get; init; }

    /// <summary>
    /// The canvas mapped exactly onto a <paramref name="target"/> of (almost) its aspect ratio (D060 §3): each axis by its own
    /// factor, so the canvas fills the target with no border and nothing cropped. The export's sizes keep the canvas's ratio
    /// within the rounding of a side to an even pixel (<c>Export.ExportResolutions</c>), so the two factors differ by less
    /// than 0.1 % — no visible distortion. The canvas's own size gives <see cref="Affine2D.Identity"/>.
    /// </summary>
    public static Affine2D Stretch(FrameSize canvas, FrameSize target) =>
        canvas == target ? Affine2D.Identity : new Affine2D((double)target.Width / canvas.Width, 0, 0, (double)target.Height / canvas.Height, 0, 0);

    /// <summary>The canvas background (gaps, letterboxing of the pictures): opaque black, BGRA.</summary>
    public static readonly (byte B, byte G, byte R, byte A) Background = (0, 0, 0, 255);

    public static readonly CompositionDrawPlan Empty =
        new(default, Affine2D.Identity, new RectD(0, 0, 0, 0), ImmutableArray<DrawOperation>.Empty);

    /// <summary>Uniform "contain" mapping of the canvas into a target of the given size, centred.</summary>
    public static Affine2D Viewport(FrameSize canvas, double targetWidth, double targetHeight)
    {
        var scale = Math.Min(targetWidth / canvas.Width, targetHeight / canvas.Height);
        return new Affine2D(scale, 0, 0, scale,
            (targetWidth - canvas.Width * scale) / 2, (targetHeight - canvas.Height * scale) / 2);
    }

    /// <summary>The plan for <paramref name="layers"/> (bottom to top, as <see cref="PlaybackSnapshot.LayersAt"/>
    /// returns them) drawn through <paramref name="canvasToTarget"/>.</summary>
    public static CompositionDrawPlan Build(FrameSize canvas, Affine2D canvasToTarget, IEnumerable<ResolvedLayer> layers)
    {
        if (!canvas.IsValid) throw new ArgumentOutOfRangeException(nameof(canvas), "The canvas must have a positive size.");
        return new CompositionDrawPlan(canvas, canvasToTarget, Bounds(canvas, canvasToTarget),
            layers.SelectMany(layer => LayerOperations(canvas, canvasToTarget, layer)).ToImmutableArray());
    }

    /// <summary>The operations of one layer: <see cref="Operation"/>, then the outline of each of its routes, if any (D034,
    /// D053 — in the clip's route order).</summary>
    public static IEnumerable<DrawOperation> LayerOperations(FrameSize canvas, Affine2D canvasToTarget, ResolvedLayer resolved, double minTargetStroke = 0)
    {
        if (BlurredBackground(canvas, canvasToTarget, resolved) is { } background) yield return WithTransition(background, resolved.Layer, canvasToTarget);
        yield return WithTransition(Operation(canvas, canvasToTarget, resolved), resolved.Layer, canvasToTarget);
        if (resolved.Layer is not PictureLayer picture || resolved.Frame is not { } frame) yield break;
        for (var i = 0; i < picture.Span.Outlines.Length; i++)
            if (Outline(canvas, canvasToTarget, picture, new FrameSize(frame.Width, frame.Height), minTargetStroke, frame.Timestamp, i) is { } outline)
                yield return WithTransition(outline, resolved.Layer, canvasToTarget);
    }

    /// <summary>D069 §8: an operation of <paramref name="layer"/> with the layer's transition parts — its reveal shape in target
    /// pixels (every operation of a revealed layer is drawn only in it), and on its picture the effect. The same for the Preview
    /// and the export.</summary>
    public static DrawOperation WithTransition(DrawOperation operation, CompositionLayer layer, Affine2D canvasToTarget)
    {
        if (layer.Reveal is null && layer.Effect.IsNone) return operation;
        var reveal = layer.Reveal?.On(canvasToTarget);
        return operation is FrameDraw { IsBackground: false } draw ? draw with { Reveal = reveal, Effect = layer.Effect } : operation with { Reveal = reveal };
    }

    /// <summary>
    /// The route outline of <paramref name="picture"/> (D034 §6): each normalized source point → the crop-local
    /// coordinates of the layer's D018 geometry (drawn through its transform, like the frame); the geometry from the source
    /// size, or — unknown — from
    /// <paramref name="decodedSize"/>, like the frame itself. An animated outline (D036) carries the opacity of each
    /// contour shown on the layer's frame (<see cref="PictureLayer.OutlineOpacities"/>); the hidden ones are left out. Null
    /// without an outline or when no contour is shown.
    /// </summary>
    /// <param name="frameTimestamp">The shown frame's timestamp: with the outline's camera motion (hold tracking) each contour
    /// is moved from the frame it was marked on to this frame, or left out where that is not reliably known (it is never
    /// drawn off its hold); null — every contour where it was marked.</param>
    /// <param name="index">D053: which of <see cref="PictureSpan.Outlines"/> (the clip's routes) — the first by default.</param>
    public static OutlineDraw? Outline(FrameSize canvas, Affine2D canvasToTarget, PictureLayer picture, FrameSize decodedSize, double minTargetStroke = 0,
        SourceTimestamp? frameTimestamp = null, int index = 0)
    {
        var outlines = picture.Span.Outlines;
        if (outlines.IsDefaultOrEmpty || index < 0 || index >= outlines.Length) return null;
        var outline = outlines[index];
        var geometry = GeometryAt(canvas, picture, decodedSize, frameTimestamp);
        var (w, h) = (geometry.Source.Width, geometry.Source.Height);
        var crop = geometry.SourceRect;
        var m = picture.Motion.Apply(canvas, geometry.Transform);   // the outline moves with its frame (D044 §2)
        var targetScale = Math.Sqrt(Math.Abs(canvasToTarget.Compose(m).Determinant));   // target pixels per source pixel

        var opacities = !picture.RouteOpacities.IsDefault && index < picture.RouteOpacities.Length ? picture.RouteOpacities[index] : default;
        var animated = !opacities.IsDefault && opacities.Length == outline.Polygons.Length;
        var polygons = ImmutableArray.CreateBuilder<ImmutableArray<PointD>>(outline.Polygons.Length);
        var shown = ImmutableArray.CreateBuilder<double>(animated ? outline.Polygons.Length : 0);
        var frameTime = outline.Motion is not null && frameTimestamp is { } timestamp
            ? CameraMotionMath.SourceTimeOf(timestamp, outline.SourceStartTime)
            : (MediaTime?)null;
        for (var i = 0; i < outline.Polygons.Length; i++)
        {
            if (animated && !(opacities[i] > 0)) continue;
            var points = outline.Polygons[i];
            if (frameTime is { } time && i < outline.MarkedAt.Length)
            {
                var mapped = outline.Motion!.Map(outline.MarkedAt[i], time);
                if (mapped.Kind == CameraMotionLookupKind.Hidden) continue;
                if (mapped.Kind == CameraMotionLookupKind.Aligned)
                    points = points.Select(mapped.Transform.Apply).ToImmutableArray();
            }
            // D065 §4: a smooth curve through the vertices, flattened for the painter (the occlusion cuts the same pieces).
            polygons.Add(ContourCurve.Flatten(points.Select(p => new PointD(p.X * w - crop.X, p.Y * h - crop.Y)).ToImmutableArray(), targetScale));
            if (animated) shown.Add(opacities[i]);
        }
        if (polygons.Count == 0) return null;

        // D061: the people in front of the holds on this very frame (the shown frame's timestamp, like the camera motion).
        var occlusion = picture.Span.PeopleMasks is { } masks && frameTimestamp is { } shownAt
            ? masks.CoverageAt(CameraMotionMath.SourceTimeOf(shownAt, picture.Span.SourceStartTime))
            : null;

        return new OutlineDraw(picture.ClipId, canvasToTarget.Compose(m), picture.Opacity, polygons.ToImmutable(),
            new RectD(0, 0, crop.Width, crop.Height), StrokeWidthOn(canvas, outline.StrokeWidth1080),
            Math.Sqrt(Math.Abs(canvasToTarget.Determinant)), outline.ColorHex,
            outline.Keyline ? RouteColor.KeylineHex(outline.ColorHex) : null, minTargetStroke)
        {
            // Every contour at 1 draws exactly as an outline without animation.
            PolygonOpacities = animated && shown.Any(o => o < 1) ? shown.ToImmutable() : ImmutableArray<double>.Empty,
            Occlusion = occlusion is not null && Array.Exists(occlusion.Coverage, c => c > 0) ? occlusion : null,
            OcclusionRect = new RectD(-crop.X, -crop.Y, w, h)
        };
    }

    /// <summary>
    /// The D018 geometry of <paramref name="picture"/> on the frame with <paramref name="frameTimestamp"/>: with a Follow camera
    /// (D061) the clip's framing on that very source frame (D063: its position and scale, the keyframes of the clip and of the
    /// followed parts included) — the frame, its outline, its blurred background and its masks all moved together, in the
    /// Preview and the export alike; otherwise the layer's own geometry (its keyframes evaluated on the frame; from the source
    /// size, or — unknown — from <paramref name="decodedSize"/>).
    /// </summary>
    public static LayerGeometry GeometryAt(FrameSize canvas, PictureLayer picture, FrameSize decodedSize, SourceTimestamp? frameTimestamp)
    {
        if (picture.Span.Follow is { } follow && frameTimestamp is { } timestamp && picture.Span.SourceSize is { } source)
            return CompositionMath.Layout(canvas, source, follow.At(CameraMotionMath.SourceTimeOf(timestamp, picture.Span.SourceStartTime)));
        return picture.Geometry ?? CompositionMath.Layout(canvas, decodedSize, picture.Visual);
    }

    /// <summary>
    /// D057 §3.7: the blurred background of a picture whose clip asks for it — the visible picture (its crop) enlarged to fill
    /// the canvas, centred, blurred moderately and slightly darkened (<see cref="BackgroundBlur"/>, §7.12),
    /// drawn over the whole canvas under the picture at the layer's opacity. The same operation for the Preview and the
    /// export (one painter), so they look the same; null for a black background or no frame.
    /// </summary>
    public static FrameDraw? BlurredBackground(FrameSize canvas, Affine2D canvasToTarget, ResolvedLayer resolved)
    {
        if (resolved.Layer is not PictureLayer { Span.Background: Entities.ClipBackground.Blur } picture || resolved.Frame is not { } frame) return null;
        if (Operation(canvas, Affine2D.Identity, resolved) is not FrameDraw placed) return null;
        var blurred = BackgroundBlur.Of(frame, canvas, placed.LocalRect, placed.FrameSourceRect);
        return new FrameDraw(picture.ClipId, canvasToTarget, picture.Opacity, new RectD(0, 0, canvas.Width, canvas.Height), blurred,
            new RectD(0, 0, blurred.Width, blurred.Height), IsBackground: true) { Color = picture.Span.Color };
    }

    /// <summary>D034 §4: the stroke in canvas (= output) pixels — <c>StrokeWidth1080 × short side / 1080</c>.</summary>
    public static double StrokeWidthOn(FrameSize canvas, double strokeWidth1080) =>
        strokeWidth1080 * Math.Min(canvas.Width, canvas.Height) / 1080.0;

    /// <summary>The target rectangle of the canvas (for a scale-and-translate <paramref name="canvasToTarget"/>).</summary>
    public static RectD Bounds(FrameSize canvas, Affine2D canvasToTarget) =>
        new(canvasToTarget.Tx, canvasToTarget.Ty, canvas.Width * canvasToTarget.A, canvas.Height * canvasToTarget.D);

    /// <summary>
    /// The operation for one layer. A picture is laid out with its D018 geometry, or — when the source size
    /// is unknown — with the same <see cref="CompositionMath.Layout"/> applied to the decoded frame's size;
    /// the crop is taken from the decoded frame through <c>NormalizedSourceRect</c>, so a frame decoded at
    /// another resolution than the source (the Preview's ≤ 1280 × 720) lands in the same place.
    /// </summary>
    public static DrawOperation Operation(FrameSize canvas, Affine2D canvasToTarget, ResolvedLayer resolved)
    {
        switch (resolved.Layer)
        {
            case TextLayer text:
                return new TextDraw(text.ClipId, canvasToTarget.Compose(text.Motion.Apply(canvas, text.Transform)), text.Opacity, text.Text);

            case SolidLayer solid:
                return new SolidDraw(solid.ClipId, canvasToTarget, solid.Opacity, new RectD(0, 0, canvas.Width, canvas.Height), solid.ColorHex);

            case TemplateLayer template:
                return new TemplateDraw(template.ClipId, canvasToTarget, 1.0, canvas, template.Kind, template.Span.Fields, template.Clock)
                {
                    HeartRate = template.HeartRate,
                    PlateCorner = template.PlateCorner,
                    PlateOffset = template.PlateOffset,
                    Summary = template.Span.Summary
                };

            case PictureLayer picture:
            {
                var frame = resolved.Frame ?? throw new ArgumentException("A picture layer needs its decoded frame.", nameof(resolved));
                var geometry = GeometryAt(canvas, picture, new FrameSize(frame.Width, frame.Height), frame.Timestamp);
                var n = geometry.NormalizedSourceRect;
                return new FrameDraw(picture.ClipId, canvasToTarget.Compose(picture.Motion.Apply(canvas, geometry.Transform)), picture.Opacity,
                    new RectD(0, 0, geometry.SourceRect.Width, geometry.SourceRect.Height), frame,
                    new RectD(n.X * frame.Width, n.Y * frame.Height, n.Width * frame.Width, n.Height * frame.Height)) { Color = picture.Span.Color };
            }

            default:
                throw new ArgumentException($"Unknown layer type {resolved.Layer?.GetType().Name}.", nameof(resolved));
        }
    }
}

/// <summary>
/// Turns a <see cref="CompositionDrawPlan"/> drawn at the canvas size (<see cref="Affine2D.Identity"/>) into
/// pixels: <c>Canvas.Width × Canvas.Height</c> BGRA, straight alpha, every pixel opaque (the background is
/// opaque black). One instance per job, used from one thread at a time; it may hold resources between
/// frames and releases them on <see cref="IDisposable.Dispose"/>.
/// </summary>
public interface ICompositionRasterizer : IDisposable
{
    /// <summary>Renders <paramref name="plan"/> into <paramref name="target"/> (rows of <paramref name="stride"/>
    /// bytes, at least <c>stride · Canvas.Height</c> bytes).</summary>
    void Render(CompositionDrawPlan plan, Span<byte> target, int stride);

    /// <summary>As <see cref="Render(CompositionDrawPlan, Span{byte}, int)"/>, cancelled with <paramref name="ct"/> where
    /// the rasterizer may wait (D043: an outlined text's glyphs prepared on the UI thread); a cancelled render throws
    /// <see cref="OperationCanceledException"/>.</summary>
    void Render(CompositionDrawPlan plan, Span<byte> target, int stride, CancellationToken ct) => Render(plan, target, stride);
}
