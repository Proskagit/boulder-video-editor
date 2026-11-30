using System.Collections.Immutable;
using AiVideoEditor.Core.Common;

namespace AiVideoEditor.Core.Highlights;

/// <summary>Why a moment was proposed (D082 §3): the part of the score that gives it most — or both.</summary>
[Flags]
public enum HighlightReason
{
    None = 0,
    People = 1,
    Sound = 2,
    /// <summary>D082 amendment 1: someone climbs in the centre of the frame (the gym).</summary>
    Climbing = 4
}

/// <summary>Which rule found a moment (D082 §2, amendment 1): the gym's climbing in the centre of the frame, or the best pieces of
/// any other video.</summary>
public enum HighlightKind
{
    Climbing,
    Moment
}

/// <summary>A moment of a video file, in its source time.</summary>
public readonly record struct HighlightMoment(MediaTime From, MediaTime To, double Score, HighlightReason Reasons);

/// <summary>
/// D082 §3: the moments of the files analysed together (one press of «Найти моменты»). Per second <c>people + sound</c>:
/// <c>people</c> = someone in frame × (0.5 + 0.5 × rank of the tallest person's height), <c>sound</c> = 0.5 × rank of the loudness's
/// burst over its <see cref="BurstSigmaSeconds"/>-s Gaussian mean + 0.5 × rank of the spectral flux, the ranks over every second of the
/// files together («bright relative to this footage»); smoothed (σ = <see cref="SmoothSigmaSeconds"/> s); the moments are the windows
/// of <see cref="MomentSeconds"/> s with the highest mean, not overlapping — two for a file longer than <see cref="SecondMomentAfter"/>,
/// one otherwise, none for a file shorter than <see cref="MinFileSeconds"/>. The constants are the research's (stage 1, the owner's
/// Sochi and Karelia projects: P@3 min 0.58–0.59). Pure, deterministic.
/// </summary>
public static class HighlightScoring
{
    public const int MomentSeconds = 13;
    public const double SmoothSigmaSeconds = 2;
    public const double BurstSigmaSeconds = 5;
    public const double SecondMomentAfter = 60;
    public const double MinFileSeconds = 5;

    /// <summary>D082 amendment 1: the gym's moments — every stretch where someone climbs in the centre of the frame
    /// (<see cref="HighlightFeatures.Climbing"/>): pauses up to <see cref="ClimbingGapSeconds"/> s joined, stretches shorter than
    /// <see cref="ClimbingMinSeconds"/> s dropped, each widened by <see cref="ClimbingPadSeconds"/> s on both sides within the file. The
    /// research's rule (the owner's 28 marked climbs of 27.09 and 08.08: 91 % of the climbing covered, ≈ 29 % of the footage lit).</summary>
    public static ImmutableArray<HighlightMoment> Climbing(HighlightFeatures f)
    {
        if (!f.IsConsistent) return ImmutableArray<HighlightMoment>.Empty;
        var runs = new List<(int From, int To)>();
        int? start = null;
        for (var i = 0; i <= f.Seconds; i++)
        {
            var on = i < f.Seconds && f.Climbing[i] != 0;
            if (on && start is null) start = i;
            else if (!on && start is { } a)
            {
                if (runs.Count > 0 && a - runs[^1].To <= ClimbingGapSeconds) runs[^1] = (runs[^1].From, i);
                else runs.Add((a, i));
                start = null;
            }
        }
        var moments = ImmutableArray.CreateBuilder<HighlightMoment>();
        foreach (var (from, to) in runs)
        {
            if (to - from < ClimbingMinSeconds) continue;
            var a = MediaTime.FromSeconds(Math.Max(0, from - ClimbingPadSeconds));
            var b = MediaTime.FromSeconds(to + ClimbingPadSeconds);
            if (b > f.Duration) b = f.Duration;
            if (b > a) moments.Add(new HighlightMoment(a, b, 1, HighlightReason.Climbing));
        }
        return moments.ToImmutable();
    }

    public const int ClimbingGapSeconds = 6;
    public const int ClimbingMinSeconds = 4;
    public const int ClimbingPadSeconds = 1;

    public static IReadOnlyDictionary<Guid, ImmutableArray<HighlightMoment>> Moments(IReadOnlyDictionary<Guid, HighlightFeatures> files)
    {
        var usable = files.Where(f => f.Value.IsConsistent).ToList();
        var bursts = usable.ToDictionary(f => f.Key, f => Burst(f.Value.LoudnessDb));
        var heights = Sorted(usable.SelectMany(f => f.Value.PersonHeight));
        var burstAll = Sorted(bursts.Values.SelectMany(b => b));
        var fluxAll = Sorted(usable.SelectMany(f => f.Value.Flux));
        var result = new Dictionary<Guid, ImmutableArray<HighlightMoment>>();
        foreach (var (id, f) in files)
        {
            if (!f.IsConsistent || f.Duration.TotalSeconds < MinFileSeconds)
            {
                result[id] = ImmutableArray<HighlightMoment>.Empty;
                continue;
            }
            var n = f.Seconds;
            var people = new double[n];
            var sound = new double[n];
            for (var i = 0; i < n; i++)
            {
                people[i] = f.People[i] > 0 ? 0.5 + 0.5 * Rank(heights, f.PersonHeight[i]) : 0;
                sound[i] = 0.5 * Rank(burstAll, bursts[id][i]) + 0.5 * Rank(fluxAll, f.Flux[i]);
            }
            var score = Gaussian(people.Zip(sound, (p, s) => p + s).ToArray(), SmoothSigmaSeconds);
            var count = f.Duration.TotalSeconds > SecondMomentAfter ? 2 : 1;
            result[id] = Pick(score, people, sound, count, f.Duration);
        }
        return result;
    }

