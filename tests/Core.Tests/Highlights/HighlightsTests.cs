using System.Collections.Immutable;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Highlights;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.Core.People;
using AiVideoEditor.Core.Playback;
using AiVideoEditor.Core.Telemetry;
using AiVideoEditor.Core.Tests.People;
using Xunit;

namespace AiVideoEditor.Core.Tests.Highlights;

/// <summary>
/// D082 §3: the moments' score (ranks, smoothing, windows, counts, reasons), the sound's level and flux, the moments of the clips
/// (the gym's FIT areas, the found moments mapped into a clip's source range at its speed), and the analyser on fakes (the key frames
/// only, the people filter, a second without a key frame, a file without sound).
/// </summary>
public class HighlightsTests
{
    private static HighlightFeatures Features(int seconds, Func<int, (byte People, float Height, float Db, float Flux)> at,
        Func<int, bool>? climbing = null)
    {
        var p = new byte[seconds]; var h = new float[seconds]; var d = new float[seconds]; var f = new float[seconds]; var c = new byte[seconds];
        for (var i = 0; i < seconds; i++)
        {
            (p[i], h[i], d[i], f[i]) = at(i);
            c[i] = climbing?.Invoke(i) == true ? (byte)1 : (byte)0;
        }
        return new HighlightFeatures(MediaTime.FromSeconds(seconds), p.ToImmutableArray(), h.ToImmutableArray(), d.ToImmutableArray(),
            f.ToImmutableArray(), "fake", c.ToImmutableArray());
    }

    [Fact]
    public void Rank_is_the_share_at_or_below()
    {
        var sorted = new double[] { 1, 2, 2, 3 };
        Assert.Equal(0, HighlightScoring.Rank(sorted, 0.5));
        Assert.Equal(0.75, HighlightScoring.Rank(sorted, 2));
        Assert.Equal(1, HighlightScoring.Rank(sorted, 9));
        Assert.Equal(0, HighlightScoring.Rank(Array.Empty<double>(), 1));
    }

    [Fact]
    public void Gaussian_keeps_a_constant_and_spreads_a_spike_symmetrically()
    {
        var flat = HighlightScoring.Gaussian(Enumerable.Repeat(2.0, 20).ToArray(), 2);
        Assert.All(flat, v => Assert.Equal(2, v, 9));
        var spike = new double[21];
        spike[10] = 1;
        var s = HighlightScoring.Gaussian(spike, 2);
        Assert.Equal(1, s.Sum(), 6);
        Assert.Equal(s[8], s[12], 12);
        Assert.True(s[10] > s[9] && s[9] > s[8]);
    }

    [Fact]
    public void A_file_gets_one_moment_up_to_a_minute_two_beyond_and_none_below_five_seconds()
    {
        var files = new Dictionary<Guid, HighlightFeatures>
        {
            [Guid.NewGuid()] = Features(4, _ => (1, 0.5f, -20, 1)),
            [Guid.NewGuid()] = Features(60, _ => (0, 0, -40, 0.1f)),
            [Guid.NewGuid()] = Features(120, _ => (0, 0, -40, 0.1f))
        };
        var moments = HighlightScoring.Moments(files);
        Assert.Equal(new[] { 0, 1, 2 }, files.Keys.Select(k => moments[k].Length));
        foreach (var m in moments.Values.SelectMany(v => v))
            Assert.Equal(HighlightScoring.MomentSeconds, (m.To - m.From).TotalSeconds, 6);
    }

    [Fact]
    public void The_moment_lies_where_people_are_in_frame_and_names_them()
    {
        var id = Guid.NewGuid();
        // 50 s of an empty quiet frame, a person (tall) from 30 s to 42 s.
        var files = new Dictionary<Guid, HighlightFeatures>
        {
            [id] = Features(50, i => i is >= 30 and < 42 ? ((byte)1, 0.6f, -40f, 0.1f) : ((byte)0, 0f, -40f, 0.1f))
        };
        var m = Assert.Single(HighlightScoring.Moments(files)[id]);
        Assert.InRange(m.From.TotalSeconds, 28, 31);
        Assert.Equal(m.From + MediaTime.FromSeconds(13), m.To);
        Assert.True(m.Reasons.HasFlag(HighlightReason.People));
    }

