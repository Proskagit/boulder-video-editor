using System.Collections.Immutable;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Highlights;
using AiVideoEditor.Core.Playback;
using AiVideoEditor.Media.Caching;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AiVideoEditor.Video.Tests;

/// <summary>
/// D082 §3: the key-frames-only decoding of the moments' analysis (<c>-skip_frame nokey</c> before the input; a real file gives fewer
/// frames than in full, in time order, with exact timestamps), and the moments' cache (a round trip, a damaged file, another key).
/// </summary>
[Collection(MediaCollection.Name)]
public sealed class HighlightsDecodeTests(TestMedia media)
{
    private static FfmpegVideoDecoder Decoder() => new(FfmpegTools.FfmpegLocator, NullLogger<FfmpegVideoDecoder>.Instance);

    private static VideoDecodeRequest Request(MediaFile file, bool keyframes) => new()
    {
        FilePath = file.Path,
        FirstSamplePoint = new SourceSamplePoint(0, 1),
        NominalFrameRate = FrameRate.Fps25,
        MaxWidth = 320,
        MaxHeight = 320,
        Hardware = HardwareDecoding.Disabled,
        KeyframesOnly = keyframes
    };

    [Fact]
    public void Key_frames_only_skips_the_other_frames_before_the_input()
    {
        var file = media.Get("cfr25.mp4");
        var args = FfmpegVideoDecoder.BuildArguments(Request(file, keyframes: true), null, null);
        var input = args.IndexOf("-i");
        Assert.Equal(new[] { "-skip_frame", "nokey" }, args.Skip(input - 2).Take(2));
        Assert.DoesNotContain("-skip_frame", FfmpegVideoDecoder.BuildArguments(Request(file, keyframes: false), null, null));
    }

    [Fact]
    public async Task A_real_file_gives_fewer_frames_in_time_order()
    {
        var file = media.Get("cfr25.mp4");
        async Task<List<long>> Pts(bool keyframes)
        {
            var list = new List<long>();
            await using var stream = await Decoder().OpenAsync(Request(file, keyframes));
            while (await stream.ReadFrameAsync() is { } frame) list.Add(frame.Timestamp.Pts);
            return list;
        }
        var all = await Pts(false);
        var keys = await Pts(true);
        Assert.NotEmpty(keys);
        Assert.True(keys.Count < all.Count, $"{keys.Count} key frames of {all.Count}");
        Assert.Equal(keys.OrderBy(p => p), keys);
        Assert.All(keys, p => Assert.Contains(p, all));
    }

    private static HighlightFeatures Sample() => new(MediaTime.FromSeconds(3), ImmutableArray.Create<byte>(0, 1, 2),
        ImmutableArray.Create(0f, 0.4f, 0.6f), ImmutableArray.Create(-40f, -20f, -10f), ImmutableArray.Create(0f, 3.5f, 1f), "m1", ImmutableArray.Create<byte>(0, 1, 1),
        ImmutableArray.Create(0.001f, 0.05f, 0.2f), ImmutableArray.Create(0.9f, 0.1f, 0.2f, 0.8f, 0.5f, 0.5f));

    [Fact]
    public void The_cache_keeps_the_features_and_drops_a_damaged_or_foreign_file()
    {
        var folder = Path.Combine(Path.GetTempPath(), "aive-hl-cache", Guid.NewGuid().ToString("N"));
        try
        {
            var store = new HighlightAnalysisCacheStore(folder, NullLogger<HighlightAnalysisCacheStore>.Instance);
            Assert.Null(store.TryLoad("k1"));
            store.Save("k1", Sample());
            var back = store.TryLoad("k1");
            Assert.NotNull(back);
            Assert.Equal(Sample().People.ToArray(), back!.People.ToArray());
            Assert.Equal(Sample().PersonHeight.ToArray(), back.PersonHeight.ToArray());
            Assert.Equal(Sample().LoudnessDb.ToArray(), back.LoudnessDb.ToArray());
            Assert.Equal(Sample().Flux.ToArray(), back.Flux.ToArray());
            Assert.Equal(Sample().Climbing.ToArray(), back.Climbing.ToArray());
            Assert.Equal(Sample().Motion.ToArray(), back.Motion.ToArray());   // D086
            Assert.Equal(Sample().Scenes.ToArray(), back.Scenes.ToArray());   // D086 amendment 1
            Assert.Equal(2, back.SceneCount);
            Assert.Equal((Sample().Duration, "m1"), (back.Duration, back.ModelId));

            Assert.Null(HighlightAnalysisCacheStore.Decode(HighlightAnalysisCacheStore.Encode(Sample(), "k1"), "k2"));   // another key
            var file = Assert.Single(Directory.GetFiles(folder, "*" + HighlightAnalysisCacheStore.Extension));
            var bytes = File.ReadAllBytes(file);
            bytes[20] ^= 0xFF;
            File.WriteAllBytes(file, bytes);
            Assert.Null(store.TryLoad("k1"));            // damaged: deleted, analysed again
            Assert.False(File.Exists(file));
        }
        finally
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
        }
    }
}
