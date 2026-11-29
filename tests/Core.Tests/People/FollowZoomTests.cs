using System.Collections.Immutable;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Composition;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.People;
using Xunit;
using static AiVideoEditor.Core.Tests.People.PeopleTestData;

namespace AiVideoEditor.Core.Tests.People;

/// <summary>D080 §3, amendment 1: «Масштаб, %» is the zoom over the starting frame on average, the scale gently follows the
/// climber's height (closer while he is far), never a black border, slow against the climb, the automatic 120 % always visible,
/// per part, off as before.</summary>
public class FollowZoomTests
{
    private static readonly FrameSize Landscape = new(1920, 1080);
    private static readonly FrameSize Portrait = new(1080, 1920);
    private static readonly FrameSize Source4K = new(3840, 2160);
    private static readonly FrameSize Source1080 = new(1920, 1080);

    /// <summary>A climber at x 0.5 climbing up (y 0.7 → 0.3) over 10 s, his box height <paramref name="height"/>(t).</summary>
    private static FollowTrajectory Climb(Func<double, double> height, int frames = 101) => new(
        Enumerable.Range(0, frames).Select(i =>
        {
            var t = i * 0.1;
            var (cx, cy, h) = (0.5, 0.7 - 0.04 * t, height(t));
            return new FollowPoint(S(t), new NormalizedPoint(cx, cy), new NormalizedBox(cx - h / 4, cy - h / 2, cx + h / 4, cy + h / 2));
        }).ToImmutableArray(), ImmutableArray.Create(0));

    /// <summary>He goes from 40 % of the source's height to 20 % (exponentially: the camera's log-scale is then linear).</summary>
    private static double Away(double t) => 0.4 * Math.Pow(0.5, t / 10);

    private static FollowZoomCurve Solve(FollowTrajectory climb, FrameSize canvas, FrameSize source, double? zoom, double baseScale = 1,
        FollowSmoothness smoothness = FollowSmoothness.Normal) =>
        FollowZoom.Solve(climb, S(0), S(10), canvas, source, VisualProperties.Default, baseScale, zoom, smoothness)!;

    [Fact]
    public void The_zoom_is_the_asked_one_on_average_and_closer_while_the_climber_is_far()
    {
        var curve = Solve(Climb(Away), Landscape, Source4K, zoom: 1.3);
        Assert.False(curve.IsAuto);
        Assert.Equal(1.3, curve.Zoom);
        Assert.InRange(curve.At(S(5)), 1.28, 1.32);                       // his mean height: the asked zoom
        var ratio = curve.At(S(8)) / curve.At(S(2));
        Assert.InRange(ratio, 1.1, 1.4);                                    // closer at the top of the wall...
        Assert.True(ratio < Away(2) / Away(8), $"{ratio}");                 // ...but gentler than his whole change in height
    }

    [Fact]
    public void The_scale_never_goes_below_the_fill_so_no_black_borders()
    {
        var curve = Solve(Climb(Away), Landscape, Source4K, zoom: 1.0);
        Assert.All(curve.Scales, s => Assert.True(s >= 1, $"{s}"));
        var fill = CompositionMath.FillScale(Portrait, Source4K, VisualProperties.Default);
        var portrait = Solve(Climb(Away), Portrait, Source4K, zoom: 1.0);
        for (var t = 0.0; t <= 10; t += 1 / 60.0)
            Assert.True(portrait.At(S(t)) >= fill, $"{t:F3} s");
    }

    [Fact]
    public void The_scale_moves_slowly_without_a_step()
    {
        var curve = Solve(Climb(t => t < 5 ? 0.4 : 0.2), Landscape, Source4K, zoom: 1.3);
        var previous = curve.At(S(0));
        for (var t = 0.0; t <= 10; t += 1 / 60.0)
        {
            var s = curve.At(S(t));
            Assert.True(Math.Abs(s - previous) < 0.004, $"step {s - previous:F4} at {t:F2} s");
            previous = s;
        }
    }

    [Fact]
    public void A_crouch_for_two_seconds_barely_moves_the_camera()
    {
        // The owner: like a wheel turned back and forth — a crouch (his box a third lower for 2 s) now changes the scale a little.
        var curve = Solve(Climb(t => t is > 4 and < 6 ? 0.2 : 0.3), Landscape, Source4K, zoom: 1.3);
        Assert.InRange(curve.At(S(5)) / curve.At(S(1)), 1.0, 1.1);
    }

    [Fact]
    public void The_arms_up_for_a_moment_do_not_change_the_scale()
    {
        var curve = Solve(Climb(t => t is > 4 and < 4.6 ? 0.45 : 0.3), Landscape, Source4K, zoom: 1.5);
        Assert.Equal(curve.At(S(2)), curve.At(S(4.3)), 6);
    }

