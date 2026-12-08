using System.Runtime.InteropServices;
using AiVideoEditor.Core.Export;
using SkiaSharp;

namespace AiVideoEditor.App.Composition;

/// <summary>D088 §4: JPEG through SkiaSharp — the library Avalonia already draws with (no new dependency).</summary>
public sealed class SkiaJpegEncoder : IJpegEncoder
{
    public byte[] Encode(RenderedFrame frame, int quality)
    {
        var info = new SKImageInfo(frame.Size.Width, frame.Size.Height, SKColorType.Bgra8888, SKAlphaType.Opaque);
        var pixels = GCHandle.Alloc(frame.Pixels, GCHandleType.Pinned);
        try
        {
            using var pixmap = new SKPixmap(info, pixels.AddrOfPinnedObject(), info.RowBytes);
            using var data = pixmap.Encode(SKEncodedImageFormat.Jpeg, quality);
            return data?.ToArray() ?? throw new InvalidOperationException("The JPEG encoder returned nothing.");
        }
        finally
        {
            pixels.Free();
        }
    }
}
