using System.Collections.Immutable;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Highlights;
using AiVideoEditor.Core.Music;
using AiVideoEditor.Core.Playback;
using Xunit;

namespace AiVideoEditor.Core.Tests.Music;

/// <summary>D086 Q5 А / Q7 А: the energy of the footage, the segments (cuts, levels, the minimum), the clips covered, the motion of
/// frames.</summary>
public class FootageSegmentsTests
{
    private const float Still = 0.002f, Busy = 0.4f;

    /// <summary>A file's features: <paramref name="seconds"/> long, each second still and quiet or busy and loud.</summary>
    private static HighlightFeatures File(int seconds, Func<int, bool> busy)
    {
        var people = new byte[seconds]; var height = new float[seconds]; var db = new float[seconds];
        var flux = new float[seconds]; var climbing = new byte[seconds]; var motion = new float[seconds];
        for (var i = 0; i < seconds; i++)
        {
            var b = busy(i);
            (people[i], db[i], motion[i]) = b ? ((byte)3, -12f, Busy) : ((byte)0, -60f, Still);
        }
        return new HighlightFeatures(MediaTime.FromSeconds(seconds), people.ToImmutableArray(), height.ToImmutableArray(),
            db.ToImmutableArray(), flux.ToImmutableArray(), "fake", climbing.ToImmutableArray(), motion.ToImmutableArray());
    }

    private sealed class Timeline
    {
        public Project Project { get; } = new();
        public Dictionary<Guid, HighlightFeatures> Features { get; } = new();

        public Timeline() => Project.Timeline.VideoTracks.Add(new Track { Type = TrackType.Video });

        /// <summary>A clip of <paramref name="length"/> s at <paramref name="start"/> s showing its own file from 0 (or no features).</summary>
        public VideoClip Add(double start, double length, HighlightFeatures? features, ClipSpeed? speed = null, int track = 0)
        {
            var asset = new MediaAsset { FilePath = $"{Guid.NewGuid():N}.mp4", Kind = MediaKind.Video };
            Project.MediaAssets.Add(asset);
            var s = speed ?? ClipSpeed.Normal;
            var clip = new VideoClip
            {
                MediaAssetId = asset.Id,
                SourceIn = MediaTime.Zero,
                SourceOut = new MediaTime(MediaTime.FromSeconds(length).Ticks * s.Numerator / s.Denominator),
                TimelineStart = MediaTime.FromSeconds(start),
                Duration = MediaTime.FromSeconds(length),
                Speed = s,
            };
            while (Project.Timeline.VideoTracks.Count <= track) Project.Timeline.VideoTracks.Add(new Track { Type = TrackType.Video });
            Project.Timeline.VideoTracks[track].Clips.Add(clip);
            if (features is not null) Features[asset.Id] = features;
            return clip;
        }

        public IReadOnlyList<MusicSegment> Segments(params Guid[] selected) =>
            FootageSegments.Of(FootageSegments.ClipsOf(Project, selected), Features);
    }

    [Fact]
    public void A_calm_clip_then_an_intense_one_are_two_segments_cut_at_the_cut()
    {
        var t = new Timeline();
        t.Add(0, 60, File(60, _ => false));
        t.Add(60, 60, File(60, _ => true));
        var s = t.Segments();
        Assert.Equal(2, s.Count);
        Assert.Equal((MediaTime.Zero, MediaTime.FromSeconds(60), MusicSpeed.VeryLow), (s[0].Start, s[0].End, s[0].Speed));
        Assert.Equal((MediaTime.FromSeconds(60), MediaTime.FromSeconds(120), MusicSpeed.VeryHigh), (s[1].Start, s[1].End, s[1].Speed));
        Assert.Equal("calm", s[0].MoodTags[0]);
        Assert.Equal("energetic", s[1].MoodTags[0]);
    }

    [Fact]
    public void Short_clips_of_one_level_join_and_a_short_burst_goes_into_its_neighbour()
    {
        var t = new Timeline();
        for (var i = 0; i < 6; i++) t.Add(i * 10, 10, File(10, _ => false));   // 60 s of calm in six clips
        t.Add(60, 10, File(10, _ => true));                                      // a 10 s burst
        t.Add(70, 40, File(40, _ => false));
        var s = Assert.Single(t.Segments());
        Assert.Equal((MediaTime.Zero, MediaTime.FromSeconds(110)), (s.Start, s.End));
        Assert.True(s.Speed <= MusicSpeed.Low);
    }

    [Fact]
    public void A_long_clip_is_split_where_its_level_changes_for_long()
    {
        var t = new Timeline();
        t.Add(0, 120, File(120, i => i >= 60));
        var s = t.Segments();
        Assert.Equal(2, s.Count);
        Assert.InRange((s[0].End - MediaTime.FromSeconds(60)).TotalSeconds, -5, 5);
        Assert.Equal(s[0].End, s[1].Start);
        Assert.True(s[0].Speed < s[1].Speed);
    }

    [Fact]
    public void Every_segment_is_at_least_the_minimum_unless_its_run_is_shorter()
    {
        var t = new Timeline();
        t.Add(0, 200, File(200, i => i / 15 % 2 == 1));   // 15 s alternating
        Assert.All(t.Segments(), s => Assert.True(s.Duration >= FootageSegments.MinSegment, $"{s.Duration.TotalSeconds} s"));

        var shortOnly = new Timeline();
        shortOnly.Add(0, 12, File(12, _ => true));
        var one = Assert.Single(shortOnly.Segments());
        Assert.Equal(MediaTime.FromSeconds(12), one.End);
    }

