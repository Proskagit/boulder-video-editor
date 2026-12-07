using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Playback;

namespace AiVideoEditor.Core.Highlights;

/// <summary>
/// D086: how much the picture changes between two frames — the luma of a small thumbnail (block means, BT.601), compared as the mean
/// absolute difference (0 … 1 of full scale). Cheap: a key frame already decoded for the people model costs one pass over its pixels.
/// Pure.
/// </summary>
public static class FrameActivity
{
    /// <summary>The thumbnail's long side; the short side follows the frame's shape.</summary>
    public const int ThumbLongSide = 64;

    /// <summary>The longest gap a change is spread over: two key frames further apart compare like ones this far apart (a camera that
    /// writes a key frame every 4 s still shows its motion).</summary>
    public static readonly MediaTime MaxGap = MediaTime.FromSeconds(4);

    /// <summary>The shortest gap (two key frames 0.1 s apart do not multiply a small change tenfold).</summary>
    public static readonly MediaTime MinGap = MediaTime.FromSeconds(0.5);

    /// <summary>The frame's thumbnail: <see cref="ThumbLongSide"/> on its long side, luma 0 … 1, row by row.</summary>
    public static float[] Thumb(DecodedFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        var (w, h) = frame.Width >= frame.Height
            ? (ThumbLongSide, Math.Max(1, (int)Math.Round(ThumbLongSide * (double)frame.Height / frame.Width)))
            : (Math.Max(1, (int)Math.Round(ThumbLongSide * (double)frame.Width / frame.Height)), ThumbLongSide);
        w = Math.Min(w, frame.Width);
        h = Math.Min(h, frame.Height);
        var sums = new double[w * h];
        var counts = new int[w * h];
        var pixels = frame.Pixels.Span;
        for (var y = 0; y < frame.Height; y++)
        {
            var ty = (int)((long)y * h / frame.Height);
            var row = pixels.Slice(y * frame.Stride, frame.Width * DecodedFrame.BytesPerPixel);
            for (var x = 0; x < frame.Width; x++)
            {
                var tx = (int)((long)x * w / frame.Width);
                var o = x * DecodedFrame.BytesPerPixel;
                sums[ty * w + tx] += 0.114 * row[o] + 0.587 * row[o + 1] + 0.299 * row[o + 2];
                counts[ty * w + tx]++;
            }
        }
        var thumb = new float[w * h];
        for (var i = 0; i < thumb.Length; i++) thumb[i] = counts[i] == 0 ? 0 : (float)(sums[i] / counts[i] / 255.0);
        return thumb;
    }

    /// <summary>The mean absolute difference of two thumbnails of the same size (0 … 1); thumbnails of different sizes (the video's
    /// size changed) count as a full change.</summary>
    public static float Difference(float[] a, float[] b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        if (a.Length != b.Length || a.Length == 0) return 1;
        double sum = 0;
        for (var i = 0; i < a.Length; i++) sum += Math.Abs(a[i] - b[i]);
        return (float)(sum / a.Length);
    }

    /// <summary>The change per second between two frames <paramref name="gap"/> apart (the gap clamped to
    /// [<see cref="MinGap"/>, <see cref="MaxGap"/>]).</summary>
    public static float Rate(float[] a, float[] b, MediaTime gap)
    {
        var seconds = Math.Clamp(gap.TotalSeconds, MinGap.TotalSeconds, MaxGap.TotalSeconds);
        return (float)(Difference(a, b) / seconds);
    }
}