    [Fact]
    public void A_long_loss_holds_the_height_like_the_position_then_eases_to_the_new_one()
    {
        // Seen at 30 % until 3 s, lost 3-7 s, seen again at 15 %: the height holds through the loss (the camera's position holds
        // too) and moves only over the last second before he is seen again — never a slow zoom on a stale point.
        var climb = Climb(t => t < 5 ? 0.3 : 0.15);
        var points = climb.Points.Select((p, i) => i is > 30 and < 70 ? p with { Anchor = null, Box = null } : p).ToImmutableArray();
        var curve = FollowZoom.Solve(climb with { Points = points }, S(0), S(10), Landscape, Source4K, VisualProperties.Default, 1, 1.3,
            FollowSmoothness.Fast)!;
        Assert.True(Math.Abs(curve.At(S(4.5)) - curve.At(S(3.5))) < 0.03);
        Assert.True(curve.At(S(9)) > curve.At(S(4.5)) * 1.2);
    }

    [Fact]
    public void The_automatic_zoom_is_always_a_visible_one()
    {
        var curve = Solve(Climb(Away), Landscape, Source4K, zoom: null);
        Assert.True(curve.IsAuto);
        Assert.Equal(FollowZoom.AutoZoom, curve.Zoom);
        Assert.InRange(curve.At(S(5)), 1.18, 1.22);
        // 1080p into 1080p too (the owner: otherwise the user does not notice it) — the picture is then upscaled a little.
        var flat = Solve(Climb(_ => 0.3), Landscape, Source1080, zoom: null);
        Assert.All(flat.Scales, s => Assert.Equal(1.2, s, 6));
    }

    [Fact]
    public void A_part_with_the_dynamic_scale_is_drawn_at_it_and_always_covers_the_canvas()
    {
        var frames = Enumerable.Range(0, 101).Select(i => new[] { Person(0.5, 0.7 - 0.004 * i, w: Away(i * 0.1) / 2, h: Away(i * 0.1)) }).ToArray();
        var clip = new VideoClip { MediaAssetId = Guid.NewGuid(), Duration = MediaTime.FromSeconds(10), SourceOut = MediaTime.FromSeconds(10) };
        var follow = new FollowSettings(ImmutableArray.Create(new FollowPart(DynamicScale: true, Zoom: 1.3)));
        var resolution = FollowResolution.For(clip, follow, Tracks(frames), Landscape, Source4K);
        Assert.Equal(FollowState.Following, resolution.State);
        Assert.Equal(1.3, resolution.Parts[0].Zoom!.Zoom);
        for (var t = 0.0; t < 10; t += 1 / 30.0)
            Assert.True(CompositionMath.Layout(Landscape, Source4K, resolution.Framing!.At(S(t))).CoversCanvas, $"{t:F2} s");
        Assert.True(resolution.Framing!.At(S(8)).Scale > resolution.Framing.At(S(2)).Scale);
        Assert.True(resolution.Framing.HasPartScale);
    }

    [Fact]
    public void Without_the_dynamic_scale_a_part_is_framed_exactly_as_before()
    {
        var frames = Enumerable.Range(0, 101).Select(i => new[] { Person(0.5, 0.7 - 0.004 * i, w: Away(i * 0.1) / 2, h: Away(i * 0.1)) }).ToArray();
        var clip = new VideoClip { MediaAssetId = Guid.NewGuid(), Duration = MediaTime.FromSeconds(10), SourceOut = MediaTime.FromSeconds(10), Scale = 1.5 };
        var resolution = FollowResolution.For(clip, FollowSettings.Whole(), Tracks(frames), Landscape, Source4K);
        Assert.Null(resolution.Parts[0].Zoom);
        Assert.Equal(1.5, resolution.Framing!.At(S(8)).Scale);
        Assert.False(resolution.Framing.HasPartScale);
    }

    [Fact]
    public void Two_parts_keep_their_own_zooms()
    {
        var frames = Enumerable.Range(0, 101).Select(i => new[] { Person(0.5, 0.5, w: 0.15, h: 0.3) }).ToArray();
        var clip = new VideoClip { MediaAssetId = Guid.NewGuid(), Duration = MediaTime.FromSeconds(10), SourceOut = MediaTime.FromSeconds(10) };
        var follow = new FollowSettings(ImmutableArray.Create(
            new FollowPart(null, S(5), DynamicScale: true, Zoom: 1.5),
            new FollowPart(S(5), null, DynamicScale: true, Zoom: 2.0)));
        var resolution = FollowResolution.For(clip, follow, Tracks(frames), Landscape, Source4K);
        Assert.Equal(1.5, resolution.Framing!.At(S(1.5)).Scale, 2);
        Assert.Equal(2.0, resolution.Framing.At(S(8.5)).Scale, 2);
    }