    [Fact]
    public void Two_moments_never_overlap_and_a_loud_burst_counts_as_sound()
    {
        var id = Guid.NewGuid();
        var files = new Dictionary<Guid, HighlightFeatures>
        {
            [id] = Features(100, i => i is >= 70 and < 80 ? ((byte)0, 0f, -10f, 30f) : ((byte)0, 0f, -45f, 0.5f))
        };
        var ms = HighlightScoring.Moments(files)[id];
        Assert.Equal(2, ms.Length);
        Assert.True(ms[0].To <= ms[1].From);
        Assert.Contains(ms, m => m.From.TotalSeconds <= 75 && m.To.TotalSeconds >= 75 && m.Reasons.HasFlag(HighlightReason.Sound));
    }

    [Fact]
    public void A_file_shorter_than_the_window_is_one_moment_over_the_whole_file()
    {
        var id = Guid.NewGuid();
        var m = Assert.Single(HighlightScoring.Moments(new Dictionary<Guid, HighlightFeatures> { [id] = Features(8, _ => (1, 0.3f, -30, 1)) })[id]);
        Assert.Equal(MediaTime.Zero, m.From);
        Assert.Equal(MediaTime.FromSeconds(8), m.To);
    }

    [Fact]
    public void Sound_activity_gives_levels_per_second_and_flux_at_an_onset()
    {
        var sound = new SoundActivity();
        // 2 s of silence, then 2 s of a 1 kHz tone (stereo, interleaved), fed in odd chunks (the stereo pair split across them).
        var samples = new float[4 * SoundActivity.SampleRate * 2];
        for (var i = 2 * SoundActivity.SampleRate; i < 4 * SoundActivity.SampleRate; i++)
            samples[2 * i] = samples[2 * i + 1] = (float)(0.5 * Math.Sin(2 * Math.PI * 1000 * i / SoundActivity.SampleRate));
        for (var offset = 0; offset < samples.Length; offset += 9_999)
            sound.Add(samples, offset, Math.Min(9_999, samples.Length - offset));
        Assert.Equal(16, sound.LevelsDb.Count);
        var (level, flux) = sound.PerSecond(5);
        Assert.True(level[3] > level[1] + 60, $"{level[3]} vs {level[1]}");
        Assert.Equal(-9.03, level[3], 1);                     // a 0.5-amplitude sine: RMS 0.354 → −9 dB
        Assert.True(flux[2] > 10 * Math.Max(flux[3], 1e-3), $"onset {flux[2]} vs steady {flux[3]}");
        Assert.Equal(level.Take(4).Min(), level[4]);           // the 5th second has no window: the quietest level
    }

    private static (Project Project, VideoClip Clip) ProjectWithClip(MediaTime sourceIn, MediaTime sourceOut, MediaTime start, ClipSpeed speed)
    {
        var project = new Project();
        var asset = new MediaAsset { FilePath = "a.mp4", Kind = MediaKind.Video };
        project.MediaAssets.Add(asset);
        var clip = new VideoClip { MediaAssetId = asset.Id, SourceIn = sourceIn, SourceOut = sourceOut, TimelineStart = start, Speed = speed };
        var a = speed.Numerator; var b = speed.Denominator;
        clip.Duration = new MediaTime((sourceOut - sourceIn).Ticks * b / a);
        if (project.Timeline.VideoTracks.Count == 0) project.Timeline.VideoTracks.Add(new Track { Type = TrackType.Video });
        project.Timeline.VideoTracks[0].Clips.Add(clip);
        return (project, clip);
    }

