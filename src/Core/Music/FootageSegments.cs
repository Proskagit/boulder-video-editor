using System.Collections.Immutable;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Highlights;

namespace AiVideoEditor.Core.Music;

/// <summary>D086: a piece of the timeline that gets one track — its span, its mean energy (0 … 1) and what it asks of the music.</summary>
public sealed record MusicSegment(MediaTime Start, MediaTime End, double Energy, MusicSpeed Speed, ImmutableArray<string> MoodTags)
{
    public MediaTime Duration => End - Start;

    /// <summary>The catalogue's query of this segment under the user's settings: a track at least as long as the segment (at most
    /// <see cref="FootageSegments.LongestAsked"/>).</summary>
    public MusicQuery Query(MusicLicences licences, MusicPopularity popularity, int count = 5) =>
        new(Speed, MoodTags, licences, popularity,
            Duration < FootageSegments.LongestAsked ? Duration : FootageSegments.LongestAsked, count);
}

/// <summary>
/// D086 Q5 А, Q7 А: the footage of the chosen clips (the selected ones, or every video clip of the timeline) cut into segments of a
/// like energy. Never the moments: only the clips and their files' features (<see cref="HighlightFeatures"/>: the motion, the sound,
/// the people). Per second of the timeline an energy 0 … 1 (a clip whose file is not analysed counts as the middle), smoothed; the
/// segments start at the clips' cuts, split inside a long clip where the energy's level changes for long, then joined: neighbours of
/// one level, and anything shorter than <see cref="MinSegment"/> into its nearer neighbour. Pure.
/// </summary>
public static class FootageSegments
{
    /// <summary>The shortest segment (a track changing faster is no music bed).</summary>
    public static readonly MediaTime MinSegment = MediaTime.FromSeconds(25);

    /// <summary>A segment longer than this asks for tracks of this length at least.</summary>
    public static readonly MediaTime LongestAsked = MediaTime.FromSeconds(300);

    /// <summary>The smoothing window of the energy, seconds (a median: one cut or one shout does not change the level).</summary>
    public const int SmoothSeconds = 9;

    /// <summary>The energy of a second of an unanalysed file.</summary>
    public const double UnknownEnergy = 0.5;

    // The scales (to be calibrated on the owner's footage): the motion per second of a still tripod shot ≈ 0.005, of a fast pan or
    // quick cuts ≈ 0.15 and more (log scale between); the sound's loudest window −45 dB (quiet) … −15 dB (loud); people up to three.
    private const double MotionLow = 0.005, MotionHigh = 0.15;
    private const double LoudLow = -45, LoudHigh = -15;
    private const double MotionWeight = 0.6, SoundWeight = 0.3, PeopleWeight = 0.1;

    /// <summary>The mood words asked of the catalogue per level (the first is the one Openverse searches by).</summary>
    public static ImmutableArray<string> MoodTagsOf(MusicSpeed level) => level switch
    {
        MusicSpeed.VeryLow => ["calm", "peaceful", "relaxing", "ambient"],
        MusicSpeed.Low => ["calm", "chill", "soft", "dreamy"],
        MusicSpeed.Medium => ["happy", "positive", "uplifting"],
        MusicSpeed.High => ["energetic", "upbeat", "groove"],
        _ => ["energetic", "epic", "powerful", "action"],
    };

    /// <summary>The level of an energy.</summary>
    public static MusicSpeed LevelOf(double energy) => energy switch
    {
        < 0.2 => MusicSpeed.VeryLow,
        < 0.4 => MusicSpeed.Low,
        < 0.6 => MusicSpeed.Medium,
        < 0.8 => MusicSpeed.High,
        _ => MusicSpeed.VeryHigh,
    };

