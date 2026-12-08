using System.Collections.Immutable;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Composition;
using AiVideoEditor.Core.Playback;
using Microsoft.Extensions.Logging;

namespace AiVideoEditor.Timeline.Playback;

/// <summary>What the pipeline has for one timeline frame: every visible layer bottom to top, and
/// whether the topmost picture layer is settled (certain for this frame), which drives the service's buffering state.</summary>
internal readonly record struct VideoFrameResult(ImmutableArray<LayerPicture> Layers, bool IsTopSettled);

/// <summary>
/// Decoding for one seek generation, starting at a timeline frame (D010/D011, multi-layer since
/// Phase 7 Step 6). Keeps a <see cref="SpanReader"/> for every decodable layer that
/// <see cref="PlaybackSnapshot.LayersAt"/> returns — layers hidden under an opaque full-canvas video
/// get none — plus, within the prefetch window, the layers that appear at the next clip edge.
/// Readers of layers no longer needed are disposed.
/// <para>
/// A snapshot that differs only in presentation (<see cref="PlaybackSnapshot.DiffersOnlyInPresentation"/>)
/// is taken over by <see cref="UpdatePresentation"/>: same pipeline, same seek generation, existing
/// readers kept. If it changes which layers are visible (opacity 1 → 0.9 uncovers a layer), the
/// newly needed reader opens and that layer is <see cref="LayerPictureState.Pending"/> until its
/// first frame — no buffering. Readers are keyed by clip: within one pipeline a clip's decoding
/// (timing, source, media) never changes, only its presentation.
/// </para>
/// <para>
/// Late frames (D012) are per layer: a layer whose decoder is behind keeps showing its last frame,
/// flagged not current. A layer whose decoding fails at run time becomes a placeholder and never
/// hides the layers below it. Pictures are requested from the service's thread; readers decode in
/// the background.
/// </para>
/// </summary>
internal sealed class VideoPipeline : IAsyncDisposable
{
    private PlaybackSnapshot _snapshot;
    private readonly IVideoDecoder _decoder;
    private readonly PlaybackSettings _settings;
    private readonly ILogger _logger;
    private readonly Dictionary<Guid, SpanReader> _readers = new();
    private readonly Dictionary<Guid, DecodedFrame> _lastFrame = new();            // per layer, for late frames
    private readonly Dictionary<Guid, VideoDecodeException> _failed = new();        // run-time failures → placeholders
    private readonly List<Task> _retired = new(); // readers being disposed after leaving the composition
    private readonly TaskCompletionSource<bool> _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly ImmutableArray<SpanReader> _startReaders;
    private readonly long _startFrame;
    private bool _disposed;

    public VideoPipeline(PlaybackSnapshot snapshot, long seekGeneration, long startFrame,
        IVideoDecoder decoder, PlaybackSettings settings, ILogger logger, FrameRate? rate = null, VideoPipeline? previous = null,
        long handoverLead = 0, bool playing = false)
    {
        Playing = playing;
        _snapshot = snapshot;
        Rate = rate ?? snapshot.FrameRate;
        SeekGeneration = seekGeneration;
        _decoder = decoder;
        _settings = settings;
        _logger = logger;
        _startFrame = startFrame;
        LastFrame = startFrame;

        if (previous is not null) TakeOver(previous);
        Playing = playing;   // the readers taken over too

        // Ready once every layer visible at the start frame has its picture (or its error).
        _startReaders = DecodableLayers(Time(startFrame))
            .Select(layer => _readers.TryGetValue(layer.Span.ClipId, out var kept) ? kept
                // A clip with a stand-in, while playing: its new decoder starts ahead, where the playhead will be once it is open.
                : Open(layer.Span, _standIns.ContainsKey(layer.Span.ClipId) ? startFrame + handoverLead : startFrame))
            .ToImmutableArray();
        foreach (var reader in _startReaders)
            reader.Updated += CheckReady;
        _startStandIns = _standIns.ToImmutableDictionary();
        foreach (var standIn in _startStandIns.Values)
            standIn.Updated += CheckReady;
        CheckReady();
    }

