using System.Collections.Immutable;
using AiVideoEditor.Core.Color;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Composition;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.People;
using AiVideoEditor.Core.Playback;
using Xunit;

namespace AiVideoEditor.Core.Tests;

/// <summary>D081 §3: the Preview decodes each video no larger than it is shown in its area — the view's scale times the clip's
/// largest drawn scale (keyframes and Follow included), the largest over the asset's clips, rounded up to an eighth of the
/// source; the source itself from 0.95 on. D081 §4: the faster colour correction gives the same bytes.</summary>
public sealed class PreviewDecodeSizesTests
{
    private static readonly FrameRate Rate = FrameRate.Fps25;
    private static readonly FrameSize Uhd = new(3840, 2160);
    private static readonly FrameSize Portrait = new(1080, 1920);
    private const double OwnersWindow = 1300.0 / 3840;   // the owner's Preview: ≈ 1 300 device pixels for a 4K canvas

    private static MediaTime F(long frame) => MediaTime.FromFrame(frame, Rate);
    private static MediaTime S(double seconds) => MediaTime.FromSeconds(seconds);

    private static PictureSpan Span(Guid asset, Func<PictureSpan, PictureSpan>? change = null, long from = 0, long frames = 250,
        FrameSize? source = null)
    {
        var span = new PictureSpan(Guid.NewGuid(), asset, SpanStatus.Video, F(from), F(from + frames), MediaTime.Zero) { SourceSize = source ?? Uhd };
        return change is null ? span : change(span);
    }

    private static PlaybackSnapshot Snapshot(FrameSize canvas, params PictureSpan[] spans) => new(1, Rate, F(10_000),
        spans.Select(s => new VideoLayer(Guid.NewGuid(), ImmutableArray.Create(s))).ToImmutableArray(), ImmutableArray<AudioSpan>.Empty,
        spans.Select(s => s.AssetId).Distinct().ToImmutableDictionary(id => id, id => new PlaybackAsset(id, @"C:\media\a.mp4", MediaKind.Video, MediaTime.Zero, Rate)),
        canvas);

    private static VisualProperties Visual(double scale = 1, CropRect? crop = null) =>
        VisualProperties.Default with { Scale = scale, Crop = crop ?? VisualProperties.Default.Crop };

    [Fact]
    public void The_views_scale_is_the_canvas_letterboxed_into_the_area_in_device_pixels()
    {
        Assert.Equal(0.25, PreviewDecodeSizes.ViewScale(960, 1000, 1, Uhd));              // the width limits
        Assert.Equal(0.5, PreviewDecodeSizes.ViewScale(4000, 540, 2, Uhd));               // the height limits, at 200 %
        Assert.Null(PreviewDecodeSizes.ViewScale(0, 540, 1, Uhd));                        // no view yet
        Assert.Null(PreviewDecodeSizes.ViewScale(960, 540, 0, Uhd));
    }

    [Fact]
    public void A_4K_source_shown_a_third_of_its_size_is_decoded_at_three_eighths()
    {
        var asset = Guid.NewGuid();
        var sizes = PreviewDecodeSizes.For(Snapshot(Uhd, Span(asset)), OwnersWindow);
        Assert.Equal(new FrameSize(1440, 810), sizes[asset]);                              // ⌈0.339 × 8⌉ / 8 = 3 / 8
    }

    [Fact]
    public void The_owners_half_width_crop_at_100_percent_is_drawn_at_one_source_pixel_per_canvas_pixel()
    {
        var asset = Guid.NewGuid();
        var half = new CropRect(0.014, 0, 0.486, 0);                                       // «25.11.26»: a half of the width
        Assert.Equal(1, PreviewDecodeSizes.LargestClipScale(Span(asset, s => s with { Visual = Visual(1, half) }), Uhd, Rate), 9);
        var sizes = PreviewDecodeSizes.For(Snapshot(Uhd, Span(asset, s => s with { Visual = Visual(1, half) })), OwnersWindow);
        Assert.Equal(new FrameSize(1440, 810), sizes[asset]);
        var zoomed = PreviewDecodeSizes.For(Snapshot(Uhd, Span(asset, s => s with { Visual = Visual(2, half) })), OwnersWindow);
        Assert.Equal(new FrameSize(2880, 1620), zoomed[asset]);                            // at 200 %: ⌈0.677 × 8⌉ / 8 = 6 / 8
    }

