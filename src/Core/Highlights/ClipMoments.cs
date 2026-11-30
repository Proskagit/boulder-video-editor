using System.Collections.Immutable;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;

namespace AiVideoEditor.Core.Highlights;

/// <summary>A moment of a clip on the timeline (D082 §4): its timeline span (inside the clip), kind, reasons.</summary>
public readonly record struct ClipMoment(MediaTime TimelineStart, MediaTime TimelineEnd, HighlightKind Kind, HighlightReason Reasons);

/// <summary>
/// D082 §2: the moments of every video clip of a project — the gym lens for a clip with the FIT's route areas anchored to it (the
/// areas' spans on the timeline), else its file's found moments (<see cref="HighlightScoring"/>) mapped into the clip's source range at
/// its speed. A clip without either has none. Pure.
/// </summary>
public static class ClipMoments
{
    /// <summary>The clips with FIT route areas (the gym lens): their moments need no analysis.</summary>
    public static IReadOnlySet<Guid> GymClips(Project project) =>
        FitAreas(project).Select(a => a.AnchorClipId!.Value).ToHashSet();

    public static IReadOnlyDictionary<Guid, ImmutableArray<ClipMoment>> Of(Project project,
        IReadOnlyDictionary<Guid, ImmutableArray<HighlightMoment>> found)
    {
        var result = new Dictionary<Guid, ImmutableArray<ClipMoment>>();
        var areas = FitAreas(project).GroupBy(a => a.AnchorClipId!.Value).ToDictionary(g => g.Key, g => g.ToList());
        foreach (var clip in project.Timeline.VideoTracks.SelectMany(t => t.Clips).OfType<VideoClip>())
        {
            var moments = new List<ClipMoment>();
            if (areas.TryGetValue(clip.Id, out var mine))
            {
                foreach (var area in mine)
                {
                    var from = Max(area.TimelineStart, clip.TimelineStart);
                    var to = Min(area.TimelineEnd, clip.TimelineEnd);
                    if (to > from) moments.Add(new ClipMoment(from, to, HighlightKind.Attempt, HighlightReason.None));
                }
            }
            else if (found.TryGetValue(clip.MediaAssetId, out var fileMoments))
            {
                foreach (var m in fileMoments)
                {
                    var from = Max(m.From, clip.SourceIn);
                    var to = Min(m.To, clip.SourceOut);
                    if (to <= from) continue;
                    var start = clip.TimelineStart + OffsetOf(clip, from);
                    var end = Min(clip.TimelineStart + OffsetOf(clip, to), clip.TimelineEnd);
                    if (end > start) moments.Add(new ClipMoment(start, end, HighlightKind.Moment, m.Reasons));
                }
            }
            if (moments.Count > 0) result[clip.Id] = moments.OrderBy(m => m.TimelineStart).ToImmutableArray();
        }
        return result;
    }

    /// <summary>The FIT's route areas anchored to a video clip («Боулдер» with a FIT climb, D053).</summary>
    private static IEnumerable<TemplateClip> FitAreas(Project project)
    {
        var videos = project.Timeline.VideoTracks.SelectMany(t => t.Clips).OfType<VideoClip>().Select(c => c.Id).ToHashSet();
        return project.Timeline.VideoTracks.SelectMany(t => t.Clips).OfType<TemplateClip>()
            .Where(t => t.Kind == TemplateKind.Boulder && t.FitClimb is not null && t.AnchorClipId is { } a && videos.Contains(a));
    }

    /// <summary>The timeline offset from the clip's start of the frame showing source time <paramref name="source"/> (its speed).</summary>
    public static MediaTime OffsetOf(VideoClip clip, MediaTime source)
    {
        long a = clip.Speed.Numerator, b = clip.Speed.Denominator;
        return new MediaTime((long)((Int128)(source - clip.SourceIn).Ticks * b / a));
    }

    private static MediaTime Max(MediaTime a, MediaTime b) => a > b ? a : b;
    private static MediaTime Min(MediaTime a, MediaTime b) => a < b ? a : b;
}