    /// <summary>The energy of one second of a file (0 … 1).</summary>
    public static double EnergyAt(HighlightFeatures features, int second)
    {
        ArgumentNullException.ThrowIfNull(features);
        if (second < 0 || second >= features.Seconds) return UnknownEnergy;
        var motion = features.Motion.IsDefault || features.Motion.Length != features.Seconds ? 0 : features.Motion[second];
        var m = motion <= MotionLow ? 0 : Math.Clamp(Math.Log(motion / MotionLow) / Math.Log(MotionHigh / MotionLow), 0, 1);
        var loud = features.LoudnessDb[second];
        var s = float.IsFinite(loud) ? Math.Clamp((loud - LoudLow) / (LoudHigh - LoudLow), 0, 1) : 0;
        var p = Math.Min(1, features.People[second] / 3.0);
        return MotionWeight * m + SoundWeight * s + PeopleWeight * p;
    }

    /// <summary>The video clips the suggestion covers: <paramref name="selected"/> ones, or with none selected every video clip of the
    /// timeline.</summary>
    public static IReadOnlyList<VideoClip> ClipsOf(Project project, IReadOnlyCollection<Guid>? selected)
    {
        ArgumentNullException.ThrowIfNull(project);
        var all = project.Timeline.VideoTracks.SelectMany(t => t.Clips).OfType<VideoClip>().Where(c => c.Duration > MediaTime.Zero).ToList();
        if (selected is not { Count: > 0 }) return all;
        var chosen = all.Where(c => selected.Contains(c.Id)).ToList();
        return chosen.Count > 0 ? chosen : all;
    }

    /// <summary>The segments of <paramref name="clips"/> (each run of touching or overlapping clips cut on its own; a gap between
    /// clips always ends a segment), in time order. <paramref name="features"/> by the clip's media asset.</summary>
    public static IReadOnlyList<MusicSegment> Of(IReadOnlyList<VideoClip> clips, IReadOnlyDictionary<Guid, HighlightFeatures> features)
    {
        ArgumentNullException.ThrowIfNull(clips);
        ArgumentNullException.ThrowIfNull(features);
        var segments = new List<MusicSegment>();
        foreach (var span in Spans(clips))
            segments.AddRange(OfSpan(span.Start, span.End, clips.Where(c => c.TimelineEnd > span.Start && c.TimelineStart < span.End).ToList(),
                features));
        return segments;
    }

    private static IEnumerable<(MediaTime Start, MediaTime End)> Spans(IReadOnlyList<VideoClip> clips)
    {
        MediaTime? start = null, end = null;
        foreach (var c in clips.OrderBy(c => c.TimelineStart))
        {
            if (start is null || c.TimelineStart > end!.Value)
            {
                if (start is not null) yield return (start.Value, end!.Value);
                (start, end) = (c.TimelineStart, c.TimelineEnd);
            }
            else if (c.TimelineEnd > end.Value) end = c.TimelineEnd;
        }
        if (start is not null) yield return (start.Value, end!.Value);
    }

    private static IEnumerable<MusicSegment> OfSpan(MediaTime start, MediaTime end, List<VideoClip> clips,
        IReadOnlyDictionary<Guid, HighlightFeatures> features)
    {
        var seconds = Math.Max(1, (int)Math.Ceiling((end - start).TotalSeconds));
        var raw = new double[seconds];
        for (var i = 0; i < seconds; i++)
        {
            var t = start + MediaTime.FromSeconds(i + 0.5);
            if (t >= end) t = end - new MediaTime(1);
            double? best = null;
            foreach (var c in clips)
            {
                if (t < c.TimelineStart || t >= c.TimelineEnd) continue;
                var e = features.TryGetValue(c.MediaAssetId, out var f)
                    ? EnergyAt(f, (int)Math.Floor(SourceAt(c, t).TotalSeconds))
                    : UnknownEnergy;
                best = Math.Max(best ?? 0, e);
            }
            raw[i] = best ?? UnknownEnergy;
        }
        var energy = Smooth(raw, SmoothSeconds);

        // The cuts: every clip start / end inside the span, as whole seconds from its start.
        var cuts = new SortedSet<int> { 0, seconds };
        foreach (var c in clips)
            foreach (var at in new[] { c.TimelineStart, c.TimelineEnd })
                if (at > start && at < end) cuts.Add((int)Math.Round((at - start).TotalSeconds));

        // Inside a long piece, a level held for at least MinSegment starts a new piece.
        var minSeconds = (int)Math.Round(MinSegment.TotalSeconds);
        var bounds = cuts.ToList();
        foreach (var (a, b) in bounds.Zip(bounds.Skip(1)).ToList())
        {
            var runStart = a;
            for (var i = a + 1; i <= b; i++)
            {
                if (i < b && LevelOf(energy[i]) == LevelOf(energy[i - 1])) continue;
                if (runStart > a && i - runStart >= minSeconds && runStart - a >= minSeconds) cuts.Add(runStart);
                runStart = i;
            }
        }

        var pieces = cuts.Zip(cuts.Skip(1)).Where(p => p.Second > p.First)
            .Select(p => new Piece(p.First, p.Second, Mean(energy, p.First, p.Second))).ToList();
        Join(pieces, energy, minSeconds);

        foreach (var p in pieces)
        {
            var level = LevelOf(p.Energy);
            var s = start + MediaTime.FromSeconds(p.From);
            var e = p.To >= seconds ? end : start + MediaTime.FromSeconds(p.To);
            yield return new MusicSegment(s, e, p.Energy, level, MoodTagsOf(level));
        }
    }

