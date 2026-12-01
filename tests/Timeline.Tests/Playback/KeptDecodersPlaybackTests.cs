using System.Diagnostics;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Composition;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.Core.Playback;
using AiVideoEditor.Timeline.Playback;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AiVideoEditor.Timeline.Tests.Playback;

/// <summary>
/// D084 §2 (A): a snapshot rebuilt at the same position keeps the decoders that still decode the same frames — an edit elsewhere, the
/// start of playing and the pause reopen nothing; a clip whose bound changed (a followed clip's size, D081 §5) gets a new decoder while
/// its old one stands in, so its picture never waits (the owner's answers Q2 / Q3).
/// </summary>
public sealed class KeptDecodersPlaybackTests : IAsyncLifetime
{
    private static readonly FrameRate Rate = FrameRate.Fps25;

    private readonly TimelineFixture _f = new();
    private readonly FakeVideoDecoder _decoder = new();
    private readonly FakeReferenceClock _clock = new();
    private readonly PlaybackService _service;
    private long _version;

    public KeptDecodersPlaybackTests() =>
        _service = new PlaybackService(_decoder, _clock, NullLogger<PlaybackService>.Instance,
            new PlaybackSettings { BufferFrames = 4, HandoverLead = TimeSpan.FromSeconds(1) });

    public Task InitializeAsync() => Task.CompletedTask;
    public async Task DisposeAsync() => await _service.DisposeAsync();

    private (MediaAsset Asset, Clip Clip) Video(string name, int frames)
    {
        var asset = _f.Video(frames / 25.0, Rate, name);
        asset.Metadata!.AvgFrameRate = Rate;
        _decoder.Add(asset.FilePath, new FakeSource(Rate, frames));
        var result = _f.Service.AddClip(asset.Id, _f.V1.Id, null);
        Assert.True(result.Success, result.Message);
        return (asset, _f.V1.Clips.OfType<MediaBackedClip>().Single(c => c.MediaAssetId == asset.Id));
    }

    private void Publish(FrameSize bound) =>
        _service.UpdateSnapshot(PlaybackSnapshotBuilder.Build(_f.Project, ++_version).WithAssets(a => a with { DecodeBound = bound }));

    private async Task<int> SettledNumberAsync()
    {
        var watch = Stopwatch.StartNew();
        while (true)
        {
            var frame = _service.Update();
            if (!frame.IsBuffering && frame.IsTopCurrent() && frame.TopPicture() is { State: LayerPictureState.Frame } top)
                return FakeVideoDecoder.Number(top.Frame!);
            if (watch.Elapsed > TimeSpan.FromSeconds(5)) throw new TimeoutException($"No settled picture; last: {frame}");
            await Task.Delay(1);
        }
    }

    /// <summary>Plays <paramref name="frames"/> frames, an Update per frame (the Preview's ticks).</summary>
    private async Task PlayFramesAsync(int frames)
    {
        for (var i = 0; i < frames; i++)
        {
            _clock.Advance(MediaTime.FromFrame(1, Rate));
            await SettledNumberAsync();
        }
    }

    private static readonly FrameSize Small = new(1280, 720), Large = new(3840, 2160);

    [Fact]
    public async Task An_edit_elsewhere_keeps_the_decoder_of_the_clip_on_screen()
    {
        var (first, _) = Video("a.mp4", 100);
        var (_, second) = Video("b.mp4", 100);
        Publish(Small);
        await _service.SeekAsync(MediaTime.FromFrame(20, Rate));
        Assert.Equal(20, await SettledNumberAsync());
        var opened = _decoder.Requests.Count;                             // the first snapshot's decoder at 0, the seek's

        Assert.True(_f.Service.TrimClip(second.Id, ClipEdge.End, second.TimelineEnd - MediaTime.FromFrame(10, Rate)).Success);
        Publish(Small);

        Assert.Equal(20, await SettledNumberAsync());
        Assert.Equal(opened, _decoder.Requests.Count);
    }

