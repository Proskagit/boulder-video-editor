using AiVideoEditor.Core.Composition;
using Xunit;

namespace AiVideoEditor.Core.Tests;

/// <summary>D088 §2: the «По строкам» background's shape — a plate per line, near edges made flush, outer and inner corners
/// rounded as far as a line and a step have room; a blank line or a wide spacing parts it.</summary>
public sealed class TextCloudTests
{
    private static RectD Line(double y, double width) => new(-width / 2, y, width, 40);

    [Fact]
    public void One_line_is_one_rounded_plate()
    {
        var cloud = TextCloud.Of(new RectD?[] { Line(0, 200) }, 10, 15, 9);
        Assert.Equal(new CloudBox(new RectD(-110, -10, 220, 60), 15, 15, 15, 15), Assert.Single(cloud.Boxes));
        Assert.Empty(cloud.Fillets);
        Assert.Equal(30, TextCloud.Of(new RectD?[] { Line(0, 200) }, 10, 500, 9).Boxes[0].TopLeft);   // a capsule at most
    }

    [Fact]
    public void A_narrow_line_under_a_wide_one_gets_rounded_inner_corners()
    {
        var cloud = TextCloud.Of(new RectD?[] { Line(0, 300), Line(40, 100) }, 10, 12, 9);
        Assert.Equal((12, 12, 12, 12), Corners(cloud.Boxes[0]));
        Assert.Equal((0, 0, 12, 12), Corners(cloud.Boxes[1]));          // hidden in the wide plate above; its own ends round
        Assert.Equal(2, cloud.Fillets.Count);
        Assert.Contains(new CloudFillet(new PointD(72, 62), 12, new RectD(60, 50, 12, 12)), cloud.Fillets);
        Assert.Contains(new CloudFillet(new PointD(-72, 62), 12, new RectD(-72, 50, 12, 12)), cloud.Fillets);
    }

    [Fact]
    public void A_wide_line_under_a_narrow_one_is_the_mirror()
    {
        var cloud = TextCloud.Of(new RectD?[] { Line(0, 100), Line(40, 300) }, 10, 12, 9);
        Assert.Equal((12, 12, 0, 0), Corners(cloud.Boxes[0]));
        Assert.Equal((12, 12, 12, 12), Corners(cloud.Boxes[1]));
        Assert.Contains(new CloudFillet(new PointD(72, 18), 12, new RectD(60, 18, 12, 12)), cloud.Fillets);
    }

    [Fact]
    public void Near_edges_become_one_and_a_small_step_gets_a_smaller_rounding()
    {
        var flush = TextCloud.Of(new RectD?[] { Line(0, 200), Line(40, 210) }, 10, 12, 9);
        Assert.Equal((230.0, 230.0), (flush.Boxes[0].Box.Width, flush.Boxes[1].Box.Width));
        Assert.Empty(flush.Fillets);

        var step = TextCloud.Of(new RectD?[] { Line(0, 200), Line(40, 230) }, 10, 12, 9);   // 15 a side: two halves of 7.5
        Assert.All(step.Fillets, f => Assert.Equal(7.5, f.Radius));
        Assert.Equal((7.5, 7.5, 12, 12), Corners(step.Boxes[1]));
    }

    [Fact]
    public void A_blank_line_and_a_wide_spacing_part_the_shape()
    {
        var blank = TextCloud.Of(new RectD?[] { Line(0, 100), null, Line(80, 300) }, 10, 12, 9);
        var wide = TextCloud.Of(new RectD?[] { Line(0, 100), Line(70, 300) }, 10, 12, 9);
        foreach (var cloud in new[] { blank, wide })
        {
            Assert.Equal(2, cloud.Boxes.Count);
            Assert.All(cloud.Boxes, b => Assert.Equal((12, 12, 12, 12), Corners(b)));
            Assert.Empty(cloud.Fillets);
        }
        Assert.Empty(TextCloud.Of(new RectD?[] { null }, 10, 12, 9).Boxes);
    }

    private static (double, double, double, double) Corners(CloudBox b) => (b.TopLeft, b.TopRight, b.BottomRight, b.BottomLeft);
}
