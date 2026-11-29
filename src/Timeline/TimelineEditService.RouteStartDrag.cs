using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.Core.Localization;
using AiVideoEditor.Core.Playback;
using AiVideoEditor.Timeline.Commands;

namespace AiVideoEditor.Timeline;

// --- D083 §3: the route's start T dragged by its blue mark --------------------------------------------------------------
public sealed partial class TimelineEditService
{
    /// <summary>
    /// D083 §3 (the owner's answers Q1 A, Q2 A): the start <c>T</c> of the route area <paramref name="templateId"/> anchored to
    /// <paramref name="videoClipId"/> moved to the timeline frame <paramref name="t"/>, stopped inside the clip and the area's green
    /// (<c>max(Vs, Ps) ≤ T ≤ min(Ve − 1, S or Pe)</c>). Only <c>T</c> moves — the green, the lilac and the plate stay; every part
    /// of a split area gets it. A route with an orange moves the orange's end instead, exactly as dragging that end (D074 amendment
    /// 1: <c>T</c> is the orange's end). One Undo step; the same <c>T</c> — no step.
    /// </summary>
    public TimelineEditResult MoveRouteStart(Guid videoClipId, Guid templateId, MediaTime t)
    {
        if (MarkupClip(videoClipId, out var video) is { } clipError) return TimelineEditResult.Fail(clipError);
        var plan = new EditPlan(Sequence, Settings);
        var template = AnchoredTemplates(plan, video).FirstOrDefault(p => p.Id == templateId && p.Kind == TemplateKind.Boulder);
        if (template is null) return TimelineEditResult.Fail(Messages.RouteStart_NoArea);
        var track = plan.TrackOf(template);
        if (track.IsLocked) return TimelineEditResult.Fail(string.Format(Messages.Edit_TrackLocked, track.Name));
        var rate = plan.Rate;
        var target = t.ToNearestFrame(rate);
        var routeId = RouteIdOf(template, video);

        if (routeId is { } withOrange && RouteOverlays.OrangeEndOf(video, withOrange, rate) is { } orangeEnd)
        {
            var end = HoldAnimationRule.StartFrame(video.TimelineStart, video.SourceIn, video.Speed, orangeEnd, rate);
            return target == end ? TimelineEditResult.Unchanged() : EditOverlayStrip(videoClipId, OverlayStripHandle.OrangeEnd, target - end, withOrange);
        }

        long vs = video.TimelineStart.ToNearestFrame(rate), ve = video.TimelineEnd.ToNearestFrame(rate);
        var green = (routeId is { } id ? OverlayStripOf(videoClipId, id)?.Green : null)
                    ?? new FrameSpan(template.TimelineStart.ToNearestFrame(rate), template.TimelineEnd.ToNearestFrame(rate));
        long low = Math.Max(vs, green.Start), high = Math.Min(ve - 1, green.End);
        if (low > high) return TimelineEditResult.Fail(Messages.Layout_OutsideClip);
        var routeStart = HoldAnimationRule.SourceTimeAt(video.TimelineStart, video.SourceIn, video.Speed, Math.Clamp(target, low, high), rate);

        var parts = routeId is { } rid ? RouteTemplates(plan, video, rid).Where(p => p.Kind == TemplateKind.Boulder).ToList() : new List<TemplateClip>();
        if (!parts.Contains(template)) parts.Add(template);
        if (parts.Select(plan.TrackOf).FirstOrDefault(p => p.IsLocked) is { } locked)
            return TimelineEditResult.Fail(string.Format(Messages.Edit_TrackLocked, locked.Name));
        var starts = parts.Where(p => p.RouteStart != routeStart).Select(p => (p, p.RouteStart, (MediaTime?)routeStart)).ToList();
        if (starts.Count == 0) return TimelineEditResult.Unchanged();
        // Its own step: a lone property command would merge with an earlier edit (D017).
        var command = new CompositeCommand("Move Route Start", new IUndoableCommand[] { new SetRouteStartsCommand(starts) });
        ExecuteTracked(new NotifyingCommand(command, _projectService.NotifyTimelineChanged));
        return TimelineEditResult.Ok(new[] { video.Id, template.Id });
    }
}
