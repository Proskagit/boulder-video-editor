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

/// <summary>D080 amendment 1 (the owner's check of 1.14.0): the magnet belongs to the main track only — a clip on another video
/// track moved a little stays where it is dropped (no pull to the left).</summary>
public sealed class Phase61AmendmentTests : IDisposable
{
    private static readonly FrameRate Rate = FrameRate.Fps25;
    private readonly UndoRedoService _undo = new();
    private readonly ProjectService _projects;
    private readonly TimelineEditService _edit;
    private readonly TimelineViewModel _t;
    private readonly string _root = Path.Combine(Path.GetTempPath(), "aive-p61a-" + Guid.NewGuid().ToString("N"));

    public Phase61AmendmentTests()
    {
        _projects = new ProjectService(_undo, NullLogger<ProjectService>.Instance, applicationDefaultsInNewProjects: true);
        _edit = new TimelineEditService(_projects, _undo, NullLogger<TimelineEditService>.Instance);
        _t = new TimelineViewModel(_projects, _edit, new StatusService(), NullLogger<TimelineViewModel>.Instance);
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); } catch (IOException) { }
    }

    private static MediaTime F(long n) => MediaTime.FromFrame(n, Rate);
    private double X(long frames) => TimelineCoordinateMapper.TimeToX(F(frames), _t.PixelsPerSecond);
    private TimelineClipViewModel Vm(Clip c) => _t.Tracks.SelectMany(x => x.Clips).Single(v => v.Id == c.Id);
    private TimelineTrackViewModel RowOf(Clip c) => _t.Tracks.Single(r => r.Clips.Contains(Vm(c)));
    private static (long, long) Span(Clip c) => (c.TimelineStart.ToNearestFrame(Rate), c.TimelineEnd.ToNearestFrame(Rate));

    private MediaAsset Asset(long length, bool audio)
    {
        var asset = new MediaAsset
        {
            FilePath = Path.Combine(_root, Guid.NewGuid().ToString("N") + ".mp4"), Kind = MediaKind.Video,
            AnalysisStatus = MediaAnalysisStatus.Completed,
            Metadata = new MediaMetadata
            {
                Duration = F(length), FrameRate = Rate, AvgFrameRate = Rate, Width = 1920, Height = 1080,
                AudioCodec = audio ? "aac" : null
            }
        };
        _projects.AddMediaAssets(new[] { asset });
        return asset;
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void A_clip_on_the_second_video_track_moved_a_little_stays_where_it_is_dropped(bool audio, bool snapping)
    {
        _t.SnappingEnabled = snapping;
        Assert.True(_edit.AddClip(Asset(500, audio).Id).Success);                       // V1: 0–500, the magnet on
        Assert.True(_projects.Current.Timeline.MagneticMainTrack);
        var v2 = new Track { Type = TrackType.Video, Name = "V2", Order = 1 };
        _projects.Current.Timeline.VideoTracks.Add(v2);
        _projects.NotifyTimelineChanged();
        Assert.True(_edit.AddClip(Asset(100, audio).Id, v2.Id, F(200)).Success);        // dropped at 200
        var clip = v2.Clips.OfType<VideoClip>().Single();
        Assert.Equal((200L, 300L), Span(clip));

        Assert.True(_t.OnClipPressed(Vm(clip), toggle: false));
        _t.BeginMove(X(250));
        _t.UpdateGesture(X(263), RowOf(clip));                                            // a little to the right
        _t.EndGesture();
        Assert.Equal((213L, 313L), Span(clip));

        Assert.True(_t.OnClipPressed(Vm(clip), toggle: false));
        _t.BeginMove(X(260));
        _t.UpdateGesture(X(240), RowOf(clip));                                            // a little to the left
        _t.EndGesture();
        Assert.Equal((193L, 293L), Span(clip));
    }

    [Fact]
    public void A_track_moved_below_V1_is_not_the_main_track_and_the_magnet_leaves_it_and_the_texts_over_it()
    {
        // D080 amendment 2 (the owner's project 25.11.26): V3 moved under V1 with ▲▼; the magnet turned on pulled its clips and
        // the texts over them to the left.
        _projects.Current.Timeline.MagneticMainTrack = false;
        Assert.True(_edit.AddClip(Asset(500, audio: false).Id).Success);               // V1: 0–500
        var v1 = _projects.Current.Timeline.VideoTracks[0];
        var v3 = new Track { Type = TrackType.Video, Name = "V3", Order = 1 };
        _projects.Current.Timeline.VideoTracks.Add(v3);
        _projects.NotifyTimelineChanged();
        Assert.True(_edit.AddClip(Asset(100, audio: false).Id, v3.Id, F(300)).Success);
        var side = v3.Clips.Single();
        Assert.True(_edit.AddTextClip(F(320)).Success);                                   // a text over the V3 clip, on its own track
        var text = _projects.Current.Timeline.VideoTracks.SelectMany(t => t.Clips).OfType<TextClip>().Single();
        Assert.True(_edit.MoveTrack(v3.Id, -1).Success);                                  // V3 under V1
        Assert.True(v3.Order < v1.Order);
        Assert.Same(v1, _projects.Current.Timeline.MainVideoTrack);

        Assert.True(_edit.SetMagneticMainTrack(true).Success);
        Assert.Equal((300L, 400L), Span(side));
        Assert.Equal(320L, text.TimelineStart.ToNearestFrame(Rate));

        // A clip on V3 moved right stays there.
        Assert.True(_t.OnClipPressed(Vm(side), toggle: false));
        _t.BeginMove(X(350));
        _t.UpdateGesture(X(380), RowOf(side));
        _t.EndGesture();
        Assert.Equal((330L, 430L), Span(side));
    }
}