    /// <summary>A 4K clip cropped to its right square (2160 × 2160) on a 1080p canvas, put on the right half.</summary>
    private static VideoClip RightSquare() => new()
    {
        MediaAssetId = Guid.NewGuid(), Duration = MediaTime.FromSeconds(10), SourceOut = MediaTime.FromSeconds(10),
        Crop = new CropRect(0.4375, 0, 0, 0), PositionX = 480
    };

    private static FollowResolution Walking(VideoClip clip, FollowSettings follow) => FollowResolution.For(clip, follow,
        Tracks(Enumerable.Range(0, 101).Select(i => new[] { Person(0.3 + i * 0.004, 0.5, w: 0.15, h: 0.3) }).ToArray()), Landscape, Source4K);

    [Fact]
    public void On_a_cropped_clip_the_window_stays_and_the_climber_is_in_its_middle()
    {
        // D080 amendment 1 (the owner): Follow keeps the climber in the middle of the cropped square, not of the canvas.
        var clip = RightSquare();
        var own = CompositionMath.Layout(Landscape, Source4K, VisualProperties.Of(clip)!.Value).Bounds;
        var resolution = Walking(clip, FollowSettings.Whole());
        Assert.Equal(FollowState.Following, resolution.State);
        foreach (var t in new[] { 3.0, 5.0, 7.0 })
        {
            var v = resolution.Framing!.At(S(t));
            var g = CompositionMath.Layout(Landscape, Source4K, v);
            Assert.Equal(own, g.Bounds);                                                   // the window never moves
            Assert.True(v.Crop.Left >= 0 && v.Crop.Right >= -1e-12, $"{v.Crop}");           // the crop inside the source
            var x = 0.3 + t * 0.04;
            var climber = g.Transform.Apply(new PointD(x * Source4K.Width - g.SourceRect.X, 0.5 * Source4K.Height - g.SourceRect.Y));
            Assert.Equal(own.X + own.Width / 2, climber.X, 0);                              // in the middle of the square
        }
    }

    [Fact]
    public void In_the_crop_the_offset_places_the_climber_and_the_zoom_shrinks_the_crop()
    {
        var clip = RightSquare();
        var own = CompositionMath.Layout(Landscape, Source4K, VisualProperties.Of(clip)!.Value).Bounds;
        var resolution = Walking(clip, FollowSettings.Of(new FollowPart(OffsetX: 100, DynamicScale: true, Zoom: 1.5)));
        var v = resolution.Framing!.At(S(5));
        var g = CompositionMath.Layout(Landscape, Source4K, v);
        Assert.Equal(own.Width, g.Bounds.Width, 6);                                         // drawn at the window's size
        Assert.Equal(0.5625 / 1.5, 1 - v.Crop.Left - v.Crop.Right, 6);                    // a crop 1.5 × smaller
        var climber = g.Transform.Apply(new PointD(0.5 * Source4K.Width - g.SourceRect.X, 0.5 * Source4K.Height - g.SourceRect.Y));
        Assert.Equal(own.X + own.Width / 2 + 100, climber.X, 0);
    }

    [Theory]
    [InlineData(90)]
    [InlineData(270)]
    public void A_cropped_clip_turned_a_quarter_keeps_the_climber_in_its_window_with_the_offset(double rotation)
    {
        var clip = RightSquare();
        clip.Crop = new CropRect(0.4375, 0.2, 0, 0.2);                                       // room to move on both axes
        clip.RotationDegrees = rotation;
        var own = CompositionMath.Layout(Landscape, Source4K, VisualProperties.Of(clip)!.Value).Bounds;
        var resolution = Walking(clip, FollowSettings.Of(new FollowPart(OffsetX: 60, OffsetY: -40)));
        var v = resolution.Framing!.At(S(5));
        var g = CompositionMath.Layout(Landscape, Source4K, v);
        Assert.Equal(own, g.Bounds);
        var climber = g.Transform.Apply(new PointD(0.5 * Source4K.Width - g.SourceRect.X, 0.5 * Source4K.Height - g.SourceRect.Y));
        Assert.Equal(own.X + own.Width / 2 + 60, climber.X, 0);
        Assert.Equal(own.Y + own.Height / 2 - 40, climber.Y, 0);
    }

