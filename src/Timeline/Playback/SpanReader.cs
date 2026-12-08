using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Playback;
using Microsoft.Extensions.Logging;

namespace AiVideoEditor.Timeline.Playback;

/// <summary>Result of asking a <see cref="SpanReader"/> for a timeline frame.</summary>
internal readonly record struct ReaderResult(DecodedFrame? Frame, VideoDecodeException? Error)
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
    private readonly List<DecodedFrame> _buffer = new();
    private readonly Task _task;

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
            return index < _buffer.Count - 1 || _ended;
        }
    }

    /// <summary>The frame for <paramref name="timelineFrame"/> if certain. Frames before it are
    /// released so decoding can continue.</summary>
    public ReaderResult TryGet(long timelineFrame)
    {
        Interlocked.Exchange(ref _lastRequestedFrame, timelineFrame);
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

            if (_buffer.Count == 1 && !_ended)
                return ReaderResult.NotReady; // the next frame might still be at or before the point

            _lastSelected = _buffer[0];
            return new ReaderResult(_lastSelected, null);
        }
    }

    /// <summary>Exact comparison of two timestamps (time bases may differ).</summary>
    private static bool IsAfter(SourceTimestamp a, SourceTimestamp b) =>
        (Int128)a.Pts * a.TimeBase.Numerator * b.TimeBase.Denominator >
        (Int128)b.Pts * b.TimeBase.Numerator * a.TimeBase.Denominator;

    private List<SourceTimestamp> Timestamps() => _buffer.Select(f => f.Timestamp).ToList();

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
                    Transport = (long)maxWidth * maxHeight > LargePicturePixels ? DecodeTransport.HighThroughput : DecodeTransport.Standard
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
                        _buffer.Add(frame);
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

    /// <summary>D085 §9: a clip so fast that at least this many of its frames pass in one of the timeline's reads only the shown ones.</summary>
    private const double SkippingRatio = 2.5;

    private bool SkipsFrames => _asset.NominalFrameRate is { IsValid: true } nominal && _rate.IsValid &&
        (double)nominal.Numerator / nominal.Denominator * Span.Speed.Numerator / Span.Speed.Denominator >=
        SkippingRatio * _rate.Numerator / _rate.Denominator;

    private bool _playing;

    /// <summary>D085 §9: whether a late reader of a sped-up clip may leave timeline frames out (while playing only).</summary>
    internal bool Playing { set { lock (_lock) _playing = value; } }

    /// <summary>D085 §9: timeline frames were left out: its pictures are near the asked ones, not exact — never kept for a pause.</summary>
    internal bool IsApproximate { get { lock (_lock) return _approximate; } }

    private bool _approximate;

    /// <summary>
    /// D085 §9: a sped-up clip, one read per timeline frame (playing on a 50 / 60 fps timeline every second frame, 25 / 30 pictures a
    /// second: 4K60 at 4× takes nearly all the card decodes) instead of every source frame. Behind the playhead it goes on ahead of it,
    /// by the time its reads take; late again within a second, it shows every 2nd, 4th, 8th timeline frame, then key frames.
    /// </summary>
    private async Task ReadSkippingAsync(ISkippingFrameStream stream, long from, Action delivered, CancellationToken ct)
    {
        var end = Math.Max(from + 1, Span.ShownEnd.ToFrameCeiling(_rate));
        var perSecond = (double)_rate.Numerator / _rate.Denominator;
        long next = from, read = long.MinValue, jumped = long.MinValue / 2, step = perSecond > 40 ? 2 : 1, cost = 1;
        var keyFrames = false;
        SourceSamplePoint? lastPoint = null;
        while (true)
        {
            await _space.WaitAsync(ct);
            DecodedFrame? frame = null;
            var kept = false;
            try
            {
                var asked = LastRequestedFrame;
                bool playing;
                lock (_lock)
                {
                    playing = _playing;
                    if (playing && step > 1) _approximate = true;
                    if (next < asked)
                    {
                        next = asked;
                        if (playing)
                        {
                            if (asked - jumped < perSecond)
                            {
                                keyFrames |= step >= 8;
                                step = Math.Min(8, step * 2);
                            }
                            jumped = asked;
                            next += 2 * cost;   // a picture is certain once the one after it is there too
                            _approximate = true;
                        }
                    }
                }
                next = Math.Min(next, end - 1);
                if (next <= read)
                {
                    Publish(() => _ended = true);
                    return;
                }
                var point = SamplePoint(next);
                if (point != lastPoint)   // a held edge frame repeats its point
                {
                    var started = System.Diagnostics.Stopwatch.GetTimestamp();
                    frame = lastPoint is null && next == from ? await stream.ReadFrameAsync(ct)
                        : await stream.ReadAtAsync(point, _asset.StartTime, keyFrames && playing, ct);
                    cost = Math.Clamp((long)Math.Ceiling(System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalSeconds * perSecond), 1, (long)perSecond);
                    lastPoint = point;
                }
                read = next;
                next += playing ? step : 1;
                if (frame is null || (_lastBuffered is { } last && !IsAfter(frame.Timestamp, last))) continue;
                kept = true;
            }
            finally
            {
                if (!kept) _space.Release();
            }
            delivered();
            Publish(() =>
            {
                _buffer.Add(frame);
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
    }
}