    /// <summary>The grid its frames are counted on: the project's, or (paused between the project's frames, D057 §3.14) the
    /// navigation grid of the timeline's highest source rate.</summary>
    public FrameRate Rate { get; }

    /// <summary>
    /// D084 §2 (A): a snapshot rebuilt at the same position (an edit, a quality, the Preview's size or the transport, D081 §5) takes
    /// over the previous pipeline's decoders instead of starting them all again. A reader whose clip is decoded alike (the same span's
    /// decoding, the same asset: file, HDR conversion and bound, the same grid) and has not passed the start frame is kept as it is,
    /// with its last picture. A reader that differs only in the bound (a followed clip's size while playing or paused) stays beside
    /// the new reader as its stand-in: its frames are shown until the new reader has the frame (the owner's answers Q2 / Q3: the
    /// pause shows the frame at once and sharpens it; a start of playing may be softer for a moment). Everything else is left to the
    /// previous pipeline, which disposes it.
    /// </summary>
    private void TakeOver(VideoPipeline previous)
    {
        foreach (var clipId in previous._readers.Keys.Concat(previous._standIns.Keys).Distinct().ToList())
        {
            if (_snapshot.SpanOf(clipId) is not { } span || !_snapshot.Assets.TryGetValue(span.AssetId, out var asset) ||
                previous._failed.ContainsKey(clipId))
                continue;
            // The clip's own reader first, then its stand-in: one that has not passed the start frame and decodes the same frames.
            var candidates = new[] { previous._readers.GetValueOrDefault(clipId), previous._standIns.GetValueOrDefault(clipId) }
                .OfType<SpanReader>()
                .Where(r => r.Rate == Rate && r.LastRequestedFrame <= _startFrame && (Playing || !r.IsApproximate) && PlaybackSnapshot.DecodesAlike(r.Span, span))
                .ToList();
            var shown = previous._lastFrame.GetValueOrDefault(clipId);
            // Paused, any decoder serves; playing, one opened for the pause hands over to a hardware one (it stands in meanwhile).
            // A still image is decoded once: its decoder serves whatever it was opened with (review finding: it was reopened on Play).
            if (candidates.FirstOrDefault(r => r.Asset == asset &&
                    (!Playing || _settings.KeepDecodersOnPlay || r.Hardware == Hardware || r.Span.Status == SpanStatus.StillImage)) is { } kept)
            {
                previous.Surrender(clipId, kept);
                _readers[clipId] = kept;
            }
            else if (candidates.FirstOrDefault(r => r.Span.Status == SpanStatus.Video &&
                                                    r.Asset with { DecodeBound = null } == asset with { DecodeBound = null }) is { } standIn)
            {
                previous.Surrender(clipId, standIn);
                _standIns[clipId] = standIn;
            }
            else if (Playing || previous._readers.GetValueOrDefault(clipId) is not { IsApproximate: true }) continue;
            if (shown is not null) _lastFrame[clipId] = shown;
        }
    }

    /// <summary>Gives <paramref name="clipId"/>'s <paramref name="reader"/> to the next pipeline: this one no longer shows or disposes
    /// it (another reader of the clip stays here and goes with this pipeline).</summary>
    private void Surrender(Guid clipId, SpanReader reader)
    {
        if (_readers.TryGetValue(clipId, out var own) && own == reader) _readers.Remove(clipId);
        if (_standIns.TryGetValue(clipId, out var standIn) && standIn == reader) _standIns.Remove(clipId);
        reader.Updated -= CheckReady;
    }

    /// <summary>D084 §2 (A): the readers decoding a clip at its previous bound, shown until the clip's own reader has the frame.</summary>
    private readonly Dictionary<Guid, SpanReader> _standIns = new();

