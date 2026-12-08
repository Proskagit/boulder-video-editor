using System.Collections.Immutable;
using System.Globalization;
using System.Runtime.InteropServices;
using AiVideoEditor.Core.Composition;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Playback;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.Immutable;
using Avalonia.Platform;

namespace AiVideoEditor.UI.Rendering;

/// <summary>
/// Draws a <see cref="CompositionDrawPlan"/> with Avalonia's <see cref="DrawingContext"/> — the one drawing
/// routine of the Preview (<see cref="CompositionView"/>, UI thread) and of the export
/// (<see cref="AvaloniaCompositionRasterizer"/>, any thread; D023). It only creates immutable brushes and
/// no <see cref="AvaloniaObject"/>s, so it can run off the UI thread.
/// <para>
/// Background, then clip to the canvas bounds, then per operation bottom to top: push the transform and
/// the opacity and draw — a frame's source rectangle into its local rectangle, text laid out by
/// <see cref="FormattedText"/> (the text box rule of <see cref="TextDraw"/>), a Preview placeholder.
/// </para>
/// </summary>
public static class CompositionPainter
{
    private static readonly IBrush Background = new ImmutableSolidColorBrush(Color.FromArgb(
        CompositionDrawPlan.Background.A, CompositionDrawPlan.Background.R, CompositionDrawPlan.Background.G, CompositionDrawPlan.Background.B));
    private static readonly IBrush PlaceholderFill = new ImmutableSolidColorBrush(Color.FromRgb(0x2B, 0x2B, 0x2B));
    private static readonly IBrush PlaceholderText = new ImmutableSolidColorBrush(Color.FromRgb(0x9A, 0x9A, 0x9A));
    private static readonly ImmutableSolidColorBrush PlaceholderBorder = new ImmutableSolidColorBrush(Color.FromRgb(0x5A, 0x5A, 0x5A));

    /// <summary>Draws <paramref name="plan"/>. <paramref name="image"/> supplies the bitmap of a frame
    /// operation (null: the layer is skipped, e.g. no bitmap yet). <paramref name="glyphs"/> supplies the glyph geometry of
    /// an outlined text (D043 variant B) — the caller's own cache, waited for with <paramref name="ct"/> off the UI thread;
    /// required when the plan has an outlined text.
    /// <para>
    /// A template with a treatment (D045 §3, VHS) treats everything drawn before it: those operations are drawn into
    /// <paramref name="treatment"/>'s offscreen target — the canvas bounds at <paramref name="renderScaling"/> device pixels
    /// per unit (exactly the canvas for the export) —, read back, treated by <see cref="TemplateTreatment"/> and drawn back
    /// as one bitmap; the operations after it are drawn as usual. Without such a template nothing of this happens (the
    /// plan is drawn exactly as before). A temporary surface is used when none is given.
    /// </para></summary>
    public static void Paint(DrawingContext context, CompositionDrawPlan plan, Func<FrameDraw, IImage?> image,
        TextGlyphCache? glyphs = null, CancellationToken ct = default, TreatmentSurface? treatment = null, double renderScaling = 1)
    {
        if (!(plan.CanvasBounds.Width > 0) || !(plan.CanvasBounds.Height > 0)) return;

        var canvasRect = RenderConversions.ToRect(plan.CanvasBounds);
        var last = LastTreatment(plan.Operations);
        if (last < 0)
        {
            context.FillRectangle(Background, canvasRect);
            using (context.PushClip(canvasRect))
                DrawOperations(context, plan.Operations, 0, plan.Operations.Length, image, glyphs, ct);
            return;
        }

        var own = treatment is null ? new TreatmentSurface() : null;
        try
        {
            var below = Treated(plan, image, glyphs, ct, treatment ?? own!, renderScaling, last);
            context.FillRectangle(Background, canvasRect);
            using (context.PushClip(canvasRect))
            {
                context.DrawImage(below, new Rect(0, 0, below.PixelSize.Width, below.PixelSize.Height), canvasRect);
                DrawOperations(context, plan.Operations, last, plan.Operations.Length, image, glyphs, ct);
            }
        }
        finally
        {
            own?.Dispose();
        }
    }