    [Fact]
    public void A_cropped_part_glides_in_and_out_and_its_crop_never_leaves_the_source()
    {
        var clip = RightSquare();
        var resolution = Walking(clip, FollowSettings.Of(new FollowPart(S(3), S(7), DynamicScale: true, Zoom: 1.5)));
        for (var t = 0.0; t < 10; t += 1 / 30.0)
        {
            var c = resolution.Framing!.At(S(t)).Crop;
            Assert.True(c.Left >= -1e-12 && c.Top >= -1e-12 && c.Right >= -1e-12 && c.Bottom >= -1e-12 && c.Left + c.Right < 1, $"{t:F2} s {c}");
        }
        Assert.Equal(clip.Crop, resolution.Framing!.At(S(1)).Crop);                  // outside the part: the clip's own crop
    }

    [Fact]
    public void A_cropped_clip_follows_the_person_inside_its_window_even_with_another_as_near_outside()
    {
        // D080 amendment 2 (the owner's project): two people about as near — one inside the square, one outside — stayed «pick a
        // climber»; only the one inside counts.
        var clip = RightSquare();                                                           // the window: x 0.4375–1
        var frames = Enumerable.Range(0, 101).Select(i => new[] { Person(0.2, 0.5, w: 0.15, h: 0.3, colour: 0), Person(0.7, 0.5, w: 0.15, h: 0.3, colour: 12) }).ToArray();
        var resolution = FollowResolution.For(clip, FollowSettings.Whole(), Tracks(frames), Landscape, Source4K);
        Assert.Equal(FollowState.Following, resolution.State);
        Assert.InRange(resolution.Parts[0].Trajectory!.Points.First(p => p.IsSeen).Anchor!.Value.X, 0.6, 0.8);
    }

    [Fact]
    public void On_a_cropped_clip_a_climber_who_walks_in_later_is_followed_chosen_automatically()
    {
        // Nobody in the first 5 s, then two people of about the same size: the most prominent where somebody is first seen.
        var frames = Enumerable.Range(0, 101).Select(i => i < 50 ? Array.Empty<PersonDetection>()
            : new[] { Person(0.3, 0.5, w: 0.15, h: 0.32, colour: 0), Person(0.7, 0.5, w: 0.15, h: 0.3, colour: 12) }).ToArray();
        var clip = RightSquare();
        clip.Crop = new CropRect(0.1, 0, 0.1, 0);                                             // a cropped clip (both inside)
        var resolution = FollowResolution.For(clip, FollowSettings.Whole(), Tracks(frames), Landscape, Source4K);
        Assert.Equal(FollowState.Following, resolution.State);
        Assert.True(resolution.Parts[0].AutoChosen);
        // D080 amendment 3 (the owner): an uncropped clip too.
        var whole = new VideoClip { MediaAssetId = Guid.NewGuid(), Duration = MediaTime.FromSeconds(10), SourceOut = MediaTime.FromSeconds(10), Scale = 1.5 };
        var uncropped = FollowResolution.For(whole, FollowSettings.Whole(), Tracks(frames), Landscape, Source4K);
        Assert.Equal(FollowState.Following, uncropped.State);
        Assert.True(uncropped.Parts[0].AutoChosen);
    }

    [Fact]
    public void Two_cropped_halves_follow_each_their_own_climber()
    {
        var left = RightSquare();
        left.Crop = new CropRect(0, 0, 0.4375, 0);
        left.PositionX = -480;
        var right = RightSquare();
        var l = Walking(left, FollowSettings.Whole()).Framing!.At(S(5));
        var r = Walking(right, FollowSettings.Whole()).Framing!.At(S(5));
        Assert.Equal(l.Crop.Left, r.Crop.Left, 6);                                          // the same crop over the climber...
        Assert.Equal(-480, l.PositionX);                                                    // ...each in its own window
        Assert.Equal(480, r.PositionX);
    }

