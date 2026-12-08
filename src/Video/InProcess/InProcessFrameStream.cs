using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Playback;

namespace AiVideoEditor.Video.InProcess;

/// <summary>
/// D085 §3: a stream of <see cref="InProcessVideoDecoder"/> — cached pictures while they follow each other, then the native
/// decoder (taken from the pool, positioned after the last cached one). Every picture it decodes goes into the cache with its
/// predecessor. Disposing returns the decoder to the pool.
/// </summary>
internal sealed class InProcessFrameStream : ISkippingFrameStream
{
    private readonly InProcessVideoDecoder _owner;
    private readonly string _path;
    private string _key;
    private readonly string _cacheKey;
    private Func<NativeDecoder> _acquire;
    private readonly TimeBase _timeBase;
    private NativeDecoder? _decoder;
    private FrameCache.Entry? _cached;       // the next cached picture to return
    private DecodedFrame? _pushedBack;
    private long? _lastPts;                  // the last picture returned (decoded or cached)
    private bool _ended;
    private int _decoded;
    private bool _skipping;                  // D085 §9: its pictures do not follow each other: not cached

    public InProcessFrameStream(InProcessVideoDecoder owner, string path, string key, string cacheKey, Func<NativeDecoder> acquire, NativeDecoder? decoder,
        TimeBase timeBase, FrameCache.Entry? cached)
    {
        _owner = owner;
        _path = path;
        _key = key;
        _cacheKey = cacheKey;
        _acquire = acquire;
        _decoder = decoder;
        _timeBase = timeBase;
        _cached = cached;
    }

    /// <summary>D089: the processor's decoder (its pool key, its source) an export goes on with when the card fails; null — none.</summary>
    public (string Key, Func<NativeDecoder> Acquire)? Software { get; set; }

    public bool SkippingPays { get; set; } = true;

    /// <summary>The card failed in the middle of an export: the processor from here.</summary>
    private void GoOnInSoftware(string reason)
    {
        _owner.CardFailed(_path, reason);
        SkippingPays = !_owner.IsTiled(_path);
        var (key, acquire) = Software!.Value;
        Software = null;
        _decoder?.Dispose();
        _decoder = null;
        _key = key;
        _acquire = acquire;
        _ended = false;
    }

    /// <summary>Positions the decoder on the last frame at or before <paramref name="target"/> and reads it (the open's check, as
    /// FfmpegVideoDecoder's preroll does); it is returned first. A seek that lands after the target (a key frame index that is
    /// not exact, as in MPEG-TS) is repeated earlier — 1 s, then ×4 up to <paramref name="maxPreroll"/> — then from the start.</summary>
    /// <exception cref="NativeDecoderException">The decoder failed.</exception>
    public void SeekAndReadFirst(string path, long target, long prerollUnit, long maxPreroll)
    {
        for (var preroll = 0L; ; preroll = preroll == 0 ? prerollUnit : preroll * 4)
        {
            var fromStart = preroll > maxPreroll;
            _decoder!.Seek(fromStart ? null : target - preroll, target, allowForward: preroll == 0);
            _lastPts = null;
            _ended = false;
            var first = Decode();
            if (first is null)
            {
                if (fromStart) throw new VideoDecodeException(VideoDecodeError.NoVideo, $"'{path}' has no decodable video frames.");
                continue;
            }
            if (fromStart || first.Timestamp.Pts <= target)
            {
                _pushedBack = first;
                return;
            }
        }
    }

    /// <summary>The next picture. Decoding is synchronous native work: called on a UI thread (the hold markup's frame) it runs on
    /// the thread pool instead, so the window never waits for a 4K frame.</summary>
    public ValueTask<DecodedFrame?> ReadFrameAsync(CancellationToken ct = default) =>
        SynchronizationContext.Current is null ? Read(ct) : new ValueTask<DecodedFrame?>(Task.Run(() => Read(ct).AsTask(), ct));

    private ValueTask<DecodedFrame?> Read(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (_pushedBack is { } first)
        {
            _pushedBack = null;
            return ValueTask.FromResult<DecodedFrame?>(first);
        }
        if (_ended) return ValueTask.FromResult<DecodedFrame?>(null);

        if (_cached is { } entry)
        {
            _lastPts = entry.Pts;
            _cached = _owner.Cache.Following(_cacheKey, entry);
            return ValueTask.FromResult<DecodedFrame?>(entry.Frame);
        }

        try
        {
            if (_decoder is null)
            {
                // The cached run ended: a decoder positioned after its last picture (the seek returns that picture again).
                _decoder = _acquire();
                if (_lastPts is { } last)
                {
                    _decoder.Seek(last, last);
                    var again = Decode();
                    if (again is null || again.Timestamp.Pts > last) return ValueTask.FromResult(again);
                }
            }
            return ValueTask.FromResult(Decode());
        }
        catch (NativeDecoderException ex) when (Software is not null)
        {
            GoOnInSoftware(ex.Message);
            return Read(ct);   // after the last picture returned
        }
        catch (NativeDecoderException ex)
        {
            throw new VideoDecodeException(VideoDecodeError.DecoderFailed, $"The in-process decoder failed: {ex.Message}");
        }
    }

    public System.Collections.Immutable.ImmutableArray<long> KeyFrames => _owner.KeyFramesOf(_path);

    public ValueTask<DecodedFrame?> ReadAtAsync(SourceSamplePoint point, MediaTime startTime, bool keyFrame, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        _skipping = true;
        _cached = null;
        _pushedBack = null;
        try
        {
            _decoder ??= _acquire();
            var target = InProcessVideoDecoder.TargetPts(point, startTime, _timeBase.Numerator, _timeBase.Denominator);
            if (keyFrame)
            {
                _decoder.Seek(target, long.MinValue + 1);   // no frame is at or before that: the first one decoded
                return ValueTask.FromResult(Decode());
            }
            var second = (long)Math.Max(1, Math.Round((double)_timeBase.Denominator / _timeBase.Numerator));
            SeekAndReadFirst(_path, target, second, 10 * second);
            var frame = _pushedBack;
            _pushedBack = null;
            return ValueTask.FromResult(frame);
        }
        catch (NativeDecoderException ex) when (Software is not null)
        {
            GoOnInSoftware(ex.Message);
            return ReadAtAsync(point, startTime, keyFrame, ct);
        }
        catch (NativeDecoderException ex)
        {
            throw new VideoDecodeException(VideoDecodeError.DecoderFailed, $"The in-process decoder failed: {ex.Message}");
        }
    }

    private DecodedFrame? Decode()
    {
        var picture = _decoder!.Read();
        if (picture is not { } p)
        {
            _ended = true;
            return null;
        }
        var frame = new DecodedFrame(p.Width, p.Height, p.Width * DecodedFrame.BytesPerPixel, p.Pixels, new SourceTimestamp(p.Pts, _timeBase));
        // D085 §5: the start of a stream (clicks, steps, scrubbing) is kept; a long run is playing — not kept.
        if (!_skipping && ++_decoded <= _owner.CachedFramesPerStream) _owner.Cache.Add(_cacheKey, frame, _lastPts);
        _lastPts = p.Pts;
        return frame;
    }

    public ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _decoder, null) is { } decoder) _owner.Return(_key, decoder);
        return ValueTask.CompletedTask;
    }
}
