using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.Core.Music;

namespace AiVideoEditor.UI.Services;

/// <summary>
/// D086 Q6 А: the picked tracks on the timeline — each segment's track from its start, as long as the segment (or the track, when it is
/// shorter), with fades where the music changes (<see cref="JoinFade"/>), a softer start and a long end; the clips' own sound
/// untouched. One Undo step.
/// <para>Amendment 3 (the owner): on the nearest free audio track — from the top, the first one free under all the music, else the first
/// one free under each piece; a new track only when none is. Never a locked or muted track, nor one a ducking listens to (the voice).
/// What is on the timeline is never cut.</para>
/// </summary>
public static class MusicPlacement
{
    /// <summary>The fade out of a track and the fade in of the next where two segments meet.</summary>
    public static readonly MediaTime JoinFade = MediaTime.FromSeconds(1.5);

    /// <summary>The music's first fade in and its last fade out.</summary>
    public static readonly MediaTime StartFade = MediaTime.FromSeconds(1);
    public static readonly MediaTime EndFade = MediaTime.FromSeconds(3);

    public sealed record Item(MusicSegment Segment, Guid AssetId);

    /// <summary>Places <paramref name="items"/> (in time order) as one step; the result's clips are the new music clips.</summary>
    public static TimelineEditResult Place(ITimelineEditService edit, Project project, IReadOnlyList<Item> items)
    {
        ArgumentNullException.ThrowIfNull(edit);
        ArgumentNullException.ThrowIfNull(project);
        if (items.Count == 0) return TimelineEditResult.Unchanged();
        var ordered = items.OrderBy(i => i.Segment.Start).ToList();
        var rate = project.Settings.FrameRate;
        var clips = new List<Guid>();
        var result = edit.EditAsOneStep("Add Music", null, () =>
        {
            var results = new List<TimelineEditResult>();
            // Whole frames, as the edit places them: a free span is judged on exactly the frames the clip will take.
            var spans = ordered.Select(i => SpanOf(project, i, rate)).ToList();
            var common = FreeTracks(project).FirstOrDefault(t => spans.All(s => IsFree(t, s, rate)));
            for (var i = 0; i < ordered.Count; i++)
            {
                var (start, end) = spans[i];
                var track = common ?? FreeTracks(project).FirstOrDefault(t => IsFree(t, spans[i], rate));
                if (track is null)
                {
                    var before = project.Timeline.AudioTracks.Select(t => t.Id).ToHashSet();
                    var added = edit.AddTrack(TrackType.Audio);
                    results.Add(added);
                    if (!added.Success) return results;
                    track = project.Timeline.AudioTracks.First(t => !before.Contains(t.Id));
                }
                var length = MediaTime.FromFrame(end - start, rate);
                var placed = edit.OverwriteClip(ordered[i].AssetId, MediaTime.Zero, length, MediaTime.FromFrame(start, rate), track.Id);
                results.Add(placed);
                if (!placed.Success || placed.ClipIds.Count == 0) return results;
                var clipId = placed.ClipIds[0];
                clips.Add(clipId);
                var clip = track.Clips.FirstOrDefault(c => c.Id == clipId);
                var clipLength = clip?.Duration ?? length;
                var fadeIn = Frames(i == 0 ? StartFade : JoinFade, clipLength, rate);
                var fadeOut = Frames(i == ordered.Count - 1 ? EndFade : JoinFade, clipLength, rate);
                var faded = edit.SetClipProperties(clipId, new ClipPropertyChange { Fade = new FadeProperties(fadeIn, fadeOut) });
                if (!faded.NoChange) results.Add(faded);
                if (!faded.Success) return results;
            }
            return results;
        });
        return result.Success ? TimelineEditResult.Ok(clips, result.Message) : result;
    }

    /// <summary>The audio tracks the music may go on, from the top.</summary>
    private static IEnumerable<Track> FreeTracks(Project project)
    {
        var timeline = project.Timeline;
        return timeline.AudioTracks.Where(t => !t.IsLocked && !t.IsMuted &&
            !timeline.VideoTracks.Concat(timeline.AudioTracks).Any(d => d.Ducking?.SpeechTrackId == t.Id)).OrderBy(t => t.Order);
    }

    private static (long Start, long End) SpanOf(Project project, Item item, FrameRate rate)
    {
        long start = item.Segment.Start.ToNearestFrame(rate), end = item.Segment.End.ToNearestFrame(rate);
        var available = project.MediaAssets.FirstOrDefault(a => a.Id == item.AssetId)?.Metadata?.Duration.ToFrameFloor(rate) ?? end - start;
        return (start, start + Math.Max(1, Math.Min(end - start, available)));
    }

    private static bool IsFree(Track track, (long Start, long End) span, FrameRate rate) =>
        track.Clips.All(c => c.TimelineEnd.ToNearestFrame(rate) <= span.Start || c.TimelineStart.ToNearestFrame(rate) >= span.End);

    /// <summary>A fade as whole frames of the project's rate, at most a third of the clip.</summary>
    private static MediaTime Fade(MediaTime wanted, MediaTime clip) =>
        wanted.Ticks < clip.Ticks / 3 ? wanted : new MediaTime(clip.Ticks / 3);

    private static MediaTime Frames(MediaTime wanted, MediaTime clip, FrameRate rate)
    {
        var fade = Fade(wanted, clip);
        var frames = (long)Math.Floor(fade.Ticks / (double)MediaTime.FromFrame(1, rate).Ticks);
        return MediaTime.FromFrame(Math.Max(0, frames), rate);
    }
}
