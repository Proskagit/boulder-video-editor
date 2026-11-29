using AiVideoEditor.Core.Composition;
using AiVideoEditor.Core.Entities;
using Xunit;

namespace AiVideoEditor.Core.Tests;

/// <summary>D080 amendment 2 (the owner: cropped clips side by side): Move snaps a picture's edges and centre to the canvas's centre
/// lines and to the edges and centres of the other pictures on the frame, within the threshold, on the axes the canvas edges did
/// not take.</summary>
public class CanvasGuideSnapTests
{
    private static readonly FrameSize Canvas = new(3840, 2160);
    private static readonly FrameSize Source = new(3840, 2160);

    /// <summary>The left half of the source (1920 × 2160) — drawn 1920 px wide at scale 1.</summary>
    private static VisualProperties Half(double x) => VisualProperties.Default with { Crop = new CropRect(0, 0, 0.5, 0), PositionX = x };

    [Fact]
    public void The_right_edge_snaps_onto_the_canvas_centre()
    {
        // Drawn centred: its right edge at 2880 + x; x = −954 → 1926, 6 px from the centre line.
        var (v, gx, gy) = CanvasSnap.MoveToGuides(Canvas, Source, Half(-954), 8, Array.Empty<RectD>());
        var b = CompositionMath.Layout(Canvas, Source, v).Bounds;
        Assert.Equal(1920, b.Right, 6);
        Assert.Equal(1920, gx);
        Assert.Equal(1080, gy);                                                             // full height: its centre on the centre line
    }

    [Fact]
    public void The_centre_snaps_onto_the_canvas_centre()
    {
        var (v, gx, _) = CanvasSnap.MoveToGuides(Canvas, Source, Half(5), 8, Array.Empty<RectD>());
        Assert.Equal(0, v.PositionX, 6);
        Assert.Equal(1920, gx);
    }

    [Fact]
    public void An_edge_snaps_onto_another_pictures_edge_and_nothing_far_away_snaps()
    {
        var other = new RectD(2400, 0, 1440, 2160);                                       // another picture from x 2400
        // This one's right edge at 2880 + x: x = −486 → 2394, 6 px short of the other's left edge.
        var (v, gx, _) = CanvasSnap.MoveToGuides(Canvas, Source, Half(-486), 8, new[] { other });
        Assert.Equal(2400, CompositionMath.Layout(Canvas, Source, v).Bounds.Right, 6);
        Assert.Equal(2400, gx);

        var (far, none, _) = CanvasSnap.MoveToGuides(Canvas, Source, Half(-300), 8, new[] { other });
        Assert.Equal(-300, far.PositionX);
        Assert.Null(none);
    }

    [Fact]
    public void An_axis_the_canvas_edges_took_is_left_alone()
    {
        var raw = Half(5) with { PositionY = 3 };
        var (v, gx, gy) = CanvasSnap.MoveToGuides(Canvas, Source, raw, 8, Array.Empty<RectD>(), snapX: false);
        Assert.Equal(5, v.PositionX);
        Assert.Null(gx);
        Assert.Equal(0, v.PositionY, 6);                                                     // the centre onto the canvas's centre line
        Assert.Equal(1080, gy);
    }
}
