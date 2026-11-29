using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Playback;
using AiVideoEditor.UI.Common;
using AiVideoEditor.UI.Localization;

namespace AiVideoEditor.UI.ViewModels.Panels;

/// <summary>A route's start <c>T</c> on its video clip (D056 §4): its frame in pixels from the clip's left edge and its
/// tooltip; editor only — never in Preview or export. D083 §3: the route area it belongs to (<paramref name="TemplateId"/>) —
/// the mark drags.</summary>
public sealed record RouteStartGlyph(double Left, string Tip, Guid TemplateId = default);

/// <summary>
/// D056 §4 (the owner's decision of 2026-11-09) on the timeline: every route area — a «Боулдер» anchored to a video clip,
/// laid out by hand or made from the FIT — shows its computed start <c>T</c> as a blue mark on its video clip; it comes with
/// the area and goes with it. The FIT marks of D051 are no longer drawn on the clips (their data, the calibration and their
/// actions in the Inspector are unchanged).
/// </summary>
public sealed partial class TimelineViewModel
{
    /// <summary>The colour of the start mark <c>T</c> (the blue the FIT's proposed marks had).</summary>
    public const string RouteStartHex = "#29B6F6";

    private void RefreshRouteStartMarks()
    {
        var clips = _projectService.Current.Timeline.VideoTracks.SelectMany(t => t.Clips).ToList();
        foreach (var vm in _clipViewModels.Values)
        {
            if (vm.Clip is not VideoClip clip)
            {
                vm.RouteStartMarks = Array.Empty<RouteStartGlyph>();
                continue;
            }
            var glyphs = new List<RouteStartGlyph>();
            long start = clip.TimelineStart.ToNearestFrame(FrameRate), end = clip.TimelineEnd.ToNearestFrame(FrameRate);
            var seen = new HashSet<long>();
            foreach (var area in RouteOverlays.AnchoredTo(clip, clips).Where(t => t.Kind == TemplateKind.Boulder))
            {
                if (RouteOverlays.RouteStartOf(area, clip, FrameRate) is not { } t) continue;
                var frame = HoldAnimationRule.StartFrame(clip.TimelineStart, clip.SourceIn, clip.Speed, t, FrameRate);
                if (frame < start || frame >= end || !seen.Add(frame)) continue;   // a split area: one mark
                var left = TimelineCoordinateMapper.TimeToX(MediaTime.FromFrame(frame, FrameRate) - clip.TimelineStart, PixelsPerSecond);
                glyphs.Add(new RouteStartGlyph(left, string.Format(Strings.Timeline_RouteStartMark, Timecode(frame)), area.Id));
            }
            vm.RouteStartMarks = glyphs;
        }
    }

    // --- D083 §3 (the owner's answers Q1 A, Q2 A): the blue mark drags ----------------------------------------------------

    private (TimelineClipViewModel Clip, RouteStartGlyph Glyph, double PressX, long Low, long High)? _routeStartDrag;

    public bool IsRouteStartDragging => _routeStartDrag is not null;

    /// <summary>A press on the blue mark <c>T</c>: the drag starts (false — not editable here: the press is the clip's).</summary>
    public bool BeginRouteStartDrag(TimelineClipViewModel vm, RouteStartGlyph glyph, double contentX)
    {
        if (vm.Clip is not VideoClip video || glyph.TemplateId == Guid.Empty || !CanEdit() || TrackOf(vm) is { IsLocked: true }) return false;
        // Where the edit service will stop it: the area's green (without the lilac) when the route has no orange; else the clip.
        long low = video.TimelineStart.ToNearestFrame(FrameRate), high = video.TimelineEnd.ToNearestFrame(FrameRate) - 1;
        if (RouteOverlays.AnchoredTo(video, _projectService.Current.Timeline.VideoTracks.SelectMany(t => t.Clips))
                .FirstOrDefault(t => t.Id == glyph.TemplateId) is { } area && RouteOverlays.RouteIdOf(area, video) is { } route &&
            RouteOverlays.OrangeEndOf(video, route, FrameRate) is null && _edit.OverlayStripOf(video.Id, route)?.Green is { } green)
            (low, high) = (Math.Max(low, green.Start), Math.Min(high, green.End));
        _routeStartDrag = (vm, glyph, contentX, low, Math.Max(low, high));
        return true;
    }

