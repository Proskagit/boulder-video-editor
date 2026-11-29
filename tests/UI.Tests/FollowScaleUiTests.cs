using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Project;
using AiVideoEditor.Timeline;
using AiVideoEditor.UI.Common;
using AiVideoEditor.UI.Services;
using AiVideoEditor.UI.ViewModels.Panels;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AiVideoEditor.UI.Tests;

/// <summary>
/// D080, the Inspector's «Динамический масштаб» and «Масштаб, %» with the real edit service: a new followed part has the dynamic
/// scale on unless the clip was scaled by hand (the owner's answer to Q3); the field writes the climber's share (one undo step),
/// «Авто» returns to the automatic one, the check box turns it off.
/// </summary>
public sealed class FollowScaleUiTests
{
    private static readonly FrameRate Rate = FrameRate.Fps25;

    private readonly UndoRedoService _undo = new();
    private readonly ProjectService _projects;
    private readonly TimelineEditService _edit;
    private readonly StatusService _status = new();

    public FollowScaleUiTests()
    {
        _projects = new ProjectService(_undo, NullLogger<ProjectService>.Instance);
        _edit = new TimelineEditService(_projects, _undo, NullLogger<TimelineEditService>.Instance);
    }

    private Action _reshow = () => { };

    /// <summary>The shell shows the clip again after every timeline change.</summary>
    private void Reshow() => _reshow();

    private (InspectorViewModel Inspector, VideoClip Clip) Shown(double scale)
    {
        var asset = new MediaAsset
        {
            FilePath = Path.Combine(Path.GetTempPath(), "follow-scale", Guid.NewGuid().ToString("N"), "climb.mp4"), Kind = MediaKind.Video,
            Metadata = new MediaMetadata { Duration = MediaTime.FromSeconds(20), FrameRate = Rate, Width = 3840, Height = 2160 },
            AnalysisStatus = MediaAnalysisStatus.Completed
        };
        _projects.Current.MediaAssets.Add(asset);
        Assert.True(_edit.AddClip(asset.Id).Success);
        var clip = (VideoClip)_projects.Current.Timeline.VideoTracks[0].Clips[0];
        clip.Scale = scale;
        var inspector = new InspectorViewModel(_edit, _status) { Playhead = () => MediaTime.FromSeconds(4) };
        var selection = new TimelineClipSelection(clip, "climb", asset, Rate);
        _reshow = () => inspector.ShowClip(selection);
        Reshow();
        return (inspector, clip);
    }

    [Fact]
    public void Follow_on_an_unscaled_clip_has_the_dynamic_scale_at_the_automatic_share()
    {
        var (inspector, clip) = Shown(scale: 1);
        inspector.FollowEnabled = true;
        Reshow();
        Assert.True(clip.Follow!.Parts[0].DynamicScale);
        Assert.Null(clip.Follow.Parts[0].Zoom);
        Assert.True(inspector.FollowDynamicScale);
        Assert.True(inspector.FollowScaleIsAuto);
        Assert.Equal(120m, inspector.FollowScalePercent);                   // amendment 1: the automatic 120 %, whole percent
        Assert.False(inspector.FollowScaleAutoCommand.CanExecute(null));
    }

    [Fact]
    public void A_slider_dragged_over_many_values_is_one_undo_step()
    {
        // D080 amendment 1 (review): every whole percent of a drag merged into one step.
        var (inspector, clip) = Shown(scale: 1);
        inspector.FollowEnabled = true;
        Reshow();
        var now = new DateTime(2026, 11, 29, 12, 0, 0);
        inspector.ZoomClock = () => now;
        foreach (var percent in new[] { 125m, 140m, 170m, 200m })
        {
            inspector.FollowScalePercent = percent;
            Reshow();
            now += TimeSpan.FromMilliseconds(50);
        }
        Assert.Equal(2.0, clip.Follow!.Parts[0].Zoom);
        _undo.Undo();
        Assert.Null(clip.Follow!.Parts[0].Zoom);                              // back to the automatic one in one step
        Assert.True(clip.Follow.Parts[0].DynamicScale);
    }

    [Fact]
    public void The_scale_is_shown_only_with_the_playhead_inside_a_blue_part()
    {
        // D080 amendment 1 (the owner): outside the followed part there is no climber to scale on.
        var (inspector, clip) = Shown(scale: 1);
        Assert.True(_edit.SetClipFollow(clip.Id, FollowSettings.Of(new FollowPart(MediaTime.FromSeconds(6), MediaTime.FromSeconds(10), DynamicScale: true))).Success);
        Reshow();                                                              // the playhead at 4 s: before the part
        Assert.False(inspector.HasFollowScale);
        inspector.FollowDynamicScale = false;                                  // no part under the playhead: nothing changes
        Assert.True(clip.Follow!.Parts[0].DynamicScale);
    }

    [Fact]
    public void Follow_on_the_whole_clip_binds_the_climber_anew()
    {
        // D080 amendment 1 (the owner): an old pick of another part could start following another climber halfway.
        var (inspector, clip) = Shown(scale: 1);
        var old = new FollowPart(MediaTime.FromSeconds(2), MediaTime.FromSeconds(8), MediaTime.FromSeconds(3), new NormalizedPoint(0.7, 0.5));
        Assert.True(_edit.SetClipFollow(clip.Id, FollowSettings.Of(old)).Success);
        Reshow();
        inspector.FollowWholeClipCommand.Execute(null);
        Assert.True(clip.Follow!.IsWholeClip);
        Assert.False(clip.Follow.Parts[0].HasTarget);
        Assert.True(clip.Follow.Parts[0].DynamicScale);
    }

    [Fact]
    public void Follow_on_a_clip_scaled_by_hand_keeps_its_scale_and_only_centres()
    {
        var (inspector, clip) = Shown(scale: 1.5);
        inspector.FollowEnabled = true;
        Reshow();
        Assert.False(clip.Follow!.Parts[0].DynamicScale);
        Assert.False(inspector.FollowDynamicScale);
        inspector.FollowFromHereCommand.Execute(null);            // a part added the same way
        Reshow();
        Assert.All(clip.Follow!.Parts, p => Assert.False(p.DynamicScale));
    }

    [Fact]
    public void The_share_is_typed_reset_to_auto_and_turned_off_one_undo_step_each()
    {
        var (inspector, clip) = Shown(scale: 1);
        inspector.FollowEnabled = true;
        Reshow();
        inspector.FollowScalePercent = 150.4m;            // whole percent
        Reshow();
        Assert.Equal(1.5, clip.Follow!.Parts[0].Zoom);
        Assert.False(inspector.FollowScaleIsAuto);
        Assert.Equal(150m, inspector.FollowScalePercent);
        Assert.True(inspector.FollowScaleAutoCommand.CanExecute(null));

        inspector.FollowScaleAutoCommand.Execute(null);
        Reshow();
        Assert.Null(clip.Follow!.Parts[0].Zoom);
        Assert.True(inspector.FollowScaleIsAuto);

        inspector.FollowDynamicScale = false;
        Reshow();
        Assert.False(clip.Follow!.Parts[0].DynamicScale);

        _undo.Undo();
        Assert.True(clip.Follow!.Parts[0].DynamicScale);
        _undo.Undo();
        Assert.Equal(1.5, clip.Follow!.Parts[0].Zoom);
        _undo.Undo();
        Assert.Null(clip.Follow!.Parts[0].Zoom);
    }
}
