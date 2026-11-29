using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.People;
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
    public void On_a_part_with_keyframes_the_switch_and_the_zoom_go_into_the_keyframe_on_the_playhead()
    {
        // D080 amendment 3 (the owner): the dynamic scale kept per keyframe — on at one keyframe, off at the next.
        var (inspector, clip) = Shown(scale: 1);
        var keys = new AiVideoEditor.Core.Composition.TransformKeyframes(System.Collections.Immutable.ImmutableArray.Create(
            new AiVideoEditor.Core.Composition.TransformKeyframe(Guid.NewGuid(), MediaTime.FromSeconds(4), 0, 0, 1)));
        Assert.True(_edit.SetClipFollow(clip.Id, FollowSettings.Of(new FollowPart(Keyframes: keys))).Success);
        Reshow();                                                               // the playhead at 4 s: on the keyframe
        Assert.True(inspector.HasFollowScale);
        Assert.False(inspector.FollowDynamicScale);

        inspector.FollowDynamicScale = true;
        Reshow();
        var key = Assert.Single(clip.Follow!.Parts[0].Keyframes!.Keys);
        Assert.Equal(FollowZoom.AutoZoom, key.Zoom);
        Assert.False(clip.Follow.Parts[0].DynamicScale);                        // the part's own switch untouched
        Assert.True(inspector.FollowDynamicScale);
        Assert.Equal(120m, inspector.FollowScalePercent);

        inspector.FollowScalePercent = 150;
        Reshow();
        Assert.Equal(1.5, clip.Follow!.Parts[0].Keyframes!.Keys[0].Zoom);

        inspector.FollowDynamicScale = false;
        Reshow();
        Assert.Null(clip.Follow!.Parts[0].Keyframes!.Keys[0].Zoom);
    }

    [Theory]
    [InlineData(true)]     // dynamic → static
    [InlineData(false)]    // static → dynamic
    public void A_keyframe_added_between_a_dynamic_and_a_static_one_keeps_the_scale_drawn_there(bool dynamicFirst)
    {
        // D080 amendment 3 (review): the frame's value there is the scale Follow draws (the blend), static — no jump.
        var (_, clip) = Shown(scale: 1);
        var keys = new AiVideoEditor.Core.Composition.TransformKeyframes(System.Collections.Immutable.ImmutableArray.Create(
            new AiVideoEditor.Core.Composition.TransformKeyframe(Guid.NewGuid(), MediaTime.FromSeconds(2), 0, 0, 1, Zoom: dynamicFirst ? 1.6 : null),
            new AiVideoEditor.Core.Composition.TransformKeyframe(Guid.NewGuid(), MediaTime.FromSeconds(8), 0, 0, 1.2, Zoom: dynamicFirst ? null : 1.6)));
        Assert.True(_edit.SetClipFollow(clip.Id, FollowSettings.Of(new FollowPart(Keyframes: keys))).Success);
        var editor = new TransformKeyframeEditor(_edit, () => Rate) { DrawnScaleAt = (_, _) => 1.47 };
        var frame = editor.FrameOf(clip, MediaTime.FromSeconds(5));
        Assert.True(editor.Toggle(clip, frame).Result.Success);
        var added = clip.Follow!.Parts[0].Keyframes!.Keys[1];
        Assert.Equal(1.47, added.Scale, 6);
        Assert.Null(added.Zoom);
    }

    [Fact]
    public void Removing_the_last_dynamic_keyframe_leaves_the_dynamic_scale_as_the_parts_own()
    {
        var (_, clip) = Shown(scale: 1);
        var id = Guid.NewGuid();
        var keys = new AiVideoEditor.Core.Composition.TransformKeyframes(System.Collections.Immutable.ImmutableArray.Create(
            new AiVideoEditor.Core.Composition.TransformKeyframe(id, MediaTime.FromSeconds(2), 30, 0, 1, Zoom: 1.4)));
        Assert.True(_edit.SetClipFollow(clip.Id, FollowSettings.Of(new FollowPart(Keyframes: keys))).Success);
        var editor = new TransformKeyframeEditor(_edit, () => Rate);
        Assert.True(editor.Delete(clip, new KeyframeOwner(clip.Id, 0), id).Success);
        var part = clip.Follow!.Parts[0];
        Assert.Null(part.Keyframes);
        Assert.True(part.DynamicScale);
        Assert.Equal(1.4, part.Zoom);
        Assert.Equal(30, part.OffsetX);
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
