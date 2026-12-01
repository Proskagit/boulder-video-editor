using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Playback;
using Xunit;

namespace AiVideoEditor.Core.Tests.Playback;

/// <summary>
/// D084 §2 (A′, the owner's answer Q4): the background jobs' decodings wait while the Preview is busy (playing, seeking — and
/// <see cref="PreviewActivity.Hold"/> after); the Preview's and the export's requests never wait.
/// </summary>
public sealed class YieldingDecoderTests
{
    private sealed class Frames : IVideoDecoder, IVideoFrameStream
    {
        public int Opens;
        public Task<IVideoFrameStream> OpenAsync(VideoDecodeRequest request, CancellationToken ct = default)
        {
            Interlocked.Increment(ref Opens);
            return Task.FromResult<IVideoFrameStream>(this);
        }

        public ValueTask<DecodedFrame?> ReadFrameAsync(CancellationToken ct = default) =>
            ValueTask.FromResult<DecodedFrame?>(new DecodedFrame(1, 1, 4, new byte[4], new SourceTimestamp(0, new TimeBase(1, 25))));

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private static VideoDecodeRequest Request(bool background) => new()
    {
        FilePath = "a.mp4", FirstSamplePoint = new SourceSamplePoint(0, 1), MaxWidth = 64, MaxHeight = 64, Background = background
    };

    [Fact]
    public async Task A_background_decoding_waits_while_the_Preview_is_busy_and_goes_on_after()
    {
        var activity = new PreviewActivity();
        var inner = new Frames();
        var decoder = new YieldingVideoDecoder(inner, activity);
        var stream = await decoder.OpenAsync(Request(background: true));

        // The Preview plays for the whole check (one touch's hold could pass on a slow runner before the assertion).
        var busy = new Timer(_ => activity.Touch(), null, TimeSpan.Zero, TimeSpan.FromMilliseconds(50));
        activity.Touch();
        var read = stream.ReadFrameAsync().AsTask();
        await Task.Delay(150);
        Assert.False(read.IsCompleted);                                      // waits…

        await busy.DisposeAsync();                                           // the Preview stops
        Assert.NotNull(await read.WaitAsync(TimeSpan.FromSeconds(5)));       // …and goes on once it is idle
        Assert.False(activity.IsBusy);
    }

    [Fact]
    public async Task The_Preview_s_own_decoding_never_waits()
    {
        var activity = new PreviewActivity();
        var decoder = new YieldingVideoDecoder(new Frames(), activity);
        activity.Touch();

        var stream = await decoder.OpenAsync(Request(background: false)).WaitAsync(TimeSpan.FromMilliseconds(100));
        Assert.NotNull(await stream.ReadFrameAsync().AsTask().WaitAsync(TimeSpan.FromMilliseconds(100)));
        Assert.True(activity.IsBusy);
    }

    [Fact]
    public async Task A_background_open_waits_too_and_a_cancelled_wait_ends_without_opening()
    {
        var activity = new PreviewActivity();
        var inner = new Frames();
        var decoder = new YieldingVideoDecoder(inner, activity);
        // The Preview stays busy for the whole test (a slow runner may take longer than one touch's hold).
        using var busy = new Timer(_ => activity.Touch(), null, TimeSpan.Zero, TimeSpan.FromMilliseconds(50));
        activity.Touch();
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => decoder.OpenAsync(Request(background: true), cts.Token));
        Assert.Equal(0, inner.Opens);
    }
}
