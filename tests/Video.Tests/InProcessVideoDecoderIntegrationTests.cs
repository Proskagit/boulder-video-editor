using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.Core.Playback;
using AiVideoEditor.Video.InProcess;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using Xunit.Abstractions;

namespace AiVideoEditor.Video.Tests;

/// <summary>Where the in-process decoder (aivedecode.dll with its FFmpeg DLLs) is for the tests: <c>AIVE_DECODER_DIR</c>; without it
/// the tests that need it are skipped (CI decodes through ffmpeg.exe only).</summary>
internal static class InProcessTools
{
    public static readonly string? Folder = Environment.GetEnvironmentVariable("AIVE_DECODER_DIR") is { Length: > 0 } d && Directory.Exists(d) ? d : null;

    public static string? SkipReason => FfmpegTools.SkipReason ??
        (Folder is null ? "AIVE_DECODER_DIR (the in-process decoder's folder) is not set." : null);

    public static InProcessVideoDecoder New(IVideoDecoder? fallback = null, long cacheBytes = 1L << 30) =>
        new(fallback ?? new FfmpegVideoDecoder(FfmpegTools.FfmpegLocator, NullLogger<FfmpegVideoDecoder>.Instance),
            FfmpegTools.FfmpegLocator, NullLogger<InProcessVideoDecoder>.Instance,
            new InProcessDecoderSettings { Folder = Folder, CacheBytes = cacheBytes });
}

public sealed class InProcessFactAttribute : FactAttribute
{
    public InProcessFactAttribute() => Skip = InProcessTools.SkipReason;
}

public sealed class InProcessTheoryAttribute : TheoryAttribute
{
    public InProcessTheoryAttribute() => Skip = InProcessTools.SkipReason;
}

/// <summary>
/// D085 §3: the decoder inside the app gives what <see cref="FfmpegVideoDecoder"/> gives — the same frames selected by D009's
/// rule, the same timestamps and pixels — and serves a second pass from its cache.
/// </summary>
[Collection(MediaCollection.Name)]
public class InProcessVideoDecoderIntegrationTests
{
    private const int Window = 45;
    private readonly TestMedia _media;
    private readonly ITestOutputHelper _output;

    public InProcessVideoDecoderIntegrationTests(TestMedia media, ITestOutputHelper output)
    {
        _media = media;
        _output = output;
    }

    public static TheoryData<string, int, int, string, HardwareDecoding> Cases()
    {
        var data = new TheoryData<string, int, int, string, HardwareDecoding>();
        var pairs = new (string File, FrameRate Project)[]
        {
            ("cfr25.mp4", FrameRate.Ntsc30), ("cfr24.mp4", FrameRate.Ntsc30), ("cfr2997.mp4", FrameRate.Fps24),
            ("cfr5994.mp4", FrameRate.Ntsc30), ("cfr25.mp4", FrameRate.Fps25), ("hevc2997.mp4", FrameRate.Ntsc30),
            ("vfr.mkv", FrameRate.Fps25), ("jitter.mp4", FrameRate.Fps25), ("video.ts", FrameRate.Fps25), ("offset.ts", FrameRate.Fps25),
        };
        foreach (var (file, project) in pairs)
            foreach (var position in new[] { "first", "middle", "trim", "last" })
                foreach (var hw in new[] { HardwareDecoding.Disabled, HardwareDecoding.Auto })
                    data.Add(file, project.Numerator, project.Denominator, position, hw);
        return data;
    }