    private static int LastTreatment(ImmutableArray<DrawOperation> operations)
    {
        for (var i = operations.Length - 1; i >= 0; i--)
            if (operations[i] is TemplateDraw { HasTreatment: true }) return i;
        return -1;
    }

    /// <summary>The picture below the treatment at <paramref name="index"/>, treated: the operations before it (the result
    /// of an earlier treatment first, recursively) drawn offscreen over the background, read back, treated.</summary>
    private static Avalonia.Media.Imaging.Bitmap Treated(CompositionDrawPlan plan, Func<FrameDraw, IImage?> image, TextGlyphCache? glyphs,
        CancellationToken ct, TreatmentSurface surface, double renderScaling, int index)
    {
        var operations = plan.Operations;
        var earlier = -1;
        for (var i = index - 1; i >= 0; i--)
            if (operations[i] is TemplateDraw { HasTreatment: true }) { earlier = i; break; }
        var below = earlier >= 0 ? Treated(plan, image, glyphs, ct, surface, renderScaling, earlier) : null;

        var bounds = plan.CanvasBounds;
        var size = new PixelSize(Math.Max(1, (int)Math.Round(bounds.Width * renderScaling)), Math.Max(1, (int)Math.Round(bounds.Height * renderScaling)));
        var target = surface.Target(size);
        var local = new Rect(0, 0, bounds.Width, bounds.Height);
        using (var offscreen = target.CreateDrawingContext())
        using (offscreen.PushTransform(Matrix.CreateTranslation(-bounds.X, -bounds.Y) * Matrix.CreateScale(renderScaling, renderScaling)))
        {
            var canvasRect = RenderConversions.ToRect(bounds);
            offscreen.FillRectangle(Background, canvasRect);
            using (offscreen.PushClip(canvasRect))
            {
                if (below is not null)
                    offscreen.DrawImage(below, new Rect(0, 0, below.PixelSize.Width, below.PixelSize.Height), canvasRect);
                DrawOperations(offscreen, operations, Math.Max(earlier, 0), index, image, glyphs, ct);
            }
        }
        surface.ReadBack();
        var template = (TemplateDraw)operations[index];
        if (template.Kind == TemplateKind.Vhs)
            TemplateTreatment.Vhs(surface.Pixels, size.Width, size.Height, size.Width * 4, template.Clock);
        return surface.Upload();
    }

    /// <summary>D069 §8: the reveal as a clip — a rectangle, or a circle as a rounded square of half its side (no Geometry: the
    /// export paints off the UI thread, where Avalonia's geometries cannot be made).</summary>
    private static RoundedRect RevealClip(RevealShape reveal)
    {
        var rect = RenderConversions.ToRect(reveal.Bounds);
        return reveal.IsEllipse ? new RoundedRect(rect, Math.Min(rect.Width, rect.Height) / 2) : new RoundedRect(rect);
    }

