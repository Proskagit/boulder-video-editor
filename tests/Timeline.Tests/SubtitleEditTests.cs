using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.Core.Subtitles;
using AiVideoEditor.Project.Persistence;
using Xunit;

namespace AiVideoEditor.Timeline.Tests;

/// <summary>D087 §4: the subtitles on the timeline — their own track, replaced in one Undo, the look kept; format v31.</summary>
public class SubtitleEditTests
{
    private static readonly Func<TextProperties, (double, double)> Box = t => (400, t.FontSize * 1.2 * t.Text.Split('\n').Length);
    private static MediaTime S(double seconds) => MediaTime.FromSeconds(seconds);
    private static SubtitleCue Cue(double from, double to, string text) => new(S(from), S(to), text);

    private static IReadOnlyList<TextClip> Set(TimelineFixture f, double from, double to, params SubtitleCue[] cues)
    {
        var result = f.Service.SetSubtitles(cues, [(S(from), S(to))], Box);
        Assert.True(result.Success, result.Message);
        f.AssertValid();
        return SubtitleFile.ClipsOf(f.Project.Timeline);
    }

    [Fact]
    public void They_go_on_a_new_top_track_and_one_undo_removes_them()
    {
        var f = new TimelineFixture();
        var before = f.Snapshot();

        var clips = Set(f, 0, 10, Cue(1, 2, "Раз"), Cue(2, 4, "Два"));

        Assert.Equal(["Раз", "Два"], clips.Select(c => c.Text));
        var track = f.Project.Timeline.VideoTracks.Single(t => t.Clips.Count > 0);
        Assert.NotSame(f.V1, track);
        Assert.Equal(f.Project.Timeline.VideoTracks.Max(t => t.Order), track.Order);
        f.UndoRedo.Undo();
        Assert.Equal(before, f.Snapshot());
    }

    [Fact]
    public void A_new_recognition_replaces_only_its_span_on_the_same_track_in_the_users_look()
    {
        var f = new TimelineFixture();
        var old = Set(f, 0, 20, Cue(1, 3, "старый"), Cue(12, 14, "дальний"));
        foreach (var c in old)
        {
            c.ColorHex = "#FFCC00";
            c.PositionY -= 100;
        }
        var y = old[0].PositionY;

        var clips = Set(f, 0, 10, Cue(1, 3, "новый"), Cue(11, 13, "у края"));

        Assert.Equal(["новый", "у края", "дальний"], clips.Select(c => c.Text));
        Assert.Single(f.Project.Timeline.VideoTracks, t => t.Clips.Count > 0);
        Assert.Equal("#FFCC00", clips[0].ColorHex);
        Assert.Equal(y, clips[0].PositionY, 6);
        Assert.Equal(clips[2].TimelineStart, clips[1].TimelineEnd);   // beside the kept one, never over it
    }

    [Fact]
    public void A_neighbours_subtitle_over_the_cut_survives_a_new_recognition_of_the_next_clip()
    {
        var f = new TimelineFixture();
        Set(f, 0, 10, Cue(9.6, 10.6, "Да!"));

        Assert.Equal(["Да!", "Новое"], Set(f, 10, 20, Cue(10.2, 12, "Новое")).Select(c => c.Text));
    }

    [Fact]
    public void A_locked_track_with_replaced_subtitles_refuses_and_changes_nothing()
    {
        var f = new TimelineFixture();
        Set(f, 0, 10, Cue(1, 3, "старый"));
        f.Project.Timeline.VideoTracks.Single(t => t.Clips.Count > 0).IsLocked = true;
        var before = f.Snapshot();

        Assert.False(f.Service.SetSubtitles([Cue(1, 3, "новый")], [(S(0), S(10))], Box).Success);
        Assert.Equal(before, f.Snapshot());
    }

    [Fact]
    public void The_mark_survives_a_split_and_a_save_and_an_ordinary_text_writes_none()
    {
        var f = new TimelineFixture();
        var clip = Set(f, 0, 10, Cue(1, 5, "Раз"))[0];
        Assert.True(f.Service.Split(S(3), [clip.Id]).Success);
        Assert.Equal(2, SubtitleFile.ClipsOf(f.Project.Timeline).Count);

        var json = ProjectSerializer.Serialize(f.Project, @"C:\P");
        var loaded = ProjectSerializer.Deserialize(json, @"C:\P", _ => true);
        Assert.Equal(2, SubtitleFile.ClipsOf(loaded.Timeline).Count);
        Assert.Equal(json, ProjectSerializer.Serialize(loaded, @"C:\P"));
        // Before v31 the member is not known.
        Assert.Empty(SubtitleFile.ClipsOf(ProjectSerializer.Deserialize(json.Replace("\"formatVersion\": 33", "\"formatVersion\": 30"), @"C:\P", _ => true).Timeline));

        foreach (var c in SubtitleFile.ClipsOf(f.Project.Timeline)) c.IsSubtitle = false;
        Assert.DoesNotContain("\"subtitle\"", ProjectSerializer.Serialize(f.Project, @"C:\P"));
    }
}
