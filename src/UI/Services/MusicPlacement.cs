using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.Core.Music;

namespace AiVideoEditor.UI.Services;

/// <summary>
/// D086 Q6 А: the picked tracks on the timeline — a new audio track; each segment's track from its start, as long as the segment (or
/// the track, when it is shorter), with fades where the music changes (<see cref="JoinFade"/>), a softer start and a long end; the
/// clips' own sound untouched. One Undo step.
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
            var before = project.Timeline.AudioTracks.Select(t => t.Id).ToHashSet();
            var added = edit.AddTrack(TrackType.Audio);
            results.Add(added);
            if (!added.Success) return results;
            var track = project.Timeline.AudioTracks.FirstOrDefault(t => !before.Contains(t.Id));
            if (track is null)
            {
                results.Add(TimelineEditResult.Fail(Localization.Strings.Music_ApplyFailed));
                return results;
            }
            for (var i = 0; i < ordered.Count; i++)
            {
                var (segment, assetId) = (ordered[i].Segment, ordered[i].AssetId);
                var asset = project.MediaAssets.FirstOrDefault(a => a.Id == assetId);
                var available = asset?.Metadata?.Duration ?? segment.Duration;
                var length = available < segment.Duration ? available : segment.Duration;
                var placed = edit.OverwriteClip(assetId, MediaTime.Zero, length, segment.Start, track.Id);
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
