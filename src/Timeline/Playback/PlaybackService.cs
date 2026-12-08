using System.Collections.Immutable;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Playback;
using Microsoft.Extensions.Logging;

namespace AiVideoEditor.Timeline.Playback;

/// <summary>
/// <see cref="IPlaybackService"/> over <see cref="PlaybackClock"/>, <see cref="VideoPipeline"/> and
/// <see cref="AudioPipeline"/> (D010). Every seek or snapshot change re-anchors the clock at the
/// target position, bumps the seek generation and replaces the pipelines; the clock keeps running
/// while the new pipelines buffer, so decoder latency never shifts the timeline position. A result
/// is used only while its (snapshot version, seek generation) is still current.
/// <para>
/// A snapshot that differs from the current one only in presentation (volume, mute, picture
/// properties, text) is not a resync:
/// the video pipeline, its readers, the seek generation and the picture stay; the audio pipeline
/// keeps its readers and only republishes the gains.
/// </para>
/// <para>
/// Audio: while playing with an available device, the device's played-frames clock is the master
/// (Stopwatch otherwise, and as fallback if the device fails). Pause and seek stop the device,
/// which discards queued audio; a snapshot update keeps it running and continues the mix at the
/// mixer's write position, reusing readers of unchanged clips.
/// </para>
/// <para>
/// Release (<see cref="DisposeAsync"/>) happens once, when the app closes and while the UI thread still runs
/// its dispatcher (D024 Step 9.3). From its first line on the service is inert: snapshots, transport and seeks
/// are ignored, so nothing — no late event or continuation — can open a decoder or an ffmpeg process again.
/// Further calls return the same release.
/// </para>
/// </summary>
public sealed class PlaybackService : IPlaybackService
{
    private readonly IVideoDecoder _decoder;
    private readonly IAudioDecoder? _audioDecoder;
    private readonly IAudioOutput? _audioOutput;
    private readonly PlaybackSettings _settings;
    private readonly ILogger<PlaybackService> _logger;
    private readonly PlaybackClock _clock;
    private readonly AudioMixer _mixer = new();

    private PlaybackSnapshot? _snapshot;
    private VideoPipeline? _pipeline;
    private readonly PreviewActivity? _activity;   // D084 §2 (A′): the background jobs wait while it is busy
    private bool _settled; // the topmost picture layer was certain since the last restart
    private long _seekGeneration;
    // Snapshot version the current video pipeline was built from (set where pipelines are made).
    // A mix-only update replaces _snapshot but not the pipeline, so the two may differ.
    private long _pictureSnapshotVersion = long.MinValue;
    private bool _decoderUnavailable;
    private AudioPipeline? _audio;
    // D085 §5: while paused the audio pipeline is built once the position rests (PausedAudioDelay), not at every seek of a drag —
    // each one started ffmpeg processes for the sound (up to ≈ 290 a minute while scrubbing).
    private Timer? _audioDelay;
    private MediaTime _audioDelayPosition;
    private readonly List<Task> _retiring = new(); // superseded pipelines being disposed
    private bool _audioRunning;
    private bool _audioFailed;
    private bool _released;   // set first thing by DisposeAsync; every entry point that could decode checks it
    private Task? _release;

    public PlaybackService(IVideoDecoder decoder, IReferenceClock referenceClock, ILogger<PlaybackService> logger,
        PlaybackSettings? settings = null, IAudioDecoder? audioDecoder = null, IAudioOutput? audioOutput = null,
        PreviewActivity? activity = null)
    {
        _activity = activity;
        _decoder = decoder;
        _audioDecoder = audioDecoder;
        _audioOutput = audioOutput;
        _logger = logger;
        _settings = settings ?? new PlaybackSettings();
        _clock = new PlaybackClock(referenceClock);
    }

    public PlaybackState State { get; private set; } = PlaybackState.Paused;

    // D057 §3.13: a waiting seek is buffering too — the Preview keeps calling Update, which starts it.
    public bool IsBuffering => _pendingSeek is not null || (_pipeline is { } pipeline && (!pipeline.IsReady || !_settled));

    public bool IsAvailable => !_decoderUnavailable;

    public bool IsAudioAvailable => _audioOutput is not null && _audioDecoder is not null && !_audioFailed;

    public MediaTime Position => Clamp(_clock.Position);

    public MediaTime Duration => _snapshot?.Duration ?? MediaTime.Zero;

    private PlaybackRange? _range;

