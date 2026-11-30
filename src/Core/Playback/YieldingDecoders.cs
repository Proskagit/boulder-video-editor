using System.Diagnostics;

namespace AiVideoEditor.Core.Playback;

/// <summary>
/// D084 §2 (A′, the owner's answer Q4): the Preview has priority. The playback marks itself busy while it plays, seeks or waits for a
/// picture (and for <see cref="Hold"/> after), and the background jobs' decodings (<see cref="VideoDecodeRequest.Background"/>) wait
/// before each read until it is idle: their ffmpeg then stops at its full pipe and leaves the processor to the Preview.
/// </summary>
public sealed class PreviewActivity
{
    /// <summary>How long after the last busy moment the background jobs still wait (a seek after a seek, a short pause).</summary>
    public static readonly TimeSpan Hold = TimeSpan.FromMilliseconds(500);

    private long _busyUntil;   // Stopwatch timestamp

    /// <summary>The Preview is busy now (playing, seeking, waiting for a picture).</summary>
    public void Touch() => Interlocked.Exchange(ref _busyUntil, Stopwatch.GetTimestamp() + (long)(Hold.TotalSeconds * Stopwatch.Frequency));

    public bool IsBusy => Stopwatch.GetTimestamp() < Interlocked.Read(ref _busyUntil);

    /// <summary>Completes once the Preview is idle.</summary>
    public async Task WaitIdleAsync(CancellationToken ct = default)
    {
        while (IsBusy) await Task.Delay(50, ct).ConfigureAwait(false);
    }
}

/// <summary>D084 §2 (A′): a video decoder whose background decodings wait while the Preview is busy; every other request passes as is.</summary>
public sealed class YieldingVideoDecoder(IVideoDecoder inner, PreviewActivity activity) : IVideoDecoder
{
    public async Task<IVideoFrameStream> OpenAsync(VideoDecodeRequest request, CancellationToken ct = default)
    {
        if (!request.Background) return await inner.OpenAsync(request, ct).ConfigureAwait(false);
        await activity.WaitIdleAsync(ct).ConfigureAwait(false);
        return new Stream(await inner.OpenAsync(request, ct).ConfigureAwait(false), activity);
    }

    private sealed class Stream(IVideoFrameStream inner, PreviewActivity activity) : IVideoFrameStream
    {
        public async ValueTask<DecodedFrame?> ReadFrameAsync(CancellationToken ct = default)
        {
            await activity.WaitIdleAsync(ct).ConfigureAwait(false);
            return await inner.ReadFrameAsync(ct).ConfigureAwait(false);
        }

        public ValueTask DisposeAsync() => inner.DisposeAsync();
    }
}

/// <summary>D084 §2 (A′): the same for the sound (the waveforms, the clean-up).</summary>
public sealed class YieldingAudioDecoder(IAudioDecoder inner, PreviewActivity activity) : IAudioDecoder
{
    public async Task<IAudioSampleStream> OpenAsync(AudioDecodeRequest request, CancellationToken ct = default)
    {
        if (!request.Background) return await inner.OpenAsync(request, ct).ConfigureAwait(false);
        await activity.WaitIdleAsync(ct).ConfigureAwait(false);
        return new Stream(await inner.OpenAsync(request, ct).ConfigureAwait(false), activity);
    }

    private sealed class Stream(IAudioSampleStream inner, PreviewActivity activity) : IAudioSampleStream
    {
        public long FirstSampleIndex => inner.FirstSampleIndex;

        public async ValueTask<int> ReadAsync(Memory<float> interleaved, CancellationToken ct = default)
        {
            await activity.WaitIdleAsync(ct).ConfigureAwait(false);
            return await inner.ReadAsync(interleaved, ct).ConfigureAwait(false);
        }

        public ValueTask DisposeAsync() => inner.DisposeAsync();
    }
}
