using System.Collections.Concurrent;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Composition;
using AiVideoEditor.Core.Playback;

namespace AiVideoEditor.Timeline.Tests.Playback;

/// <summary>Advances by one tick on every read, like a real clock that keeps running between calls.</summary>
internal sealed class AutoAdvancingReferenceClock : IReferenceClock
{
    private long _value = 1_000;
    public List<long> Reads { get; } = new();
    public ReferenceTime Now
    {
        get
        {
            var value = Interlocked.Increment(ref _value);
            lock (Reads) Reads.Add(value);
            return new ReferenceTime(value, TimeSpan.TicksPerSecond);
        }
    }
}

internal sealed class FakeReferenceClock : IReferenceClock
{
    private long _value;
    public ReferenceTime Now => new(Interlocked.Read(ref _value), TimeSpan.TicksPerSecond);
    public void Advance(MediaTime by) => Interlocked.Add(ref _value, by.Ticks);
    public void Advance(double seconds) => Advance(MediaTime.FromSeconds(seconds));
}

/// <summary>A synthetic source: CFR frames whose 1×1 pixel encodes the frame number.</summary>
internal sealed record FakeSource(FrameRate Rate, int FrameCount, long StartPts = 0)
{
    public TimeBase TimeBase => new(Rate.Denominator, Rate.Numerator);

    public DecodedFrame Frame(int index)
    {
        var pixels = BitConverter.GetBytes(index);
        return new DecodedFrame(1, 1, 4, pixels, new SourceTimestamp(StartPts + index, TimeBase));
    }

    public List<SourceTimestamp> Timestamps() => Enumerable.Range(0, FrameCount).Select(i => new SourceTimestamp(StartPts + i, TimeBase)).ToList();
}

/// <summary>
/// Fake <see cref="IVideoDecoder"/> honouring the decoder contract: the stream starts at the
/// frame selected for the first sample point (D009). Per file it can delay opening until a gate
/// is released, fail on open, or fail after some frames.
/// </summary>
internal sealed class FakeVideoDecoder : IVideoDecoder
{
    private readonly ConcurrentDictionary<string, FakeSource> _sources = new();
    private readonly ConcurrentDictionary<string, TaskCompletionSource> _gates = new();
    private readonly ConcurrentDictionary<string, TaskCompletionSource> _softwareGates = new();
    private readonly ConcurrentDictionary<string, VideoDecodeError> _openFailures = new();
    private readonly ConcurrentDictionary<string, (int Frames, bool Software)> _failAfter = new();
    private readonly ConcurrentDictionary<string, (int Frames, TaskCompletionSource Release)> _holds = new();

    public ConcurrentQueue<VideoDecodeRequest> Requests { get; } = new();

    private int _liveStreams;

    /// <summary>Streams opened and not yet disposed.</summary>
    public int LiveStreams => Volatile.Read(ref _liveStreams);

    public void Add(string path, FakeSource source) => _sources[path] = source;
    public TaskCompletionSource Gate(string path) => _gates[path] = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    /// <summary>Delays only opens with <see cref="HardwareDecoding.Disabled"/> (the software fallback).</summary>
    public TaskCompletionSource GateSoftware(string path) => _softwareGates[path] = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    public void FailOpen(string path, VideoDecodeError error) => _openFailures[path] = error;
    /// <summary>Streams fail after <paramref name="frames"/> frames — only hardware ones (the default,
    /// a hardware failure the software fallback recovers from) or, with <paramref name="software"/>,
    /// every stream (a genuine decode failure).</summary>
    public void FailAfter(string path, int frames, bool software = false) => _failAfter[path] = (frames, software);

