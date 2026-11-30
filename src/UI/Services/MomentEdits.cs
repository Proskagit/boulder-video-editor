using System.Collections.Immutable;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Highlights;
using AiVideoEditor.Core.Interfaces;

namespace AiVideoEditor.UI.Services;

/// <summary>What a moments' edit did: its result, the clips it changed and the clips it left because their track is locked.</summary>
public readonly record struct MomentEditOutcome(TimelineEditResult Result, int Clips, int Locked);

/// <summary>
/// D082 §4: the moments' two edits, each one Undo step made of the timeline's own edits (their rules: a linked sound goes with its
/// video, the magnetic main track closes the gaps, the anchored areas stay with their clips, a dissolve is never cut into — a cut
/// inside a dissolve's zone refuses the whole edit, nothing changes).
/// <list type="bullet">
/// <item><see cref="KeepOnlyMoments"/>: every given clip with moments is split at its moments' edges — on the project's frame grid,
/// as <c>Split</c> judges them (a cut on the clip's edge or two cuts on one frame are one or none) — and the pieces outside them are
/// deleted; the clips are done from the last to the first, so an edit never moves a clip still to be done.</item>
/// <item><see cref="DeleteClipsWithoutMoments"/>: the given clips that were looked at (the gym's, or their file analysed) and have no
/// moment inside are deleted; a clip not looked at is never deleted.</item>
/// </list>
/// Clips on a locked track are left out of both (refinement of D082 §4, 2026-11-30: the rest is done, the message says how many).
/// </summary>
public static class MomentEdits
{
    public const string KeepDescription = "Keep Only Moments";
    public const string DeleteDescription = "Delete Clips Without Moments";

    public static MomentEditOutcome KeepOnlyMoments(ITimelineEditService edit, IProjectService projects,
        IReadOnlyCollection<Guid> clipIds, IReadOnlyDictionary<Guid, ImmutableArray<ClipMoment>> moments)
    {
        var project = projects.Current;
        var rate = project.Settings.FrameRate;
        var asked = Videos(project).Where(x => clipIds.Contains(x.Clip.Id) && moments.TryGetValue(x.Clip.Id, out var m) && m.Length > 0).ToList();
        var locked = asked.Count(x => x.Track.IsLocked);
        var targets = asked.Where(x => !x.Track.IsLocked && HasOutside(x.Clip, moments[x.Clip.Id], rate))
            .OrderByDescending(x => x.Clip.TimelineStart).Select(x => (x.Clip.Id, TrackId: x.Track.Id, Moments: moments[x.Clip.Id])).ToList();
        if (targets.Count == 0) return new MomentEditOutcome(TimelineEditResult.Unchanged(), 0, locked);
        var changed = 0;
        var result = edit.EditAsOneStep(KeepDescription, null, () =>
        {
            changed = 0;
            var steps = new List<TimelineEditResult>();
            foreach (var (clipId, trackId, clipMoments) in targets)
            {
                if (Find(projects.Current, clipId) is not { } clip) continue;
                var (start, end, asset) = (clip.TimelineStart, clip.TimelineEnd, clip.MediaAssetId);
                // From the right: every piece left of a cut is still the clip itself.
                foreach (var cut in Cuts(clip, clipMoments, rate).OrderByDescending(t => t))
                {
                    var split = edit.Split(cut, new[] { clipId });
                    steps.Add(split);
                    if (!split.Success) return steps;
                }
                var pieces = projects.Current.Timeline.VideoTracks.Where(t => t.Id == trackId).SelectMany(t => t.Clips).OfType<VideoClip>()
                    .Where(c => c.MediaAssetId == asset && c.TimelineStart >= start && c.TimelineEnd <= end).ToList();
                var outside = pieces.Where(p => !Inside(Mid(p), clipMoments)).Select(p => p.Id).ToList();
                if (outside.Count > 0)
                {
                    var delete = edit.DeleteClips(outside);
                    steps.Add(delete);
                    if (!delete.Success) return steps;
                }
                changed++;
            }
            return steps;
        });
        return new MomentEditOutcome(result, result.Success && !result.NoChange ? changed : 0, locked);
    }

    public static MomentEditOutcome DeleteClipsWithoutMoments(ITimelineEditService edit, Project project,
        IReadOnlyCollection<Guid> clipIds, IReadOnlyDictionary<Guid, ImmutableArray<ClipMoment>> moments, Func<VideoClip, bool> lookedAt)
    {
        var empty = Videos(project)
            .Where(x => clipIds.Contains(x.Clip.Id) && lookedAt(x.Clip) && !(moments.TryGetValue(x.Clip.Id, out var m) && m.Length > 0)).ToList();
        var locked = empty.Count(x => x.Track.IsLocked);
        var ids = empty.Where(x => !x.Track.IsLocked).Select(x => x.Clip.Id).ToList();
        if (ids.Count == 0) return new MomentEditOutcome(TimelineEditResult.Unchanged(), 0, locked);
        var result = edit.EditAsOneStep(DeleteDescription, null, () => new[] { edit.DeleteClips(ids) });
        return new MomentEditOutcome(result, result.Success && !result.NoChange ? ids.Count : 0, locked);
    }

    /// <summary>The moments' edges strictly inside the clip on the frame grid (the frame <c>Split</c> snaps to), one per frame.</summary>
    internal static List<MediaTime> Cuts(VideoClip clip, ImmutableArray<ClipMoment> moments, FrameRate rate)
    {
        long first = clip.TimelineStart.ToNearestFrame(rate), last = clip.TimelineEnd.ToNearestFrame(rate);
        return moments.SelectMany(m => new[] { m.TimelineStart, m.TimelineEnd }).Select(t => t.ToNearestFrame(rate))
            .Where(f => f > first && f < last).Distinct().Select(f => MediaTime.FromFrame(f, rate)).ToList();
    }

    /// <summary>Some whole frame of the clip lies outside every moment (a clip its moments cover is left as it is).</summary>
    private static bool HasOutside(VideoClip clip, ImmutableArray<ClipMoment> moments, FrameRate rate)
    {
        long first = clip.TimelineStart.ToNearestFrame(rate), last = clip.TimelineEnd.ToNearestFrame(rate);
        var bounds = moments.Select(m => (m.TimelineStart.ToNearestFrame(rate), m.TimelineEnd.ToNearestFrame(rate))).OrderBy(b => b.Item1).ToList();
        var at = first;
        foreach (var (a, b) in bounds)
        {
            if (a > at) return true;
            at = Math.Max(at, b);
            if (at >= last) return false;
        }
        return at < last;
    }

    private static bool Inside(MediaTime t, ImmutableArray<ClipMoment> moments) => moments.Any(m => t >= m.TimelineStart && t <= m.TimelineEnd);

    private static MediaTime Mid(Clip clip) => new((clip.TimelineStart.Ticks + clip.TimelineEnd.Ticks) / 2);

    private static IEnumerable<(VideoClip Clip, Track Track)> Videos(Project project) =>
        project.Timeline.VideoTracks.SelectMany(t => t.Clips.OfType<VideoClip>().Select(c => (c, t)));

    private static VideoClip? Find(Project project, Guid id) =>
        project.Timeline.VideoTracks.SelectMany(t => t.Clips).OfType<VideoClip>().FirstOrDefault(c => c.Id == id);
}
