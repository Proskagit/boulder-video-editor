using System.Collections.Immutable;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Highlights;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.Core.People;
using AiVideoEditor.Core.Playback;
using AiVideoEditor.Core.Telemetry;
using AiVideoEditor.Project;
using AiVideoEditor.Timeline;
using AiVideoEditor.UI.Localization;
using AiVideoEditor.UI.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AiVideoEditor.UI.Tests;

/// <summary>
/// D082 §3: «Найти моменты» in the background — one file at a time, a file analysed or waiting never asked again, the gym's clips
/// skipped, every analysed file re-scored together when one more is done, a cache hit without decoding, a failure reported (never
/// «found» when nothing was), another project cancelling the work and emptying the queue, the badge's queue, <c>IsAnalysed</c>.
/// </summary>
public sealed class HighlightsCoordinatorTests
{
    private static readonly FrameRate Rate = FrameRate.Fps25;
    private static readonly DateTimeOffset W0 = new(2026, 11, 3, 10, 0, 0, TimeSpan.Zero);
    private readonly UndoRedoService _undo = new();
    private readonly ProjectService _projects;
    private readonly TimelineEditService _edit;
    private readonly StatusService _status = new();
    private readonly Decoder _decoder = new();
    private readonly Cache _cache = new();

    public HighlightsCoordinatorTests()
    {
        _projects = new ProjectService(_undo, NullLogger<ProjectService>.Instance);
        _projects.Current.Settings.FrameRate = Rate;
        _edit = new TimelineEditService(_projects, _undo, NullLogger<TimelineEditService>.Instance);
    }

    /// <summary>Key frames every second; <see cref="Gate"/> (when set) holds the decoding until released; <see cref="Fail"/> files throw.</summary>
    internal sealed class Decoder : IVideoDecoder
    {
        public readonly List<string> Opened = new();
        public TaskCompletionSource? Gate;
        public HashSet<string> Fail = new();

        public async Task<IVideoFrameStream> OpenAsync(VideoDecodeRequest request, CancellationToken ct = default)
        {
            lock (Opened) Opened.Add(Path.GetFileName(request.FilePath));
            if (Gate is { } gate) await gate.Task.WaitAsync(ct);
            if (Fail.Contains(Path.GetFileName(request.FilePath))) throw new VideoDecodeException(VideoDecodeError.NoVideo, "broken");
            return new Stream(20);
        }

        private sealed class Stream(int seconds) : IVideoFrameStream
        {
            private int _next;

            public ValueTask<DecodedFrame?> ReadFrameAsync(CancellationToken ct = default) =>
                ValueTask.FromResult<DecodedFrame?>(_next >= seconds ? null
                    : new DecodedFrame(16, 16, 64, new byte[16 * 16 * 4], new SourceTimestamp(_next++, new TimeBase(1, 1))));

            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }

    internal sealed class NoSound : IAudioDecoder
    {
        public Task<IAudioSampleStream> OpenAsync(AudioDecodeRequest request, CancellationToken ct = default) =>
            throw new AudioDecodeException(VideoDecodeError.NoVideo, "no audio");
    }

    internal sealed class Vision : IPeopleVision
    {
        public string ModelId => "fake";
        public InferenceDevice DetectorDevice => InferenceDevice.Cpu;
        public InferenceDevice PrepareDetector(CancellationToken cancellationToken) => DetectorDevice;
        public IPersonSegmenter CreateSegmenter(CancellationToken cancellationToken) => throw new NotSupportedException();

        public IReadOnlyList<PersonDetection> Detect(DecodedFrame frame, CancellationToken cancellationToken) =>
            frame.Timestamp.Pts is >= 5 and < 12
                ? new[] { new PersonDetection(new NormalizedBox(0.3, 0.2, 0.5, 0.9), 0.9f, null, ImmutableArray<float>.Empty) }
                : Array.Empty<PersonDetection>();
    }

    internal sealed class Cache : IHighlightAnalysisCache
    {
        public readonly Dictionary<string, HighlightFeatures> Stored = new();
        public string? Fingerprint(string filePath) => "fp-" + Path.GetFileName(filePath);
        public HighlightFeatures? TryLoad(string key) => Stored.GetValueOrDefault(key);
        public void Save(string key, HighlightFeatures features) => Stored[key] = features;
    }

