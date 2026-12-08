using AiVideoEditor.Core.Composition;
using AiVideoEditor.Core.Entities;
using Xunit;

namespace AiVideoEditor.Core.Tests;

/// <summary>D088 §3: the plates' shifts — shares of the canvas in whole pixels, inside the picture; a heart rate beside a plate
/// goes with it and changes sides when there is no room.</summary>
public sealed class CornerShiftTests
{
    private static readonly FrameSize Canvas = new(1920, 1080);

    [Fact]
    public void A_shift_moves_by_shares_of_the_canvas_and_stays_inside()
    {
        var block = new RectD(60, 800, 300, 62);
        Assert.Equal(block, CornerOverlayLayout.Shift(Canvas, block, default));
        Assert.Equal(new RectD(252, 692, 300, 62), CornerOverlayLayout.Shift(Canvas, block, new PointD(0.1, -0.1)));
        Assert.Equal(new RectD(1620, 1018, 300, 62), CornerOverlayLayout.Shift(Canvas, block, new PointD(1, 1)));
        Assert.Equal(new RectD(0, 0, 300, 62), CornerOverlayLayout.Shift(Canvas, block, new PointD(-1, -1)));
    }

    [Fact]
    public void A_heart_rate_beside_a_plate_goes_with_it_and_changes_sides_without_room()
    {
        const OverlayCorner corner = OverlayCorner.BottomLeft;
        var still = CornerOverlayLayout.HeartRate(Canvas, corner, 200, 65, corner);
        var moved = CornerOverlayLayout.HeartRate(Canvas, corner, 200, 65, corner, new PointD(0.1, -0.2));
        Assert.Equal((still.X + 192, still.Y - 216), (moved.X, moved.Y));
        var own = CornerOverlayLayout.HeartRate(Canvas, corner, 200, 65, corner, new PointD(0.1, -0.2), new PointD(0, -0.1));
        Assert.Equal(moved.Y - 108, own.Y);

        var top = CornerOverlayLayout.HeartRate(Canvas, corner, 200, 65, corner, new PointD(0, -1));   // the plate at the very top
        Assert.Equal(CornerOverlayLayout.PlateHeightUnits + CornerOverlayLayout.StackGapUnits, top.Y);  // below it
        var bottom = CornerOverlayLayout.HeartRate(Canvas, OverlayCorner.TopRight, 200, 65, OverlayCorner.TopRight, new PointD(0, 1));
        Assert.Equal(1080 - CornerOverlayLayout.PlateHeightUnits - CornerOverlayLayout.StackGapUnits - 65, bottom.Y);

        // A plate in another corner does not move it.
        Assert.Equal(CornerOverlayLayout.HeartRate(Canvas, corner, 200, 65, null),
            CornerOverlayLayout.HeartRate(Canvas, corner, 200, 65, OverlayCorner.TopLeft, new PointD(0.5, 0.5)));
    }

    /// <summary>A separate heart-rate overlay gets the shift of the plate in its corner, and only of that one.</summary>
    [Theory]
    [InlineData(OverlayCorner.BottomLeft, true)]
    [InlineData(OverlayCorner.TopRight, false)]
    public void The_snapshot_gives_the_heart_rate_its_plates_shift(OverlayCorner heartCorner, bool follows)
    {
        var project = new Project { Name = "p" };
        var length = Common.MediaTime.FromSeconds(5);
        var offset = new PointD(0.1, -0.2);
        project.Timeline.VideoTracks.Clear();
        foreach (var clip in new[]
        {
            new TemplateClip { Kind = TemplateKind.Boulder, Route = "1", PlateCorner = OverlayCorner.BottomLeft, PlateOffset = offset, Duration = length },
            new TemplateClip { Kind = TemplateKind.HeartRate, Corner = heartCorner, AccentHex = TemplateRules.HeartRateAccentHex, Duration = length }
        })
        {
            var track = new Track { Type = TrackType.Video, Name = "V", Order = project.Timeline.VideoTracks.Count };
            track.Clips.Add(clip);
            project.Timeline.VideoTracks.Add(track);
        }

        var heart = AiVideoEditor.Core.Playback.PlaybackSnapshotBuilder.Build(project, 0).LayersAt(Common.MediaTime.FromSeconds(1)).OfType<TemplateLayer>()
            .Single(l => l.Kind == TemplateKind.HeartRate);
        Assert.Equal(follows ? offset : default, heart.PlateOffset);
    }

    [Fact]
    public void A_shift_past_the_canvas_is_refused()
    {
        var fields = TemplateRules.Defaults(TemplateKind.Boulder);
        Assert.Null(TemplateRules.Validate(fields with { PlateOffset = new PointD(1, -1) }));
        Assert.NotNull(TemplateRules.Validate(fields with { PlateOffset = new PointD(1.01, 0) }));
        Assert.NotNull(TemplateRules.Validate(fields with { HeartOffset = new PointD(0, double.NaN) }));
    }
}
