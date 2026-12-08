using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.Core.Playback;
using Microsoft.Extensions.Logging;

namespace AiVideoEditor.Video.InProcess;

/// <summary>Limits of <see cref="InProcessVideoDecoder"/> (D085 §3).</summary>
public sealed class InProcessDecoderSettings
{
    /// <summary>The folder of <c>aivedecode.dll</c> and its FFmpeg DLLs; null: <c>decoder\</c> beside ffmpeg's <c>bin\</c> (the
    /// portable build), then ffmpeg's own folder. The environment variable <c>AIVE_DECODER_DIR</c> wins (development).</summary>
    public string? Folder { get; init; }

    /// <summary>The decoded pictures kept for a second pass and steps back (the owner's Q3: up to ≈ 1 GB).</summary>
    public long CacheBytes { get; init; } = 1L << 30;

    /// <summary>Open decoders kept for the next seek when no stream uses them: a click into a file whose decoder is open costs
    /// tens of milliseconds, into one whose decoder must open first ≈ 0.1–0.3 s (its header, the decoder's start). A decoder of
    /// the graphics card holds ≈ 0.15–0.25 GB of the process's memory (measured on the app's path with 4K HEVC: ≈ 4.9–5.6 GB in all with 6 and the 1 GB cache; D085 §4).</summary>
    public int MaxIdleDecoders { get; init; } = 12;

    /// <summary>D085 §5 (the owner on 1.18.0: the card ran out of video memory, files fell back to software): an idle decoder
    /// sleeps after this long — its decoder and graph closed (≈ 0.46 GB of video memory for 4K HEVC), its file kept open.</summary>
    public TimeSpan IdleSleep { get; init; } = TimeSpan.FromSeconds(3);

    /// <summary>D085 §5: the pictures of a stream kept in the cache — its start (clicks, steps, scrubbing); a long run is playing,
    /// and keeping it only churned the memory.</summary>
    public int CachedFramesPerStream { get; init; } = 120;

    /// <summary>D085 §3: the export's pictures decoded by the graphics card here too (its repacked frames are the software decoder's
    /// bytes). Off since D085 §6 (pending the owner's word on Q5): export-bench — 4k the card 36.8 fps, the processor 35.8 (even);
    /// 4k → 1080 the processor 114 fps, the card 88; the same MP4 either way; the export's encoder stays on the card (NVENC).</summary>
    public bool GraphicsCardForExport { get; init; }

    /// <summary>Threads of a software decoder (frame threads cost memory: ≈ 0.4–0.8 GB at 16 for 4K, D085 §1).</summary>
    public int SoftwareThreads { get; init; } = 8;
}

/// <summary>
/// D085 §3 (variant B): <see cref="IVideoDecoder"/> that decodes inside the app through <c>aivedecode</c> — FFmpeg's libraries of
/// the same sources as <c>ffmpeg.exe</c>, the same graph (<see cref="FfmpegVideoDecoder.FilterGraph"/>), so the same bytes.
/// <list type="bullet">
/// <item>Native decoders stay open in a pool (per file, graph and decoding): a seek on an open one costs the decoding from the key
/// frame, not a new process, a header read and a decoder start.</item>
/// <item>The first frame of a stream is the last frame at or before the sample point (the contract of
/// <see cref="IVideoDecoder.OpenAsync"/>); the frames before it are decoded, not filtered.</item>
/// <item>The pictures delivered are kept in a cache bounded in bytes, with their order: a stream that starts where pictures are
/// cached serves them without decoding (a second pass, steps back over seen frames).</item>
/// <item>The graphics card (D3D11VA) decodes when the request allows hardware; its frame is repacked into the software decoder's
/// format, so the bytes are the same either way (D085 §3).</item>
/// <item>Whatever it does not take — the background jobs, key frames only, a rotated video — or whenever the library is missing or
/// fails to open a file, the request goes to <paramref name="fallback"/> (<c>ffmpeg.exe</c>) as it is.</item>
/// </list>
/// </summary>
public sealed class InProcessVideoDecoder : IVideoDecoder, IDisposable
{
    private readonly IVideoDecoder _fallback;
    private readonly IFfmpegLocator _locator;
    private readonly IHdrLutStore? _luts;
    private readonly ILogger<InProcessVideoDecoder> _logger;
    private readonly InProcessDecoderSettings _settings;
    private readonly FrameCache _cache;
    private readonly object _gate = new();
    private readonly LinkedList<(string Key, NativeDecoder Decoder, long Since)> _idle = new();
    private readonly Timer _sleeper;
    private readonly HashSet<string> _refused = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, int> _rotations = new(StringComparer.OrdinalIgnoreCase);   // D085 §5: the display rotation found
    // D085 §5: files the card did not take, until when (a failure can be the card's memory running out: tried again later).
    private readonly Dictionary<string, long> _softwareUntil = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, bool> _tiled = new(StringComparer.OrdinalIgnoreCase);   // D085 §8: HEVC in tiles
    private readonly Dictionary<string, System.Collections.Immutable.ImmutableArray<long>> _keyFrames = new(StringComparer.OrdinalIgnoreCase);   // D089
    private Task<bool>? _loaded;
    private bool _disposed;