    /// <summary>D084 §2 (A): whether playback runs — the readers opened from now on decode as playing (hardware where the settings
    /// allow) or as paused (<see cref="PlaybackSettings.PausedHardware"/>).</summary>
    public bool Playing
    {
        get => _playing;
        set
        {
            _playing = value;
            foreach (var reader in _readers.Values.Concat(_standIns.Values)) reader.Playing = value;
        }
    }

    private bool _playing;

    /// <summary>D085 §9: a sped-up clip's reader left frames out while playing: a pause needs the exact one.</summary>
    internal bool IsApproximate => _readers.Values.Concat(_standIns.Values).Any(r => r.IsApproximate);

    /// <summary>Whether a reader decodes otherwise than playing asks (opened while paused): Play hands it over (D084 §2).</summary>
    internal bool NeedsPlayingDecoders => !_settings.KeepDecodersOnPlay &&
        _readers.Values.Any(r => r.Span.Status == SpanStatus.Video && r.Hardware != PlayingHardware);

    private HardwareDecoding PlayingHardware => _settings.Hardware;

    private HardwareDecoding Hardware =>
        Playing ? _settings.Hardware : _settings.PausedHardware;

    /// <summary>Clips with a stand-in reader (tests).</summary>
    internal IReadOnlyCollection<Guid> StandInClipIds => _standIns.Keys.ToList();

    /// <summary>Version of the snapshot the pipeline currently works with (changes with
    /// <see cref="UpdatePresentation"/>, never the decoding).</summary>
    public long SnapshotVersion => _snapshot.SnapshotVersion;

    public long SeekGeneration { get; }

    /// <summary>The frame the pipeline was started at (D057 §3.13: shown while a newer seek waits).</summary>
    public long StartFrame => _startFrame;

    /// <summary>The frame last asked for by <see cref="GetFrame"/> (the start frame before that): where its readers are.</summary>
    public long LastFrame { get; private set; }

    /// <summary>Completes with true when every layer visible at the start frame is known, false if
    /// the pipeline was disposed first.</summary>
    public Task<bool> Ready => _ready.Task;

    public bool IsReady => _ready.Task.IsCompletedSuccessfully && _ready.Task.Result;

    /// <summary>Set once any reader reported that no decoder backend is available.</summary>
    public bool DecoderUnavailable { get; private set; }

    /// <summary>Open readers (diagnostics/tests).</summary>
    internal int ReaderCount => _readers.Count + _standIns.Count;   // D084 §2: a stand-in is a live decoder too

    /// <summary>Clips that currently have a reader (diagnostics/tests).</summary>
    internal IReadOnlyCollection<Guid> ReaderClipIds => _readers.Keys.ToList();

    /// <summary>Takes over a snapshot that differs from the current one only in presentation. The
    /// caller guarantees that (<see cref="PlaybackSnapshot.DiffersOnlyInPresentation"/>); readers,
    /// buffered frames and the seek generation stay, the next <see cref="GetFrame"/> opens or closes
    /// readers for layers that became visible or hidden.</summary>
    public void UpdatePresentation(PlaybackSnapshot snapshot)
    {
        if (_disposed) return;
        _snapshot = snapshot;
    }