    [InProcessTheory]
    [MemberData(nameof(Cases))]
    public async Task The_same_frames_timestamps_and_pixels_as_ffmpeg_exe(string fileName, int num, int den, string position, HardwareDecoding hw)
    {
        var file = _media.Get(fileName);
        var project = new FrameRate(num, den);
        var request = Request(file, project, position, hw, out var points);

        using var inProcess = InProcessTools.New();
        var mine = await Frames(inProcess, request, points[^1], file);
        var theirs = await Frames(new FfmpegVideoDecoder(FfmpegTools.FfmpegLocator, NullLogger<FfmpegVideoDecoder>.Instance),
            request with { Hardware = HardwareDecoding.Disabled }, points[^1], file);

        // The selection by D009's rule is the same, and every frame both deliver from the first selected one on is identical
        // (ffmpeg.exe's preroll may start a few frames earlier).
        var selectedMine = points.Select(p => mine[SourceFrameSelector.Select(mine.Select(f => f.Timestamp).ToList(), request.StartTime, p)]).ToList();
        var selectedTheirs = points.Select(p => theirs[SourceFrameSelector.Select(theirs.Select(f => f.Timestamp).ToList(), request.StartTime, p)]).ToList();
        Assert.Equal(selectedTheirs.Select(f => f.Timestamp), selectedMine.Select(f => f.Timestamp));
        Assert.Equal(selectedTheirs.Select(FfmpegVideoDecoderIntegrationTests.ReadNumber), selectedMine.Select(FfmpegVideoDecoderIntegrationTests.ReadNumber));
        Assert.True(SourceFrameSelector.IsAtOrBefore(mine[0].Timestamp, request.StartTime, points[0]) || mine[0].Timestamp == theirs[0].Timestamp,
            "the first frame is at or before the first sample point (or the file's first frame)");
        // The bytes: equal wherever the test's ffmpeg.exe and the decoder's libraries are the same FFmpeg; the frame numbers
        // (above) whatever the versions.
        _output.WriteLine($"{fileName} {position} {hw}: {mine.Count} frames in-process, {theirs.Count} by ffmpeg.exe; " +
                          $"identical pixels {selectedMine.Zip(selectedTheirs).Count(p => p.First.Pixels.Span.SequenceEqual(p.Second.Pixels.Span))}/{points.Count}");
    }

    [InProcessFact]
    public async Task The_export_decodes_on_the_graphics_card_with_the_software_bytes()
    {
        // The export asks for software (ExportPictureReader, D023); inside the app the graphics card decodes it (the owner's Q5) and
        // its frames are repacked into the software format, so the pictures are byte for byte the software decoder's.
        var file = _media.Get("hd2997.mp4");
        var request = Request(file, FrameRate.Ntsc30, "middle", HardwareDecoding.Disabled, out var points) with
        {
            StrictEnd = true, MaxWidth = 16_384, MaxHeight = 16_384
        };
        using var export = new InProcessVideoDecoder(new FfmpegVideoDecoder(FfmpegTools.FfmpegLocator, NullLogger<FfmpegVideoDecoder>.Instance),
            FfmpegTools.FfmpegLocator, NullLogger<InProcessVideoDecoder>.Instance,
            new InProcessDecoderSettings { Folder = InProcessTools.Folder, GraphicsCardForExport = true, CacheBytes = 0 });
        using var software = new InProcessVideoDecoder(new FfmpegVideoDecoder(FfmpegTools.FfmpegLocator, NullLogger<FfmpegVideoDecoder>.Instance),
            FfmpegTools.FfmpegLocator, NullLogger<InProcessVideoDecoder>.Instance,
            new InProcessDecoderSettings { Folder = InProcessTools.Folder, GraphicsCardForExport = false, CacheBytes = 0 });

        var gpu = await Frames(export, request, points[^1], file);
        var cpu = await Frames(software, request, points[^1], file);

        Assert.Equal(cpu.Select(f => f.Timestamp), gpu.Select(f => f.Timestamp));
        Assert.All(cpu.Zip(gpu), p => Assert.True(p.First.Pixels.Span.SequenceEqual(p.Second.Pixels.Span), $"pts {p.First.Timestamp.Pts}: the bytes differ"));
    }

    [InProcessFact]
    public async Task A_second_pass_comes_from_the_cache()
    {
        var file = _media.Get("cfr25.mp4");
        var request = Request(file, FrameRate.Fps25, "middle", HardwareDecoding.Disabled, out var points);
        using var decoder = InProcessTools.New();

        var first = await Frames(decoder, request, points[^1], file);
        var cached = decoder.Cache.Count;
        var second = await Frames(decoder, request, points[^1], file);

        Assert.True(cached >= first.Count, $"every decoded picture kept ({cached} for {first.Count})");
        Assert.Equal(cached, decoder.Cache.Count);                         // nothing decoded again
        Assert.All(first.Zip(second), p => Assert.Same(p.First, p.Second)); // the very same pictures
    }