    private static void DrawOperations(DrawingContext context, ImmutableArray<DrawOperation> operations, int from, int to,
        Func<FrameDraw, IImage?> image, TextGlyphCache? glyphs, CancellationToken ct)
    {
        for (var index = from; index < to; index++)
        {
            var op = operations[index];
            // D069 §8: a revealed layer only in its shape (target pixels, outside the operation's own transform).
            using (op.Reveal is { } reveal ? context.PushClip(RevealClip(reveal)) : default(DrawingContext.PushedState?))
            using (context.PushTransform(RenderConversions.ToMatrix(op.Transform)))
            {
            // D088 §2: a «По строкам» background composites its opacity itself, as a group.
            if (op is TextDraw { Text.Background: { IsEnabled: true, PerLine: true } } cloud) DrawCloud(context, cloud.Text, op.Opacity);
            // An outline composites its opacity itself, as a group (D036 §4).
            using (context.PushOpacity(op is OutlineDraw ? 1.0 : op.Opacity))
            {
                switch (op)
                {
                    case FrameDraw frame:
                        if (image(frame) is { } bitmap)
                            context.DrawImage(bitmap, RenderConversions.ToRect(frame.FrameSourceRect), RenderConversions.ToRect(frame.LocalRect));
                        break;
                    case TextDraw text when text.Text.IsPlain:
                        DrawText(context, text.Text);       // every text before D043: exactly as before
                        break;
                    case TextDraw text:
                        DrawStyledText(context, text.Text, glyphs, ct);
                        break;
                    case SolidDraw solid:          // a fill transition (D044 §2)
                        context.FillRectangle(new ImmutableSolidColorBrush(Color.Parse(solid.ColorHex)), RenderConversions.ToRect(solid.LocalRect));
                        break;
                    case PlaceholderDraw placeholder:
                        DrawPlaceholder(context, placeholder);
                        break;
                    case OutlineDraw outline:
                        DrawOutline(context, outline);
                        break;
                    case TemplateDraw template:    // D045: its graphics (its treatment, if any, was applied below it)
                        TemplatePainter.Draw(context, template);
                        break;
                    default:
                        throw new NotSupportedException($"Unknown draw operation {op.GetType().Name}.");
                }
            }
            }
        }
    }

    /// <summary>The text box rule (<see cref="TextDraw"/>): laid out at its font size (local units; the
    /// transform scales it), no wrapping, box as wide as the widest line incl. trailing spaces, lines aligned
    /// inside the box, box centred on the local origin. A font that isn't installed falls back to Avalonia's
    /// default family.</summary>
    public static FormattedText Layout(TextProperties text) => Layout(text, text.ColorHex);

    /// <summary>The layout in <paramref name="colorHex"/> (the shadow's copy, D075 amendment 1). Italic, the line spacing (× the
    /// font's own line height) and the block's width (the lines wrapped by words) — none of them set: exactly as before.</summary>
    public static FormattedText Layout(TextProperties text, string colorHex)
    {
        var typeface = text.Bold || text.Italic
            ? new Typeface(text.FontFamily, text.Italic ? FontStyle.Italic : FontStyle.Normal, text.Bold ? FontWeight.Bold : FontWeight.Normal)
            : new Typeface(text.FontFamily);
        var formatted = new FormattedText(text.Text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            typeface, text.FontSize, new ImmutableSolidColorBrush(Color.Parse(colorHex)));
        if (text.LineSpacing != 1.0)
        {
            var line = new FormattedText("Ag", CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, typeface, text.FontSize, Brushes.White);
            formatted.LineHeight = line.Height * text.LineSpacing;
        }
        formatted.MaxTextWidth = text.BoxWidth is { } width ? Math.Max(width, 1) : Math.Max(formatted.WidthIncludingTrailingWhitespace, 1);
        formatted.TextAlignment = text.Alignment switch
        {
            Core.Entities.TextAlignment.Left => Avalonia.Media.TextAlignment.Left,
            Core.Entities.TextAlignment.Right => Avalonia.Media.TextAlignment.Right,
            _ => Avalonia.Media.TextAlignment.Center
        };
        return formatted;
    }

    /// <summary>The top-left corner of a laid-out text box centred on the local origin.</summary>
    public static Point BoxOrigin(FormattedText layout) => new(-layout.MaxTextWidth / 2, -layout.Height / 2);

    /// <summary>The text box (<see cref="Layout"/>) with what is drawn around it (D043 §2): the background's padding when
    /// the background is on — the Move tool's frame and the placement grid's box.</summary>
    public static Rect DrawnBox(TextProperties text)
    {
        var layout = Layout(text);
        var box = new Rect(BoxOrigin(layout), new Size(layout.MaxTextWidth, layout.Height));
        return text.Background.IsEnabled ? box.Inflate(TextBackground.PaddingFactor * text.FontSize) : box;
    }