    [Fact]
    public void A_found_moment_is_mapped_into_the_clip_at_its_speed_and_cut_to_its_range()
    {
        var (project, clip) = ProjectWithClip(MediaTime.FromSeconds(10), MediaTime.FromSeconds(50), MediaTime.FromSeconds(100), ClipSpeed.FromSteps(40));
        var found = new Dictionary<Guid, ImmutableArray<HighlightMoment>>
        {
            [clip.MediaAssetId] = ImmutableArray.Create(
                new HighlightMoment(MediaTime.FromSeconds(4), MediaTime.FromSeconds(17), 1, HighlightReason.People),     // starts before SourceIn
                new HighlightMoment(MediaTime.FromSeconds(30), MediaTime.FromSeconds(43), 1, HighlightReason.Sound),
                new HighlightMoment(MediaTime.FromSeconds(60), MediaTime.FromSeconds(73), 1, HighlightReason.Sound))     // outside
        };
        var moments = ClipMoments.Of(project, found)[clip.Id];
        Assert.Equal(2, moments.Length);
        // 2× speed: source 10 s → timeline 100 s; source 17 s → 103.5 s; source 30..43 → 110..116.5.
        Assert.Equal((MediaTime.FromSeconds(100), MediaTime.FromSeconds(103.5)), (moments[0].TimelineStart, moments[0].TimelineEnd));
        Assert.Equal((MediaTime.FromSeconds(110), MediaTime.FromSeconds(116.5)), (moments[1].TimelineStart, moments[1].TimelineEnd));
        Assert.All(moments, m => Assert.Equal(HighlightKind.Moment, m.Kind));
    }

    [Fact]
    public void The_gym_moments_are_the_climbing_with_short_pauses_joined_short_bits_dropped_and_padded()
    {
        // Climbing 10–20 s, a 5-s pause, 25–40 s (joined: ≤ 6 s); a 3-s bit at 60–63 s (dropped: < 4 s); 80–89 s, the file ends at 90 s.
        var f = Features(90, _ => (0, 0, -40, 0), i => i is >= 10 and < 20 or >= 25 and < 40 or >= 60 and < 63 or >= 80 and < 89);
        var ms = HighlightScoring.Climbing(f);
        Assert.Equal(new[] { (9.0, 41.0), (79.0, 90.0) }, ms.Select(m => (m.From.TotalSeconds, m.To.TotalSeconds)));
        Assert.All(ms, m => Assert.Equal(HighlightReason.Climbing, m.Reasons));
        Assert.Empty(HighlightScoring.Climbing(Features(30, _ => (1, 0.5f, -20, 1))));   // people, but nobody climbing in the centre
    }

    [Fact]
    public void A_climber_counts_in_the_middle_half_and_off_the_bottom_edge()
    {
        Assert.True(HighlightAnalyzer.IsClimbingInCentre(new NormalizedBox(0.4, 0.1, 0.6, 0.9)));
        Assert.True(HighlightAnalyzer.IsClimbingInCentre(new NormalizedBox(0.6, 0.1, 0.9, 0.8)));    // centre 0.75: the edge of the half
        Assert.False(HighlightAnalyzer.IsClimbingInCentre(new NormalizedBox(0.7, 0.1, 0.9, 0.8)));   // centre 0.8
        Assert.False(HighlightAnalyzer.IsClimbingInCentre(new NormalizedBox(0.4, 0.3, 0.6, 0.98)));  // standing at the bottom edge
    }

    [Fact]
    public void A_project_with_a_FIT_training_is_a_gym_session_and_climbing_moments_are_their_kind()
    {
        var (project, clip) = ProjectWithClip(MediaTime.Zero, MediaTime.FromSeconds(60), MediaTime.Zero, ClipSpeed.Normal);
        Assert.False(ClipMoments.IsGym(project));
        var found = new Dictionary<Guid, ImmutableArray<HighlightMoment>>
        {
            [clip.MediaAssetId] = ImmutableArray.Create(new HighlightMoment(MediaTime.FromSeconds(9), MediaTime.FromSeconds(41), 1, HighlightReason.Climbing))
        };
        var m = Assert.Single(ClipMoments.Of(project, found)[clip.Id]);
        Assert.Equal((MediaTime.FromSeconds(9), MediaTime.FromSeconds(41), HighlightKind.Climbing), (m.TimelineStart, m.TimelineEnd, m.Kind));
    }

