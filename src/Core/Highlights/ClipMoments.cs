using System.Collections.Immutable;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;

namespace AiVideoEditor.Core.Highlights;

/// <summary>A moment of a clip on the timeline (D082 §4): its timeline span (inside the clip), kind, reasons.</summary>
public readonly record struct ClipMoment(MediaTime TimelineStart, MediaTime TimelineEnd, HighlightKind Kind, HighlightReason Reasons);

/// <summary>
/// D082 §2 (amendment 1): the moments of every video clip of a project — its file's found moments (the gym's climbing in the centre of
/// the frame, or the best pieces of any other video) mapped into the clip's source range at its speed. A clip whose file is not
/// analysed has none. Pure.
/// </summary>
public static class ClipMoments
{
    /// <summary>D082 amendment 1: a project with a FIT training attached is a gym session — its videos' moments are the climbing in the
    /// centre of the frame (<see cref="HighlightScoring.Climbing"/>); any other project's are the best pieces. The training's file need not
    /// be readable (the rule needs no watch data), so the answer never changes while the file is resolved or goes missing — only when a
    /// training is attached or removed, which refreshes the timeline.</summary>
    public static bool IsGym(Project project) => project.Training is not null;

    public static IReadOnlyDictionary<Guid, ImmutableArray<ClipMoment>> Of(Project project,
        IReadOnlyDictionary<Guid, ImmutableArray<HighlightMoment>> found)
    {
        var result = new Dictionary<Guid, ImmutableArray<ClipMoment>>();
        foreach (var clip in project.Timeline.VideoTracks.SelectMany(t => t.Clips).OfType<VideoClip>())
        {
            if (!found.TryGetValue(clip.MediaAssetId, out var fileMoments)) continue;
            var moments = new List<ClipMoment>();
            foreach (var m in fileMoments)
            {
                var from = Max(m.From, clip.SourceIn);
                var to = Min(m.To, clip.SourceOut);
                if (to <= from) continue;
                var start = clip.TimelineStart + OffsetOf(clip, from);
                var end = Min(clip.TimelineStart + OffsetOf(clip, to), clip.TimelineEnd);
                if (end > start)
                    moments.Add(new ClipMoment(start, end, m.Reasons.HasFlag(HighlightReason.Climbing) ? HighlightKind.Climbing : HighlightKind.Moment,
                        m.Reasons));
            }
            if (moments.Count > 0) result[clip.Id] = moments.OrderBy(m => m.TimelineStart).ToImmutableArray();
        }
        return result;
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