    [Fact]
    public void While_playing_an_HDR_video_is_decoded_no_larger_than_1080p_and_sharp_on_pause()   // D085 §7
    {
        var hdr = Guid.NewGuid();
        var sdr = Guid.NewGuid();
        var snapshot = Snapshot(Uhd, Span(hdr, s => s with { Visual = Visual(2.24) }), Span(sdr, s => s with { Visual = Visual(2.24) }));
        snapshot = snapshot.WithAssets(a => a.Id == hdr
            ? a with { Hdr = AiVideoEditor.Core.Color.HdrConversion.Hlg() }
            : a);

        var playing = PreviewDecodeSizes.For(snapshot, OwnersWindow, playing: true);
        var paused = PreviewDecodeSizes.For(snapshot, OwnersWindow, playing: false);

        Assert.Equal(new FrameSize(1920, 1080), playing[hdr]);   // the owner's clip ×2.24: 3360 × 1890 played at 56 fps, a still frame
        Assert.Equal(new FrameSize(3360, 1890), playing[sdr]);   // an SDR video keeps its size
        Assert.Equal(new FrameSize(3360, 1890), paused[hdr]);    // sharp on pause

        // A 1080p HDR source plays as it is (only larger sources get smaller); a small window's smaller bound is kept.
        var hd = Guid.NewGuid();
        var hdSnapshot = Snapshot(Uhd, Span(hd, s => s with { Visual = Visual(2.24) }, source: new FrameSize(1920, 1080)))
            .WithAssets(a => a with { Hdr = AiVideoEditor.Core.Color.HdrConversion.Hlg() });
        Assert.Equal(new FrameSize(1920, 1080), PreviewDecodeSizes.For(hdSnapshot, OwnersWindow, playing: true)[hd]);
        Assert.Equal(new FrameSize(960, 540), PreviewDecodeSizes.For(snapshot, 0.1, playing: true)[hdr]);   // 0.224 → 2 / 8: below already
    }

    [Fact]
    public void A_picture_shown_at_its_own_size_or_larger_is_decoded_as_it_is()
    {
        var asset = Guid.NewGuid();
        Assert.Equal(Uhd, PreviewDecodeSizes.For(Snapshot(Uhd, Span(asset)), 1.0)[asset]);
        Assert.Equal(Uhd, PreviewDecodeSizes.For(Snapshot(Uhd, Span(asset)), 0.96)[asset]);   // ≥ 0.95: no resampling for so little
        Assert.Equal(Uhd, PreviewDecodeSizes.For(Snapshot(Uhd, Span(asset, s => s with { Visual = Visual(4) })), OwnersWindow)[asset]);
        Assert.Equal(Uhd, PreviewDecodeSizes.Bound(Uhd, 0.9));                             // rounded up to 8 / 8
    }

    [Fact]
    public void A_tiny_view_still_decodes_an_eighth_and_the_bound_moves_only_by_eighths()
    {
        var asset = Guid.NewGuid();
        Assert.Equal(new FrameSize(480, 270), PreviewDecodeSizes.For(Snapshot(Uhd, Span(asset)), 0.01)[asset]);
        Assert.Equal(PreviewDecodeSizes.Bound(Uhd, 0.30), PreviewDecodeSizes.Bound(Uhd, 0.37));   // a window resized a little: the same
        Assert.NotEqual(PreviewDecodeSizes.Bound(Uhd, 0.37), PreviewDecodeSizes.Bound(Uhd, 0.38));
    }

    [Fact]
    public void Keyframes_inside_the_span_count_and_keyframes_outside_it_do_not()
    {
        var asset = Guid.NewGuid();
        var keys = new TransformKeyframes(ImmutableArray.Create(
            new TransformKeyframe(Guid.NewGuid(), S(1), 0, 0, 1), new TransformKeyframe(Guid.NewGuid(), S(5), 0, 0, 2.5),
            new TransformKeyframe(Guid.NewGuid(), S(9), 0, 0, 1)));
        Assert.Equal(2.5, PreviewDecodeSizes.LargestClipScale(Span(asset, s => s with { Keyframes = keys }), Uhd, Rate), 9);
        // The same keys on a span that shows only 6–8 s of the source: the 250 % key is never shown — the largest is at 6 s.
        var later = Span(asset, s => s with { Keyframes = keys }, frames: 50) with { SourceIn = S(6) };
        Assert.Equal(2.125, PreviewDecodeSizes.LargestClipScale(later, Uhd, Rate), 9);
    }

    [Fact]
    public void A_followed_parts_zoom_is_found_on_its_framing()
    {
        var asset = Guid.NewGuid();
        var source = new FrameSize(2160, 3840);
        var times = Enumerable.Range(0, 101).Select(i => S(i * 0.1)).ToImmutableArray();
        var path = new FollowPath(times, times.Select(_ => -100.0).ToImmutableArray(), times.Select(_ => 0.0).ToImmutableArray())
        {
            MovesX = true, Extent = new FollowExtent(new RectD(-1000, -1000, 3080, 3920), 2)
        };
        var partKeys = new TransformKeyframes(ImmutableArray.Create(new TransformKeyframe(Guid.NewGuid(), S(2), 0, 0, 3)));
        var framing = new FollowFraming(new[] { new FollowFramingPart(0, path, S(2), S(6), Keyframes: partKeys) }, S(0), S(10),
            VisualProperties.Default with { Scale = 2 }, null, Portrait);
        var span = Span(asset, s => s with { Visual = VisualProperties.Default with { Scale = 2 }, Follow = framing }, source: source);
        // fit 0.5 (1080 / 2160): the clip's own 200 % is 1.0, the part's 300 % is 1.5 canvas pixels per source pixel.
        Assert.Equal(1.5, PreviewDecodeSizes.LargestClipScale(span, Portrait, Rate), 6);
        // D081 §5: while playing the part's zoom is not counted — the clip's own 200 % is.
        Assert.Equal(1.0, PreviewDecodeSizes.LargestClipScale(span, Portrait, Rate, withoutFollow: true), 6);
        var snapshot = Snapshot(Portrait, span);
        Assert.NotEqual(PreviewDecodeSizes.For(snapshot, 0.3)[asset], PreviewDecodeSizes.For(snapshot, 0.3, playing: true)[asset]);
        Assert.Equal(new FrameSize(810, 1440), PreviewDecodeSizes.For(snapshot, 0.3, playing: true)[asset]);   // ⌈0.3 × 8⌉ / 8 = 3 / 8
    }