    private sealed record Piece(int From, int To, double Energy)
    {
        public int Length => To - From;
    }

    /// <summary>Joins neighbours of one level, then the shortest piece under the minimum into its neighbour of the nearer energy,
    /// until neither is left.</summary>
    private static void Join(List<Piece> pieces, double[] energy, int minSeconds)
    {
        while (pieces.Count > 1)
        {
            var same = Enumerable.Range(0, pieces.Count - 1)
                .FirstOrDefault(i => LevelOf(pieces[i].Energy) == LevelOf(pieces[i + 1].Energy), -1);
            if (same >= 0)
            {
                Merge(pieces, same, energy);
                continue;
            }
            var shortest = Enumerable.Range(0, pieces.Count).Where(i => pieces[i].Length < minSeconds)
                .OrderBy(i => pieces[i].Length).FirstOrDefault(-1);
            if (shortest < 0) break;
            var left = shortest > 0 ? Math.Abs(pieces[shortest - 1].Energy - pieces[shortest].Energy) : double.PositiveInfinity;
            var right = shortest < pieces.Count - 1 ? Math.Abs(pieces[shortest + 1].Energy - pieces[shortest].Energy) : double.PositiveInfinity;
            Merge(pieces, left <= right ? shortest - 1 : shortest, energy);
        }
    }

    private static void Merge(List<Piece> pieces, int i, double[] energy)
    {
        var (a, b) = (pieces[i], pieces[i + 1]);
        pieces[i] = new Piece(a.From, b.To, Mean(energy, a.From, b.To));
        pieces.RemoveAt(i + 1);
    }

    private static double Mean(double[] values, int from, int to)
    {
        from = Math.Clamp(from, 0, values.Length);
        to = Math.Clamp(to, from, values.Length);
        if (to == from) return UnknownEnergy;
        double sum = 0;
        for (var i = from; i < to; i++) sum += values[i];
        return sum / (to - from);
    }

    /// <summary>A running median of <paramref name="window"/> seconds (shorter at the ends).</summary>
    private static double[] Smooth(double[] values, int window)
    {
        var half = window / 2;
        var result = new double[values.Length];
        var buffer = new List<double>(window);
        for (var i = 0; i < values.Length; i++)
        {
            buffer.Clear();
            for (var j = Math.Max(0, i - half); j <= Math.Min(values.Length - 1, i + half); j++) buffer.Add(values[j]);
            buffer.Sort();
            result[i] = buffer.Count % 2 == 1 ? buffer[buffer.Count / 2] : 0.5 * (buffer[buffer.Count / 2 - 1] + buffer[buffer.Count / 2]);
        }
        return result;
    }

    /// <summary>The source time a clip shows at timeline time <paramref name="t"/> (its speed).</summary>
    private static MediaTime SourceAt(VideoClip clip, MediaTime t)
    {
        long a = clip.Speed.Numerator, b = clip.Speed.Denominator;
        return clip.SourceIn + new MediaTime((long)((Int128)(t - clip.TimelineStart).Ticks * a / b));
    }
}