    /// <summary>Key frames every second (1 s apart), a person at 3 s only small, at 5 s tall; the sound fails.</summary>
    private sealed class KeyframeDecoder : IVideoDecoder
    {
        public VideoDecodeRequest? Request { get; private set; }

        public Task<IVideoFrameStream> OpenAsync(VideoDecodeRequest request, CancellationToken ct = default)
        {
            Request = request;
            return Task.FromResult<IVideoFrameStream>(new Stream());
        }

        private sealed class Stream : IVideoFrameStream
        {
            private int _next;
            private static readonly int[] Seconds = { 0, 1, 3, 5, 6 };   // no key frame at 2 s and 4 s

            public ValueTask<DecodedFrame?> ReadFrameAsync(CancellationToken ct = default) =>
                ValueTask.FromResult<DecodedFrame?>(_next >= Seconds.Length ? null
                    : new DecodedFrame(64, 36, 256, new byte[64 * 36 * 4], new SourceTimestamp(Seconds[_next++] * 30, new TimeBase(1, 30))));

            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }

    private sealed class Vision : IPeopleVision
    {
        public string ModelId => "fake-model";
        public InferenceDevice DetectorDevice => InferenceDevice.Cpu;
        public InferenceDevice PrepareDetector(CancellationToken cancellationToken) => DetectorDevice;
        public IPersonSegmenter CreateSegmenter(CancellationToken cancellationToken) => throw new NotSupportedException();

        public IReadOnlyList<PersonDetection> Detect(DecodedFrame frame, CancellationToken cancellationToken) => (frame.Timestamp.Pts / 30) switch
        {
            3 => new[] { PeopleTestData.Person(0.5, 0.5, h: 0.05) },                                                          // too small
            5 => new[] { PeopleTestData.Person(0.5, 0.5, h: 0.6), PeopleTestData.Person(0.2, 0.5, h: 0.3) },
            6 => new[] { new PersonDetection(new NormalizedBox(0.1, 0.1, 0.3, 0.9), 0.3f, null, ImmutableArray<float>.Empty) }, // low score
            _ => Array.Empty<PersonDetection>()
        };
    }

    /// <summary>D086 amendment 1: a scene model whose embedding is the frame's second along three axes (0 s → axis 0, …).</summary>
    private sealed class Scenes : AiVideoEditor.Core.Music.ISceneVision
    {
        public int Calls { get; private set; }
        public string ModelId => "fake-scenes";
        public Task<string?> CheckAsync(CancellationToken cancellationToken) => Task.FromResult<string?>(null);

        public float[] Embed(DecodedFrame frame)
        {
            Calls++;
            var e = new float[3];
            e[(int)(frame.Timestamp.Pts / 30) % 3] = 1;
            return e;
        }
    }

    private static AiVideoEditor.Core.Music.SceneCatalog ThreeScenes() => AiVideoEditor.Core.Music.SceneCatalog.Parse(new MemoryStream(
        System.Text.Encoding.UTF8.GetBytes("""
        {"id":"t","logitScale":100,"scenes":[
         {"prompt":"a","energy":1,"tags":["x"],"ru":"а","en":"a","embedding":[1,0,0]},
         {"prompt":"b","energy":3,"tags":["y"],"ru":"б","en":"b","embedding":[0,1,0]},
         {"prompt":"c","energy":5,"tags":["z"],"ru":"в","en":"c","embedding":[0,0,1]}]}
        """)));

