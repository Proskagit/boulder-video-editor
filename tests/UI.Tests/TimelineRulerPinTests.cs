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
}