    public MediaTime PlaybackEnd => _range is { } r && r.End < Duration ? r.End : Duration;

    public void SetPlaybackRange(PlaybackRange? range)
    {
        _range = range;
        _mixer.SetEnd(range is { } r ? AudioTiming.CeilingSample(r.End) : long.MaxValue);
    }

    /// <summary>Current seek generation (diagnostics and tests). Changes only on user seeks
    /// and snapshot updates, never on decoder-internal recovery.</summary>
    internal long SeekGeneration => Interlocked.Read(ref _seekGeneration);

    /// <summary>True when the audio for timeline samples [from, until) is decoded (tests).</summary>
    internal bool AudioHasData(long from, long until) => _audio?.HasData(from, until) ?? true;

    /// <summary>Open audio readers (tests).</summary>
    internal int AudioReaderCount => _audio?.ReaderCount ?? 0;

    /// <summary>Completes when every pipeline retired so far is disposed — its readers' tasks have
    /// ended, so none of them can still open a decoder (tests that count decoder opens).</summary>
    internal Task RetiringSettledAsync() => Task.WhenAll(_retiring.ToArray());

    /// <summary>Open video readers of the current pipeline (tests).</summary>
    internal int VideoReaderCount => _pipeline?.ReaderCount ?? 0;

    /// <summary>Clips with an open video reader in the current pipeline (tests).</summary>
    internal IReadOnlyCollection<Guid> VideoReaderClipIds => _pipeline?.ReaderClipIds ?? Array.Empty<Guid>();

    /// <summary>Current pipelines, compared by identity in tests.</summary>
    internal object? VideoPipelineInstance => _pipeline;
    internal object? AudioPipelineInstance => _audio;

    public event EventHandler? StateChanged;

    public void UpdateSnapshot(PlaybackSnapshot snapshot)
    {
        if (_released) return;
        if (_snapshot is { } current && snapshot.SnapshotVersion <= current.SnapshotVersion)
        {
            _logger.LogDebug("Ignoring playback snapshot {Version}; {Current} is newer.", snapshot.SnapshotVersion, current.SnapshotVersion);
            return;
        }

        if (_snapshot is { } previous && _pipeline is not null && snapshot.DiffersOnlyInPresentation(previous))
        {
            // Volume/mute or picture properties only: nothing to decode differently. The video
            // pipeline takes the snapshot over (same seek generation, readers, picture and buffering
            // state; readers open/close only if the set of visible layers changed); the audio
            // pipeline keeps its readers and continues at the mixer's write position with the new gains.
            _snapshot = snapshot;
            _pipeline.UpdatePresentation(snapshot);
            Volatile.Write(ref _pictureSnapshotVersion, snapshot.SnapshotVersion);
            _audio?.UpdateMix(snapshot, _audioRunning ? _mixer.WritePosition : AudioTiming.NearestSample(Position));
            return;
        }

        _snapshot = snapshot;

        // Resync where playback is now; state unchanged. The clock anchor is kept unless the
        // position has to be clamped (shorter timeline): re-anchoring would drop the time that
        // passes between reading the position and setting the new anchor.
        var position = _clock.Position;
        var clamped = Clamp(position);
        Restart(clamped, reanchor: clamped != position);
    }

    public void Play()
    {
        if (_released || _snapshot is null || Duration <= MediaTime.Zero || State == PlaybackState.Playing)
            return;

        if (_range is { } range && (Position < range.Start || Position >= PlaybackEnd))
            Restart(range.Start);                     // Loop with an In / Out range (D030 §8, Q9)
        else if (Position >= Duration)
            Restart(MediaTime.Zero);
        else if (_pendingSeek is not null || (_pipeline is { } current && current.Rate != _snapshot.FrameRate))
            // The waiting seek starts now (D085 §8): started later, it would pull the running playhead back to its position.
            Restart(MediaTime.FromFrame(Position.ToFrameFloor(_snapshot.FrameRate), _snapshot.FrameRate));   // D057 §3.14: play on the project's grid
        StartAudio();
        _clock.Start();
        SetState(PlaybackState.Playing);
        if (_pipeline is { } pipeline)
        {
            pipeline.Playing = true;   // D084 §2: its next readers decode as playing
            // The paused readers (software) hand over to playing ones opened ahead; they show the frames until then.
            if (pipeline.NeedsPlayingDecoders && _pendingSeek is null) Restart(Position, reanchor: false);
        }
    }