    public InProcessVideoDecoder(IVideoDecoder fallback, IFfmpegLocator locator, ILogger<InProcessVideoDecoder> logger,
        InProcessDecoderSettings? settings = null, IHdrLutStore? luts = null)
    {
        _fallback = fallback;
        _locator = locator;
        _logger = logger;
        _luts = luts;
        _settings = settings ?? new InProcessDecoderSettings();
        _cache = new FrameCache(_settings.CacheBytes);
        _sleeper = new Timer(_ => SleepIdle(), null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));
    }

    /// <summary>D085 §5: the idle decoders waiting longer than <see cref="InProcessDecoderSettings.IdleSleep"/> sleep.</summary>
    private void SleepIdle()
    {
        var limit = Environment.TickCount64 - (long)_settings.IdleSleep.TotalMilliseconds;
        lock (_gate)
        {
            if (_disposed) return;
            foreach (var (_, decoder, since) in _idle)
                if (since <= limit && !decoder.Sleeping) decoder.Sleep();
        }
    }

    internal int CachedFramesPerStream => _settings.CachedFramesPerStream;

    /// <summary>Whether the native library is loaded (after the first open, or <see cref="EnsureLoadedAsync"/>).</summary>
    public bool IsAvailable => _loaded is { IsCompletedSuccessfully: true, Result: true };

    /// <summary>Loads the native library if it is there (once).</summary>
    public Task<bool> EnsureLoadedAsync(CancellationToken ct = default)
    {
        lock (_gate) return _loaded ??= LoadAsync();
    }

    private async Task<bool> LoadAsync()
    {
        foreach (var folder in await CandidateFoldersAsync())
            if (NativeDecoderLibrary.TryLoad(folder, _logger)) return true;
        _logger.LogInformation("No in-process decoder found; the Preview decodes through ffmpeg.exe.");
        return false;
    }

    private async Task<IEnumerable<string>> CandidateFoldersAsync()
    {
        var folders = new List<string>();
        if (Environment.GetEnvironmentVariable("AIVE_DECODER_DIR") is { Length: > 0 } env) folders.Add(env);
        if (_settings.Folder is { } configured) folders.Add(configured);
        try
        {
            if (await _locator.GetFfmpegPathAsync(CancellationToken.None) is { } found &&
                Path.GetDirectoryName(Path.IsPathRooted(found) ? found : Path.Combine(AppContext.BaseDirectory, found)) is { } bin)
            {
                folders.Add(Path.GetFullPath(Path.Combine(bin, "..", "decoder")));
                folders.Add(bin);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogDebug(ex, "ffmpeg's folder is unknown; the in-process decoder is looked for elsewhere only.");
        }
        return folders.Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase);
    }

    public async Task<IVideoFrameStream> OpenAsync(VideoDecodeRequest request, CancellationToken ct = default)
    {
        if (!Takes(request) || !await EnsureLoadedAsync(ct))
            return await _fallback.OpenAsync(request, ct);
        bool refused;
        lock (_gate) refused = _refused.Contains(request.FilePath);
        if (refused) return await _fallback.OpenAsync(request, ct);
        if (!File.Exists(request.FilePath))
            throw new VideoDecodeException(VideoDecodeError.FileNotFound, $"File not found: {request.FilePath}");

        string filters;
        if (request.Hdr is { } hdr)
        {
            if (_luts is null)
                throw new VideoDecodeException(VideoDecodeError.DecoderFailed, $"'{request.FilePath}' is HDR, but no HDR → SDR conversion is available to decode it.");
            string lut;
            try { lut = await _luts.GetLutPathAsync(hdr, ct); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                throw new VideoDecodeException(VideoDecodeError.DecoderFailed, $"'{request.FilePath}' is HDR, and its HDR → SDR conversion could not be prepared: {ex.Message}", ex);
            }
            filters = FfmpegVideoDecoder.FilterGraph(request, lut);
        }
        else
        {
            filters = FfmpegVideoDecoder.FilterGraph(request, null);
        }

        bool softwareFile;
        lock (_gate) softwareFile = _softwareUntil.TryGetValue(request.FilePath, out var until) && until > Environment.TickCount64;
        // D089: the export's sped-up HEVC in tiles too (its request asks for software, D023; the card's frames are the same bytes, and a
        // failure of the card goes on in software).
        var onCard = !softwareFile && (request.StrictEnd
            ? request.Skips && IsTiled(request.FilePath)
            : request.Hardware != HardwareDecoding.Disabled && (request.Skips || IsTiled(request.FilePath)));
        var hardware = !softwareFile && (request.Hardware == HardwareDecoding.Auto || onCard || (request.StrictEnd && _settings.GraphicsCardForExport));
        int rotation;
        lock (_gate) rotation = _rotations.GetValueOrDefault(request.FilePath);
        if (rotation != 0)
        {
            filters = RotationFilters(rotation) + "," + filters;
            // A turned picture from the card differed from ffmpeg.exe's on FFmpeg 9.0.2 (8-bit HEVC at full size; equal on 9.1):
            // turned videos are decoded on the processor inside the app — byte for byte ffmpeg.exe's (D085 §6) — except the
            // Preview's HEVC in tiles (§8) and sped-up clips (D089: in the export HEVC in tiles), too slow there.
            hardware &= onCard;
        }
        try
        {
            try
            {
                return await Task.Run(() => Open(request, filters, hardware, ct), ct);
            }
            catch (RotationFoundException)
            {
                return await OpenAsync(request, ct);   // the rotation is known now
            }
            catch (NativeDecoderException ex) when (hardware)
            {
                // The graphics card failed on this file: the in-process decoder in software (the same bytes, D085 §3).
                _logger.LogWarning("The graphics card could not decode '{Path}' ({Reason}); decoding it in software.", request.FilePath, ex.Message);
                return await Task.Run(() => Open(request, filters, hardware: false, ct), ct);
            }
        }
        catch (NativeDecoderException ex)
        {
            // A file the native decoder can't open (or a rotated one): today's path for it from now on.
            _logger.LogWarning("The in-process decoder could not decode '{Path}' ({Reason}); it is decoded through ffmpeg.exe.", request.FilePath, ex.Message);
            lock (_gate) _refused.Add(request.FilePath);
            return await _fallback.OpenAsync(request, ct);
        }
    }

    /// <summary>The requests decoded here: the Preview's and the export's pictures (the background jobs stay on ffmpeg.exe, apart
    /// from the app's process, and wait for the Preview there — D084 §2 A′).</summary>
    internal static bool Takes(VideoDecodeRequest request) => !request.Background && !request.KeyframesOnly;


    /// <summary>D089: the card failed in the middle of an export: this file in software for a minute.</summary>
    internal void CardFailed(string path, string reason)
    {
        _logger.LogWarning("The graphics card failed on '{Path}' ({Reason}); the export goes on in software.", path, reason);
        lock (_gate) _softwareUntil[path] = Environment.TickCount64 + 60_000;
    }

    internal bool IsTiled(string path)
    {
        lock (_gate) if (_tiled.TryGetValue(path, out var known)) return known;
        var tiled = HevcTiles.InFile(path);
        lock (_gate) _tiled[path] = tiled;
        return tiled;
    }

    /// <summary>D089: the key frames of <paramref name="path"/>, read from its header once.</summary>
    internal System.Collections.Immutable.ImmutableArray<long> KeyFramesOf(string path)
    {
        lock (_gate) if (_keyFrames.TryGetValue(path, out var known)) return known;
        var keys = Mp4KeyFrames.InFile(path);
        lock (_gate) _keyFrames[path] = keys;
        return keys;
    }

    private IVideoFrameStream Open(VideoDecodeRequest request, string filters, bool hardware, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        // The pool's key: the file, the graph and the decoding. The cache's: the file and the graph (D085 §3: the graphics card's
        // repacked pictures are the software decoder's bytes).
        var key = $"{request.FilePath}\n{filters}\n{(hardware ? "hw" : "sw")}";
        var cacheKey = $"{request.FilePath}\n{filters}";
        // D085 §8: a turned picture from the card is kept apart: never served to an export decoding on the processor.
        bool turned;
        lock (_gate) turned = _rotations.ContainsKey(request.FilePath);
        if (hardware && turned) cacheKey += "\nhw";
        NativeDecoder Acquire() => Take(key) ?? Create(request, filters, hardware);
        // D089: an export must not fail with the card: its stream goes on with a decoder on the processor.
        var softwareKey = $"{request.FilePath}\n{filters}\nsw";
        (string, Func<NativeDecoder>)? software = hardware && request.StrictEnd
            ? (softwareKey, () => Take(softwareKey) ?? Create(request, filters, hardware: false)) : null;
        var pays = hardware || !request.StrictEnd || !IsTiled(request.FilePath);
        var decoder = Acquire();
        var target = TargetPts(request, decoder);
        var timeBase = new TimeBase(decoder.TimeBaseNumerator, decoder.TimeBaseDenominator);

        // A cached run of pictures that covers the point: served without decoding (the decoder waits in the pool).
        if (_cache.StartAt(cacheKey, target) is { } cached)
        {
            Return(key, decoder);
            return new InProcessFrameStream(this, request.FilePath, key, cacheKey, Acquire, null, timeBase, cached) { Software = software, SkippingPays = pays };
        }

        try
        {
            var stream = new InProcessFrameStream(this, request.FilePath, key, cacheKey, Acquire, decoder, timeBase, null) { Software = software, SkippingPays = pays };
            var second = (long)Math.Max(1, Math.Round((double)decoder.TimeBaseDenominator / decoder.TimeBaseNumerator));
            stream.SeekAndReadFirst(request.FilePath, target, second, 10 * second);
            if (hardware && !decoder.Hardware)
            {
                // The card did not take this stream (or there is no device): this file in software from now on, by a decoder
                // with its threads — not this single-threaded one (D085 §4, the review's finding).
                decoder.Dispose();
                lock (_gate) _softwareUntil[request.FilePath] = Environment.TickCount64 + 60_000;
                _logger.LogInformation("The graphics card does not decode '{Path}'; the in-process decoder decodes it in software.", request.FilePath);
                return Open(request, filters, hardware: false, ct);
            }
            return stream;
        }
        catch
        {
            decoder.Dispose();
            throw;
        }
    }

    private NativeDecoder Create(VideoDecodeRequest request, string filters, bool hardware)
    {
        var decoder = NativeDecoder.Open(request.FilePath, filters, hardware, hardware ? 1 : _settings.SoftwareThreads);
        // D085 §5: a rotated video is turned as ffmpeg.exe's -autorotate turns it — its filters first in the graph. Found at the
        // file's first open: remembered, and the decoder opened again with them (Open asks RotationOf before building the graph).
        if (decoder.Rotation != 0 && !filters.StartsWith(RotationFilters(decoder.Rotation) + ",", StringComparison.Ordinal))
        {
            var rotation = decoder.Rotation;
            decoder.Dispose();
            if (RotationFilters(rotation) is "") throw new NativeDecoderException($"a rotation of {rotation}° is turned only by ffmpeg.exe");
            lock (_gate) _rotations[request.FilePath] = rotation;
            throw new RotationFoundException();
        }
        _logger.LogInformation("The in-process decoder opened '{Path}' ({Decoding}).", request.FilePath, hardware ? "on the graphics card" : "in software");
        return decoder;
    }

    /// <summary>D085 §5: the filters ffmpeg.exe's <c>-autorotate</c> inserts first for a display matrix's rotation (fftools: θ = −the
    /// matrix's counter-clockwise angle; 90° transpose=clock, 180° hflip + vflip, 270° transpose=cclock); "" for another angle.</summary>
    internal static string RotationFilters(int rotation)
    {
        var theta = ((-rotation % 360) + 360) % 360;
        return theta switch
        {
            90 => "transpose=clock",
            180 => "hflip,vflip",
            270 => "transpose=cclock",
            _ => ""
        };
    }

    private sealed class RotationFoundException : Exception;

    /// <summary>The last stream timestamp whose frame starts at or before the request's sample point (exact, as
    /// <see cref="SourceFrameSelector.IsAtOrBefore"/>): Pts·tbN/tbD·10⁷ − start ≤ num/den.</summary>
    internal static long TargetPts(VideoDecodeRequest request, NativeDecoder decoder) =>
        TargetPts(request.FirstSamplePoint, request.StartTime, decoder.TimeBaseNumerator, decoder.TimeBaseDenominator);

    internal static long TargetPts(SourceSamplePoint point, MediaTime startTime, long tbNum, long tbDen)
    {
        checked
        {
            var right = (point.TicksNumerator + (Int128)startTime.Ticks * point.TicksDenominator) * tbDen;
            var unit = (Int128)tbNum * TimeSpan.TicksPerSecond * point.TicksDenominator;
            var q = right / unit;
            if (right % unit != 0 && right < 0) q -= 1;   // floor
            return q > long.MaxValue ? long.MaxValue : q < long.MinValue ? long.MinValue : (long)q;
        }
    }

    private NativeDecoder? Take(string key)
    {
        lock (_gate)
        {
            for (var node = _idle.First; node is not null; node = node.Next)
            {
                if (node.Value.Key != key) continue;
                // An awake one first (a seek continuing forward, no decoder to open); else a sleeping one.
                if (node.Value.Decoder.Sleeping && FindAwake(key) is { } awake) node = awake;
                _idle.Remove(node);
                return node.Value.Decoder;
            }
            return null;
        }
    }

    /// <summary>A stream's decoder back to the pool (the least recently used one beyond the limit closed).</summary>
    internal void Return(string key, NativeDecoder decoder)
    {
        if (decoder.Broken) { decoder.Dispose(); return; }
        decoder.Trim();   // its frames given back while it waits
        NativeDecoder? evicted = null;
        lock (_gate)
        {
            if (_disposed) { evicted = decoder; }
            else
            {
                _idle.AddFirst((key, decoder, Environment.TickCount64));
                if (_idle.Count > _settings.MaxIdleDecoders)
                {
                    evicted = _idle.Last!.Value.Decoder;
                    _idle.RemoveLast();
                }
            }
        }
        evicted?.Dispose();
    }

    internal FrameCache Cache => _cache;

    /// <summary>Diagnostics (the bench): the native decoders open now and how many of them wait in the pool.</summary>
    public (int Open, int Idle, int Created) DecoderCounts { get { lock (_gate) return (NativeDecoder.OpenCount, _idle.Count, NativeDecoder.CreatedCount); } }

    /// <summary>Diagnostics (the bench): the idle decoders asleep.</summary>
    public int SleepingCount { get { lock (_gate) return _idle.Count(x => x.Decoder.Sleeping); } }

    private LinkedListNode<(string Key, NativeDecoder Decoder, long Since)>? FindAwake(string key)
    {
        for (var node = _idle.First; node is not null; node = node.Next)
            if (node.Value.Key == key && !node.Value.Decoder.Sleeping) return node;
        return null;
    }

    /// <summary>Closes the idle decoders (tests; the app's end).</summary>
    public void Dispose()
    {
        List<NativeDecoder> idle;
        lock (_gate)
        {
            _disposed = true;
            idle = _idle.Select(x => x.Decoder).ToList();
            _sleeper.Dispose();
            _idle.Clear();
        }
        foreach (var d in idle) d.Dispose();
        _cache.Clear();
    }

}
