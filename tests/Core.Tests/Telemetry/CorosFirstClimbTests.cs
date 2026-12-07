using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Telemetry;
using Xunit;
using W = AiVideoEditor.Core.Tests.Telemetry.FitTestWriter;

namespace AiVideoEditor.Core.Tests.Telemetry;

/// <summary>COROS's first climb (D062 amendment 2): its split begins at the training's start; the import puts it where the
/// next split begins, when the altitude agrees. Shaped like the owner's export of 2026-11-25 (route fields 69 / 71 as uint8).</summary>
public class CorosFirstClimbTests
{
    private static readonly DateTimeOffset Start = new(2026, 11, 25, 12, 47, 41, TimeSpan.Zero);
    private static readonly long T0 = W.FitTime(Start);
    private const long Ground = 2500;

    private static DateTimeOffset At(double seconds) => Start.AddSeconds(seconds);

    /// <summary>A first climb stated at 0 … <paramref name="elapsedMs"/>, the rest from <paramref name="restAt"/>; the altitude
    /// rises 1.6 m in <paramref name="up"/> (null: never).</summary>
    private static ClimbingWorkout Parse(long restAt, (long From, long To)? up, long elapsedMs = 6_000, long manufacturer = 294,
        (long From, long To)? pause = null, bool altitude = true, long firstStart = 0, bool rest = true)
    {
        var w = new FitTestWriter()
            .Define(0, 0, (0, 1, W.Enum), (1, 2, W.UInt16), (2, 2, W.UInt16))
            .Data(0, 4L, manufacturer, 814L)
            .Define(1, 21, (253, 4, W.UInt32), (0, 1, W.Enum), (1, 1, W.Enum))
            .Data(1, T0, 0L, 0L)
            .Define(2, 20, (253, 4, W.UInt32), (3, 1, W.UInt8), (2, 2, W.UInt16));
        for (long s = 0; s <= 700; s++)
        {
            if (pause is { } p && s > p.From && s < p.To) continue;
            var height = up is { } u && s >= u.From && s <= u.To ? Ground + 8 * (s - u.From) / Math.Max(1, u.To - u.From) : Ground;
            w.Data(2, T0 + s, 100L, altitude ? height : null);
        }
        if (pause is { } q) w.Data(1, T0 + q.From, 0L, 4L).Data(1, T0 + q.To, 0L, 0L);
        w.Data(1, T0 + 700, 0L, 4L);
        w.Define(3, 312, (0, 1, W.Enum), (1, 4, W.UInt32), (9, 4, W.UInt32), (27, 4, W.UInt32), (69, 1, W.UInt8), (70, 4, W.UInt32), (71, 1, W.UInt8), (72, 2, W.UInt16))
            .Data(3, 9L, elapsedMs, T0 + firstStart, T0 + firstStart + elapsedMs / 1000, 9L, 13L, 2L, 0L);
        if (rest)
            w.Data(3, 10L, 60_000L, T0 + restAt, T0 + restAt + 60, null, null, null, null)
                .Data(3, 9L, 10_000L, T0 + restAt + 60, T0 + restAt + 70, 9L, 13L, 3L, 0L);
        w.Define(4, 18, (253, 4, W.UInt32), (2, 4, W.UInt32), (7, 4, W.UInt32), (8, 4, W.UInt32), (5, 1, W.Enum), (6, 1, W.Enum))
            .Data(4, T0 + 700, T0, 700_000L, 700_000L, 31L, 69L);
        return FitWorkoutParser.Parse(w.Build());
    }

    private static void AssertNotMoved(ClimbingWorkout workout, double start = 0)
    {
        var first = workout.Climbs.First();
        Assert.Equal(At(start), first.StartUtc);
        Assert.Null(first.Stated);
    }

