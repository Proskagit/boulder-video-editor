using System.Xml.Linq;
using Xunit;

namespace AiVideoEditor.UI.Tests;

/// <summary>D080 amendment 2 (the owner): the time ruler, its range bar and the markers' corner stay at the top while the tracks
/// scroll down (TimelineView.PinRuler moves them by the vertical offset), drawn over the tracks and under the playhead.</summary>
public sealed class TimelineRulerPinTests
{
    private static XDocument Timeline()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "AiVideoEditor.sln"))) root = root.Parent;
        return XDocument.Load(Path.Combine(root!.FullName, "src", "UI", "Views", "Panels", "TimelineView.axaml"));
    }

    private static string? Attr(XElement e, string name) => e.Attributes().FirstOrDefault(a => a.Name.LocalName == name)?.Value;

    [Fact]
    public void The_pinned_parts_are_named_and_drawn_over_the_tracks_and_under_the_playhead()
    {
        var all = Timeline().Descendants().ToList();
        int Z(string name) => int.Parse(Attr(all.Single(e => Attr(e, "Name") == name), "ZIndex") ?? "0");
        Assert.True(Z("Ruler") >= 5 && Z("RangeBar") > Z("Ruler") && Z("HeaderCorner") >= 5);
        var playhead = all.Single(e => e.Name.LocalName == "Canvas" && e.Elements().Any(r => (Attr(r, "Canvas.Left") ?? "") == "{Binding PlayheadX}"));
        Assert.True(int.Parse(Attr(playhead, "ZIndex") ?? "0") > Z("RangeBar"));
        var code = File.ReadAllText(Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(
            Path.GetDirectoryName(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar))))))!, "src", "UI", "Views", "Panels", "TimelineView.axaml.cs"));
        Assert.Contains("PinRuler(ContentScroll.Offset.Y)", code);
    }

    /// <summary>D083 §1 (the owner, v1.15.0: the markers' buttons were drawn over a track's buttons): the headers scroll as far as the
    /// tracks (a pad as tall as the tracks' horizontal scroll bar ends them), the corner covers the header's whole width and is
    /// pinned by the headers' own offset.</summary>
    [Fact]
    public void The_headers_scroll_as_far_as_the_tracks_and_the_corner_covers_their_width()
    {
        var all = Timeline().Descendants().ToList();
        var corner = all.Single(e => Attr(e, "Name") == "HeaderCorner");
        Assert.Equal("Stretch", Attr(corner, "HorizontalAlignment"));
        Assert.NotNull(Attr(corner, "Background"));
        var headers = all.Single(e => Attr(e, "Name") == "HeaderScroll").Elements().Single();
        Assert.Equal("HeaderScrollPad", Attr(headers.Elements().Last(), "Name"));

        Assert.Equal(12, AiVideoEditor.UI.Views.Panels.TimelineView.HorizontalBarRoom(300, 288));
        Assert.Equal(0, AiVideoEditor.UI.Views.Panels.TimelineView.HorizontalBarRoom(300, 300));
        Assert.Equal(0, AiVideoEditor.UI.Views.Panels.TimelineView.HorizontalBarRoom(double.NaN, 288));
        var code = File.ReadAllText(Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(
            Path.GetDirectoryName(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar))))))!, "src", "UI", "Views", "Panels", "TimelineView.axaml.cs"));
        Assert.Contains("var y = HeaderScroll.Offset.Y;", code);
    }
}