    [Theory]
    [InlineData(1.0, false)]     // «Вписать»
    [InlineData(1.5, true)]
    public void A_clip_scaled_by_hand_starts_Follow_without_the_dynamic_scale(double scale, bool hand)
    {
        var clip = new VideoClip { MediaAssetId = Guid.NewGuid(), Duration = MediaTime.FromSeconds(10), SourceOut = MediaTime.FromSeconds(10), Scale = scale };
        Assert.Equal(hand, FollowZoom.IsHandScaled(clip, Landscape, Source4K));
        var fill = CompositionMath.FillScale(Portrait, Source4K, VisualProperties.Default);
        clip.Scale = fill;
        Assert.False(FollowZoom.IsHandScaled(clip, Portrait, Source4K));
        // Keyframes that change the scale are a scale set by hand; keyframes of the position only are not.
        clip.Scale = 1;
        clip.Keyframes = new TransformKeyframes(ImmutableArray.Create(new TransformKeyframe(Guid.NewGuid(), S(0), 0, 0, 1), new TransformKeyframe(Guid.NewGuid(), S(5), 0, 0, 1.4)));
        Assert.True(FollowZoom.IsHandScaled(clip, Landscape, Source4K));
        clip.Keyframes = new TransformKeyframes(ImmutableArray.Create(new TransformKeyframe(Guid.NewGuid(), S(0), 0, 0, 1), new TransformKeyframe(Guid.NewGuid(), S(5), 200, 0, 1)));
        Assert.False(FollowZoom.IsHandScaled(clip, Landscape, Source4K));   // «Заполнить»
    }

    [Fact]
    public void A_part_with_place_keyframes_and_the_dynamic_scale_takes_the_curves_scale_and_the_keys_place()
    {
        var frames = Enumerable.Range(0, 101).Select(i => new[] { Person(0.5, 0.5, w: 0.15, h: 0.3) }).ToArray();
        var clip = new VideoClip { MediaAssetId = Guid.NewGuid(), Duration = MediaTime.FromSeconds(10), SourceOut = MediaTime.FromSeconds(10) };
        // D080 amendment 3: the keyframe holds the dynamic scale (its zoom), not the part.
        var keys = new TransformKeyframes(ImmutableArray.Create(new TransformKeyframe(Guid.NewGuid(), S(0), 100, 0, 3, Zoom: 1.5)));
        var follow = new FollowSettings(ImmutableArray.Create(new FollowPart(Keyframes: keys)));
        var resolution = FollowResolution.For(clip, follow, Tracks(frames), Landscape, Source4K);
        var v = resolution.Framing!.At(S(5));
        Assert.Equal(1.5, v.Scale, 3);                                    // the curve at the keyframe's zoom, not its static 3
        // The climber (x 0.5 of the source) stands 100 px right of the canvas centre, as the key puts him.
        var g = CompositionMath.Layout(Landscape, Source4K, v);
        Assert.Equal(960 + 100, g.Transform.Apply(new PointD(0.5 * Source4K.Width, 0.5 * Source4K.Height)).X, 0);
    }

    [Fact]
    public void The_dynamic_scale_of_one_keyframe_passes_into_the_static_scale_of_the_next()
    {
        // D080 amendment 3 (the owner): dynamic up to a keyframe, static after it — the scale passes between them, no jump.
        var frames = Enumerable.Range(0, 101).Select(i => new[] { Person(0.5, 0.5, w: 0.15, h: 0.3) }).ToArray();
        var clip = new VideoClip { MediaAssetId = Guid.NewGuid(), Duration = MediaTime.FromSeconds(10), SourceOut = MediaTime.FromSeconds(10) };
        var keys = new TransformKeyframes(ImmutableArray.Create(
            new TransformKeyframe(Guid.NewGuid(), S(2), 0, 0, 1, Zoom: 1.6),
            new TransformKeyframe(Guid.NewGuid(), S(8), 0, 0, 1.2)));
        var resolution = FollowResolution.For(clip, FollowSettings.Of(new FollowPart(Keyframes: keys)), Tracks(frames), Landscape, Source4K);
        var f = resolution.Framing!;
        Assert.Equal(1.6, f.At(S(2)).Scale, 3);                           // the dynamic keyframe: the curve at its zoom
        Assert.Equal(1.4, f.At(S(5)).Scale, 3);                           // half-way
        Assert.Equal(1.2, f.At(S(8)).Scale, 3);                           // the static keyframe
        Assert.Equal(1.2, f.At(S(9.5)).Scale, 3);                         // static after it
        var previous = f.At(S(2)).Scale;
        for (var t = 2.0; t <= 8; t += 1 / 30.0)
        {
            var s = f.At(S(t)).Scale;
            Assert.True(Math.Abs(s - previous) < 0.01, $"{t:F2} s");
            previous = s;
        }
    }

    [Fact]
    public void A_zoom_out_of_its_limits_is_not_a_valid_part()
    {
        Assert.False(FollowSettings.AreValid(ImmutableArray.Create(new FollowPart(DynamicScale: true, Zoom: 3.5))));
        Assert.False(FollowSettings.AreValid(ImmutableArray.Create(new FollowPart(DynamicScale: true, Zoom: 0.9))));
        Assert.True(FollowSettings.AreValid(ImmutableArray.Create(new FollowPart(DynamicScale: true, Zoom: 1.4))));
    }
}
