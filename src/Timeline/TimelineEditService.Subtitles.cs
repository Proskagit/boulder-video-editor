using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Composition;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.Core.Localization;
using AiVideoEditor.Core.Subtitles;

namespace AiVideoEditor.Timeline;

/// <summary>D087 §4: the recognised subtitles placed as text clips.</summary>
public sealed partial class TimelineEditService
{
    public TimelineEditResult SetSubtitles(IReadOnlyList<SubtitleCue> cues, IReadOnlyList<(MediaTime From, MediaTime To)> covered,
        Func<TextProperties, (double Width, double Height)> measureBox)
    {
        var plan = new EditPlan(Sequence, Settings);
        var rate = plan.Rate;
        var existing = SubtitleFile.ClipsOf(Sequence);
        var replaced = SubtitleFile.Within(Sequence, covered);
        if (CheckEditable(plan, replaced) is { } locked) return TimelineEditResult.Fail(locked);
        foreach (var clip in replaced) plan.Remove(clip);

        // The look the user gave the subtitles is kept; the first ones get the default.
        var canvas = new FrameSize(Settings.FrameWidth, Settings.FrameHeight);
        var model = existing.FirstOrDefault();
        var text = model is null ? SubtitleLayout.DefaultText(canvas) : TextProperties.Of(model)!.Value;
        var visual = model is null ? VisualProperties.Default : VisualProperties.Of(model)!.Value;
        var offset = model is null ? (0, 0) : SubtitleLayout.OffsetOf(canvas, text, visual, measureBox);
        var line = SubtitleLayout.LineLength(canvas, text.FontSize * visual.Scale);

        // Beside the kept subtitles, never over them.
        var busy = existing.Except(replaced).Select(c => (Start: c.TimelineStart.ToNearestFrame(rate), End: c.TimelineEnd.ToNearestFrame(rate))).ToList();
        var clips = new List<(TextClip Clip, long Start, long End)>();
        long free = 0;
        foreach (var cue in cues.OrderBy(c => c.Start))
        {
            long start = Math.Max(free, cue.Start.ToNearestFrame(rate)), end = cue.End.ToNearestFrame(rate);
            foreach (var b in busy)
            {
                if (b.Start <= start && b.End > start) start = b.End;
                else if (b.Start > start && b.Start < end) end = b.Start;
            }
            if (end <= start) continue;
            free = end;
            var t = text with { Text = SubtitleLayout.Wrap(cue.Text, line) };
            var v = SubtitleLayout.Place(canvas, t, visual, offset, measureBox);
            var clip = new TextClip
            {
                IsSubtitle = true, Text = t.Text, FontFamily = t.FontFamily, FontSize = t.FontSize, ColorHex = t.ColorHex, Alignment = t.Alignment,
                Bold = t.Bold, Italic = t.Italic, Outline = t.Outline, Background = t.Background, Shadow = t.Shadow, LineSpacing = t.LineSpacing,
                BoxWidth = t.BoxWidth, MotionIn = t.MotionIn, MotionOut = t.MotionOut,
                PositionX = v.PositionX, PositionY = v.PositionY, Scale = v.Scale, RotationDegrees = v.RotationDegrees, Opacity = v.Opacity
            };
            ClipState.FromFrames(start, end, MediaTime.Zero, rate).ApplyTo(clip);
            if (model is not null) (clip.FadeIn, clip.FadeOut) = EditPlan.Clamp(FadeProperties.Of(model), end - start, rate);
            clips.Add((clip, start, end));
        }
        if (clips.Count > 0)
        {
            // The subtitles' own track when it is free there, else a new one over everything.
            bool IsFree(Track track) => plan.EffectiveClips(track).All(c =>
                clips.All(n => c.State.End.ToNearestFrame(rate) <= n.Start || c.State.Start.ToNearestFrame(rate) >= n.End));
            var target = Sequence.VideoTracks.OrderByDescending(t => t.Order)
                .FirstOrDefault(t => !t.IsLocked && t != MainTrack && t.Clips.Any(c => c is TextClip { IsSubtitle: true }) && IsFree(t)) ?? TopNewVideoTrack(plan);
            foreach (var (clip, _, _) in clips) plan.Insert(target, clip);
        }
        if (plan.IsEmpty) return TimelineEditResult.Unchanged();
        if (Validate(plan) is { } error) return TimelineEditResult.Fail(string.Format(Messages.Edit_CantAddSubtitles, error));
        Commit(plan, "Add Subtitles");
        return TimelineEditResult.Ok(clips.Select(c => c.Clip.Id).ToList());
    }
}