    /// <summary>The layers for <paramref name="timelineFrame"/>, and whether the topmost picture layer
    /// shows something certain for this frame (false while it is pending or late).</summary>
    public VideoFrameResult GetFrame(long timelineFrame)
    {
        if (_disposed) return new VideoFrameResult(ImmutableArray<LayerPicture>.Empty, false);
        LastFrame = timelineFrame;

        var time = Time(timelineFrame);
        // A layer found failing while the pictures are collected stops occluding; collect again so
        // the layers it hid appear in the same frame (at most once per layer).
        for (var attempt = 0; ; attempt++)
        {
            var failuresBefore = _failed.Count;
            var layers = _snapshot.LayersAt(time, MayOcclude);
            var prefetch = PrefetchLayers(time);
            Retain(layers.OfType<PictureLayer>().Where(IsDecodable).Select(l => l.Span.ClipId)
                .Concat(prefetch.Select(p => p.Span.ClipId)).ToHashSet());
            foreach (var (span, frame) in prefetch)
                if (!_readers.ContainsKey(span.ClipId)) Open(span, frame);

            var pictures = layers.Select(layer => Picture(layer, timelineFrame)).ToImmutableArray();
            if (_failed.Count == failuresBefore || attempt >= layers.Length)
                return new VideoFrameResult(pictures, IsTopSettled(pictures));
        }
    }

    private LayerPicture Picture(CompositionLayer layer, long timelineFrame)
    {
        if (layer is not PictureLayer picture)
            return new LayerPicture(layer, LayerPictureState.Text);

        var span = picture.Span;
        switch (span.Status)
        {
            case SpanStatus.Offline:
                return new LayerPicture(layer, LayerPictureState.Offline, Message: span.Reason);
            case SpanStatus.Unsupported:
                return new LayerPicture(layer, LayerPictureState.Unsupported, Message: span.Reason);
        }

        if (_failed.TryGetValue(span.ClipId, out var failure))
            return Failed(layer, failure);

        var reader = _readers.TryGetValue(span.ClipId, out var existing) ? existing : Open(span, timelineFrame);
        if (_standIns.TryGetValue(span.ClipId, out var standIn))
        {
            // The stand-in shows the frames until the clip's own reader has this one (never a frame before the reader's start); once
            // the playhead reached the reader's start and its decoder runs, the stand-in goes, so the two never compete for long.
            if (timelineFrame >= reader.FirstFrame && (reader.IsReady(timelineFrame) || reader.HasStarted)) RetireStandIn(span.ClipId);
            else
            {
                var stood = standIn.TryGet(timelineFrame);
                if (stood is { IsLate: false, Frame: { } standInFrame })
                {
                    _lastFrame[span.ClipId] = standInFrame;
                    return new LayerPicture(layer, LayerPictureState.Frame, standInFrame);
                }
                if (stood.Error is not null) RetireStandIn(span.ClipId);
            }
        }
        // A reader opened ahead (D084 §2) has no frame of its own before its start — the held picture, late, never a later frame.
        if (span.Status == SpanStatus.Video && timelineFrame < reader.FirstFrame)
            return _lastFrame.TryGetValue(span.ClipId, out var held)
                ? new LayerPicture(layer, LayerPictureState.Frame, held, IsCurrent: false)
                : new LayerPicture(layer, LayerPictureState.Pending, IsCurrent: false);
        var result = reader.TryGet(timelineFrame);
        if (result.Error is { } error)
        {
            if (error.Error == VideoDecodeError.DecoderUnavailable) DecoderUnavailable = true;
            _failed[span.ClipId] = error;
            return Failed(layer, error);
        }
        if (result.Frame is { } frame)
        {
            _lastFrame[span.ClipId] = frame;
            return new LayerPicture(layer, LayerPictureState.Frame, frame, IsCurrent: !result.IsLate);
        }
        return _lastFrame.TryGetValue(span.ClipId, out var late)
            ? new LayerPicture(layer, LayerPictureState.Frame, late, IsCurrent: false)
            : new LayerPicture(layer, LayerPictureState.Pending, IsCurrent: false);
    }

    private static LayerPicture Failed(CompositionLayer layer, VideoDecodeException error) =>
        new(layer, error.Error == VideoDecodeError.FileNotFound ? LayerPictureState.Offline : LayerPictureState.DecodeError,
            Message: error.Message);

