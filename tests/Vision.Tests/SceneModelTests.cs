using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Music;
using AiVideoEditor.Core.Playback;
using AiVideoEditor.Vision.Installation;
using AiVideoEditor.Vision.Scenes;
using Xunit;

namespace AiVideoEditor.Vision.Tests;

/// <summary>D086 amendment 1: the scene model's pinning, its picture preparation, a missing model.</summary>
public class SceneModelTests
{
    [Fact]
    public void The_scene_model_is_pinned_and_in_the_catalog()
    {
        Assert.Equal("scene-v1", SceneModel.Id);
        Assert.Equal(186_152_435, SceneModel.Vision.Length);
        Assert.Contains(ModelCatalog.Folders, f => f.Folder == SceneModel.FolderName && f.Files.Single() == SceneModel.Vision);
        Assert.Equal(SceneModel.Dimensions, SceneCatalog.Default.Dimensions);
    }

    private static DecodedFrame Frame(int w, int h, Func<int, int, (byte R, byte G, byte B)> at)
    {
        var px = new byte[w * h * 4];
        for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                var (r, g, b) = at(x, y);
                var o = (y * w + x) * 4;
                (px[o], px[o + 1], px[o + 2], px[o + 3]) = (b, g, r, 255);
            }
        return new DecodedFrame(w, h, w * 4, px, new SourceTimestamp(0, new TimeBase(1, 1000)));
    }

    [Fact]
    public void A_frame_is_stretched_to_224_RGB_planes_in_minus_one_to_one()
    {
        var input = OnnxSceneVision.Preprocess(Frame(448, 112, (x, _) => x < 224 ? ((byte)255, (byte)0, (byte)0) : ((byte)0, (byte)0, (byte)255)));
        const int P = 224 * 224;
        Assert.Equal(3 * P, input.Length);
        Assert.Equal(1, input[0], 4);                 // R plane, left half red
        Assert.Equal(-1, input[2 * P], 4);            // B plane, left
        Assert.Equal(-1, input[223], 4);              // R plane, right half blue
        Assert.Equal(1, input[2 * P + 223], 4);
        var grey = OnnxSceneVision.Preprocess(Frame(10, 10, (_, _) => ((byte)128, (byte)128, (byte)128)));
        Assert.All(grey, v => Assert.InRange(v, 0.0, 0.01));   // one source pixel per many output pixels still works
    }

    [Fact]
    public async Task A_missing_model_says_so_and_is_not_kept()
    {
        var folder = Path.Combine(Path.GetTempPath(), "aive-scene-missing", Guid.NewGuid().ToString("N"));
        using var vision = new OnnxSceneVision(folder);
        Assert.NotNull(await vision.CheckAsync(CancellationToken.None));
        Assert.Throws<InvalidOperationException>(() => vision.Embed(Frame(4, 4, (_, _) => (0, 0, 0))));
    }
}
