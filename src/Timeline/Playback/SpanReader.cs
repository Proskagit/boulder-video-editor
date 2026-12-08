using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Playback;
using Microsoft.Extensions.Logging;

namespace AiVideoEditor.Timeline.Playback;

/// <summary>Result of asking a <see cref="SpanReader"/> for a timeline frame. <paramref name="IsLate"/>: the newest picture there is,
/// not the frame's own (D089: a sped-up clip while playing).</summary>
internal readonly record struct ReaderResult(DecodedFrame? Frame, VideoDecodeException? Error, bool IsLate = false)
{
    public static readonly ReaderResult NotReady = default;
    public bool IsReady => Frame is not null || Error is not null;
}

/// <summary>
/// Decodes one <see cref="PictureSpan"/> in the background. Video: a bounded buffer of frames
/// ahead of the playhead; the frame for a timeline frame is chosen with
/// <see cref="SourceFrameSelector"/> (D009) and is only returned once it is certain (a later
/// frame is buffered or the stream ended). Still image: a single decoded frame, cached and
/// held for the whole span. The background task only writes into this reader's own buffer
/// and stops publishing once cancelled.
/// </summary>
internal sealed class SpanReader : IAsyncDisposable
{
    private readonly IVideoDecoder _decoder;
    private readonly PlaybackAsset _asset;
    private readonly FrameRate _rate;
    private readonly PlaybackSettings _settings;
    private readonly ILogger _logger;
    private readonly CancellationTokenSource _cts = new();
    private readonly SemaphoreSlim _space;
    private readonly object _lock = new();
    private readonly List<Buffered> _buffer = new();
    private readonly SemaphoreSlim _wake = new(0, 1);   // D089: a paused sped-up reader waits for Play or the next frame
    private readonly Task _task;

    /// <summary>D089: a skipping read says for which timeline frames its picture is the right one; a plain read does not (From > To).</summary>
    private readonly record struct Buffered(DecodedFrame Frame, long From = 1, long To = 0)
    {
        public bool IsFor(long timelineFrame) => timelineFrame >= From && timelineFrame <= To;
    }

    private DecodedFrame? _still;
    private DecodedFrame? _lastSelected;
    private SourceTimestamp? _lastBuffered;
    private bool _ended;
    private VideoDecodeException? _error;
    private long _lastRequestedFrame;
    private bool _retired;

    public SpanReader(PictureSpan span, PlaybackAsset asset, FrameRate rate, long firstFrame,
        IVideoDecoder decoder, PlaybackSettings settings, ILogger logger, HardwareDecoding? hardware = null)
    {
        Hardware = hardware ?? settings.Hardware;
        Span = span;
        _asset = asset;
        _rate = rate;
        _decoder = decoder;
        _settings = settings;
        _logger = logger;
        _space = new SemaphoreSlim(Math.Max(2, settings.BufferFrames));
        _lastRequestedFrame = firstFrame;
        FirstFrame = firstFrame;
        _task = Task.Run(() => RunAsync(firstFrame));
    }

    public PictureSpan Span { get; }

    /// <summary>The timeline frame its decoding starts at: earlier frames are not its own (D084 §2: a reader opened ahead of the
    /// playhead while a stand-in shows the frames before).</summary>
    internal long FirstFrame { get; }

    /// <summary>The decoding it was opened with (a mid-stream hardware failure still falls back to software).</summary>
    internal HardwareDecoding Hardware { get; }

    /// <summary>The asset as this reader decodes it (its file, HDR conversion and bound).</summary>
    internal PlaybackAsset Asset => _asset;

    /// <summary>The grid its frames are counted on.</summary>
    internal FrameRate Rate => _rate;

    /// <summary>The timeline frame last asked for (the start frame before that): frames before it are released, so the reader can
    /// only serve this frame or later ones (D084 §2: whether a rebuilt pipeline may take it over).</summary>
    internal long LastRequestedFrame => Interlocked.Read(ref _lastRequestedFrame);

    /// <summary>Raised on a background thread whenever new data (frame, end, error) arrived.</summary>
    public event Action? Updated;

