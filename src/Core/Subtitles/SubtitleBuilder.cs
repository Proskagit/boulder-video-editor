using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;

namespace AiVideoEditor.Core.Subtitles;

/// <summary>D087 §4: from the clips' speech to the subtitles on the timeline. Pure.</summary>
public static class SubtitleBuilder
{
    private static readonly MediaTime MaxDuration = MediaTime.FromSeconds(6);
    private static readonly MediaTime MinDuration = MediaTime.FromSeconds(1);

    /// <summary>The least a part gets inside its clip: the model may give its last words no time at all.</summary>
    private static readonly MediaTime Least = MediaTime.FromSeconds(0.3);

    private static readonly MediaTime Pause = MediaTime.FromSeconds(0.8);

    /// <summary>The clips whose speech gets subtitles: the selected ones, else every video clip and every unlinked sound of a video (a
    /// music file's singing only when it is selected). Only clips that are heard.</summary>
    public static IReadOnlyList<MediaBackedClip> ClipsOf(Project project, IReadOnlyCollection<Guid>? selected)
    {
        var assets = project.MediaAssets.ToDictionary(a => a.Id);
        var timeline = project.Timeline;
        var anySolo = timeline.VideoTracks.Concat(timeline.AudioTracks).Any(t => t.IsSolo);
        var clips = timeline.VideoTracks.Concat(timeline.AudioTracks).Where(t => !t.IsMuted && (!anySolo || t.IsSolo) && t.Volume > 0).SelectMany(t => t.Clips).OfType<MediaBackedClip>()
            .Where(c => assets.TryGetValue(c.MediaAssetId, out var asset) && !asset.IsMissing && asset.Metadata?.AudioCodec is not null && !AudioProperties.IsSilencedBySpeed(c) && c switch
            {
                VideoClip v => !v.IsMuted && !v.IsAudioDetached && v.Volume > 0,
                AudioClip a => !a.IsMuted && a.Volume > 0,
                _ => false
            })
            .OrderBy(c => c.TimelineStart).ToList();
        if (selected is { Count: > 0 })
        {
            // A video whose sound was unlinked stands for that sound.
            var links = timeline.VideoTracks.SelectMany(t => t.Clips).OfType<VideoClip>()
                .Where(v => selected.Contains(v.Id) && v.IsAudioDetached && v.LinkId is not null).Select(v => v.LinkId).ToHashSet();
            var chosen = timeline.VideoTracks.Concat(timeline.AudioTracks).SelectMany(t => t.Clips)
                .Any(c => c is VideoClip or AudioClip && selected.Contains(c.Id));
            if (chosen) return clips.Where(c => selected.Contains(c.Id) || (c is AudioClip && c.LinkId is not null && links.Contains(c.LinkId))).ToList();
        }
        return clips.Where(c => c is VideoClip || assets[c.MediaAssetId].Kind == MediaKind.Video).ToList();
    }

    /// <param name="line">The letters of a line (<see cref="SubtitleLayout.LineLength"/>); a subtitle has at most two.</param>
    public static IReadOnlyList<SubtitleCue> Cues(IEnumerable<MediaBackedClip> clips, IReadOnlyDictionary<Guid, IReadOnlyList<SpokenPhrase>> speech, int line)
    {
        var cues = new List<Placed>();
        foreach (var clip in clips)
        {
            if (!speech.TryGetValue(clip.MediaAssetId, out var phrases)) continue;
            foreach (var phrase in phrases)
            {
                // A word belongs to the clip that has its middle.
                var words = phrase.Words.Where(w => Middle(w) >= clip.SourceIn && Middle(w) < clip.SourceOut).ToList();
                foreach (var part in Split(words, clip, line))
                {
                    var start = Max(clip.TimelineStart, OnTimeline(clip, part[0].Start));
                    var end = Min(clip.TimelineEnd, OnTimeline(clip, part[^1].End));
                    if (end - start < Least) end = Min(clip.TimelineEnd, start + Least);
                    if (end - start < Least) start = Max(clip.TimelineStart, end - Least);
                    cues.Add(new Placed(new SubtitleCue(start, end, string.Join(' ', part.Select(w => w.Text))), clip.TimelineStart, clip.TimelineEnd));
                }
            }
        }
        return Arrange(cues, line);
    }

    /// <summary>A subtitle and its clip's span.</summary>
    private sealed record Placed(SubtitleCue Cue, MediaTime From, MediaTime To);