    /// <summary>Streams of <paramref name="path"/> opened from now on deliver <paramref name="frames"/>
    /// frames and then stall until the returned source is completed (a decoder falling behind).</summary>
    public TaskCompletionSource HoldAfter(string path, int frames)
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _holds[path] = (frames, release);
        return release;
    }
    public int OpenCount(string path) => Requests.Count(r => r.FilePath == path);

    public async Task<IVideoFrameStream> OpenAsync(VideoDecodeRequest request, CancellationToken ct = default)
    {
        // The gate is taken before the request is logged: once a test sees the request, replacing the file's gate
        // (Gate again) affects only later opens, never this one.
        _gates.TryGetValue(request.FilePath, out var gate);
        Requests.Enqueue(request);
        if (gate is not null)
            await gate.Task.WaitAsync(ct);
        if (request.Hardware == HardwareDecoding.Disabled && _softwareGates.TryGetValue(request.FilePath, out var softwareGate))
            await softwareGate.Task.WaitAsync(ct);
        if (_openFailures.TryGetValue(request.FilePath, out var error))
            throw new VideoDecodeException(error, $"fake {error}");
        if (!_sources.TryGetValue(request.FilePath, out var source))
            throw new VideoDecodeException(VideoDecodeError.FileNotFound, "fake: no such file");

        var first = Math.Max(0, SourceFrameSelector.Select(source.Timestamps(), request.StartTime, request.FirstSamplePoint)); // −1: no frames
        var failAfter = _failAfter.TryGetValue(request.FilePath, out var n) && (n.Software || request.Hardware != HardwareDecoding.Disabled)
            ? n.Frames : int.MaxValue;
        Interlocked.Increment(ref _liveStreams);
        var hold = _holds.TryGetValue(request.FilePath, out var h) ? h : ((int, TaskCompletionSource)?)null;
        var stream = new Stream(source, first, failAfter, () => Interlocked.Decrement(ref _liveStreams), hold);
        return BeforeSkip is null ? stream : new SkippingStream(this, stream, source);
    }

    /// <summary>D085 §9: the frames each skipping read returned.</summary>
    public ConcurrentQueue<(int Number, bool KeyFrame)> Skipped { get; } = new();

    /// <summary>The streams can skip; each such read waits for this.</summary>
    public Func<Task>? BeforeSkip { get; set; }

    /// <summary>D089: a key frame every this many frames, and whether the streams say where they are.</summary>
    public int KeyFrameEvery { get; set; } = 25;
    public bool KnowsKeyFrames { get; set; }

    private sealed class SkippingStream(FakeVideoDecoder owner, Stream inner, FakeSource source) : ISkippingFrameStream
    {
        public System.Collections.Immutable.ImmutableArray<long> KeyFrames { get; } = !owner.KnowsKeyFrames ? [] :
            [.. source.Timestamps().Where((_, i) => i % owner.KeyFrameEvery == 0).Select(t => t.Pts * t.TimeBase.Numerator * TimeSpan.TicksPerSecond / t.TimeBase.Denominator)];

        public ValueTask<DecodedFrame?> ReadFrameAsync(CancellationToken ct = default) => inner.ReadFrameAsync(ct);

        public async ValueTask<DecodedFrame?> ReadAtAsync(SourceSamplePoint point, MediaTime startTime, bool keyFrame, CancellationToken ct = default)
        {
            await owner.BeforeSkip!().WaitAsync(ct);
            var index = Math.Max(0, SourceFrameSelector.Select(source.Timestamps(), startTime, point));
            if (keyFrame) index -= index % owner.KeyFrameEvery;
            inner.GoTo(index + 1);
            owner.Skipped.Enqueue((index, keyFrame));
            return source.Frame(index);
        }

        public ValueTask DisposeAsync() => inner.DisposeAsync();
    }

    private sealed class Stream : IVideoFrameStream
    {
        private readonly FakeSource _source;
        private readonly Action _onDispose;
        private int _next;
        private int _remainingBeforeFailure;
        private int _disposed;
        private readonly (int Frames, TaskCompletionSource Release)? _hold;
        private int _delivered;

        public Stream(FakeSource source, int first, int failAfter, Action onDispose, (int, TaskCompletionSource)? hold = null) =>
            (_source, _next, _remainingBeforeFailure, _onDispose, _hold) = (source, first, failAfter, onDispose, hold);

        public void GoTo(int next) => _next = next;

        public async ValueTask<DecodedFrame?> ReadFrameAsync(CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            if (_hold is { } hold && _delivered++ >= hold.Frames)
                await hold.Release.Task.WaitAsync(ct);
            if (_remainingBeforeFailure-- <= 0)
                throw new VideoDecodeException(VideoDecodeError.DecoderFailed, "fake hardware failure");
            return _next < _source.FrameCount ? _source.Frame(_next++) : null;
        }

        public ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0) _onDispose();
            return ValueTask.CompletedTask;
        }
    }

    public static int Number(DecodedFrame frame) => BitConverter.ToInt32(frame.Pixels.Span);
}

/// <summary>
/// The topmost picture layer of a <see cref="PlaybackFrame"/> — what the tests check where they used the
/// removed single-picture view (<c>PlaybackFrame.Picture</c> / <c>IsPictureCurrent</c>, D024 Step 9.8).
/// </summary>
public static class PlaybackFrameView
{
    /// <summary>The topmost picture layer (text layers skipped); null when no picture layer is visible (black).</summary>
    public static LayerPicture? TopPicture(this PlaybackFrame frame)
    {
        var layers = frame.Layers;
        for (var i = layers.Length - 1; i >= 0; i--)
            if (layers[i].Layer is PictureLayer) return layers[i];
        return null;
    }

    /// <summary>True when the topmost picture layer shows something certain for this frame: its current decoded
    /// frame, a placeholder, or black (no picture layer); false while it is pending or late.</summary>
    public static bool IsTopCurrent(this PlaybackFrame frame) => frame.TopPicture() switch
    {
        null => true,
        { State: LayerPictureState.Frame } p => p.IsCurrent,
        var p => p.IsPlaceholder
    };

    /// <summary>The decoded frame of the topmost picture layer (current or late); null for none.</summary>
    public static DecodedFrame? TopFrame(this PlaybackFrame frame) => frame.TopPicture()?.Frame;
}