    /// <summary>D043 §2–§3: the background, then the outline, then the fill. The fill of an outlined text is its glyph
    /// geometry (the outline's own shape — ClearType fringes and a hinting offset otherwise, Step 27.1); a text without an
    /// outline is filled by <c>DrawText</c> (bold or with a background only).</summary>
    private static void DrawStyledText(DrawingContext context, TextProperties text, TextGlyphCache? glyphs, CancellationToken ct)
    {
        var layout = Layout(text);
        var origin = BoxOrigin(layout);
        if (text.Background is { IsEnabled: true, PerLine: false })   // «По строкам» is drawn before (DrawCloud)
        {
            var background = text.Background;
            var box = new Rect(origin, new Size(layout.MaxTextWidth, layout.Height)).Inflate(TextBackground.PaddingFactor * text.FontSize);
            var radius = Math.Min(background.Corner * text.FontSize, Math.Min(box.Width, box.Height) / 2);
            context.DrawRectangle(new ImmutableSolidColorBrush(Color.Parse(background.ColorHex), background.Opacity), null, box, radius, radius);
        }

        if (text.Shadow.IsEnabled) DrawShadow(context, text, origin);

        if (!text.Outline.IsEnabled)
        {
            context.DrawText(layout, origin);
            return;
        }

        var cache = glyphs ?? throw new InvalidOperationException("An outlined text needs a glyph cache (D043, variant B).");
        if (cache.Get(text, ct) is not { } geometry) return;
        var outline = text.Outline;
        // The visible width outside the glyphs is half the pen; the fill drawn over it covers the inner half.
        var pen = new ImmutablePen(new ImmutableSolidColorBrush(Color.Parse(outline.ColorHex)), 2 * outline.Thickness * text.FontSize,
            lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
        context.DrawGeometry(null, pen, geometry);
        context.DrawGeometry(new ImmutableSolidColorBrush(Color.Parse(text.ColorHex)), null, geometry);
    }

    /// <summary>D088 §2: the lines of <paramref name="text"/>'s layout in local units (its box centred on the origin); null for a
    /// blank line. Laid out like <see cref="Layout(TextProperties)"/>, whose own lines Avalonia does not show.</summary>
    internal static IReadOnlyList<RectD?> Lines(TextProperties text)
    {
        var box = Layout(text);
        var origin = BoxOrigin(box);
        var typeface = new Typeface(text.FontFamily, text.Italic ? FontStyle.Italic : FontStyle.Normal, text.Bold ? FontWeight.Bold : FontWeight.Normal);
        using var layout = new Avalonia.Media.TextFormatting.TextLayout(text.Text, typeface, text.FontSize, Brushes.White, box.TextAlignment,
            TextWrapping.Wrap, maxWidth: box.MaxTextWidth, lineHeight: box.LineHeight);
        var lines = new List<RectD?>();
        var y = origin.Y;
        foreach (var line in layout.TextLines)
        {
            lines.Add(line.Width > 0 ? new RectD(origin.X + line.Start, y, line.Width, line.Height) : null);
            y += line.Height;
        }
        return lines;
    }

    /// <summary>D088 §2: the «По строкам» background — the lines' plates and the rounded inner corners drawn opaque and faded
    /// once as a group (an opacity mask, as the outlines: their overlaps never darken). An inner corner is a ring around its
    /// circle, clipped to its square (no Geometry off the UI thread).</summary>
    private static void DrawCloud(DrawingContext context, TextProperties text, double layerOpacity)
    {
        var opacity = text.Background.Opacity * layerOpacity;
        if (!(opacity > 0)) return;
        var cloud = TextCloud.Of(Lines(text), TextBackground.PaddingFactor * text.FontSize, text.Background.Corner * text.FontSize,
            TextCloud.FlushFactor * text.FontSize);
        if (cloud.Boxes.Count == 0) return;
        var brush = new ImmutableSolidColorBrush(Color.Parse(text.Background.ColorHex));
        var bounds = cloud.Boxes.Select(b => RenderConversions.ToRect(b.Box)).Aggregate((a, b) => a.Union(b)).Inflate(2);
        using (opacity < 1 ? context.PushOpacityMask(new ImmutableSolidColorBrush(Colors.White, opacity), bounds) : default(DrawingContext.PushedState?))
        {
            foreach (var b in cloud.Boxes)
                context.DrawRectangle(brush, null, new RoundedRect(RenderConversions.ToRect(b.Box), b.TopLeft, b.TopRight, b.BottomRight, b.BottomLeft));
            foreach (var f in cloud.Fillets)
            {
                var square = RenderConversions.ToRect(f.Square);
                // A little into both plates, so no seam shows between them.
                var seam = Math.Min(f.Radius, text.FontSize * 0.04);
                var (dx, dy) = (f.Centre.X > square.Center.X ? -seam : 0, f.Centre.Y > square.Center.Y ? -seam : 0);
                var clip = new Rect(square.X + dx, square.Y + dy, square.Width + seam, square.Height + seam);
                var ring = f.Radius;         // reaches past the square's corner (√2 r) and the seam
                using (context.PushClip(clip))
                    context.DrawEllipse(null, new ImmutablePen(brush, ring), new Point(f.Centre.X, f.Centre.Y), f.Radius + ring / 2, f.Radius + ring / 2);
            }
        }
    }

    /// <summary>D075 amendment 1: «Тень» — the text in the shadow's colour, shifted by its offset; its softness drawn as copies
    /// on a small ring around the offset, each at a share of the opacity (no blur effect: off the UI thread, Preview = export).</summary>
    private static void DrawShadow(DrawingContext context, TextProperties text, Point origin)
    {
        var shadow = text.Shadow;
        var layout = Layout(text, shadow.ColorHex);
        var offset = new Vector(shadow.OffsetX * text.FontSize, shadow.OffsetY * text.FontSize);
        var blur = shadow.Blur * text.FontSize;
        if (blur < 0.5)
        {
            using (context.PushOpacity(shadow.Opacity))
                context.DrawText(layout, origin + offset);
            return;
        }
        const int Ring = 8;
        // Two rings (half and full softness) and the centre: the copies overlap toward the middle, fading outward.
        var copies = new List<Vector> { offset };
        foreach (var radius in new[] { blur * 0.5, blur })
            for (var k = 0; k < Ring; k++)
            {
                var angle = 2 * Math.PI * k / Ring;
                copies.Add(offset + new Vector(Math.Cos(angle) * radius, Math.Sin(angle) * radius));
            }
        // Where every copy overlaps (the middle of a stroke) the shadow is exactly its opacity; toward the edges it fades.
        var each = 1 - Math.Pow(1 - shadow.Opacity, 1.0 / copies.Count);
        foreach (var at in copies)
            using (context.PushOpacity(each))
                context.DrawText(layout, origin + at);
    }

    private static void DrawText(DrawingContext context, TextProperties text)
    {
        var formatted = Layout(text);
        context.DrawText(formatted, new Point(-formatted.MaxTextWidth / 2, -formatted.Height / 2));
    }

    /// <summary>
    /// The route outline (D034, <see cref="OutlineDraw"/>), in the layer's crop-local coordinates under its transform
    /// already pushed: clipped to the crop rectangle; each contour a closed polyline of segments with round caps (round
    /// joins) — no geometry objects, so it runs off the UI thread like the rest of the painter; with a keyline, every
    /// contour in the keyline colour over the full width first, then every core over the middle half, so the keyline of
    /// one hold never covers the core of another. The contours are drawn per group of one opacity
    /// (<see cref="OutlineDraw.OpacityGroups"/>; one group without animation), each group composited once with the hold's ×
    /// the layer's opacity through an opacity mask (a layer, D036 §4) — the keyline and the core of a fading hold fade
    /// together and its overlapping segments never darken; the keyline-then-core rule holds within a group.
    /// </summary>
    private static void DrawOutline(DrawingContext context, OutlineDraw op)
    {
        var localScale = Math.Sqrt(Math.Abs(op.Transform.Determinant));   // target pixels per local unit
        if (!(localScale > 0) || op.Polygons.IsEmpty) return;
        var fullWidth = Math.Max(op.StrokeWidth * op.CanvasScale, op.MinTargetStroke) / localScale;

        var bounds = RenderConversions.ToRect(op.LocalRect);
        if (op.Occlusion is not null)
        {
            // D061: people in front of the holds — the contours' pieces grouped by the hold's opacity × their visibility.
            using (context.PushClip(bounds))
            {
                foreach (var (groupOpacity, segments) in Core.People.OutlineOcclusion.Groups(op))
                {
                    var opacity = groupOpacity * op.Opacity;
                    if (!(opacity > 0)) continue;
                    using (opacity < 1 ? context.PushOpacityMask(new ImmutableSolidColorBrush(Colors.White, opacity), bounds) : default(DrawingContext.PushedState?))
                    {
                        var width = fullWidth;
                        if (op.KeylineHex is { } keyline)
                        {
                            StrokeSegments(context, segments, Pen(keyline, width));
                            width *= OutlineDraw.CoreShare;
                        }
                        StrokeSegments(context, segments, Pen(op.CoreHex, width));
                    }
                }
            }
            return;
        }
        using (context.PushClip(bounds))
        {
            foreach (var (holdOpacity, polygons) in op.OpacityGroups())
            {
                // The group's opacity — the hold's × the layer's (clip opacity, fade, dissolve) — applied once to what the
                // group drew (an opacity mask is a layer; a plain opacity would fade every segment on its own).
                var opacity = holdOpacity * op.Opacity;
                if (!(opacity > 0)) continue;
                using (opacity < 1 ? context.PushOpacityMask(new ImmutableSolidColorBrush(Colors.White, opacity), bounds) : default(DrawingContext.PushedState?))
                {
                    var width = fullWidth;
                    if (op.KeylineHex is { } keyline)
                    {
                        Stroke(context, polygons, Pen(keyline, width));
                        width *= OutlineDraw.CoreShare;
                    }
                    Stroke(context, polygons, Pen(op.CoreHex, width));
                }
            }
        }
    }

    private static void Stroke(DrawingContext context, ImmutableArray<ImmutableArray<PointD>> polygons, ImmutablePen pen)
    {
        foreach (var polygon in polygons)
        {
            for (var i = 0; i < polygon.Length; i++)
            {
                var (a, b) = (polygon[i], polygon[(i + 1) % polygon.Length]);
                context.DrawLine(pen, new Point(a.X, a.Y), new Point(b.X, b.Y));
            }
        }
    }

    private static void StrokeSegments(DrawingContext context, ImmutableArray<Core.People.OutlineSegment> segments, ImmutablePen pen)
    {
        foreach (var s in segments) context.DrawLine(pen, new Point(s.A.X, s.A.Y), new Point(s.B.X, s.B.Y));
    }

    private static ImmutablePen Pen(string hex, double width) =>
        new(new ImmutableSolidColorBrush(Color.Parse(hex)), width, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);

    private static void DrawPlaceholder(DrawingContext context, PlaceholderDraw op)
    {
        var rect = RenderConversions.ToRect(op.LocalRect);
        var shortSide = Math.Min(rect.Width, rect.Height);
        context.DrawRectangle(PlaceholderFill, new ImmutablePen(PlaceholderBorder, Math.Max(1, shortSide * 0.004)), rect);

        var label = new FormattedText(op.Label, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            Typeface.Default, Math.Max(8, shortSide * 0.06), PlaceholderText);
        context.DrawText(label, new Point(rect.Center.X - label.Width / 2, rect.Center.Y - label.Height / 2));
    }
}

/// <summary>Copies <see cref="DecodedFrame"/>s into Avalonia bitmaps. Decoded frames are BGRA with straight
/// alpha (ffmpeg <c>bgra</c>): the bitmap is <see cref="AlphaFormat.Unpremul"/>, so images with transparency
/// blend with the layers below (D018); video frames are opaque either way.</summary>
public static class FrameBitmap
{
    /// <summary><paramref name="bitmap"/> if it has the frame's size, otherwise a new one (the old one is disposed).</summary>
    public static WriteableBitmap Ensure(WriteableBitmap? bitmap, DecodedFrame frame)
    {
        if (bitmap is not null && bitmap.PixelSize.Width == frame.Width && bitmap.PixelSize.Height == frame.Height)
            return bitmap;
        bitmap?.Dispose();
        return new WriteableBitmap(new PixelSize(frame.Width, frame.Height), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Unpremul);
    }

