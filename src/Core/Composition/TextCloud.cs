namespace AiVideoEditor.Core.Composition;

/// <summary>One line's plate of a «По строкам» background: its box and the radius of each corner.</summary>
public readonly record struct CloudBox(RectD Box, double TopLeft, double TopRight, double BottomRight, double BottomLeft);

/// <summary>A rounded inner corner between two lines' plates: the square of side <see cref="Radius"/> at the meeting point,
/// filled outside the circle of that radius around <see cref="Centre"/> (the square's far corner).</summary>
public readonly record struct CloudFillet(PointD Centre, double Radius, RectD Square);

/// <summary>
/// D088 §2: the text background «По строкам» — a plate along each line's own width, the plates of neighbouring lines joined
/// into one shape with rounded outer and inner corners. Pure geometry: the painter draws the boxes and the fillets.
/// </summary>
public sealed record TextCloud(IReadOnlyList<CloudBox> Boxes, IReadOnlyList<CloudFillet> Fillets)
{
    /// <summary>Edges of neighbouring lines closer than this (× the font size) are made flush (the wider one's).</summary>
    public const double FlushFactor = 0.3;

    /// <param name="lines">The lines' text boxes from top to bottom; null — a blank line (nothing behind it; it parts the shape).</param>
    /// <param name="padding">Added on every side of each line.</param>
    /// <param name="radius">The wanted corner radius (made smaller where a line or a step is too small for it).</param>
    /// <param name="flush">Edges closer than this become one.</param>
    public static TextCloud Of(IReadOnlyList<RectD?> lines, double padding, double radius, double flush)
    {
        var boxes = new List<CloudBox>();
        var fillets = new List<CloudFillet>();
        var group = new List<RectD>();
        foreach (var line in lines)
        {
            if (line is not { } l)
            {
                Close();
                continue;
            }
            var box = new RectD(l.X - padding, l.Y - padding, l.Width + 2 * padding, l.Height + 2 * padding);
            if (group.Count > 0 && Bottom(group[^1]) <= box.Y) Close();   // a wide line spacing: plates apart
            group.Add(box);
        }
        Close();
        return new TextCloud(boxes, fillets);

        void Close()
        {
            if (group.Count > 0) Join(group, Math.Max(0, radius), flush, boxes, fillets);
            group.Clear();
        }
    }

    private static double Bottom(RectD r) => r.Y + r.Height;

    private static void Join(List<RectD> group, double radius, double flush, List<CloudBox> boxes, List<CloudFillet> fillets)
    {
        var n = group.Count;
        var left = group.Select(b => b.X).ToArray();
        var right = group.Select(b => b.X + b.Width).ToArray();
        for (var changed = true; changed;)      // only ever outward, to another line's edge: ends
        {
            changed = false;
            for (var i = 0; i + 1 < n; i++)
            {
                changed |= Flush(left, i, flush, Math.Min);
                changed |= Flush(right, i, flush, Math.Max);
            }
        }

        // Half of what a line shows between its neighbours: no corner of its own and no fillet beside it is larger.
        var room = new double[n];
        for (var i = 0; i < n; i++)
        {
            var above = i > 0 ? Bottom(group[i - 1]) - group[i].Y : 0;
            var below = i + 1 < n ? Bottom(group[i]) - group[i + 1].Y : 0;
            room[i] = Math.Max(0, Math.Min(group[i].Height - above - below, right[i] - left[i]) / 2);
        }

        var corners = new (double TopLeft, double TopRight, double BottomRight, double BottomLeft)[n];
        for (var i = 0; i < n; i++)
        {
            var outer = Math.Min(radius, room[i]);
            if (i == 0) (corners[i].TopLeft, corners[i].TopRight) = (outer, outer);
            if (i == n - 1) (corners[i].BottomLeft, corners[i].BottomRight) = (outer, outer);
        }
        for (var i = 0; i + 1 < n; i++)
        {
            (corners[i].BottomLeft, corners[i + 1].TopLeft) = Step(i, left[i], left[i + 1], outward: -1);
            (corners[i].BottomRight, corners[i + 1].TopRight) = Step(i, right[i], right[i + 1], outward: 1);
        }
        for (var i = 0; i < n; i++)
            boxes.Add(new CloudBox(new RectD(left[i], group[i].Y, right[i] - left[i], group[i].Height),
                corners[i].TopLeft, corners[i].TopRight, corners[i].BottomRight, corners[i].BottomLeft));

        // The step between line i and the next on one side: the wider line's corner rounded, the inner corner filled.
        (double Upper, double Lower) Step(int i, double upper, double lower, int outward)
        {
            var upperIsWider = (upper - lower) * outward > 0;
            var (wide, narrow) = upperIsWider ? (i, i + 1) : (i + 1, i);
            var r = Math.Min(Math.Min(radius, Math.Abs(upper - lower) / 2), Math.Min(group[wide].Height / 2, room[narrow]));
            if (!(r > 0)) return (0, 0);
            var x = upperIsWider ? lower : upper;                                       // the narrow line's edge
            var y = upperIsWider ? Bottom(group[i]) : group[i + 1].Y;                   // the wide line's edge
            var down = upperIsWider ? 1 : -1;
            fillets.Add(new CloudFillet(new PointD(x + outward * r, y + down * r), r,
                new RectD(outward > 0 ? x : x - r, down > 0 ? y : y - r, r, r)));
            return upperIsWider ? (r, 0) : (0, r);
        }
    }

    private static bool Flush(double[] edges, int i, double flush, Func<double, double, double> outer)
    {
        if (edges[i] == edges[i + 1] || Math.Abs(edges[i] - edges[i + 1]) >= flush) return false;
        edges[i] = edges[i + 1] = outer(edges[i], edges[i + 1]);
        return true;
    }
}