    /// <summary>True when the topmost picture layer has something certain for this frame — its current
    /// decoded frame or a placeholder — or there is no picture layer (black); false while it is pending
    /// or late. The service's buffering state follows it.</summary>
    private static bool IsTopSettled(ImmutableArray<LayerPicture> pictures)
    {
        for (var i = pictures.Length - 1; i >= 0; i--)
        {
            var p = pictures[i];
            if (p.Layer is not PictureLayer) continue;
            return p.State == LayerPictureState.Frame ? p.IsCurrent : p.IsPlaceholder;
        }
        return true;
    }

    private bool MayOcclude(PictureLayer layer) => !_failed.ContainsKey(layer.Span.ClipId);

    private MediaTime Time(long frame) => MediaTime.FromFrame(frame, Rate);

    private IEnumerable<PictureLayer> DecodableLayers(MediaTime time) =>
        _snapshot.LayersAt(time, MayOcclude).OfType<PictureLayer>().Where(IsDecodable);

    /// <summary>Decodable layers that become visible at the next clip edge within the prefetch window.</summary>
    private List<(PictureSpan Span, long Frame)> PrefetchLayers(MediaTime time)
    {
        var change = _snapshot.NextPictureChange(time);
        if (change >= _snapshot.Duration || (change - time).Ticks > _settings.PrefetchWindow.Ticks)
            return new List<(PictureSpan, long)>();
        var frame = FrameMath.CeilingFrame(change, Rate);
        return DecodableLayers(Time(frame)).Select(l => (l.Span, frame)).ToList();
    }

    private void RetireStandIn(Guid clipId)
    {
        if (!_standIns.Remove(clipId, out var standIn)) return;
        standIn.Updated -= CheckReady;
        _retired.RemoveAll(t => t.IsCompleted);
        _retired.Add(standIn.DisposeAsync().AsTask());
    }

    private void Retain(HashSet<Guid> needed)
    {
        foreach (var clipId in _standIns.Keys.Where(id => !needed.Contains(id)).ToList()) RetireStandIn(clipId);
        foreach (var (clipId, reader) in _readers.ToList())
        {
            if (needed.Contains(clipId)) continue;
            _readers.Remove(clipId);
            _lastFrame.Remove(clipId);
            _failed.Remove(clipId);
            _retired.RemoveAll(t => t.IsCompleted);
            _retired.Add(reader.DisposeAsync().AsTask());
            CheckReady();   // a start layer left behind before its first picture: it is not waited for (D085 §8)
        }
    }

    private SpanReader Open(PictureSpan span, long firstFrame)
    {
        var asset = _snapshot.Assets[span.AssetId];
        var reader = new SpanReader(span, asset, Rate, firstFrame, _decoder, _settings, _logger, Hardware) { Playing = Playing };
        _readers[span.ClipId] = reader;
        return reader;
    }

    /// <summary>The start readers' stand-ins as the constructor left them: <see cref="CheckReady"/> runs on the decoders' threads
    /// and never reads <see cref="_standIns"/>, which the service's thread changes.</summary>
    private readonly ImmutableDictionary<Guid, SpanReader> _startStandIns = ImmutableDictionary<Guid, SpanReader>.Empty;

    private void CheckReady()
    {
        if (_ready.Task.IsCompleted) return;
        foreach (var reader in _startReaders)
            if (!reader.IsRetired && !reader.IsReady(_startFrame) && !(_startStandIns.TryGetValue(reader.Span.ClipId, out var standIn) && standIn.IsReady(_startFrame)))
                return;
        _ready.TrySetResult(true);
    }

    private static bool IsDecodable(PictureLayer layer) => IsDecodable(layer.Span);

    private static bool IsDecodable(PictureSpan span) => span.Status is SpanStatus.Video or SpanStatus.StillImage;

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        _ready.TrySetResult(false);
        var readers = _readers.Values.Concat(_standIns.Values).ToList();
        _readers.Clear();
        _standIns.Clear();
        foreach (var reader in readers)
            await reader.DisposeAsync();
        await Task.WhenAll(_retired);
    }
}