    /// <summary>Waits (up to 10 s) until the decoder was opened <paramref name="count"/> times.</summary>
    private async Task Opened(int count)
    {
        for (var i = 0; i < 1000 && _decoder.Opened.Count < count; i++) await Task.Delay(10);
        Assert.Equal(count, _decoder.Opened.Count);
    }

    private HighlightsCoordinator Coordinator(IPeopleVision? vision = null) =>
        new(_projects, _decoder, new NoSound(), _status, vision ?? new Vision(), _cache);

    private MediaAsset AddClip(string name, double seconds = 20)
    {
        var asset = new MediaAsset
        {
            FilePath = Path.Combine(Path.GetTempPath(), "aive-hl-coord", name), Kind = MediaKind.Video, AnalysisStatus = MediaAnalysisStatus.Completed,
            Metadata = new MediaMetadata
            {
                Duration = MediaTime.FromSeconds(seconds), FrameRate = Rate, AvgFrameRate = Rate, Width = 1920, Height = 1080,
                RecordingTimeProbe = RecordingTimeProbe.Found(W0.AddSeconds(seconds).UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ss.ffffffZ"), RecordingTimeTagOrigin.Format)
            }
        };
        _projects.Current.MediaAssets.Add(asset);
        Assert.True(_edit.AddClip(asset.Id).Success);
        return asset;
    }

    [Fact]
    public async Task Files_are_analysed_one_at_a_time_and_scored_together()
    {
        var a = AddClip("a.mp4");
        var b = AddClip("b.mp4");
        var hl = Coordinator();
        var changes = 0;
        hl.MomentsChanged += (_, _) => changes++;
        _decoder.Gate = new TaskCompletionSource();
        Assert.Equal((2, 0), hl.Find(null));
        await Opened(1);
        Assert.Equal(new[] { "a.mp4" }, _decoder.Opened);             // the second waits
        Assert.Equal(2, hl.ActivityQueue.Count);
        Assert.True(hl.ActivityQueue[0].Running);
        Assert.False(hl.ActivityQueue[1].Running);
        Assert.Equal((0, 0), hl.Find(null));                         // both running / waiting: not asked again
        _decoder.Gate.SetResult();
        await hl.Idle;
        Assert.Equal(new[] { "a.mp4", "b.mp4" }, _decoder.Opened);
        Assert.True(hl.IsAnalysed(a.Id) && hl.IsAnalysed(b.Id));
        Assert.Equal(2, changes);                                    // re-scored after each file
        Assert.All(new[] { a.Id, b.Id }, id => Assert.Single(hl.Moments[id]));
        Assert.Equal(Strings.Moments_Done, _status.Message);
        Assert.Empty(hl.ActivityQueue);
        Assert.Equal((0, 2), hl.Find(null));                      // analysed: nothing queued
        Assert.Equal(2, _cache.Stored.Count);
    }

    [Fact]
    public async Task A_cached_file_is_not_decoded()
    {
        var a = AddClip("a.mp4");
        var first = Coordinator();
        first.Find(null);
        await first.Idle;
        _decoder.Opened.Clear();
        var second = Coordinator();                                   // a new session: only the cache
        Assert.False(second.IsAnalysed(a.Id));
        second.Find(null);
        await second.Idle;
        Assert.Empty(_decoder.Opened);
        Assert.True(second.IsAnalysed(a.Id));
        Assert.Single(second.Moments[a.Id]);
    }

    /// <summary>A FIT climbing workout: the project is a gym session (D082 amendment 1).</summary>
    internal static TrainingReference Training() => new()
    {
        FilePath = @"C:it.fit", FileSizeBytes = 1, Sha256 = new string('a', 64),
        Activity = new TrainingActivity(W0.AddMinutes(-5), W0.AddHours(1), 294, 814),
        Workout = new ClimbingWorkout
        {
            DeviceName = "COROS", Manufacturer = 294, Product = 814, StartUtc = W0.AddMinutes(-5), EndUtc = W0.AddHours(1),
            UtcOffset = TimeSpan.FromHours(3), ElapsedTime = MediaTime.FromSeconds(3900), TimerTime = MediaTime.FromSeconds(3900),
            Sport = 31, SubSport = 69, AverageHeartRate = null, MaxHeartRate = null, HeartRate = [], Pauses = [], Warnings = [],
            Segments = new[] { new WorkoutSegment(0, WorkoutSegmentKind.Climb, 1, W0.AddSeconds(30), W0.AddSeconds(50), MediaTime.FromSeconds(20), null, null) }
        },
        Availability = TrainingAvailability.Available
    };

    [Fact]
    public async Task In_a_gym_session_the_moments_are_the_climbing_in_the_centre()
    {
        var a = AddClip("climb.mp4");
        var hl = Coordinator();
        hl.Find(null);
        await hl.Idle;
        var best = Assert.Single(hl.Moments[a.Id]);                   // no training: the best piece
        Assert.False(best.Reasons.HasFlag(HighlightReason.Climbing));

        _projects.SetTraining(Training());                            // a gym session: the same analysis, the climbing rule
        var climbing = Assert.Single(hl.Moments[a.Id]);
        Assert.True(climbing.Reasons.HasFlag(HighlightReason.Climbing));
        Assert.Equal((MediaTime.FromSeconds(4), MediaTime.FromSeconds(13)), (climbing.From, climbing.To));   // 5..12 s ± 1 s
        Assert.Single(_decoder.Opened);
    }

    [Fact]
    public async Task A_failure_is_reported_and_never_ends_as_found()
    {
        var a = AddClip("a.mp4");
        _decoder.Fail.Add("a.mp4");
        var hl = Coordinator();
        hl.Find(null);
        await hl.Idle;
        Assert.False(hl.IsAnalysed(a.Id));
        Assert.True(_status.IsWarning);
        Assert.Contains("a.mp4", _status.Message);
        Assert.NotEqual(Strings.Moments_Done, _status.Message);

        AddClip("b.mp4");
        _decoder.Fail.Add("c.mp4");
        AddClip("c.mp4");
        _decoder.Fail.Remove("a.mp4");
        hl.Find(null);                                                // a, b fine now; c fails
        await hl.Idle;
        Assert.True(_status.IsWarning);
        Assert.Contains("c.mp4", _status.Message);
        Assert.Equal(string.Format(Strings.Moments_DonePartly, 1, string.Format(Strings.Moments_Failed, "c.mp4", Strings.Moments_ReadError)), _status.Message);
        Assert.Equal(2, hl.Moments.Count(m => m.Value.Length > 0));
    }

    [Fact]
    public async Task Without_the_people_model_the_message_says_so()
    {
        AddClip("a.mp4");
        var hl = new HighlightsCoordinator(_projects, _decoder, new NoSound(), _status, vision: null, _cache);
        hl.Find(null);
        await hl.Idle;
        Assert.True(_status.IsWarning);
        Assert.Contains(nameof(IPeopleVision), _status.Message);
    }

    [Fact]
    public async Task Another_project_cancels_the_work_and_empties_the_queue()
    {
        var a = AddClip("a.mp4");
        AddClip("b.mp4");
        var hl = Coordinator();
        _decoder.Gate = new TaskCompletionSource();
        hl.Find(null);
        await Opened(1);
        _projects.CreateNew("other");
        await hl.Idle;
        Assert.Empty(hl.ActivityQueue);
        Assert.False(hl.IsBusy);
        Assert.Equal(new[] { "a.mp4" }, _decoder.Opened);
        Assert.False(hl.IsAnalysed(a.Id));
        Assert.Empty(hl.Moments);
    }

    [Fact]
    public void A_missing_or_unknown_file_is_never_analysed()
    {
        var a = AddClip("a.mp4");
        a.IsMissing = true;
        var hl = Coordinator();
        Assert.False(hl.IsAnalysed(a.Id));
        Assert.False(hl.IsAnalysed(Guid.NewGuid()));
        Assert.Equal((0, 0), hl.Find(null));
    }
}