    [Fact]
    public async Task The_analyser_names_the_scene_once_a_second_and_fills_the_gaps()
    {
        var scenes = new Scenes();
        var analyzer = new HighlightAnalyzer(new KeyframeDecoder(), new NoSound(), new Vision(), scenes, ThreeScenes());
        var f = await analyzer.AnalyzeAsync(new HighlightAnalyzer.Source("a.mp4", MediaTime.Zero, null, null, MediaTime.FromSeconds(7)), null,
            CancellationToken.None);
        Assert.Equal(5, scenes.Calls);                                   // the key frames at 0, 1, 3, 5, 6 s
        Assert.Equal(3, f.SceneCount);
        int Top(int s) => f.SceneAt(s).ToArray().Select((p, i) => (p, i)).MaxBy(x => x.p).i;
        Assert.Equal(new[] { 0, 1, 0, 0, 2, 2, 0 }, Enumerable.Range(0, 7).Select(Top).ToArray());   // 2 s ← 3 s (a tie: the later), 4 s ← 5 s
        var none = await new HighlightAnalyzer(new KeyframeDecoder(), new NoSound(), new Vision())
            .AnalyzeAsync(new HighlightAnalyzer.Source("a.mp4", MediaTime.Zero, null, null, MediaTime.FromSeconds(7)), null, CancellationToken.None);
        Assert.Equal(0, none.SceneCount);
    }

    private sealed class NoSound : IAudioDecoder
    {
        public Task<IAudioSampleStream> OpenAsync(AudioDecodeRequest request, CancellationToken ct = default) =>
            throw new AudioDecodeException(VideoDecodeError.NoVideo, "no audio stream");
    }

    [Fact]
    public async Task The_analyser_reads_key_frames_only_fills_the_gaps_and_survives_a_file_without_sound()
    {
        var decoder = new KeyframeDecoder();
        var analyzer = new HighlightAnalyzer(decoder, new NoSound(), new Vision());
        var f = await analyzer.AnalyzeAsync(new HighlightAnalyzer.Source("a.mp4", MediaTime.Zero, null, null, MediaTime.FromSeconds(7)), null,
            CancellationToken.None);
        Assert.True(decoder.Request!.KeyframesOnly);
        Assert.Equal(HighlightAnalyzer.AnalysisLongSide, decoder.Request.MaxWidth);
        Assert.Equal(7, f.Seconds);
        Assert.True(f.IsConsistent);
        Assert.Equal(new byte[] { 0, 0, 0, 0, 2, 2, 0 }, f.People.ToArray());   // 2 s ← 1 s (tie: the later 3 s has nobody counted either), 4 s ← 5 s
        Assert.Equal(0.6f, f.PersonHeight[5], 3);
        Assert.Equal(0, f.Flux.Sum());
        Assert.Equal("fake-model", f.ModelId);
        Assert.Equal(new byte[] { 0, 0, 0, 0, 1, 1, 0 }, f.Climbing.ToArray());   // the tall person at 5 s stands in the centre, off the bottom
        Assert.Equal(7, f.Motion.Length);                                           // D086: the motion per second, the gaps filled
        Assert.All(f.Motion, m => Assert.True(m >= 0 && float.IsFinite(m)));
    }

    /// <summary>A sound that delivers a little and then fails (a decoder dying midway).</summary>
    private sealed class DyingSound : IAudioDecoder
    {
        public AudioDecodeRequest? Request { get; private set; }

        public Task<IAudioSampleStream> OpenAsync(AudioDecodeRequest request, CancellationToken ct = default)
        {
            Request = request;
            return Task.FromResult<IAudioSampleStream>(new Stream());
        }

        private sealed class Stream : IAudioSampleStream
        {
            private int _reads;
            public long FirstSampleIndex => 0;

            public ValueTask<int> ReadAsync(Memory<float> interleaved, CancellationToken ct = default) =>
                _reads++ == 0 ? ValueTask.FromResult(Math.Min(interleaved.Length, 9600))
                    : throw new AudioDecodeException(VideoDecodeError.DecoderFailed, "died");

            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }

    [Fact]
    public async Task A_sound_decoder_dying_midway_fails_the_analysis_instead_of_a_silent_tail()
    {
        var sound = new DyingSound();
        var analyzer = new HighlightAnalyzer(new KeyframeDecoder(), sound, new Vision());
        await Assert.ThrowsAsync<AudioDecodeException>(() => analyzer.AnalyzeAsync(
            new HighlightAnalyzer.Source("a.mp4", MediaTime.Zero, null, null, MediaTime.FromSeconds(7)), null, CancellationToken.None));
        Assert.True(sound.Request!.StrictEnd);
    }
}