    /// <summary>The mark follows the pointer frame by frame inside its clip; it sticks to the playhead and (with «Притягивать начало
    /// трассы к отрыву» on) to the lift-offs found nearby. The edit service stops it at the area's green on the release.</summary>
    public void UpdateRouteStartDrag(double contentX)
    {
        if (_routeStartDrag is not { } drag || drag.Clip.Clip is not VideoClip video) return;
        var left = Math.Clamp(drag.Glyph.Left + contentX - drag.PressX, 0, Math.Max(0, drag.Clip.Width - 1));
        var frame = RouteStartSnap(video, FrameAt(drag.Clip, left));
        frame = MediaTime.FromFrame(Math.Clamp(frame.ToNearestFrame(FrameRate), drag.Low, drag.High), FrameRate);
        var x = TimelineCoordinateMapper.TimeToX(frame - video.TimelineStart, PixelsPerSecond);
        drag.Clip.RouteStartMarks = drag.Clip.RouteStartMarks.Select(m => m.TemplateId == drag.Glyph.TemplateId ? m with { Left = x } : m).ToList();
        drag.Clip.StripText = string.Format(Strings.Timeline_RouteStartMoving, Timecode(frame.ToNearestFrame(FrameRate)));
        drag.Clip.IsStripInvalid = false;
    }

    /// <summary>The release: <c>T</c> moves to the frame under the mark (one undo step); a click without a move edits nothing.</summary>
    public void EndRouteStartDrag()
    {
        if (_routeStartDrag is not { } drag) return;
        _routeStartDrag = null;
        drag.Clip.StripText = null;
        IsSnapIndicatorVisible = false;
        var shown = drag.Clip.RouteStartMarks.FirstOrDefault(m => m.TemplateId == drag.Glyph.TemplateId);
        if (shown is not null && Math.Abs(shown.Left - drag.Glyph.Left) >= 0.5 && CanEdit())
            Report(_edit.MoveRouteStart(drag.Clip.Id, drag.Glyph.TemplateId, FrameAt(drag.Clip, shown.Left)));
        RefreshRouteStartMarks();
    }

    public void CancelRouteStartDrag()
    {
        if (_routeStartDrag is not { } drag) return;
        _routeStartDrag = null;
        drag.Clip.StripText = null;
        IsSnapIndicatorVisible = false;
        RefreshRouteStartMarks();
    }

    /// <summary>Q2 A: the nearest of the playhead and the clip's lift-offs (D078's setting on) within the snap tolerance, else
    /// <paramref name="frame"/>.</summary>
    private MediaTime RouteStartSnap(VideoClip video, MediaTime frame)
    {
        IsSnapIndicatorVisible = false;
        if (!SnappingEnabled) return frame;
        var targets = new List<MediaTime> { MediaTime.FromFrame(Playhead.ToNearestFrame(FrameRate), FrameRate) };
        if (_attemptEvents is not null)
            foreach (var lift in _attemptEvents.LiftOffsAround(video, SourceAt(video, frame)))
                targets.Add(MediaTime.FromFrame(HoldAnimationRule.StartFrame(video.TimelineStart, video.SourceIn, video.Speed, lift, FrameRate), FrameRate));
        var tolerance = TimelineCoordinateMapper.XToTime(SnapTolerancePixels, PixelsPerSecond).Ticks;
        MediaTime? best = null;
        foreach (var at in targets)
        {
            if (at < video.TimelineStart || at >= video.TimelineEnd) continue;
            var d = Math.Abs((at - frame).Ticks);
            if (d <= tolerance && (best is not { } b || d < Math.Abs((b - frame).Ticks))) best = at;
        }
        if (best is not { } snapped) return frame;
        SnapIndicatorX = TimelineCoordinateMapper.TimeToX(snapped, PixelsPerSecond);
        IsSnapIndicatorVisible = true;
        return snapped;
    }
}