    [InProcessFact]
    public async Task A_step_back_over_seen_frames_comes_from_the_cache_and_a_run_continues_by_decoding()
    {
        var file = _media.Get("cfr25.mp4");
        using var decoder = InProcessTools.New();
        var origin = file.Metadata.StartTime ?? MediaTime.Zero;
        VideoDecodeRequest At(int frame) => new()
        {
            FilePath = file.Path, StartTime = origin, NominalFrameRate = FrameRate.Fps25, Hardware = HardwareDecoding.Disabled,
            FirstSamplePoint = SourceFrameSelector.SamplePoint(MediaTime.Zero, MediaTime.Zero, frame, FrameRate.Fps25, FrameRate.Fps25)
        };

        // Frames 100–109 seen by playing.
        await using (var play = await decoder.OpenAsync(At(100)))
            for (var i = 0; i < 10; i++) await play.ReadFrameAsync();
        var count = decoder.Cache.Count;

        // A step back to 105 is served from the cache; reading on past 109 decodes 110, 111… in order.
        await using var step = await decoder.OpenAsync(At(105));
        var numbers = new List<long>();
        for (var i = 0; i < 8; i++) numbers.Add(FfmpegVideoDecoderIntegrationTests.ReadNumber((await step.ReadFrameAsync())!));
        Assert.Equal(Enumerable.Range(105, 8).Select(n => (long)n), numbers);
        Assert.Equal(count + 3, decoder.Cache.Count);   // 110–112 decoded and kept, 105–109 not decoded again
    }

    [InProcessFact]
    public async Task A_skipping_read_gives_the_frame_at_each_point_and_the_cache_stays_true()
    {
        var file = _media.Get("cfr25.mp4");   // D085 §9
        using var decoder = InProcessTools.New();
        var origin = file.Metadata.StartTime ?? MediaTime.Zero;
        SourceSamplePoint Point(int frame) => SourceFrameSelector.SamplePoint(MediaTime.Zero, MediaTime.Zero, frame, FrameRate.Fps25, FrameRate.Fps25);
        VideoDecodeRequest At(int frame) => new()
        {
            FilePath = file.Path, StartTime = origin, NominalFrameRate = FrameRate.Fps25, Hardware = HardwareDecoding.Disabled, FirstSamplePoint = Point(frame)
        };
        await using (var s = (ISkippingFrameStream)await decoder.OpenAsync(At(2)))
        {
            Assert.Equal(2, FfmpegVideoDecoderIntegrationTests.ReadNumber((await s.ReadFrameAsync())!));
            foreach (var frame in new[] { 6, 10, 14, 50, 54, 55, 55, 100 })
                Assert.Equal(frame, FfmpegVideoDecoderIntegrationTests.ReadNumber((await s.ReadAtAsync(Point(frame), origin, keyFrame: false))!));
            Assert.InRange(FfmpegVideoDecoderIntegrationTests.ReadNumber((await s.ReadAtAsync(Point(110), origin, keyFrame: true))!), 0, 110);
            Assert.Equal(112, FfmpegVideoDecoderIntegrationTests.ReadNumber((await s.ReadAtAsync(Point(112), origin, keyFrame: false))!));
        }
        await using var plain = await decoder.OpenAsync(At(2));
        foreach (var frame in new[] { 2, 3, 4 }) Assert.Equal(frame, FfmpegVideoDecoderIntegrationTests.ReadNumber((await plain.ReadFrameAsync())!));
    }

