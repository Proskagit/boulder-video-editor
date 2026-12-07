using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using Xunit;

namespace AiVideoEditor.Timeline.Tests;

/// <summary>D086 amendment 3: an audio track a move to another track or a deletion leaves empty goes with it; which ones stay.</summary>
public class EmptiedAudioTrackTests
{
    /// <summary>A1–A3 (and A4, empty, the user's); one audio clip on A3.</summary>
    private static (TimelineFixture F, AudioClip Clip, List<Track> Tracks) Layout()
    {
        var f = new TimelineFixture();
        for (var i = 0; i < 3; i++) Assert.True(f.Service.AddTrack(TrackType.Audio).Success);
        var tracks = f.Project.Timeline.AudioTracks;
        var added = f.Service.AddClip(f.Audio(10).Id, tracks[2].Id, MediaTime.Zero);
        Assert.True(added.Success, added.Message);
        return (f, (AudioClip)tracks[2].Clips.Single(), tracks);
    }

    [Fact]
    public void The_track_a_clip_is_dragged_off_is_removed_and_undo_brings_it_back()
    {
        var (f, clip, tracks) = Layout();
        var (a2, a3, a4) = (tracks[1], tracks[2], tracks[3]);
        var before = f.Snapshot();

        Assert.True(f.Service.MoveClips(new[] { clip.Id }, 0, a2.Id).Success);
        Assert.Contains(clip, a2.Clips);
        Assert.DoesNotContain(a3, tracks);
        Assert.Contains(a4, tracks);                                  // an empty track the user made stays
        f.AssertValid();

        f.UndoRedo.Undo();
        Assert.Equal(before, f.Snapshot());
        Assert.Equal(4, tracks.Count);
        f.UndoRedo.Redo();
        Assert.Equal(3, tracks.Count);
    }

    [Fact]
    public void The_first_track_a_track_with_clips_left_and_a_voice_track_of_a_ducking_stay()
    {
        var (f, clip, tracks) = Layout();
        var (a1, a2, a3) = (tracks[0], tracks[1], tracks[2]);
        Assert.True(f.Service.AddClip(f.Audio(10).Id, a3.Id, MediaTime.FromSeconds(20)).Success);
        Assert.True(f.Service.MoveClips(new[] { clip.Id }, 0, a1.Id).Success);
        Assert.Contains(a3, tracks);                                  // another clip is still there

        Assert.True(f.Service.MoveClips(new[] { clip.Id }, 0, a2.Id).Success);
        Assert.Contains(a1, tracks);                                  // the first audio track

        a1.Ducking = new Core.Audio.DuckingSettings(a2.Id, -15, 250, 500, 50);
        Assert.True(f.Service.MoveClips(new[] { clip.Id }, 0, a3.Id).Success);
        Assert.Contains(a2, tracks);                                  // A1 listens to it
        f.AssertValid();
    }

    [Theory]
    [InlineData("delete")]
    [InlineData("ripple")]
    [InlineData("media")]
    public void The_track_whose_last_clip_is_deleted_goes_and_undo_brings_it_back_with_its_volume(string how)
    {
        var (f, clip, tracks) = Layout();
        var (a1, a3, a4) = (tracks[0], tracks[2], tracks[3]);
        a3.Volume = 0.4;
        Assert.True(f.Service.AddClip(f.Audio(5).Id, a1.Id, MediaTime.FromSeconds(60)).Success);
        var before = f.Snapshot();

        var result = how switch
        {
            "delete" => f.Service.DeleteClips(new[] { clip.Id }),
            "ripple" => f.Service.RippleDeleteClips(new[] { clip.Id }),
            _ => f.Service.RemoveMediaMany(new[] { clip.MediaAssetId }),
        };
        Assert.True(result.Success, result.Message);
        Assert.DoesNotContain(a3, tracks);
        Assert.Contains(a4, tracks);                                  // an empty track the user made stays
        f.AssertValid();

        f.UndoRedo.Undo();
        Assert.Equal(before, f.Snapshot());
        Assert.Contains(a3, tracks);
        Assert.Equal(0.4, a3.Volume);

        Assert.True(f.Service.DeleteClips(a1.Clips.Select(c => c.Id).ToList()).Success);
        Assert.Contains(a1, tracks);                                  // the first audio track stays, empty
    }

    [Fact]
    public void Clips_cut_off_a_track_that_went_with_them_are_pasted_on_a_free_track_or_a_new_one()
    {
        var (f, clip, tracks) = Layout();
        var (a1, a2) = (tracks[0], tracks[1]);
        Assert.True(f.Service.AddClip(f.Audio(10).Id, a1.Id, MediaTime.Zero).Success);          // A1 busy at 0–10 s
        var cut = f.Service.CopyClips(new[] { clip.Id })!;
        Assert.True(f.Service.DeleteClips(new[] { clip.Id }).Success);

        var first = f.Service.PasteClips(cut, MediaTime.Zero);
        Assert.True(first.Success, first.Message);
        Assert.Contains(a2.Clips, c => c.Id == first.ClipIds.Single());                       // the nearest free there
        Assert.True(f.Service.PasteClips(cut, MediaTime.Zero).Success);                        // A4, empty
        var count = tracks.Count;
        var last = f.Service.PasteClips(cut, MediaTime.Zero);
        Assert.True(last.Success, last.Message);
        Assert.Equal(count + 1, tracks.Count);                                                  // none free: a new one
        f.AssertValid();
        f.UndoRedo.Undo();
        Assert.Equal(count, tracks.Count);
    }

    [Fact]
    public void A_move_in_time_keeps_the_track()
    {
        var (f, clip, tracks) = Layout();
        Assert.True(f.Service.MoveClips(new[] { clip.Id }, 50).Success);
        Assert.Equal(4, tracks.Count);
    }
}
