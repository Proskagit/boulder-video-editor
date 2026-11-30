using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Project;
using AiVideoEditor.Timeline;
using AiVideoEditor.UI.Services;
using AiVideoEditor.UI.ViewModels.Panels;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AiVideoEditor.UI.Tests;

/// <summary>
/// D084 §1 (b), backlog FU-TL.1 (b): after «Обрезать слева» (Q) that the magnetic main track closes up, and after deleting a
/// clip (Delete, Ripple Delete), the playhead goes to the place of the cut — with a seek, outside the Undo step.
/// </summary>
public sealed class PlayheadAfterCutUiTests
{
    private static readonly FrameRate Rate = FrameRate.Default;

    private readonly UndoRedoService _undo = new();
    private readonly ProjectService _projects;
    private readonly TimelineEditService _edit;
    private readonly StatusService _status = new();
    private readonly EditingLock _lock = new();

    public PlayheadAfterCutUiTests()
    {
        _projects = new ProjectService(_undo, NullLogger<ProjectService>.Instance);
        _edit = new TimelineEditService(_projects, _undo, NullLogger<TimelineEditService>.Instance);
    }

    private TimelineViewModel Timeline() => new(_projects, _edit, _status, NullLogger<TimelineViewModel>.Instance, _lock);

    private Track V1 => _projects.Current.Timeline.VideoTracks[0];
    private static MediaTime F(long n) => MediaTime.FromFrame(n, Rate);
    private static (long, long) Frames(Clip c) => (c.TimelineStart.ToNearestFrame(Rate), c.TimelineEnd.ToNearestFrame(Rate));

    private static TextClip Text(Track track, long start, long end)
    {
        var clip = new TextClip { Text = "T", TimelineStart = F(start), Duration = F(end) - F(start) };
        track.Clips.Add(clip);
        return clip;
    }

    private static void Select(TimelineViewModel timeline, params Clip[] clips)
    {
        foreach (var clip in clips)
            timeline.OnClipPressed(timeline.Tracks.SelectMany(t => t.Clips).Single(c => c.Id == clip.Id), toggle: true);
    }

    [Fact]
    public void Q_on_the_magnetic_main_track_takes_the_playhead_to_the_cut()
    {
        Text(V1, 0, 100);
        var b = Text(V1, 100, 200);
        _projects.Current.Timeline.MagneticMainTrack = true;
        var timeline = Timeline();
        Select(timeline, b);
        timeline.SetPlayhead(F(140));
        var seeks = new List<MediaTime>();
        timeline.SeekRequested += (_, at) => seeks.Add(at);

        timeline.TrimStartToPlayheadCommand.Execute(null);

        Assert.Equal((100L, 160L), Frames(b));                    // the magnet closed the gap
        Assert.Equal(F(100), timeline.Playhead);                  // the frame that was at the playhead
        Assert.Equal(new[] { F(100) }, seeks);
    }

    [Fact]
    public void Q_without_the_magnet_leaves_the_playhead_at_the_cut_it_already_stands_on()
    {
        var a = Text(V1, 0, 100);
        var timeline = Timeline();
        Select(timeline, a);
        timeline.SetPlayhead(F(30));

        timeline.TrimStartToPlayheadCommand.Execute(null);

        Assert.Equal((30L, 100L), Frames(a));
        Assert.Equal(F(30), timeline.Playhead);
    }

    [Fact]
    public void Delete_takes_the_playhead_to_where_the_deleted_clips_began()
    {
        Text(V1, 0, 100);
        var b = Text(V1, 100, 200);
        var c = Text(V1, 200, 300);
        _projects.Current.Timeline.MagneticMainTrack = true;
        var timeline = Timeline();
        Select(timeline, b, c);
        timeline.SetPlayhead(F(250));

        timeline.DeleteSelectedCommand.Execute(null);

        Assert.Equal(F(100), timeline.Playhead);
    }

    [Fact]
    public void Ripple_delete_takes_the_playhead_to_the_cut()
    {
        Text(V1, 0, 100);
        var b = Text(V1, 100, 200);
        var c = Text(V1, 200, 300);
        var timeline = Timeline();
        Select(timeline, b);
        timeline.SetPlayhead(F(20));

        timeline.RippleDeleteCommand.Execute(null);

        Assert.Equal((100L, 200L), Frames(c));
        Assert.Equal(F(100), timeline.Playhead);
    }

    [Fact]
    public void A_refused_delete_leaves_the_playhead()
    {
        var a = Text(V1, 0, 100);
        var timeline = Timeline();
        Select(timeline, a);
        V1.IsLocked = true;
        timeline.SetPlayhead(F(50));

        timeline.DeleteSelectedCommand.Execute(null);

        Assert.Equal(F(50), timeline.Playhead);
    }
}