    public void Pause()
    {
        if (_released || State == PlaybackState.Paused) return;
        StopAudio();
        _clock.Pause();          // the last position the device reported as played
        SetState(PlaybackState.Paused);
        if (_pipeline is { } pipeline)
        {
            pipeline.Playing = false;
            // D085 §9: a sped-up clip that left frames out while playing: the paused frame is decoded exactly.
            if (pipeline.IsApproximate) Restart(Clamp(_clock.Position), reanchor: false);
        }
        RestartAudio(Position, reuse: false);
    }

    public void Stop()
    {
        Pause();
        _ = SeekAsync(MediaTime.Zero);
    }

    public async Task<bool> SeekAsync(MediaTime position, CancellationToken ct = default)
    {
        if (_released) return false;
        if (_snapshot is null)
        {
            _clock.Seek(MediaTime.Zero);
            return true;
        }

        var target = Clamp(position);
        _activity?.Touch();   // D084 §2 (A′)

        // D057 §3.13: while paused, a seek made while the previous one has no picture yet is not started at once — only the
        // newest waits, and it starts once that picture is there (on the next Update, or on the caller's context when that
        // comes first); a seek it supersedes is dropped (false), never queued. The position is the newest at once, so the
        // playhead never steps back.
        TaskCompletionSource<bool>? waiting = null;
        VideoPipeline? continued = null;
        lock (_seekGate)
        {
            // A short step forward while paused (the next frames, a slow drag forward): the running decoders go on reading —
            // their next frames are often buffered already — instead of a new ffmpeg process at the target (~0.2–0.4 s at 4K).
            if (State != PlaybackState.Playing && _pendingSeek is null && _pipeline is { } current && current.IsReady &&
                ReferenceEquals(_shown, current) && IsCurrent(current) && _snapshot is { } snapshot && ContinuesTo(snapshot, current, target))
            {
                _clock.Seek(target);
                _settled = false;
                RestartAudio(target, reuse: false);
                continued = current;
            }
            else
            // Busy: still decoding, or finished with a picture no Update has returned yet (the owner's acceptance of
            // 2026-11-10 — every finished picture is shown, so a drag shows a picture per decode, not only the last).
            // A pipeline that played on from its start is not waited for: its start's picture is no longer wanted and may never
            // come (the owner's freeze of 2026-12-08, D085 §8).
            if (State != PlaybackState.Playing && _pipeline is { } busy && busy.LastFrame == busy.StartFrame &&
                (!busy.IsReady || !ReferenceEquals(_shown, busy)))
            {
                _clock.Seek(target);
                _pendingSeekDone?.TrySetResult(false);
                waiting = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                _pendingSeek = target;
                _pendingSeekDone = waiting;
                var context = SynchronizationContext.Current;
                var mine = waiting;
                // Normally the Preview's next Update starts it, right after it has shown the busy pipeline's picture; this
                // is the fallback when no Update comes — a moment later, so that picture can still be shown first.
                _ = busy.Ready.ContinueWith(_ => Task.Delay(_settings.InterimPictureGrace), TaskScheduler.Default).Unwrap().ContinueWith(_ =>
                {
                    if (context is null) TryStartPendingSeek(mine);
                    else context.Post(_ => TryStartPendingSeek(mine), null);
                }, TaskScheduler.Default);
            }
        }
        if (continued is not null) return await ReachAsync(continued, target, ct).ConfigureAwait(false);
        if (waiting is not null)
        {
            using var registration = ct.Register(() => waiting.TrySetCanceled(ct));
            return await waiting.Task.ConfigureAwait(false);
        }

        var pipeline = Restart(target);
        var ready = await pipeline.Ready.WaitAsync(ct).ConfigureAwait(false);
        return ready && IsCurrent(pipeline);
    }

    /// <summary>How far ahead a paused seek may be reached by reading on instead of restarting the decoders.</summary>
    internal static readonly MediaTime MaxContinueAhead = MediaTime.FromSeconds(0.5);

    /// <summary>Whether a paused seek to <paramref name="target"/> can be reached by <paramref name="pipeline"/> reading on: on
    /// its grid, at or after the frame it was last asked for and at most <see cref="MaxContinueAhead"/> later.</summary>
    private bool ContinuesTo(PlaybackSnapshot snapshot, VideoPipeline pipeline, MediaTime target)
    {
        var rate = GridFor(snapshot, target);
        if (rate != pipeline.Rate) return false;
        var frame = Math.Min(target.ToFrameFloor(rate), FrameMath.CeilingFrame(snapshot.Duration, rate) - 1);
        var from = pipeline.LastFrame;
        return frame >= from && MediaTime.FromFrame(frame, rate) - MediaTime.FromFrame(from, rate) <= MaxContinueAhead;
    }