    [Fact]
    public void An_asset_used_by_several_clips_is_decoded_for_the_largest_of_them()
    {
        var asset = Guid.NewGuid();
        var snapshot = Snapshot(Uhd, Span(asset), Span(asset, s => s with { Visual = Visual(2) }, from: 300));
        Assert.Equal(new FrameSize(2880, 1620), PreviewDecodeSizes.For(snapshot, OwnersWindow)[asset]);
    }

    [Fact]
    public void Still_images_and_sources_of_unknown_size_get_no_bound_of_this_kind()
    {
        var (still, unknown) = (Guid.NewGuid(), Guid.NewGuid());
        var snapshot = Snapshot(Uhd, Span(still) with { Status = SpanStatus.StillImage }, Span(unknown) with { SourceSize = null });
        Assert.Empty(PreviewDecodeSizes.For(snapshot, OwnersWindow));
    }

    // --- D081 §4: the colour correction --------------------------------------------------------------------------------

    /// <summary>The correction's loop as it was before D081 (D069 §7) — the reference of the same bytes.</summary>
    private static void ReferenceRow(byte[] b, byte[] g, byte[] r, int saturation256, Span<byte> row)
    {
        for (var i = 0; i + 3 < row.Length; i += 4)
        {
            int bb = b[row[i]], gg = g[row[i + 1]], rr = r[row[i + 2]];
            if (saturation256 != 256)
            {
                var luma = (54 * rr + 183 * gg + 19 * bb) >> 8;
                bb = Math.Clamp(luma + (((bb - luma) * saturation256) >> 8), 0, 255);
                gg = Math.Clamp(luma + (((gg - luma) * saturation256) >> 8), 0, 255);
                rr = Math.Clamp(luma + (((rr - luma) * saturation256) >> 8), 0, 255);
            }
            row[i] = (byte)bb;
            row[i + 1] = (byte)gg;
            row[i + 2] = (byte)rr;
        }
    }

    public static IEnumerable<object[]> Corrections() => new[]
    {
        new object[] { new ColorCorrection(-26, 0, 17, 0, 0, 8, -25, 6) },     // the owner's Vivo clip
        new object[] { new ColorCorrection(-13, 0, 23, 0, 0, 16, 0, 2) },      // his Sony clip
        new object[] { new ColorCorrection(40, -30, -50, 60, -60, 0, 70, -80) },   // no saturation change
        new object[] { new ColorCorrection(0, 0, 0, 0, 0, -100, 0, 0) },       // grey
        new object[] { new ColorCorrection(100, 100, 100, 100, 100, 100, 100, 100) }
    };

    [Theory]
    [MemberData(nameof(Corrections))]
    public void The_faster_correction_gives_the_same_bytes_as_the_reference_loop(ColorCorrection correction)
    {
        var adjust = ColorAdjust.For(correction);
        var field = (string name) => typeof(ColorAdjust).GetField(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(adjust)!;
        var (b, g, r, s) = ((byte[])field("_b"), (byte[])field("_g"), (byte[])field("_r"), (int)field("_saturation256"));

        const int width = 517, height = 701, stride = width * 4 + 12;   // odd sizes, a padded stride, enough for the parallel path
        var pixels = new byte[stride * height + 8];
        new Random(81).NextBytes(pixels);
        var expected = (byte[])pixels.Clone();
        for (var y = 0; y < height; y++) ReferenceRow(b, g, r, s, expected.AsSpan(4 + y * stride, width * 4));

        var actual = (byte[])pixels.Clone();
        adjust.Apply(actual, 4, width, height, stride);
        Assert.True(expected.AsSpan().SequenceEqual(actual));

        var row = (byte[])pixels.Clone();                                  // one row, with a partial pixel at its end
        ReferenceRow(b, g, r, s, pixels.AsSpan(0, 4 * 9 + 3));
        adjust.ApplyRow(row.AsSpan(0, 4 * 9 + 3));
        Assert.True(pixels.AsSpan().SequenceEqual(row));
    }
}