    /// <summary>The best non-overlapping windows; the last window ends at the file's end (a short file: the whole file).</summary>
    private static ImmutableArray<HighlightMoment> Pick(double[] score, double[] people, double[] sound, int count, MediaTime duration)
    {
        var n = score.Length;
        var k = Math.Min(MomentSeconds, n);
        var windows = new double[n - k + 1];
        double sum = 0;
        for (var i = 0; i < n; i++)
        {
            sum += score[i];
            if (i >= k) sum -= score[i - k];
            if (i >= k - 1) windows[i - k + 1] = sum / k;
        }
        var taken = new bool[windows.Length];
        var moments = new List<HighlightMoment>();
        foreach (var start in Enumerable.Range(0, windows.Length).OrderByDescending(i => windows[i]).ThenBy(i => i))
        {
            if (moments.Count >= count) break;
            if (taken[start]) continue;
            for (var j = Math.Max(0, start - k + 1); j < Math.Min(windows.Length, start + k); j++) taken[j] = true;
            var from = MediaTime.FromSeconds(start);
            var to = MediaTime.FromSeconds(start + k);
            if (to > duration) to = duration;
            moments.Add(new HighlightMoment(from, to, windows[start], ReasonsOf(people, sound, start, k)));
        }
        return moments.OrderBy(m => m.From).ToImmutableArray();
    }

    /// <summary>The part that gives the window most; both when they are close (within a fifth).</summary>
    private static HighlightReason ReasonsOf(double[] people, double[] sound, int start, int k)
    {
        double p = 0, s = 0;
        for (var i = start; i < start + k; i++)
        {
            p += people[i];
            s += sound[i];
        }
        if (p <= 0.01 && s <= 0.01) return HighlightReason.None;
        if (Math.Abs(p - s) <= 0.2 * Math.Max(p, s)) return HighlightReason.People | HighlightReason.Sound;
        return p > s ? HighlightReason.People : HighlightReason.Sound;
    }

    /// <summary>The loudness above its slow (Gaussian) mean — a burst; never negative.</summary>
    public static double[] Burst(ImmutableArray<float> levelDb)
    {
        var level = levelDb.Select(v => (double)v).ToArray();
        var slow = Gaussian(level, BurstSigmaSeconds);
        return level.Select((v, i) => Math.Max(0, v - slow[i])).ToArray();
    }

    private static double[] Sorted(IEnumerable<double> values)
    {
        var a = values.ToArray();
        Array.Sort(a);
        return a;
    }

    private static double[] Sorted(IEnumerable<float> values) => Sorted(values.Select(v => (double)v));

    /// <summary>The share of <paramref name="sorted"/> at or below <paramref name="value"/> (0..1).</summary>
    public static double Rank(double[] sorted, double value)
    {
        if (sorted.Length == 0) return 0;
        int lo = 0, hi = sorted.Length;
        while (lo < hi)
        {
            var mid = (lo + hi) / 2;
            if (sorted[mid] <= value) lo = mid + 1;
            else hi = mid;
        }
        return lo / (double)sorted.Length;
    }

    /// <summary>A Gaussian smoothing with the edges reflected (as SciPy's <c>gaussian_filter1d</c>, truncated at 4 σ).</summary>
    public static double[] Gaussian(double[] x, double sigma)
    {
        var n = x.Length;
        if (n == 0 || sigma <= 0) return (double[])x.Clone();
        var radius = (int)(4 * sigma + 0.5);
        var kernel = new double[2 * radius + 1];
        double total = 0;
        for (var i = -radius; i <= radius; i++) total += kernel[i + radius] = Math.Exp(-0.5 * i * i / (sigma * sigma));
        for (var i = 0; i < kernel.Length; i++) kernel[i] /= total;
        var y = new double[n];
        for (var i = 0; i < n; i++)
        {
            double v = 0;
            for (var j = -radius; j <= radius; j++) v += kernel[j + radius] * x[Reflect(i + j, n)];
            y[i] = v;
        }
        return y;
    }

    private static int Reflect(int i, int n)
    {
        if (n == 1) return 0;
        while (i < 0 || i >= n) i = i < 0 ? -i - 1 : 2 * n - i - 1;
        return i;
    }
}