    /// <summary>Completes when <paramref name="pipeline"/> has the target's picture (true), or false once another seek or
    /// snapshot replaced it. It asks for the frame itself as an Update would, so the readers move on without one.</summary>
    private async Task<bool> ReachAsync(VideoPipeline pipeline, MediaTime target, CancellationToken ct)
    {
        while (true)
        {
            lock (_seekGate)
            {
                if (_released || !ReferenceEquals(_pipeline, pipeline) || !IsCurrent(pipeline) || _clock.Position != target) return false;
                var frame = Math.Min(target.ToFrameFloor(pipeline.Rate), FrameMath.CeilingFrame(_snapshot!.Duration, pipeline.Rate) - 1);
                if (pipeline.GetFrame(frame).IsTopSettled)
                {
                    _settled = true;
                    return true;
                }
            }
            await Task.Delay(2, ct).ConfigureAwait(false);
        }
    }

    /// <summary>D057 §3.13: the position of the newest seek waiting for the previous one's picture, or null.</summary>
    private MediaTime? _pendingSeek;

    private TaskCompletionSource<bool>? _pendingSeekDone;

    /// <summary>Guards the waiting seek and the restarts (D057 §3.13) — its start may come from a continuation.</summary>
    private readonly object _seekGate = new();

    /// <summary>The pipeline whose finished picture an Update has returned (the owner's acceptance of 2026-11-10: that
    /// picture is shown before a waiting seek replaces the pipeline).</summary>
    private VideoPipeline? _shown;

    /// <summary>Whether a seek waits for the previous one's picture (tests, diagnostics).</summary>
    internal bool HasPendingSeek => _pendingSeek is not null;

    private void TryStartPendingSeek(TaskCompletionSource<bool> mine)
    {
        lock (_seekGate)
        {
            if (_released || !ReferenceEquals(_pendingSeekDone, mine) || _pendingSeek is not { } target) return;
            _pendingSeek = null;
            _pendingSeekDone = null;
            var pipeline = RestartLocked(target, reanchor: true);
            _ = pipeline.Ready.ContinueWith(t => mine.TrySetResult(t.Result && IsCurrent(pipeline)), TaskScheduler.Default);
        }
    }

    public PlaybackFrame Update()
    {
        // D057 §3.13: a waiting seek may start from a continuation; the frame is read under the same lock.
        lock (_seekGate) return UpdateLocked();
    }

    private PlaybackFrame UpdateLocked()
    {
        if (_snapshot is not { } snapshot || _pipeline is not { } pipeline)
            return new PlaybackFrame(Position, 0, State, false);
        // The waiting seek starts once the busy pipeline's picture was returned by an Update (shown), never before.
        if (_pendingSeekDone is { } pending && pipeline.IsReady && ReferenceEquals(_shown, pipeline))
        {
            TryStartPendingSeek(pending);
            pipeline = _pipeline!;
        }

        if (_audioRunning && _audioOutput!.HasFailed)
        {
            // Device lost: keep going on the Stopwatch from the same position, without sound.
            _logger.LogWarning("Audio output failed; continuing playback without sound.");
            _audioOutput.Stop();
            _audioRunning = false;
            _audioFailed = true;
            _clock.SetMaster(null);
        }

        var position = _clock.Position;
        var end = PlaybackEnd;
        if (State == PlaybackState.Playing && position >= end)
        {
            Pause();
            _clock.Seek(end);
        }
        position = Clamp(_clock.Position);
        _audio?.Maintain(_audioRunning ? _mixer.WritePosition : AudioTiming.NearestSample(position));

        var rate = pipeline.Rate;
        var frame = position.ToFrameFloor(rate);
        // At Duration no clip covers the time (half-open spans): show the last frame instead.
        var lastFrame = FrameMath.CeilingFrame(snapshot.Duration, rate) - 1;
        var pictureFrame = lastFrame >= 0 ? Math.Min(frame, lastFrame) : 0;

        // D057 §3.13: while the newest seek waits, the picture is the waiting pipeline's own (its start), never a frame it
        // would have to decode forward to reach.
        if (_pendingSeek is not null) pictureFrame = Math.Min(pipeline.StartFrame, Math.Max(0, lastFrame));
        var result = pipeline.GetFrame(pictureFrame);
        if (pipeline.DecoderUnavailable) _decoderUnavailable = true;
        if (result.IsTopSettled && IsCurrent(pipeline))
            _settled = true;
        var finished = pipeline.IsReady && result.IsTopSettled && IsCurrent(pipeline);
        if (finished) _shown = pipeline;
        var interim = finished && _pendingSeek is not null;

        // D084 §2 (A′): playing, seeking or waiting for a picture — the background jobs wait.
        if (State == PlaybackState.Playing || !finished || _pendingSeek is not null) _activity?.Touch();

        return new PlaybackFrame(position, frame, State, IsBuffering)
        {
            Layers = IsCurrent(pipeline) ? result.Layers : ImmutableArray<LayerPicture>.Empty,
            Canvas = snapshot.Canvas,
            Rate = rate,
            IsInterimPicture = interim
        };
    }