    [Fact]
    public async Task Paused_decoders_are_software_play_hands_over_to_hardware_ahead_and_a_pause_before_it_takes_the_old_one_back()
    {
        var (asset, _) = Video("a.mp4", 200);
        Publish(Small);
        await _service.SeekAsync(MediaTime.FromFrame(20, Rate));
        Assert.Equal(20, await SettledNumberAsync());
        var opened = _decoder.Requests.Count;
        Assert.Equal(HardwareDecoding.Disabled, _decoder.Requests.Last().Hardware);   // a paused seek: no hardware context to create

        _service.Play();
        Publish(Small);                                                    // the Preview's rebuild on the transport (D081 §5)
        await Eventually(() => _decoder.Requests.Count == opened + 1, "no decoder opened ahead");
        var ahead = _decoder.Requests.Last();
        Assert.Equal(HardwareDecoding.Auto, ahead.Hardware);
        var point = new MediaTime((long)(ahead.FirstSamplePoint.TicksNumerator / ahead.FirstSamplePoint.TicksDenominator));
        Assert.Equal(20 + 25, point.ToFrameFloor(Rate));                  // a second ahead; the software one plays until then
        await PlayFramesAsync(15);
        _service.Pause();
        Publish(Small);

        Assert.Equal(35, await SettledNumberAsync());                      // the software one goes on showing: no new decoder
        Assert.Equal(opened + 1, _decoder.Requests.Count);
        Assert.Equal(_service.VideoReaderCount, _decoder.LiveStreams);    // the hardware one waits for its frame, nothing else
    }

    [Fact]
    public async Task With_the_decoder_inside_the_app_play_keeps_the_paused_decoder_and_a_jump_while_playing_decodes_as_playing()   // D085 §5
    {
        await using var service = new PlaybackService(_decoder, _clock, NullLogger<PlaybackService>.Instance, new PlaybackSettings
        {
            BufferFrames = 4, PausedHardware = HardwareDecoding.Auto, Hardware = HardwareDecoding.Disabled, KeepDecodersOnPlay = true
        });
        Video("a.mp4", 400);
        service.UpdateSnapshot(PlaybackSnapshotBuilder.Build(_f.Project, ++_version).WithAssets(a => a with { DecodeBound = Small }));
        await service.SeekAsync(MediaTime.FromFrame(20, Rate));
        while (service.Update().IsBuffering) await Task.Delay(1);
        var opened = _decoder.Requests.Count;
        Assert.Equal(HardwareDecoding.Auto, _decoder.Requests.Last().Hardware);     // paused: the graphics card

        service.Play();
        service.UpdateSnapshot(PlaybackSnapshotBuilder.Build(_f.Project, ++_version).WithAssets(a => a with { DecodeBound = Small }));
        for (var i = 0; i < 10; i++) { _clock.Advance(MediaTime.FromFrame(1, Rate)); service.Update(); await Task.Delay(5); }
        Assert.Equal(opened, _decoder.Requests.Count);                               // Play kept it: no hand-over

        await service.SeekAsync(MediaTime.FromFrame(200, Rate));                     // a jump while playing
        await Eventually(() => _decoder.Requests.Count == opened + 1, "the jump's decoder");
        Assert.Equal(HardwareDecoding.Disabled, _decoder.Requests.Last().Hardware);  // playing: the processor
    }

    [Fact]
    public async Task Playing_past_the_handover_continues_on_the_hardware_decoder()
    {
        Video("a.mp4", 200);
        Publish(Small);
        await _service.SeekAsync(MediaTime.FromFrame(20, Rate));
        Assert.Equal(20, await SettledNumberAsync());

        _service.Play();
        Publish(Small);
        await PlayFramesAsync(40);                                         // never a wait across the handover at 45

        Assert.Equal(60, await SettledNumberAsync());
        await Eventually(() => _decoder.LiveStreams == 1, "the software decoder was not closed after the handover");
    }

    private static async Task Eventually(Func<bool> condition, string what)
    {
        var watch = Stopwatch.StartNew();
        while (!condition())
        {
            if (watch.Elapsed > TimeSpan.FromSeconds(5)) throw new TimeoutException(what);
            await Task.Delay(1);
        }
    }

    [Fact]
    public async Task A_new_bound_while_paused_shows_the_old_decoders_frame_at_once_then_the_new_ones()
    {
        var (asset, _) = Video("a.mp4", 100);
        Publish(Small);
        await _service.SeekAsync(MediaTime.FromFrame(20, Rate));
        Assert.Equal(20, await SettledNumberAsync());
        var opened = _decoder.Requests.Count;                             // the first snapshot's decoder at 0, the seek's
        var gate = _decoder.Gate(asset.FilePath);                         // the new decoder does not open yet

        var before = _decoder.Requests.Count;
        Publish(Large);                                                    // the pause sharpens a followed clip

        var frame = _service.Update();
        Assert.False(frame.IsBuffering);
        Assert.True(frame.IsTopCurrent());
        Assert.Equal(20, FakeVideoDecoder.Number(frame.TopFrame()!));      // the stand-in's frame, at once
        await Eventually(() => _decoder.Requests.Count == before + 1, "the sharp decoder did not open");
        Assert.Equal((3840, 2160), (_decoder.Requests.Last().MaxWidth, _decoder.Requests.Last().MaxHeight));

        gate.SetResult();
        Assert.Equal(20, await SettledNumberAsync());
    }

