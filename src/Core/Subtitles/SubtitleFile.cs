using System.Globalization;
using System.Text;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;

namespace AiVideoEditor.Core.Subtitles;

/// <summary>D087 Q3: the timeline's subtitles as a SubRip (.srt) text.</summary>
public static class SubtitleFile
{
    /// <summary>The subtitles, in time order.</summary>
    public static IReadOnlyList<TextClip> ClipsOf(Sequence sequence) =>
        sequence.VideoTracks.SelectMany(t => t.Clips).OfType<TextClip>().Where(c => c.IsSubtitle).OrderBy(c => c.TimelineStart).ToList();

    /// <summary>The subtitles of the spans — those that start there; the end of a neighbour's one over the cut is not theirs.</summary>
    public static IReadOnlyList<TextClip> Within(Sequence sequence, IReadOnlyList<(MediaTime From, MediaTime To)> spans) =>
        ClipsOf(sequence).Where(c => spans.Any(r => c.TimelineStart >= r.From && c.TimelineStart < r.To)).ToList();

    /// <summary>The subtitles of [<paramref name="from"/>, <paramref name="to"/>), their times from <paramref name="from"/>; empty: none.</summary>
    public static string Srt(Sequence sequence, MediaTime? from = null, MediaTime? to = null)
    {
        var zero = from ?? MediaTime.Zero;
        var text = new StringBuilder();
        var number = 0;
        foreach (var clip in ClipsOf(sequence))
        {
            var start = clip.TimelineStart > zero ? clip.TimelineStart : zero;
            var end = to is { } limit && limit < clip.TimelineEnd ? limit : clip.TimelineEnd;
            var lines = clip.Text.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
            if (end <= start || lines.Count == 0) continue;
            text.Append(++number).Append("\r\n").Append(Time(start - zero)).Append(" --> ").Append(Time(end - zero)).Append("\r\n")
                .Append(string.Join("\r\n", lines)).Append("\r\n\r\n");
        }
        return text.ToString();
    }

    private static string Time(MediaTime time) => time.ToTimeSpan() is var t
        ? string.Create(CultureInfo.InvariantCulture, $"{(int)t.TotalHours:00}:{t.Minutes:00}:{t.Seconds:00},{t.Milliseconds:000}") : "";
}