    [Fact]
    public void A_climb_stated_at_the_trainings_start_is_moved_to_the_next_splits_start()
    {
        var workout = Parse(restAt: 510, up: (505, 511), elapsedMs: 5_990);
        var first = workout.Climbs.First();

        Assert.Equal(At(504).AddMilliseconds(10), first.StartUtc);
        Assert.Equal(At(510), first.End);
        Assert.Equal(At(510), first.EndUtc);
        Assert.Equal(MediaTime.FromSeconds(5.99), first.Elapsed);
        Assert.Equal(new WorkoutInterval(At(0), At(5)), first.Stated);
        Assert.Equal(("7A", BoulderStatus.Attempt), (first.Route!.Grade, first.Route.Status));
        // The others keep the file's time; «completed» is a top, never a flash.
        var second = workout.Climbs.Last();
        Assert.Equal((At(570), BoulderStatus.Top), (second.StartUtc, second.Route!.Status));
        Assert.All(workout.Segments.Skip(1), s => Assert.Null(s.Stated));
    }

    [Fact]
    public void The_moved_climb_keeps_the_identity_of_the_projects_saved_before()
    {
        var workout = Parse(restAt: 510, up: (505, 511));
        var saved = new ClimbIdentity(0, 1, At(0));

        Assert.Equal(saved, FitMarkRules.IdentityOf(workout.Climbs.First()));
        Assert.Same(workout.Climbs.First(), FitMarkRules.ClimbOf(workout, saved));
    }

    [Fact]
    public void A_climb_right_after_the_start_stays() => AssertNotMoved(Parse(restAt: 6, up: (0, 6)));

    [Fact]
    public void A_gap_without_a_rise_of_the_altitude_there_stays() => AssertNotMoved(Parse(restAt: 510, up: null));

    [Fact]
    public void A_gap_after_a_climb_seen_at_the_stated_time_stays() => AssertNotMoved(Parse(restAt: 510, up: (0, 6)));

    [Fact]
    public void Without_the_altitude_the_files_time_stays() => AssertNotMoved(Parse(restAt: 510, up: null, altitude: false));

    [Fact]
    public void A_gap_explained_by_a_pause_stays() => AssertNotMoved(Parse(restAt: 46, up: (39, 46), pause: (4, 44)));

    [Fact]
    public void A_pause_inside_the_moved_climb_leaves_the_files_time() => AssertNotMoved(Parse(restAt: 510, up: (470, 511), pause: (475, 505)));

    [Fact]
    public void A_pause_in_the_wait_does_not_stop_the_move() =>
        Assert.Equal(At(504), Parse(restAt: 510, up: (504, 510), pause: (100, 200)).Climbs.First().StartUtc);

    [Fact]
    public void A_wait_shorter_than_the_climb_is_seen_too() =>
        Assert.Equal(At(10), Parse(restAt: 40, up: (10, 40), elapsedMs: 30_000).Climbs.First().StartUtc);

    [Fact]
    public void A_first_climb_with_its_own_start_stays() => AssertNotMoved(Parse(restAt: 510, up: (505, 511), firstStart: 100), start: 100);

    [Fact]
    public void Another_makers_file_stays() => AssertNotMoved(Parse(restAt: 510, up: (505, 511), manufacturer: 1));

    [Fact]
    public void A_single_climb_without_a_following_split_stays() => AssertNotMoved(Parse(restAt: 0, up: (505, 511), rest: false));

    [Fact]
    public void The_climb_is_shown_by_its_own_video_and_not_by_one_of_the_trainings_start()
    {
        var workout = Parse(restAt: 510, up: (505, 511));
        ShownClimb[] Shown(double from) => FitRouteBinding.ClimbsShown(workout, new FitBindingTime(At(from), FitBindingTimeSource.FileName),
            MediaTime.Zero, MediaTime.FromSeconds(12).Ticks,
            new VideoClip { MediaAssetId = Guid.NewGuid(), SourceIn = MediaTime.Zero, SourceOut = MediaTime.FromSeconds(60) }).ToArray();

        Assert.Equal(1, Assert.Single(Shown(470)).Climb.ClimbNumber);
        Assert.Empty(Shown(-20));
    }
}