    public static void Copy(DecodedFrame frame, WriteableBitmap bitmap) => Copy(frame, bitmap, null);

    /// <summary>D069 §7, §8: the frame's pixels with the colour correction and then a transition's effect applied in the
    /// bitmap's memory.</summary>
    public static unsafe void Copy(DecodedFrame frame, WriteableBitmap bitmap, Core.Color.ColorCorrection? color, LayerEffect effect)
    {
        Copy(frame, bitmap, color);
        if (effect.IsNone) return;
        using var target = bitmap.Lock();
        var pixels = new Span<byte>((void*)target.Address, target.RowBytes * frame.Height);
        TransitionEffects.Apply(pixels, frame.Width, frame.Height, target.RowBytes, effect);
    }

    /// <summary>D069 §7: the frame's pixels with the clip's colour correction applied on the way (the frame itself is never
    /// changed — decoders and caches share it); a neutral or null correction copies them as they are.</summary>
    public static void Copy(DecodedFrame frame, WriteableBitmap bitmap, Core.Color.ColorCorrection? color)
    {
        using var target = bitmap.Lock();
        // DecodedFrame buffers are array-backed; copy rows straight from the array.
        var source = MemoryMarshal.TryGetArray(frame.Pixels, out var segment)
            ? segment
            : new ArraySegment<byte>(frame.Pixels.ToArray());
        var rowBytes = frame.Width * DecodedFrame.BytesPerPixel;
        if (frame.Stride == rowBytes && target.RowBytes == rowBytes)
            Marshal.Copy(source.Array!, source.Offset, target.Address, rowBytes * frame.Height);   // D077 §3: one block, the same bytes
        else
            for (var y = 0; y < frame.Height; y++)
                Marshal.Copy(source.Array!, source.Offset + y * frame.Stride, target.Address + y * target.RowBytes, rowBytes);
        if (color is { IsNeutral: false })
            Correct(target.Address, target.RowBytes, frame.Width, frame.Height, Core.Color.ColorAdjust.For(color));   // in the bitmap's memory
    }

    /// <summary>D069 §7: the correction applied to the bitmap's rows in place (blocks of rows in parallel for a large picture).</summary>
    private static unsafe void Correct(nint address, int rowBytes, int width, int height, Core.Color.ColorAdjust adjust)
    {
        var bytes = width * DecodedFrame.BytesPerPixel;
        if ((long)width * height < Core.Color.ColorAdjust.ParallelPixels)
        {
            for (var y = 0; y < height; y++) adjust.ApplyRow(new Span<byte>((byte*)address + (long)y * rowBytes, bytes));
            return;
        }
        // D081 §4: blocks of rows per task (one task per row cost more than the rows).
        const int rows = Core.Color.ColorAdjust.RowsPerTask;
        Parallel.For(0, (height + rows - 1) / rows, block =>
        {
            for (int y = block * rows, end = Math.Min(height, y + rows); y < end; y++)
                adjust.ApplyRow(new Span<byte>((byte*)address + (long)y * rowBytes, bytes));
        });
    }
}