    [Fact]
    public void Only_the_selected_clips_are_covered_and_a_gap_ends_a_segment()
    {
        var t = new Timeline();
        var a = t.Add(0, 40, File(40, _ => false));
        t.Add(40, 40, File(40, _ => true));
        var c = t.Add(100, 40, File(40, _ => false));                   // after a 20 s gap
        var s = t.Segments(a.Id, c.Id);
        Assert.Equal(2, s.Count);
        Assert.Equal((MediaTime.Zero, MediaTime.FromSeconds(40)), (s[0].Start, s[0].End));
        Assert.Equal((MediaTime.FromSeconds(100), MediaTime.FromSeconds(140)), (s[1].Start, s[1].End));
        Assert.Equal(3, FootageSegments.ClipsOf(t.Project, null).Count);
        Assert.Equal(3, FootageSegments.ClipsOf(t.Project, [Guid.NewGuid()]).Count);   // a stale selection: the whole timeline
    }

    [Fact]
    public void An_unanalysed_file_is_the_middle()
    {
        var t = new Timeline();
        t.Add(0, 60, null);
        var s = Assert.Single(t.Segments());
        Assert.Equal(MusicSpeed.Medium, s.Speed);
        Assert.Equal(FootageSegments.UnknownEnergy, s.Energy, 6);
    }

    [Fact]
    public void A_fast_clip_reads_its_file_at_its_speed()
    {
        var t = new Timeline();
        // At 2× a 60 s clip shows the file's 0–120 s: calm in 0–60 s, busy in 60–120 s → the clip turns busy at 30 s, not at 60 s.
        t.Add(0, 60, File(120, i => i >= 60), ClipSpeed.FromSteps(2 * ClipSpeed.StepsPerUnit));
        var s = t.Segments();
        Assert.Equal(2, s.Count);
        Assert.Equal(MusicSpeed.VeryHigh, s[1].Speed);
        Assert.InRange(s[1].Start.TotalSeconds, 25, 35);
    }

    [Fact]
    public void Overlapping_tracks_take_the_livelier_picture()
    {
        var t = new Timeline();
        t.Add(0, 60, File(60, _ => false));
        t.Add(0, 60, File(60, _ => true), track: 1);
        Assert.Equal(MusicSpeed.VeryHigh, Assert.Single(t.Segments()).Speed);
    }

    [Fact]
    public void The_query_asks_for_a_track_as_long_as_the_segment_up_to_five_minutes()
    {
        var shortOne = new MusicSegment(MediaTime.Zero, MediaTime.FromSeconds(90), 0.1, MusicSpeed.VeryLow, ["calm"]);
        var q = shortOne.Query(MusicLicences.By, MusicPopularity.Week);
        Assert.Equal((MediaTime.FromSeconds(90), MusicSpeed.VeryLow, MusicLicences.By, MusicPopularity.Week, 5),
            (q.MinDuration, q.Speed, q.Licences, q.Popularity, q.Count));
        var longOne = shortOne with { End = MediaTime.FromSeconds(900) };
        Assert.Equal(FootageSegments.LongestAsked, longOne.Query(MusicLicences.All, MusicPopularity.Month).MinDuration);
    }

    [Theory]
    [InlineData(0.0, MusicSpeed.VeryLow)]
    [InlineData(0.39, MusicSpeed.Low)]
    [InlineData(0.5, MusicSpeed.Medium)]
    [InlineData(0.7, MusicSpeed.High)]
    [InlineData(0.95, MusicSpeed.VeryHigh)]
    public void Levels_of_the_energy(double energy, MusicSpeed level) => Assert.Equal(level, FootageSegments.LevelOf(energy));

    private static DecodedFrame Frame(int width, int height, Func<int, int, byte> luma)
    {
        var pixels = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var v = luma(x, y);
                var o = (y * width + x) * 4;
                (pixels[o], pixels[o + 1], pixels[o + 2], pixels[o + 3]) = (v, v, v, 255);
            }
        return new DecodedFrame(width, height, width * 4, pixels, new SourceTimestamp(0, new TimeBase(1, 1000)));
    }

    [Fact]
    public void Frame_activity_is_zero_for_the_same_picture_and_grows_with_the_change()
    {
        var dark = FrameActivity.Thumb(Frame(320, 180, (_, _) => 0));
        var light = FrameActivity.Thumb(Frame(320, 180, (_, _) => 255));
        var half = FrameActivity.Thumb(Frame(320, 180, (x, _) => x < 160 ? (byte)255 : (byte)0));
        Assert.Equal(64 * 36, dark.Length);
        Assert.Equal(0, FrameActivity.Difference(dark, dark), 6);
        Assert.Equal(1, FrameActivity.Difference(dark, light), 3);
        Assert.Equal(0.5, FrameActivity.Difference(dark, half), 2);
        Assert.Equal(1, FrameActivity.Difference(dark, FrameActivity.Thumb(Frame(320, 240, (_, _) => 0))));   // another size
        // Per second, the gap clamped: 0.1 s apart counts as 0.5 s, 10 s apart as 4 s.
        Assert.Equal(1, FrameActivity.Rate(dark, half, MediaTime.FromSeconds(0.1)), 2);
        Assert.Equal(0.125, FrameActivity.Rate(dark, half, MediaTime.FromSeconds(10)), 2);
    }
}