    private bool IsStill => Span.Status == SpanStatus.StillImage;

    /// <summary>D071 §2: a bound above 1920 × 1080 pixels decodes over the high-throughput transport.</summary>
    internal const long LargePicturePixels = 1920L * 1080;

    public SourceSamplePoint SamplePoint(long timelineFrame) =>
        SourceFrameSelector.SamplePoint(Span.TimelineStart, Span.SourceIn, Span.Speed, Span.SourceFrameOf(timelineFrame, _rate), _rate,
            _asset.NominalFrameRate);   // D069 amendment 2: a held edge frame where the source ends

    /// <summary>D084 §2: whether its decoder delivered anything yet (a frame, the end or an error).</summary>
    internal bool HasStarted
    {
        get { lock (_lock) return _buffer.Count > 0 || _lastSelected is not null || _ended || _error is not null || _still is not null; }
    }

    /// <summary>Whether it was disposed: it delivers nothing any more.</summary>
    internal bool IsRetired { get { lock (_lock) return _retired; } }

    /// <summary>True once <see cref="TryGet"/> would return a certain answer for the frame, without consuming anything.</summary>
    public bool IsReady(long timelineFrame)
    {
        lock (_lock)
        {
            if (_error is not null || (IsStill && (_still is not null || _ended))) return true;
            if (_buffer.Count == 0) return _ended;
            var index = SourceFrameSelector.Select(Timestamps(), _asset.StartTime, SamplePoint(timelineFrame));
            return index < _buffer.Count - 1 || _ended || _buffer[index].IsFor(timelineFrame);
        }
    }

    /// <summary>The frame for <paramref name="timelineFrame"/> if certain. Frames before it are
    /// released so decoding can continue.</summary>
    public ReaderResult TryGet(long timelineFrame)
    {
        if (Interlocked.Exchange(ref _lastRequestedFrame, timelineFrame) != timelineFrame) Wake();
        lock (_lock)
        {
            if (_error is not null) return new ReaderResult(null, _error);

            if (IsStill)
            {
                if (_still is not null) return new ReaderResult(_still, null);
                return _ended ? new ReaderResult(null, NoFrame()) : ReaderResult.NotReady;
            }

            if (_buffer.Count == 0)
            {
                if (!_ended) return ReaderResult.NotReady;
                return _lastSelected is not null ? new ReaderResult(_lastSelected, null) : new ReaderResult(null, NoFrame());
            }

            var index = SourceFrameSelector.Select(Timestamps(), _asset.StartTime, SamplePoint(timelineFrame));
            if (index > 0)
            {
                _buffer.RemoveRange(0, index);
                _space.Release(index);
            }

            var picture = _buffer[0];
            var late = false;
            if (_buffer.Count == 1 && !_ended && !picture.IsFor(timelineFrame))
            {
                // The next frame might still be at or before the point. D089: a sped-up clip shows the newest picture meanwhile.
                if (!_playing || picture.From > picture.To || timelineFrame < picture.From) return ReaderResult.NotReady;
                late = !_approximate || timelineFrame - picture.To > _rate.Numerator / (4L * _rate.Denominator);
            }

            _lastSelected = picture.Frame;
            return new ReaderResult(_lastSelected, null, late);
        }
    }

    /// <summary>Exact comparison of two timestamps (time bases may differ).</summary>
    private static bool IsAfter(SourceTimestamp a, SourceTimestamp b) =>
        (Int128)a.Pts * a.TimeBase.Numerator * b.TimeBase.Denominator >
        (Int128)b.Pts * b.TimeBase.Numerator * a.TimeBase.Denominator;

    private List<SourceTimestamp> Timestamps() => _buffer.Select(f => f.Frame.Timestamp).ToList();

    private VideoDecodeException NoFrame() =>
        new(VideoDecodeError.NoVideo, $"'{_asset.FilePath}' produced no frame.");