    [Fact]
    public async Task A_new_bound_while_playing_opens_the_new_decoder_ahead_and_the_old_one_plays_until_then()
    {
        var (asset, _) = Video("a.mp4", 200);
        Publish(Large);
        await _service.SeekAsync(MediaTime.FromFrame(20, Rate));
        Assert.Equal(20, await SettledNumberAsync());
        var opened = _decoder.Requests.Count;                             // the first snapshot's decoder at 0, the seek's

        _service.Play();
        Publish(Small);                                                    // playing: the followed clip at the window's size

        await Eventually(() => _decoder.Requests.Any(r => r.MaxWidth == 1280 && r.Hardware == HardwareDecoding.Auto), "no decoder opened ahead");
        var request = _decoder.Requests.Last(r => r.MaxWidth == 1280);
        var point = new MediaTime((long)(request.FirstSamplePoint.TicksNumerator / request.FirstSamplePoint.TicksDenominator));
        Assert.Equal(20 + 25, point.ToFrameFloor(Rate));                  // a second ahead
        await PlayFramesAsync(40);                                         // the old decoder, then the new one — never a wait
        Assert.Equal(60, await SettledNumberAsync());
    }

    [Fact]
    public async Task A_seek_starts_afresh()
    {
        var (asset, _) = Video("a.mp4", 100);
        Publish(Small);
        await _service.SeekAsync(MediaTime.FromFrame(20, Rate));
        Assert.Equal(20, await SettledNumberAsync());
        var opened = _decoder.Requests.Count;                             // the first snapshot's decoder at 0, the seek's

        await _service.SeekAsync(MediaTime.FromFrame(70, Rate));

        Assert.Equal(70, await SettledNumberAsync());
        Assert.Equal(opened + 1, _decoder.Requests.Count);
    }

    [Fact]
    public async Task The_playback_marks_the_Preview_busy_while_it_plays_or_seeks_and_idle_when_paused()   // D084 §2 (A′)
    {
        var activity = new PreviewActivity();
        await using var service = new PlaybackService(_decoder, _clock, NullLogger<PlaybackService>.Instance,
            new PlaybackSettings { BufferFrames = 4 }, activity: activity);
        Video("a.mp4", 100);
        service.UpdateSnapshot(PlaybackSnapshotBuilder.Build(_f.Project, 1));
        var seek = service.SeekAsync(MediaTime.FromFrame(20, Rate));
        Assert.True(activity.IsBusy);                                       // a seek (marked as it starts: a slow runner may take longer than the hold)
        await seek;

        service.Play();
        service.Update();
        Assert.True(activity.IsBusy);                                       // playing
        service.Pause();
        while (service.Update().IsBuffering) await Task.Delay(1);
        await Task.Delay(PreviewActivity.Hold + TimeSpan.FromMilliseconds(100));
        service.Update();                                                   // paused, the picture there: idle
        Assert.False(activity.IsBusy);
    }

    [Fact]
    public async Task A_still_image_opened_while_paused_is_kept_by_play_and_by_an_edit_while_playing()   // D084 §2, review finding
    {
        var image = _f.Image("logo.png");
        _decoder.Add(image.FilePath, new FakeSource(Rate, 1));
        Assert.True(_f.Service.AddClip(image.Id).Success);                 // 5 s
        Publish(Small);
        await _service.SeekAsync(MediaTime.FromFrame(20, Rate));
        Assert.Equal(0, await SettledNumberAsync());
        var opened = _decoder.OpenCount(image.FilePath);                  // the first snapshot's, the seek's

        _service.Play();
        Publish(Small);
        var frame = _service.Update();
        Assert.False(frame.IsBuffering);
        await PlayFramesAsync(5);
        Publish(Small);                                                    // another rebuild while playing

        Assert.False(_service.Update().IsBuffering);
        Assert.Equal(opened, _decoder.OpenCount(image.FilePath));
    }
}