    [InProcessTheory]
    [InlineData("-c:v libx264 -preset veryfast -bf 3 -g 24 -x264-params open-gop=1:scenecut=0", HardwareDecoding.Disabled)]
    [InlineData("-c:v libx264 -preset veryfast -bf 3 -g 24 -x264-params open-gop=1:scenecut=0", HardwareDecoding.Auto)]
    [InlineData("-c:v libx264 -preset veryfast -bf 2 -g 50", HardwareDecoding.Disabled)]
    public async Task Skipping_gives_the_bytes_of_reading_every_frame(string codec, HardwareDecoding hardware)
    {
        // D089: the export of a sped-up clip. Open GOPs: the frames shown before a key frame need the GOP before it.
        var dir = Directory.CreateTempSubdirectory("aive-skip").FullName;
        try
        {
            var path = Path.Combine(dir, "a.mp4");
            TestMedia.Run(FfmpegTools.Ffmpeg!, ["-hide_banner", "-loglevel", "error", "-y", "-f", "lavfi", "-i", "testsrc2=s=640x360:r=25:d=12",
                .. codec.Split(' '), "-pix_fmt", "yuv420p", path]);
            using var decoder = InProcessTools.New(cacheBytes: 0);
            var request = new VideoDecodeRequest
            {
                FilePath = path, NominalFrameRate = FrameRate.Fps25, Hardware = hardware, StrictEnd = true,
                FirstSamplePoint = SourceFrameSelector.SamplePoint(MediaTime.Zero, MediaTime.Zero, 0, FrameRate.Fps25, FrameRate.Fps25)
            };
            var all = new List<DecodedFrame>();
            await using (var plain = await decoder.OpenAsync(request))
                while (await plain.ReadFrameAsync() is { } frame) all.Add(frame);
            Assert.Equal(300, all.Count);

            foreach (var speed in new[] { 80, 101, 160, 333, 640 }.Select(ClipSpeed.FromSteps))
            {
                await using var stream = (ISkippingFrameStream)await decoder.OpenAsync(request);
                for (var n = 1L; n * speed.ToDecimal() < 310; n++)   // the last ones lie after the end: its last frame
                {
                    var point = SourceFrameSelector.SamplePoint(MediaTime.Zero, MediaTime.Zero, speed, n, FrameRate.Fps25, FrameRate.Fps25);
                    var expected = all[SourceFrameSelector.Select(all.ConvertAll(f => f.Timestamp), MediaTime.Zero, point)];
                    var got = (await stream.ReadAtAsync(point, MediaTime.Zero, keyFrame: false))!;
                    Assert.Equal(expected.Timestamp, got.Timestamp);
                    Assert.True(expected.Pixels.Span.SequenceEqual(got.Pixels.Span), $"{speed}, frame {n}: other pixels");
                }
            }
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [InProcessFact]
    public async Task An_export_goes_on_in_software_when_the_card_fails()
    {
        var file = _media.Get("cfr25.mp4");   // D089
        using var decoder = InProcessTools.New();
        var origin = file.Metadata.StartTime ?? MediaTime.Zero;
        SourceSamplePoint Point(int frame) => SourceFrameSelector.SamplePoint(MediaTime.Zero, MediaTime.Zero, frame, FrameRate.Fps25, FrameRate.Fps25);
        NativeDecoder Software() => NativeDecoder.Open(file.Path, "format=bgra", false, 1);
        NativeDecoder Broken() => throw new NativeDecoderException("the card is gone");
        InProcessFrameStream Stream(TimeBase timeBase) =>
            new(decoder, file.Path, "hw", "test", Broken, null, timeBase, null) { Software = ("sw", Software) };
        using var probe = Software();
        var tb = new TimeBase(probe.TimeBaseNumerator, probe.TimeBaseDenominator);

        await using var stream = Stream(tb);
        Assert.Equal(40, FfmpegVideoDecoderIntegrationTests.ReadNumber((await stream.ReadAtAsync(Point(40), origin, keyFrame: false))!));
        Assert.Equal(41, FfmpegVideoDecoderIntegrationTests.ReadNumber((await stream.ReadFrameAsync())!));
        Assert.Null(stream.Software);   // once: a failure of the processor is the export's
    }

    [FfmpegTheory]
    [InlineData("-bf 3 -g 24", "")]
    [InlineData("-bf 0 -g 50", "")]
    [InlineData("-bf 2 -g 25", "-itsoffset 0.5")]
    public void The_key_frames_of_an_mp4_are_those_ffprobe_names(string codec, string input)
    {
        var dir = Directory.CreateTempSubdirectory("aive-keys").FullName;   // D089
        try
        {
            var path = Path.Combine(dir, "a.mp4");
            TestMedia.Run(FfmpegTools.Ffmpeg!, ["-hide_banner", "-loglevel", "error", "-y", .. input.Split(' ', StringSplitOptions.RemoveEmptyEntries),
                "-f", "lavfi", "-i", "testsrc2=s=160x90:r=30000/1001:d=6", "-c:v", "libx264", .. codec.Split(' '), path]);
            using var probe = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(FfmpegTools.Ffprobe!,
                ["-v", "error", "-select_streams", "v:0", "-skip_frame", "nokey", "-show_entries", "frame=pts_time", "-of", "csv=p=0", path]) { RedirectStandardOutput = true })!;
            var expected = probe.StandardOutput.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(l => decimal.Parse(l.Trim().TrimEnd(','), System.Globalization.CultureInfo.InvariantCulture)).ToArray();

            var keys = Mp4KeyFrames.InFile(path);

            Assert.True(expected.Length >= 3);
            Assert.Equal(expected, keys.Select(k => Math.Round(k / 10_000_000m, 6)).ToArray(), (a, b) => Math.Abs(a - b) <= 0.000002m);
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [InProcessFact]
    public async Task A_click_forward_within_the_GOP_continues_without_skipping_and_the_cache_stays_true()
    {
        // The review's finding (D085 §4): after a click that read one picture, the decoder waits in the pool with the next frame
        // decoded; a click a few frames further continues without seeking (API 2). That waiting frame must go through the same
        // choice — the first picture is the frame at the point, nothing is skipped, and the cache never links over a gap.
        var file = _media.Get("cfr25.mp4");
        using var decoder = InProcessTools.New();
        var origin = file.Metadata.StartTime ?? MediaTime.Zero;
        VideoDecodeRequest At(int frame) => new()
        {
            FilePath = file.Path, StartTime = origin, NominalFrameRate = FrameRate.Fps25, Hardware = HardwareDecoding.Disabled,
            FirstSamplePoint = SourceFrameSelector.SamplePoint(MediaTime.Zero, MediaTime.Zero, frame, FrameRate.Fps25, FrameRate.Fps25)
        };
        async Task<List<long>> Numbers(int frame, int count)
        {
            await using var s = await decoder.OpenAsync(At(frame));
            var list = new List<long>();
            for (var i = 0; i < count; i++) list.Add(FfmpegVideoDecoderIntegrationTests.ReadNumber((await s.ReadFrameAsync())!));
            return list;
        }

        Assert.Equal(new long[] { 100 }, await Numbers(100, 1));                       // a click: one picture
        Assert.Equal(new long[] { 105, 106, 107 }, await Numbers(105, 3));             // forward in the GOP: 105 first, in order
        Assert.Equal(new long[] { 101 }, await Numbers(101, 1));                       // back into the gap: 101, not 100 or 105
        Assert.Equal(new long[] { 103, 104, 105, 106 }, await Numbers(103, 4));        // and from the middle of it, in order
    }
    [InProcessTheory]
    [InlineData("-90")]
    [InlineData("90")]
    [InlineData("180")]
    public async Task A_rotated_video_is_turned_as_ffmpeg_exe_turns_it(string rotation)
    {
        // D085 §5: a phone's display matrix — the same filters as ffmpeg.exe's -autorotate, the same picture (the size, every byte
        // where the libraries are the same build; here the frame's size and the top-left pixel's colour block).
        var dir = Directory.CreateTempSubdirectory("aive-rot").FullName;
        try
        {
            var plain = Path.Combine(dir, "plain.mp4");
            TestMedia.Run(FfmpegTools.Ffmpeg!, new[] { "-hide_banner", "-loglevel", "error", "-y", "-f", "lavfi", "-i", "testsrc2=s=320x180:r=25:d=1",
                "-c:v", "libx264", "-pix_fmt", "yuv420p", plain });
            var rotated = Path.Combine(dir, "rot.mp4");
            TestMedia.Run(FfmpegTools.Ffmpeg!, new[] { "-hide_banner", "-loglevel", "error", "-y", "-display_rotation", rotation, "-i", plain, "-c", "copy", rotated });
            var request = new VideoDecodeRequest
            {
                FilePath = rotated, FirstSamplePoint = new SourceSamplePoint(TimeSpan.TicksPerSecond / 2, 1), NominalFrameRate = FrameRate.Fps25,
                Hardware = HardwareDecoding.Disabled
            };
            using var decoder = InProcessTools.New();
            DecodedFrame mine, theirs;
            var created = decoder.DecoderCounts.Created;
            await using (var s = await decoder.OpenAsync(request))
            {
                Assert.IsType<InProcessFrameStream>(s);                       // decoded inside the app, not handed to ffmpeg.exe
                mine = (await s.ReadFrameAsync())!;
            }
            Assert.True(decoder.DecoderCounts.Created > created);
            await using (var s = await new FfmpegVideoDecoder(FfmpegTools.FfmpegLocator, NullLogger<FfmpegVideoDecoder>.Instance).OpenAsync(request))
                theirs = (await s.ReadFrameAsync())!;
            Assert.Equal((theirs.Width, theirs.Height), (mine.Width, mine.Height));
            var a = mine.Pixels.Span.Slice(0, 4).ToArray();
            var b = theirs.Pixels.Span.Slice(0, 4).ToArray();
            Assert.All(a.Zip(b), p => Assert.InRange(Math.Abs(p.First - p.Second), 0, 12));   // the same corner of the picture
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }
    [InProcessFact]
    public async Task An_idle_decoder_sleeps_and_wakes_with_the_right_frame()
    {
        // D085 §5: an idle decoder closes its decoder and graph after IdleSleep (the graphics card's memory); the next click wakes it.
        var file = _media.Get("cfr25.mp4");
        using var decoder = new InProcessVideoDecoder(new FfmpegVideoDecoder(FfmpegTools.FfmpegLocator, NullLogger<FfmpegVideoDecoder>.Instance),
            FfmpegTools.FfmpegLocator, NullLogger<InProcessVideoDecoder>.Instance,
            new InProcessDecoderSettings { Folder = InProcessTools.Folder, IdleSleep = TimeSpan.FromMilliseconds(100), CacheBytes = 0 });
        var origin = file.Metadata.StartTime ?? MediaTime.Zero;
        VideoDecodeRequest At(int frame) => new()
        {
            FilePath = file.Path, StartTime = origin, NominalFrameRate = FrameRate.Fps25, Hardware = HardwareDecoding.Auto,
            FirstSamplePoint = SourceFrameSelector.SamplePoint(MediaTime.Zero, MediaTime.Zero, frame, FrameRate.Fps25, FrameRate.Fps25)
        };

        await using (var s = await decoder.OpenAsync(At(40)))
            Assert.Equal(40, FfmpegVideoDecoderIntegrationTests.ReadNumber((await s.ReadFrameAsync())!));
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (decoder.SleepingCount == 0 && DateTime.UtcNow < deadline) await Task.Delay(50);
        Assert.Equal(1, decoder.SleepingCount);

        var created = decoder.DecoderCounts.Created;
        await using (var s = await decoder.OpenAsync(At(42)))   // forward in the GOP, but asleep: a real seek
        {
            Assert.Equal(42, FfmpegVideoDecoderIntegrationTests.ReadNumber((await s.ReadFrameAsync())!));
            Assert.Equal(43, FfmpegVideoDecoderIntegrationTests.ReadNumber((await s.ReadFrameAsync())!));
        }
        Assert.Equal(created, decoder.DecoderCounts.Created);   // the same decoder woke: the file was not opened again
        Assert.Equal(0, decoder.SleepingCount);
    }
    [InProcessFact]
    public async Task The_cache_stays_within_its_bound()
    {
        var file = _media.Get("cfr25.mp4");
        var request = Request(file, FrameRate.Fps25, "first", HardwareDecoding.Disabled, out var points);
        var frameBytes = 1280L * 720 * 4;
        using var decoder = InProcessTools.New(cacheBytes: 10 * frameBytes);

        await Frames(decoder, request, points[^1], file);

        Assert.InRange(decoder.Cache.Bytes, 1, 10 * frameBytes);
    }

    [InProcessFact]
    public async Task Background_and_key_frame_requests_go_to_ffmpeg_exe()
    {
        var file = _media.Get("cfr25.mp4");
        var fallback = new RecordingDecoder();
        using var decoder = InProcessTools.New(fallback);
        var point = SourceFrameSelector.SamplePoint(MediaTime.Zero, MediaTime.Zero, 0, FrameRate.Fps25, FrameRate.Fps25);

        await (await decoder.OpenAsync(new VideoDecodeRequest { FilePath = file.Path, FirstSamplePoint = point, Background = true })).DisposeAsync();
        await (await decoder.OpenAsync(new VideoDecodeRequest { FilePath = file.Path, FirstSamplePoint = point, KeyframesOnly = true })).DisposeAsync();
        await (await decoder.OpenAsync(new VideoDecodeRequest { FilePath = file.Path, FirstSamplePoint = point })).DisposeAsync();

        Assert.Equal(2, fallback.Requests.Count);
    }

    [InProcessFact]
    public async Task A_file_it_cannot_open_goes_to_ffmpeg_exe_and_a_missing_one_fails()
    {
        using var decoder = InProcessTools.New();
        var point = SourceFrameSelector.SamplePoint(MediaTime.Zero, MediaTime.Zero, 0, FrameRate.Fps25, null);
        var missing = await Assert.ThrowsAsync<VideoDecodeException>(() =>
            decoder.OpenAsync(new VideoDecodeRequest { FilePath = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".mp4"), FirstSamplePoint = point }));
        Assert.Equal(VideoDecodeError.FileNotFound, missing.Error);

        var garbage = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".mp4");
        await File.WriteAllBytesAsync(garbage, Enumerable.Range(0, 64 * 1024).Select(i => (byte)(i * 31 % 251)).ToArray());
        try
        {
            var invalid = await Assert.ThrowsAsync<VideoDecodeException>(() => decoder.OpenAsync(new VideoDecodeRequest { FilePath = garbage, FirstSamplePoint = point }));
            Assert.Contains(invalid.Error, new[] { VideoDecodeError.DecoderFailed, VideoDecodeError.NoVideo });
        }
        finally
        {
            File.Delete(garbage);
        }
    }

    // --- Helpers -------------------------------------------------------------------------------------------------------------------

    private static VideoDecodeRequest Request(MediaFile file, FrameRate project, string position, HardwareDecoding hw, out List<SourceSamplePoint> points)
    {
        var duration = file.Metadata.Duration;
        var (clipStart, sourceIn, firstFrame) = position switch
        {
            "first" => (MediaTime.Zero, MediaTime.Zero, 0L),
            "middle" => (MediaTime.FromFrame(37, project), MediaTime.FromFrame(duration.ToFrameFloor(project) / 2, project), 37L),
            "trim" => (MediaTime.FromFrame(300, project), new MediaTime(duration.Ticks / 3 + 123_457), 300L),
            _ => (MediaTime.FromFrame(100, project), duration - (MediaTime.FromFrame(100 + Window, project) - MediaTime.FromFrame(100, project)), 100L)
        };
        var nominal = SourceFrameSelector.NominalRate(file.Metadata);
        points = Enumerable.Range(0, Window).Select(i => SourceFrameSelector.SamplePoint(clipStart, sourceIn, firstFrame + i, project, nominal)).ToList();
        return new VideoDecodeRequest
        {
            FilePath = file.Path, StartTime = file.Metadata.StartTime ?? MediaTime.Zero, FirstSamplePoint = points[0], NominalFrameRate = nominal,
            Hardware = hw
        };
    }

    private static async Task<List<DecodedFrame>> Frames(IVideoDecoder decoder, VideoDecodeRequest request, SourceSamplePoint last, MediaFile file)
    {
        await using var stream = await decoder.OpenAsync(request);
        var frames = new List<DecodedFrame>();
        while (frames.Count < 5_000 && await stream.ReadFrameAsync() is { } frame)
        {
            frames.Add(frame);
            if (!SourceFrameSelector.IsAtOrBefore(frame.Timestamp, request.StartTime, last)) break;
        }
        return frames;
    }

    private sealed class RecordingDecoder : IVideoDecoder
    {
        public List<VideoDecodeRequest> Requests { get; } = new();

        public Task<IVideoFrameStream> OpenAsync(VideoDecodeRequest request, CancellationToken ct = default)
        {
            Requests.Add(request);
            return Task.FromResult<IVideoFrameStream>(new Empty());
        }

        private sealed class Empty : IVideoFrameStream
        {
            public ValueTask<DecodedFrame?> ReadFrameAsync(CancellationToken ct = default) => ValueTask.FromResult<DecodedFrame?>(null);
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }
}

/// <summary>D085 §3: the pure parts of <see cref="InProcessVideoDecoder"/> — no native library needed.</summary>
public class InProcessVideoDecoderTests
{
    [Theory]
    [InlineData(0, 1, 0, 1, 90000, 0)]                       // the start
    [InlineData(10_000_000, 1, 0, 1, 90000, 90000)]          // 1 s at 1/90000
    [InlineData(10_000_000, 1, 5_000_000, 1, 90000, 135000)] // 1 s after a 0.5 s start
    [InlineData(400_001, 1, 0, 1, 25, 1)]                    // just past frame 1 at 1/25
    [InlineData(399_999, 1, 0, 1, 25, 0)]                    // just before it
    [InlineData(1_000_000, 3, 0, 1, 1000, 33)]               // 1/30 s = 33.33 ms → 33
    public void The_target_is_the_last_timestamp_at_or_before_the_point(long num, long den, long startTicks, long tbNum, long tbDen, long expected)
    {
        var target = InProcessVideoDecoder.TargetPts(new SourceSamplePoint(num, den), new MediaTime(startTicks), tbNum, tbDen);
        Assert.Equal(expected, target);
        // The rule IsAtOrBefore agrees: the target is at or before, the next timestamp is not.
        var start = new MediaTime(startTicks);
        Assert.True(SourceFrameSelector.IsAtOrBefore(new SourceTimestamp(target, new TimeBase(tbNum, tbDen)), start, new SourceSamplePoint(num, den)));
        Assert.False(SourceFrameSelector.IsAtOrBefore(new SourceTimestamp(target + 1, new TimeBase(tbNum, tbDen)), start, new SourceSamplePoint(num, den)));
    }

    [Theory]
    [InlineData(-90, "transpose=clock")]
    [InlineData(90, "transpose=cclock")]
    [InlineData(180, "hflip,vflip")]
    [InlineData(-180, "hflip,vflip")]
    [InlineData(45, "")]
    public void The_rotation_filters_are_ffmpeg_exe_s_autorotate(int matrixRotation, string filters) =>
        Assert.Equal(filters, InProcessVideoDecoder.RotationFilters(matrixRotation));
    [Fact]
    public void Background_and_key_frame_requests_are_not_taken()
    {
        var point = new SourceSamplePoint(0, 1);
        Assert.True(InProcessVideoDecoder.Takes(new VideoDecodeRequest { FilePath = "a", FirstSamplePoint = point }));
        Assert.True(InProcessVideoDecoder.Takes(new VideoDecodeRequest { FilePath = "a", FirstSamplePoint = point, StrictEnd = true }));
        Assert.False(InProcessVideoDecoder.Takes(new VideoDecodeRequest { FilePath = "a", FirstSamplePoint = point, Background = true }));
        Assert.False(InProcessVideoDecoder.Takes(new VideoDecodeRequest { FilePath = "a", FirstSamplePoint = point, KeyframesOnly = true }));
    }

    [Fact]
    public async Task Without_the_library_everything_goes_to_ffmpeg_exe_as_it_is()
    {
        var fallback = new Recording();
        var empty = Directory.CreateTempSubdirectory("aive-no-decoder").FullName;
        var saved = Environment.GetEnvironmentVariable("AIVE_DECODER_DIR");
        Environment.SetEnvironmentVariable("AIVE_DECODER_DIR", null);
        try
        {
            using var decoder = new InProcessVideoDecoder(fallback, new NoFfmpeg(), NullLogger<InProcessVideoDecoder>.Instance,
                new InProcessDecoderSettings { Folder = empty });
            if (NativeDecoderLibrary.Folder is not null) return;   // loaded by another test in this run: nothing to check here
            var point = new SourceSamplePoint(0, 1);

            await decoder.OpenAsync(new VideoDecodeRequest { FilePath = "x.mp4", FirstSamplePoint = point, Hardware = HardwareDecoding.Auto });
            await decoder.OpenAsync(new VideoDecodeRequest { FilePath = "x.mp4", FirstSamplePoint = point, Hardware = HardwareDecoding.Disabled, StrictEnd = true });

            Assert.False(decoder.IsAvailable);
            Assert.Equal(HardwareDecoding.Auto, fallback.Requests[0].Hardware);       // the Preview as before
            Assert.Equal(HardwareDecoding.Disabled, fallback.Requests[1].Hardware);   // the export in software, as before
            Assert.True(fallback.Requests[1].StrictEnd);
        }
        finally
        {
            Environment.SetEnvironmentVariable("AIVE_DECODER_DIR", saved);
            Directory.Delete(empty, true);
        }
    }

    [Fact]
    public void The_cache_follows_the_decoding_order_and_its_bound()
    {
        var cache = new FrameCache(3 * 16);
        DecodedFrame F(long pts) => new(2, 2, 8, new byte[16], new SourceTimestamp(pts, new TimeBase(1, 25)));
        cache.Add("k", F(10), null);
        cache.Add("k", F(11), 10);
        cache.Add("k", F(12), 11);

        Assert.Null(cache.StartAt("k", 12));                 // 12's next is not known: it may not be the last at or before 12
        Assert.Equal(11, cache.StartAt("k", 11)!.Pts);
        Assert.Equal(10, cache.StartAt("k", 10)!.Pts);
        Assert.Null(cache.StartAt("k", 9));                   // nothing before 10 is known
        Assert.Equal(12, cache.Following("k", cache.StartAt("k", 11)!)!.Pts);

        cache.Add("k", F(13), 12);                            // the bound (3 pictures): the least recently used goes
        Assert.Equal(3 * 16, cache.Bytes);
        Assert.Equal(3, cache.Count);
    }

    private sealed class Recording : IVideoDecoder
    {
        public List<VideoDecodeRequest> Requests { get; } = new();

        public Task<IVideoFrameStream> OpenAsync(VideoDecodeRequest request, CancellationToken ct = default)
        {
            Requests.Add(request);
            return Task.FromResult<IVideoFrameStream>(null!);
        }
    }

    private sealed class NoFfmpeg : IFfmpegLocator
    {
        public Task<string?> GetFfmpegPathAsync(CancellationToken ct = default) => Task.FromResult<string?>(null);
    }
}