    private static bool Fits(string text, int line) => SubtitleLayout.Wrap(text, line).Count(c => c == '\n') < 2;

    /// <summary>A phrase cut at its pauses and sentences, then into equal parts that fit the two lines and the longest time.</summary>
    private static IEnumerable<List<SpokenWord>> Split(List<SpokenWord> words, MediaBackedClip clip, int line)
    {
        var letters = 2 * line;
        var sentence = new List<SpokenWord>();
        for (var i = 0; i < words.Count; i++)
        {
            sentence.Add(words[i]);
            var last = i == words.Count - 1;
            if (!last && words[i + 1].Start - words[i].End < Pause && !(".!?…".Contains(words[i].Text[^1]) && Length(sentence) > letters / 3)) continue;
            var time = OnTimeline(clip, sentence[^1].End) - OnTimeline(clip, sentence[0].Start);
            // Two lines broken at words hold a little less than 2 × the line.
            var parts = Math.Max((int)Math.Ceiling(Length(sentence) / (0.9 * letters)), (int)Math.Ceiling(time.Ticks / (double)MaxDuration.Ticks));
            parts = Math.Max(1, parts);
            var pieces = SubtitleLayout.Pieces(sentence, w => w.Text.Length, parts);
            while (parts < sentence.Count && !pieces.All(p => Fits(string.Join(' ', p.Select(w => w.Text)), line)))
                pieces = SubtitleLayout.Pieces(sentence, w => w.Text.Length, ++parts);
            foreach (var piece in pieces) yield return piece;
            sentence = new List<SpokenWord>();
        }
    }

    private static int Length(List<SpokenWord> words) => words.Sum(w => w.Text.Length + 1) - 1;

    /// <summary>One after another: two at once (a split screen) are joined or follow each other; a short one stays for
    /// <see cref="MinDuration"/> when its neighbours leave room — never over its clip's edge: there it would be the next clip's.</summary>
    private static IReadOnlyList<SubtitleCue> Arrange(List<Placed> cues, int line)
    {
        var result = new List<Placed>();
        foreach (var placed in cues.OrderBy(c => c.Cue.Start).ThenBy(c => c.Cue.End))
        {
            var cue = placed.Cue;
            if (result.Count > 0 && cue.Start < result[^1].Cue.End)
            {
                var before = result[^1].Cue;
                if (cue.Start - before.Start >= MinDuration) result[^1] = result[^1] with { Cue = before with { End = cue.Start } };
                else if (cue.End - before.End >= MinDuration)
                {
                    result.Add(placed with { Cue = cue with { Start = before.End } });
                    continue;
                }
                else
                {
                    if (string.Equals(before.Text, cue.Text, StringComparison.OrdinalIgnoreCase)) continue;
                    var end = Max(before.End, cue.End);
                    var both = before.Text + " " + cue.Text;
                    if (Fits(both, line))
                    {
                        result[^1] = result[^1] with { Cue = new SubtitleCue(before.Start, end, both) };
                        continue;
                    }
                    var half = new MediaTime((before.Start.Ticks + end.Ticks) / 2);
                    result[^1] = result[^1] with { Cue = before with { End = half } };
                    result.Add(placed with { Cue = cue with { Start = half, End = end } });
                    continue;
                }
            }
            result.Add(placed);
        }
        for (var i = 0; i < result.Count; i++)
        {
            var (cue, from, to) = result[i];
            var longer = Min(to, cue.Start + MinDuration);
            if (i + 1 < result.Count) longer = Min(longer, result[i + 1].Cue.Start);
            if (longer > cue.End) cue = cue with { End = longer };
            var earlier = Max(from, cue.End - MinDuration);
            if (i > 0) earlier = Max(earlier, result[i - 1].Cue.End);
            if (cue.End == to && earlier < cue.Start) cue = cue with { Start = earlier };   // at the cut: a little before its word
            result[i] = result[i] with { Cue = cue };
        }
        return result.Select(r => r.Cue).ToList();
    }

    private static MediaTime Middle(SpokenWord w) => new((w.Start.Ticks + w.End.Ticks) / 2);

    private static MediaTime OnTimeline(MediaBackedClip clip, MediaTime source) =>
        clip.TimelineStart + new MediaTime((long)((Int128)(source - clip.SourceIn).Ticks * clip.Speed.Denominator / clip.Speed.Numerator));

    private static MediaTime Max(MediaTime a, MediaTime b) => a > b ? a : b;
    private static MediaTime Min(MediaTime a, MediaTime b) => a < b ? a : b;
}
