using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Composition;
using AiVideoEditor.Core.Entities;

namespace AiVideoEditor.Core.Subtitles;

/// <summary>D087: one subtitle on the timeline; its text on one line (broken into lines when it is drawn).</summary>
public sealed record SubtitleCue(MediaTime Start, MediaTime End, string Text);

/// <summary>D087 §4: the subtitles' size, line breaks and place. Pure.</summary>
public static class SubtitleLayout
{
    /// <summary>The usual limit of a subtitle's line.</summary>
    public const int MaxLine = 42;

    public static double FontSize(FrameSize canvas) =>
        canvas.Height > canvas.Width ? 0.055 * canvas.Width : 48.0 * canvas.Height / 1080;

    /// <summary>The letters of a line that fit 84 % of the canvas (a bold letter ≈ 0.6 of the font size).</summary>
    public static int LineLength(FrameSize canvas, double fontSize) =>
        (int)Math.Clamp(0.84 * canvas.Width / (0.6 * Math.Max(1, fontSize)), 8, MaxLine);

    /// <summary>The text in as few lines as fit, about equally long; a word is never broken.</summary>
    public static string Wrap(string text, int line)
    {
        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var one = string.Join(' ', words);
        if (one.Length <= line) return one;
        for (var count = (one.Length + line - 1) / line; count <= words.Length && words.All(w => w.Length <= line); count++)
        {
            var lines = Pieces(words, w => w.Length, count).Select(p => string.Join(' ', p)).ToList();
            if (lines.All(l => l.Length <= line)) return string.Join('\n', lines);
        }
        // A word longer than the line: it alone has a line of its own.
        var filled = new List<string>();
        foreach (var word in words)
            if (filled.Count > 0 && filled[^1].Length + 1 + word.Length <= line) filled[^1] += " " + word;
            else filled.Add(word);
        return string.Join('\n', filled);
    }

    /// <summary>The items in <paramref name="count"/> runs of about the same length.</summary>
    internal static List<List<T>> Pieces<T>(IReadOnlyList<T> items, Func<T, int> length, int count)
    {
        var pieces = new List<List<T>> { new() };
        double total = items.Sum(i => length(i) + 1), done = 0;
        foreach (var item in items)
        {
            var size = length(item) + 1;
            if (pieces[^1].Count > 0 && pieces.Count < count && done + size / 2.0 > total * pieces.Count / count) pieces.Add(new List<T>());
            pieces[^1].Add(item);
            done += size;
        }
        return pieces;
    }

    /// <summary>D088 §2: a new subtitle's background rounding, × the font size.</summary>
    public const double CloudCorner = 0.45;

    /// <summary>The look of a project's first subtitles: white, bold, on a dark plate, at the bottom.</summary>
    public static TextProperties DefaultText(FrameSize canvas) =>   // D088 §2: on a rounded cloud along each line
        new("", new TextClip().FontFamily, FontSize(canvas), "#FFFFFF", TextAlignment.Center)
        {
            Bold = true, Background = TextBackground.Default with { IsEnabled = true, Corner = CloudCorner, PerLine = true }
        };

    /// <summary>Where a subtitle's bottom edge is against the default place (0: there) — kept when its text or look changes.</summary>
    public static (double X, double Y) OffsetOf(FrameSize canvas, TextProperties text, VisualProperties visual,
        Func<TextProperties, (double Width, double Height)> measure)
    {
        var (x, y) = Bottom(canvas, text, visual, measure);
        return (visual.PositionX - x, visual.PositionY - y);
    }

    public static VisualProperties Place(FrameSize canvas, TextProperties text, VisualProperties visual, (double X, double Y) offset,
        Func<TextProperties, (double Width, double Height)> measure)
    {
        var (x, y) = Bottom(canvas, text, visual, measure);
        return visual with { PositionX = x + offset.X, PositionY = y + offset.Y };
    }

    private static (double X, double Y) Bottom(FrameSize canvas, TextProperties text, VisualProperties visual,
        Func<TextProperties, (double Width, double Height)> measure)
    {
        var (width, height) = measure(text);
        return TextPlacement.Position(canvas, text, visual, width, height, TextGridRow.Bottom, TextGridColumn.Centre);
    }
}