    private async Task RunAsync(long firstFrame)
    {
        var ct = _cts.Token;
        var hardware = Hardware;
        var from = firstFrame;
        var bound = _asset.DecodeBound;
        var (maxWidth, maxHeight) = bound is { } b ? (b.Width, b.Height) : (_settings.MaxWidth, _settings.MaxHeight);
        while (true)
        {
            var delivered = 0;
            try
            {
                var request = new VideoDecodeRequest
                {
                    FilePath = _asset.FilePath,
                    StartTime = _asset.StartTime,
                    FirstSamplePoint = IsStill ? SourceFrameSelector.StillImage : SamplePoint(from),
                    NominalFrameRate = _asset.NominalFrameRate,
                    MaxWidth = maxWidth,
                    MaxHeight = maxHeight,
                    Hardware = hardware,
                    Hdr = _asset.Hdr,   // D033: the same conversion as the thumbnail and the export
                    // D071 §2: a picture above 1080p (the «Оригинал» of a 4K source) needs the export's transport (D059 E1).
                    Transport = (long)maxWidth * maxHeight > LargePicturePixels ? DecodeTransport.HighThroughput : DecodeTransport.Standard,
                    Skips = !IsStill && SkipsFrames
                };

                // A reader retired before its task ran (e.g. superseded by the next seek at once)
                // must not start a decoder process only to cancel it.
                ct.ThrowIfCancellationRequested();
                await using var stream = await _decoder.OpenAsync(request, ct);
                if (IsStill)
                {
                    var frame = await stream.ReadFrameAsync(ct);
                    Publish(() => { _still = frame; _ended = true; });
                    return;
                }

                if (SkipsFrames && stream is ISkippingFrameStream skipping)
                {
                    await ReadSkippingAsync(skipping, from, () => delivered++, ct);
                    return;
                }

                while (true)
                {
                    await _space.WaitAsync(ct);
                    DecodedFrame? frame;
                    try
                    {
                        frame = await stream.ReadFrameAsync(ct);
                    }
                    catch
                    {
                        _space.Release(); // no frame arrived for this slot
                        throw;
                    }
                    if (frame is null)
                    {
                        Publish(() => _ended = true);
                        return;
                    }
                    if (_lastBuffered is { } last && !IsAfter(frame.Timestamp, last))
                    {
                        _space.Release(); // already buffered before a fallback reopen
                        continue;
                    }
                    delivered++;
                    Publish(() =>
                    {
                        _buffer.Add(new Buffered(frame));
                        _lastBuffered = frame.Timestamp;
                    });
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return;
            }
            catch (VideoDecodeException ex) when (hardware != HardwareDecoding.Disabled && delivered > 0 && !ct.IsCancellationRequested)
            {
                // Hardware failure after decoding started: reopen the same span in software at
                // the frame playback last asked for. Frames already buffered stay valid; the new
                // stream's frames up to the last buffered PTS are skipped, so nothing is shown
                // twice, dropped or re-sought from the start of the clip.
                _logger.LogWarning(ex, "Decoding '{Path}' failed mid-stream; reopening without hardware decoding.", _asset.FilePath);
                hardware = HardwareDecoding.Disabled;
                from = Math.Max(firstFrame, Interlocked.Read(ref _lastRequestedFrame));
            }
            catch (VideoDecodeException ex)
            {
                _logger.LogWarning(ex, "Decoding '{Path}' failed.", _asset.FilePath);
                Publish(() => _error = ex);
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected failure decoding '{Path}'.", _asset.FilePath);
                Publish(() => _error = new VideoDecodeException(VideoDecodeError.DecoderFailed, ex.Message, ex));
                return;
            }
        }
    }

    /// <summary>D085 §9: a clip so fast that the reader prepares only the shown frames.</summary>
    private bool SkipsFrames => SourceFrameSelector.SkipsFrames(Span.Speed, _asset.NominalFrameRate, _rate);

    private bool _playing;

    /// <summary>D085 §9: whether a late reader of a sped-up clip may leave timeline frames out (while playing only).</summary>
    internal bool Playing
    {
        set
        {
            lock (_lock) _playing = value;
            Wake();
        }
    }

    private void Wake()
    {
        lock (_lock)
            if (!_retired && _wake.CurrentCount == 0) _wake.Release();
    }

    /// <summary>D085 §9: timeline frames were left out: its pictures are near the asked ones, not exact — never kept for a pause.</summary>
    internal bool IsApproximate { get { lock (_lock) return _approximate; } }

    private bool _approximate;

    /// <summary>
    /// D085 §9, D089: a sped-up clip, one read per timeline frame (playing on a 50 / 60 fps timeline every second one, 25 / 30 pictures
    /// a second) instead of every source frame. What a read costs is measured; while playing, when the next picture would be late and
    /// a key frame of the file is due, that key frame is read — nothing between is decoded. With none due it goes on reading, a
    /// little behind, until the next one. Where the key frames are not known, a late reader goes on ahead of the playhead.
    /// Paused, only the asked frame and, once the position rests, the next two are read.
    /// </summary>
    private async Task ReadSkippingAsync(ISkippingFrameStream stream, long from, Action delivered, CancellationToken ct)
    {
        var end = Math.Max(from + 1, Span.ShownEnd.ToFrameCeiling(_rate));
        var perSecond = (double)_rate.Numerator / _rate.Denominator;
        var sourceRate = _asset.NominalFrameRate is { IsValid: true } nominal ? (double)nominal.Numerator / nominal.Denominator : perSecond;
        var keys = stream.KeyFrames;
        var cadence = perSecond > 40 ? 2 : 1;
        double jumpCost = 0.015, frameCost = 0.0025, lastCost = 0;   // seconds: a key frame alone; each frame decoded on the way
        long read = from - 1, lastTime = long.MinValue;              // the last read's timeline frame; its picture's time in the file
        var lastWasKey = false;
        SourceSamplePoint? lastPoint = null;

        long TimeOf(long timelineFrame)
        {
            var p = SamplePoint(timelineFrame);
            return (long)(p.TicksNumerator / p.TicksDenominator) + _asset.StartTime.Ticks;
        }
        long FrameOf(long time) => (long)Math.Ceiling(((time - _asset.StartTime.Ticks - Span.SourceIn.Ticks) * (double)Span.Speed.Denominator / Span.Speed.Numerator
                                                       + Span.TimelineStart.Ticks) / TimeSpan.TicksPerSecond * perSecond - 1e-6);
        long KeyBefore(long time)
        {
            var i = keys.AsSpan().BinarySearch(time);
            if (i < 0) i = ~i - 1;
            return i < 0 ? long.MinValue : keys[i];
        }
        long? KeyAfter(long time)
        {
            var i = keys.AsSpan().BinarySearch(time);
            i = i < 0 ? ~i : i + 1;
            return i < keys.Length ? keys[i] : null;
        }
        double FramesTo(long time) => Math.Max(1, (time - Math.Max(lastTime, KeyBefore(time))) * sourceRate / TimeSpan.TicksPerSecond);

        while (true)
        {
            await _space.WaitAsync(ct);
            DecodedFrame? frame = null;
            var kept = false;
            long next;
            try
            {
                bool playing;
                long asked;
                for (var rested = false; ; )
                {
                    lock (_lock) playing = _playing;
                    asked = LastRequestedFrame;
                    next = read + 1;
                    if (playing || next <= asked || read < from || (rested && next <= asked + 2) || next >= end) break;
                    rested = !await _wake.WaitAsync(TimeSpan.FromMilliseconds(200), ct);
                }

                long? key = null;
                var keyFrame = false;
                if (!playing)
                {
                    next = Math.Max(next, asked);
                }
                else if (read >= from)
                {
                    next = read + cadence;
                    if (keys.Length > 0)
                    {
                        var decoding = FramesTo(TimeOf(next)) * frameCost * perSecond;
                        var ready = asked + jumpCost * perSecond + decoding;
                        if (KeyBefore(TimeOf(Math.Min(next, end - 1))) is var passed && passed > lastTime && FrameOf(passed) > read && decoding > cadence)
                        {
                            (key, next) = (passed, FrameOf(passed));   // more work than its time from the key frame it passes: that one
                        }
                        else if (next < ready)
                        {
                            // Due: the last one by the time it is read — or the next one, when it comes before the next picture
                            // would be decoded (it then waits for its moment).
                            var due = asked + (long)Math.Ceiling(jumpCost * perSecond) + cadence;
                            var k = KeyBefore(TimeOf(Math.Min(due, end - 1)));
                            if (k <= lastTime && KeyAfter(lastTime) is { } following && FrameOf(following) is var f && f <= ready && f < end) k = following;
                            if (k > lastTime && FrameOf(k) > read) (key, next) = (k, FrameOf(k));
                            else if (asked - next > perSecond / 2) next += (asked - next) / 4;
                        }
                    }
                    else if (next < asked)
                    {
                        next = asked + Math.Clamp((long)Math.Ceiling(lastCost * perSecond), 1, (long)perSecond);
                        keyFrame = lastCost > 0.25 && !lastWasKey;
                    }
                }
                else if (asked > next)
                {
                    next = asked;   // the first picture is late already
                }
                next = Math.Min(next, end - 1);
                if (next <= read)
                {
                    Publish(() => _ended = true);
                    return;
                }
                if (playing && (key is not null || keyFrame || next != read + 1))
                    lock (_lock)
                    {
                        if (!_playing) continue;   // paused meanwhile: the pause counts on this reader being exact
                        _approximate = true;
                    }

                // A key frame's own time, half a frame on: the last key frame at or before it is that one.
                var point = key is { } at
                    ? new SourceSamplePoint(at - _asset.StartTime.Ticks + (long)(TimeSpan.TicksPerSecond / sourceRate / 2), 1)
                    : SamplePoint(next);
                if (point != lastPoint)   // a held edge frame repeats its point
                {
                    var first = lastPoint is null && next == from;
                    var frames = lastTime == long.MinValue ? 0 : FramesTo(TimeOf(next));
                    var started = System.Diagnostics.Stopwatch.GetTimestamp();
                    frame = first ? await stream.ReadFrameAsync(ct) : await stream.ReadAtAsync(point, _asset.StartTime, key is not null || keyFrame, ct);
                    lastCost = System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalSeconds;
                    lastWasKey = keyFrame;
                    if (key is not null) jumpCost = Math.Clamp(0.7 * jumpCost + 0.3 * lastCost, 0.002, 0.2);
                    else if (!first && frames >= 4) frameCost = Math.Clamp(0.7 * frameCost + 0.3 * Math.Max(0, lastCost - jumpCost) / frames, 0.0002, 0.1);
                    lastPoint = point;
                    if (frame is not null)
                        lastTime = (long)((Int128)frame.Timestamp.Pts * frame.Timestamp.TimeBase.Numerator * TimeSpan.TicksPerSecond / frame.Timestamp.TimeBase.Denominator);
                }
                read = next;
                if (frame is null || (_lastBuffered is { } last && !IsAfter(frame.Timestamp, last)))
                {
                    // The same picture again: the right one for this frame too.
                    if (key is null && !keyFrame)
                        Publish(() =>
                        {
                            if (_buffer.Count > 0 && _buffer[^1] is var same && same.From <= same.To &&
                                (frame is null || frame.Timestamp == same.Frame.Timestamp)) _buffer[^1] = same with { To = next };
                        });
                    continue;
                }
                kept = true;
            }
            finally
            {
                if (!kept) _space.Release();
            }
            delivered();
            Publish(() =>
            {
                _buffer.Add(new Buffered(frame, next, next));
                _lastBuffered = frame.Timestamp;
            });
        }
    }

    /// <summary>Applies a change to the shared state unless this reader was cancelled.</summary>
    private void Publish(Action change)
    {
        lock (_lock)
        {
            if (_cts.IsCancellationRequested) return;
            change();
        }
        if (!_cts.IsCancellationRequested)
            Updated?.Invoke();
    }

    public async ValueTask DisposeAsync()
    {
        lock (_lock)
        {
            if (_retired) return;
            _retired = true;
            _cts.Cancel();
        }
        try
        {
            await _task;
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Span reader ended with an exception.");
        }
        _cts.Dispose();
        _space.Dispose();
        _wake.Dispose();
    }
}