    /// <summary>
    /// D057 §3.14: the grid a pipeline starting at <paramref name="position"/> counts its frames on — the project's, or, while
    /// paused at a position between the project's frames, the navigation grid of the highest source rate of the video
    /// clips (so the exact source frame there is shown). Playback always runs on the project's grid.
    /// </summary>
    private FrameRate GridFor(PlaybackSnapshot snapshot, MediaTime position)
    {
        var project = snapshot.FrameRate;
        if (State == PlaybackState.Playing || MediaTime.FromFrame(position.ToFrameFloor(project), project) == position) return project;
        var best = project;
        foreach (var asset in snapshot.Assets.Values)
            if (asset.Kind == MediaKind.Video && asset.NominalFrameRate is { } rate &&
                (Int128)rate.Numerator * best.Denominator > (Int128)best.Numerator * rate.Denominator)
                best = rate;
        return best;
    }

    private VideoPipeline Restart(MediaTime position, bool reanchor = true)
    {
        lock (_seekGate)
        {
            // Any other restart (a new snapshot, Play, Stop) starts at the clock's position — the waiting seek's: it is done.
            if (_pendingSeekDone is { } superseded)
            {
                _pendingSeek = null;
                _pendingSeekDone = null;
                superseded.TrySetResult(false);
            }
            return RestartLocked(position, reanchor);
        }
    }

    private VideoPipeline RestartLocked(MediaTime position, bool reanchor)
    {
        var snapshot = _snapshot!;
        var resumeAudio = reanchor && _audioRunning;
        if (reanchor)
        {
            StopAudio(); // discard queued audio of the old position before the new anchor
            _clock.Seek(position);
        }
        var generation = Interlocked.Increment(ref _seekGeneration);

        var old = _pipeline;
        Volatile.Write(ref _pictureSnapshotVersion, snapshot.SnapshotVersion);
        // D084 §2 (A): a rebuild at the same position keeps the grid it runs on — the pause after playing stands between the project's
        // frames, and D057 §3.14's navigation grid (for a seek there) would restart every decoder for the same picture.
        var grid = GridFor(snapshot, position);
        var rate = !reanchor && old is not null && old.Rate == snapshot.FrameRate ? old.Rate : grid;
        var startFrame = Math.Max(0, Math.Min(position.ToFrameFloor(rate),
            FrameMath.CeilingFrame(snapshot.Duration, rate) - 1));
        // D084 §2 (A): a rebuild at the same position (no re-anchoring: an edit, the Preview's size, the transport) keeps the decoders
        // that still decode the same frames; a seek starts afresh.
        var lead = State == PlaybackState.Playing ? MediaTime.FromTimeSpan(_settings.HandoverLead).ToFrameFloor(rate) : 0;
        _pipeline = new VideoPipeline(snapshot, generation, startFrame, _decoder, _settings, _logger, rate, reanchor ? null : old, lead,
            State == PlaybackState.Playing);
        _settled = false;
        if (old is not null) Retire(old);

        RestartAudio(position, reuse: !reanchor);
        if (resumeAudio) StartAudio();
        return _pipeline;
    }

    /// <summary>New audio pipeline: at the mixer's write position if the device keeps running
    /// (snapshot update), otherwise at <paramref name="position"/>. Paused, with <see cref="PlaybackSettings.PausedAudioDelay"/>,
    /// it is built once the position has rested that long (or at Play).</summary>
    private void RestartAudio(MediaTime position, bool reuse)
    {
        if (_audioDecoder is null || _snapshot is null) return;
        if (!_audioRunning && State != PlaybackState.Playing && _settings.PausedAudioDelay > TimeSpan.Zero)
        {
            var stale = _audio;
            _audio = null;
            if (stale is not null) Retire(stale);
            _audioDelayPosition = position;
            _audioDelay ??= new Timer(_ => BuildDelayedAudio());
            _audioDelay.Change(_settings.PausedAudioDelay, Timeout.InfiniteTimeSpan);
            return;
        }
        BuildAudio(position, reuse);
    }

