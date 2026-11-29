using AiVideoEditor.Core.Common;
using AiVideoEditor.Project;
using AiVideoEditor.UI.Common;
using AiVideoEditor.UI.Controls;
using AiVideoEditor.UI.ViewModels.Panels;
using AiVideoEditor.UI.Views.Panels;
using Avalonia.LogicalTree;
using Xunit;

namespace AiVideoEditor.UI.Tests;

/// <summary>D080 §2 (the owner's order of 2026-11-24): the Inspector's sections of a clip, top to bottom.</summary>
[Collection(AvaloniaControlsCollection.Name)]
public sealed class InspectorSectionOrderTests
{
    private static List<string> SectionIds() =>
        new InspectorView().GetLogicalDescendants().OfType<InspectorSection>().Select(s => s.SectionId ?? "").ToList();

    [Fact]
    public void A_clip_reads_transform_follow_holds_fit_colour_timing_audio_and_clip_last()
    {
        var ids = SectionIds();
        string[] order = { "frame", "template", "text", "text.animation", "people", "holds", "training", "fit", "color", "timing", "audio", "clip" };
        var at = order.Select(id => ids.IndexOf(id)).ToList();
        Assert.DoesNotContain(-1, at);
        Assert.Equal(at.OrderBy(i => i), at);
    }

    [Fact]
    public void The_rail_lists_its_groups_in_the_order_of_the_sections_clip_last()
    {
        // D080 amendment 1 (the owner): «Клип» was first on the rail while its section is last in the list.
        var undo = new UndoRedoService();
        var projects = new AiVideoEditor.Project.ProjectService(undo, Microsoft.Extensions.Logging.Abstractions.NullLogger<AiVideoEditor.Project.ProjectService>.Instance);
        var edit = new AiVideoEditor.Timeline.TimelineEditService(projects, undo, Microsoft.Extensions.Logging.Abstractions.NullLogger<AiVideoEditor.Timeline.TimelineEditService>.Instance);
        var rail = new InspectorViewModel(edit, new AiVideoEditor.UI.Services.StatusService()).Categories.Select(c => c.Category).ToList();
        Assert.Equal(new[] { InspectorCategory.Transform, InspectorCategory.Text, InspectorCategory.People, InspectorCategory.Holds,
            InspectorCategory.Fit, InspectorCategory.Color, InspectorCategory.Timing, InspectorCategory.Audio, InspectorCategory.Clip }, rail);
        // Each section's anchor names its group, in the same order down the list.
        var tags = new InspectorView().GetLogicalDescendants().OfType<Avalonia.Controls.Panel>()
            .Where(p => p.Classes.Contains("category") && p.Children.OfType<InspectorSection>().Any(s => !(s.SectionId ?? "").StartsWith("group.")))
            .Select(p => Enum.Parse<InspectorCategory>((string)p.Tag!)).Distinct().ToList();
        Assert.Equal(rail, tags);
    }

    [Fact]
    public void A_group_reads_frame_holds_colour_audio()
    {
        var ids = SectionIds();
        string[] order = { "group.frame", "group.holds", "group.color", "group.audio" };
        var at = order.Select(id => ids.IndexOf(id)).ToList();
        Assert.DoesNotContain(-1, at);
        Assert.Equal(at.OrderBy(i => i), at);
    }
}
