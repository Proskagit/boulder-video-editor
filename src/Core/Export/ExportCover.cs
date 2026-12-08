using AiVideoEditor.Core.Composition;

namespace AiVideoEditor.Core.Export;

/// <summary>One frame of the timeline as drawn: BGRA rows without gaps.</summary>
public sealed record RenderedFrame(FrameSize Size, byte[] Pixels);

/// <summary>D088 §4: turns a drawn frame into a JPEG (the bundled FFmpeg has no JPEG encoder).</summary>
public interface IJpegEncoder
{
    byte[] Encode(RenderedFrame frame, int quality);
}

/// <summary>D088 §4: the export's cover — the timeline's frame at the playhead as a JPEG.</summary>
public static class ExportCover
{
    /// <summary>The cover's longer side at most.</summary>
    public const int MaxSide = 1920;

    /// <summary>YouTube refuses a larger thumbnail.</summary>
    public const int MaxBytes = 2_000_000;

    public const int BestQuality = 92, WorstQuality = 60;

    public const string Extension = ".jpg";

    /// <summary>The canvas made smaller to <see cref="MaxSide"/> (never larger), with even sides.</summary>
    public static FrameSize SizeFor(FrameSize canvas)
    {
        var scale = Math.Min(1, MaxSide / (double)Math.Max(canvas.Width, canvas.Height));
        return new FrameSize(Even(canvas.Width * scale), Even(canvas.Height * scale));

        static int Even(double side) => Math.Max(2, (int)Math.Round(side / 2) * 2);
    }

    /// <summary>The best quality that fits <paramref name="maxBytes"/>; the worst one when none does.</summary>
    public static byte[] Jpeg(RenderedFrame frame, IJpegEncoder encoder, int maxBytes = MaxBytes)
    {
        for (var quality = BestQuality;; quality -= 8)
        {
            var jpeg = encoder.Encode(frame, Math.Max(quality, WorstQuality));
            if (jpeg.Length <= maxBytes || quality <= WorstQuality) return jpeg;
        }
    }
}
