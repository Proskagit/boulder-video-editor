using AiVideoEditor.Core.Composition;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.UI.Rendering;
using Xunit;
using TextAlignment = AiVideoEditor.Core.Entities.TextAlignment;

namespace AiVideoEditor.Rendering.Tests;

/// <summary>
/// D088 §2: the «По строкам» background in the one painter — export = Preview; it follows each line's width, has one even
/// opacity where its pieces overlap, rounds with «Скругление»; the lines it measures are the lines the text is drawn with.
/// </summary>
[Collection(AvaloniaCollection.Name)]
public sealed class TextCloudRenderTests
{
    private static readonly FrameSize Canvas = new(640, 360);

    private static TextProperties Props(string text, double corner = 0.45, double opacity = 1, bool perLine = true) =>
        new(text, "Segoe UI", 40, "#FFFFFF", TextAlignment.Center)
        {
            Background = new TextBackground(true, "#0000FF", opacity, corner, perLine)
        };

    private static ResolvedLayer Layer(TextProperties text) => new(Scene.Text(Canvas, text, null), null);

    private static Image Export(TextProperties text) => Render.Export(Scene.Plan(Canvas, Layer(text)));

    private static int BlueWidth(Image image, int y)
    {
        var xs = Enumerable.Range(0, image.Width).Where(x => image.At(x, y).B > 100).ToList();
        return xs.Count == 0 ? 0 : xs[^1] - xs[0] + 1;
    }

    [Theory]
    [InlineData("Очень длинная первая строка\nкороткая", 0.45, 0.6)]
    [InlineData("один\nдва слова тут\n\nтри", 1, 1)]
    public void The_export_draws_it_exactly_like_the_preview(string text, double corner, double opacity)
    {
        var props = Props(text, corner, opacity);
        var export = Export(props);
        Assert.Equal(Render.Preview(Canvas, Canvas.Width, Canvas.Height, new[] { Scene.AsPreview(Layer(props)) }).Pixels, export.Pixels);
        Dump(export, text.Length.ToString());
    }

    [Fact]
    public void It_follows_the_lines_with_one_even_opacity()
    {
        var props = Props("Очень длинная первая строка\nкороткая", opacity: 0.5) with { ColorHex = "#000000" };   // black letters only darken
        var image = Export(props);
        var lines = CompositionPainter.Lines(props);
        Assert.Equal(2, lines.Count);
        int Row(int i) => (int)(180 + lines[i]!.Value.Y + lines[i]!.Value.Height / 2);
        Assert.InRange(BlueWidth(image, Row(0)), lines[0]!.Value.Width + 18, lines[0]!.Value.Width + 22);   // the padding: 10 a side
        Assert.InRange(BlueWidth(image, Row(1)), lines[1]!.Value.Width + 18, lines[1]!.Value.Width + 22);

        // Black letters only darken: half blue at most — never more where the pieces overlap.
        for (var y = 0; y < image.Height; y++)
        for (var x = 0; x < image.Width; x++)
            Assert.True(image.At(x, y).B <= 129, $"{x},{y}: {image.At(x, y)}");
    }

    [Fact]
    public void The_measured_lines_are_the_drawn_ones()
    {
        foreach (var alignment in Enum.GetValues<TextAlignment>())
        foreach (var text in new[]
                 {
                     Props("Первая строка\nвторая подлиннее\nтри"),
                     Props("Слова переносятся по ширине блока сами") with { BoxWidth = 260, LineSpacing = 1.5 },
                     Props("Жирный курсив\nтут") with { Bold = true, Italic = true, LineSpacing = 0.8 }
                 })
        {
            var props = text with { Alignment = alignment };
            var lines = CompositionPainter.Lines(props);
            Assert.Equal(CompositionPainter.Layout(props).Height, lines.Sum(l => l!.Value.Height), 3);
            var plain = Export(props with { Background = TextBackground.Default });
            foreach (var line in lines.Select(l => l!.Value))
            {
                var centre = 180 + line.Y + line.Height / 2;
                var ink = plain.InkBox(128, (int)centre - 5, (int)centre + 5)!.Value;   // across the middle of the small letters
                Assert.InRange(ink.Left, 320 + line.X - 3, 320 + line.X + 14);
                Assert.InRange(ink.Right, 320 + line.X + line.Width - 14, 320 + line.X + line.Width + 4);
            }
        }
    }

    [Fact]
    public void The_rounding_also_works_on_the_one_rectangle_and_its_default_is_as_before()
    {
        var sharp = Export(Props("Строка", corner: 0, perLine: false));
        var round = Export(Props("Строка", corner: 1, perLine: false));
        var box = CompositionPainter.DrawnBox(Props("Строка"));
        var (x, y) = ((int)(320 + box.X) + 2, (int)(180 + box.Y) + 2);
        Assert.Equal(255, sharp.At(x, y).B);
        Assert.Equal(0, round.At(x, y).B);
        Assert.Equal(Export(Props("Строка") with { Background = new TextBackground(true, "#0000FF", 1) }).Pixels,
            Export(Props("Строка", corner: TextBackground.CornerFactor, perLine: false)).Pixels);
    }

    private static void Dump(Image image, string name)
    {
        if (Environment.GetEnvironmentVariable("AIVE_DUMP") is { } folder)
            File.WriteAllBytes(Path.Combine(folder, $"cloud-{name}-{image.Width}x{image.Height}.bgra"), image.Pixels);
    }
}