    /// <summary>The paused position rested: its audio pipeline (unless Play built one meanwhile).</summary>
    private void BuildDelayedAudio()
    {
        lock (_seekGate)
        {
            if (_released || _audio is not null || _audioRunning || State == PlaybackState.Playing || _snapshot is null) return;
            BuildAudio(_audioDelayPosition, reuse: false);
        }
    }

    private void BuildAudio(MediaTime position, bool reuse)
    {
        if (_audioDecoder is null || _snapshot is null) return;
        var start = _audioRunning ? _mixer.WritePosition : AudioTiming.NearestSample(position);
        var old = _audio;
        _audio = new AudioPipeline(_snapshot, Interlocked.Read(ref _seekGeneration), start, _mixer, _audioDecoder,
            _settings, _logger, reuse ? old : null);
        if (!_audioRunning) _mixer.Reset(start);
        if (old is not null) Retire(old);
    }

    /// <summary>Starts the device from the current position and makes it the master clock;
    /// falls back to the Stopwatch when there is no usable device.</summary>
    private void StartAudio()
    {
        if (_audioRunning) return;
        // D085 §5: a paused position that had no time to rest has no audio pipeline yet — built now, for Play.
        lock (_seekGate)
        {
            _audioDelay?.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
            if (_audio is null && _audioDecoder is not null && _snapshot is not null) BuildAudio(Position, reuse: false);
        }
        if (_audioOutput is null || _audioDecoder is null)
        {
            _clock.SetMaster(null);
            return;
        }

        _mixer.Reset(AudioTiming.NearestSample(Position));
        if (_audioOutput.TryStart(_mixer))
        {
            _audioRunning = true;
            _audioFailed = false;
            _clock.SetMaster(_audioOutput.Clock);
        }
        else
        {
            _logger.LogWarning("No audio output could be started; playing without sound.");
            _audioFailed = true;
            _clock.SetMaster(null);
        }
    }

    private void StopAudio()
    {
        if (!_audioRunning) return;
        _audioOutput!.Stop();
        _audioRunning = false;
    }

    /// <summary>True while the pipeline still belongs to the latest picture-relevant snapshot and seek.</summary>
    private bool IsCurrent(VideoPipeline pipeline) =>
        pipeline.SeekGeneration == Interlocked.Read(ref _seekGeneration) &&
        pipeline.SnapshotVersion == Volatile.Read(ref _pictureSnapshotVersion);

    /// <summary>Disposes a superseded pipeline in the background; <see cref="DisposeAsync"/> waits for it.</summary>
    private void Retire(IAsyncDisposable pipeline)
    {
        _retiring.RemoveAll(t => t.IsCompleted);
        _retiring.Add(DisposeInBackground(pipeline));
    }

    private async Task DisposeInBackground(IAsyncDisposable pipeline)
    {
        try
        {
            await pipeline.DisposeAsync();
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Disposing a superseded playback pipeline failed.");
        }
    }

    private MediaTime Clamp(MediaTime time) =>
        time < MediaTime.Zero ? MediaTime.Zero : time > Duration ? Duration : time;

    private void SetState(PlaybackState state)
    {
        if (State == state) return;
        State = state;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public ValueTask DisposeAsync()
    {
        _released = true;
        _pendingSeekDone?.TrySetResult(false);
        _pendingSeekDone = null;
        _pendingSeek = null;
        return new ValueTask(_release ??= ReleaseAsync());
    }

    private async Task ReleaseAsync()
    {
        StopAudio();
        _clock.Pause();
        SetState(PlaybackState.Paused);
        var pipeline = _pipeline;
        AudioPipeline? audio;
        lock (_seekGate)   // a delayed audio build (PausedAudioDelay) either ran already or never will
        {
            _audioDelay?.Dispose();
            audio = _audio;
            _audio = null;
        }
        _pipeline = null;
        if (pipeline is not null) await pipeline.DisposeAsync();
        if (audio is not null) await audio.DisposeAsync();
        await Task.WhenAll(_retiring);
    }
}
