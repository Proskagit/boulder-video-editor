using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.UI.Common;
using AiVideoEditor.UI.Localization;
using AiVideoEditor.UI.ViewModels.Panels;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace AiVideoEditor.UI.Views.Panels;

/// <summary>
/// View glue only: translates pointer, wheel and drag-drop events into content-space
/// coordinates and calls <see cref="TimelineViewModel"/>. No timeline logic here —
/// hit-testing decides *what* was pressed (ruler, clip body, trim handle, empty lane);
/// the view model decides what that means.
/// </summary>
public partial class TimelineView : UserControl
{
    private TimelineViewModel? _viewModel;
    private bool _scrubbing;
    private TimelineClipViewModel? _pressedClip;
    private bool _pressedWithToggle;
    private bool _gestureStarted;
    private bool _marqueeStarted;

    // D037 §4: while a drag is near an edge of the view, a timer scrolls it and replays the pointer at the same view place.
    private readonly DispatcherTimer _autoScroll = new() { Interval = TimeSpan.FromMilliseconds(16) };
    // D048 §4.2: the strip handle pressed (its gesture runs in the view model like a trim).
    private (TimelineClipViewModel Clip, OverlayStripHandle Handle)? _pressedStrip;

    /// <summary>D061 amendment 1: an edge of a followed part is being dragged.</summary>
    private bool _pressedFollow;
    private bool _pressedKeyframe;
    private bool _pressedRouteStart;   // D083 §3
    /// <summary>D064 §2: the clip's rectangle whose volume line, point or fade handle is being dragged.</summary>
    private Control? _pressedVolume;
    private Control? _volumeHoverTarget;
    private static readonly Cursor VerticalCursor = new(StandardCursorType.SizeNorthSouth);
    private static readonly Cursor HandCursor = new(StandardCursorType.Hand);
    private TimelineClipViewModel? _pressedTemplate;   // variant B: the «Боулдер» the strip press was on
    // Variant B (D048 §4.1 / §4.2): the plate (or its overflow) whose cursor and tooltip the pointer currently sets.
    private Control? _stripHoverTarget;
    private static readonly Cursor ResizeCursor = new(StandardCursorType.SizeWestEast);
    private static readonly Cursor MoveCursor = new(StandardCursorType.SizeAll);

    private double _pointerViewportX;
    private double _pointerLanesY;

    public TimelineView()
    {
        InitializeComponent();
        // D068 amendment 1: «Пульс» in the template menu follows the training, read when the menu opens.
        if (Resources["TemplateMenu"] is MenuFlyout templates)
            templates.Opening += (_, _) => (DataContext as TimelineViewModel)?.RefreshTemplateMenu();

        ContentScroll.ScrollChanged += (_, _) => SyncViewport();
        MarkerLabelBox.AddHandler(KeyDownEvent, (_, e) =>
        {
            if (_viewModel is null) return;
            if (e.Key == Key.Enter) { _viewModel.CommitMarkerLabelCommand.Execute(null); Focus(); e.Handled = true; }
            else if (e.Key == Key.Escape) { _viewModel.CancelMarkerLabelCommand.Execute(null); Focus(); e.Handled = true; }
        }, RoutingStrategies.Tunnel);
        MarkerLabelBox.LostFocus += (_, _) => _viewModel?.CommitMarkerLabelCommand.Execute(null);
        // D058 §1: the scroll bar dragged while playing pauses the following (a press on the tracks or the ruler does not).
        ContentScroll.AddHandler(PointerPressedEvent, (_, e) =>
        {
            if (e.Source is Avalonia.Visual source && source.FindAncestorOfType<Avalonia.Controls.Primitives.ScrollBar>(includeSelf: true) is not null)
                _viewModel?.SuspendFollowing();
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel, handledEventsToo: true);
        ContentScroll.SizeChanged += (_, _) => SyncViewport();
        // D083 §1: the headers' extent grows a layout pass later (the scroll bar's pad): catch up with the tracks' offset then.
        HeaderScroll.ScrollChanged += (_, _) =>
        {
            if (Math.Abs(HeaderScroll.Offset.Y - ContentScroll.Offset.Y) > 0.5) HeaderScroll.Offset = new Vector(0, ContentScroll.Offset.Y);
            PinHeaderCorner();
        };

        Ruler.PointerPressed += OnRulerPressed;
        Ruler.PointerMoved += OnRulerMoved;
        Ruler.PointerReleased += (_, _) => EndRulerScrub();
        Ruler.PointerCaptureLost += (_, _) => EndRulerScrub();

        TrackRows.PointerPressed += OnTracksPressed;
        TrackRows.PointerMoved += OnTracksMoved;
        TrackRows.PointerReleased += OnTracksReleased;
        TrackRows.PointerExited += (_, _) => { ClearStripHover(); if (!_pressedZone) TrackRows.Cursor = null; if (_volumeHoverTarget is { } v) { v.Cursor = null; ToolTip.SetTip(v, null); _volumeHoverTarget = null; } };
        TrackRows.PointerCaptureLost += (_, _) =>
        {
            if (_pressedClip is not null || _pressedStrip is not null || _pressedFollow || _pressedKeyframe || _pressedRouteStart || _pressedVolume is not null || _pressedZone) CancelGesture();
            if (_marqueeStarted) CancelMarquee();
        };

        TrackRows.AddHandler(DragDrop.DragOverEvent, OnDragOver);
        TrackRows.AddHandler(DragDrop.DragLeaveEvent, (_, _) => _viewModel?.ClearDropTargets());
        TrackRows.AddHandler(DragDrop.DropEvent, OnDrop);

        _autoScroll.Tick += (_, _) => AutoScrollTick();

        // Tunnel so Ctrl+wheel zooms instead of letting the ScrollViewer scroll first.
        ContentScroll.AddHandler(PointerWheelChangedEvent, OnWheel, RoutingStrategies.Tunnel);

        // D085 §2: the middle button held drags the timeline like a canvas (tunnel: before the ruler's and the tracks' own handlers).
        ContentScroll.AddHandler(PointerPressedEvent, OnPanPressed, RoutingStrategies.Tunnel);
        ContentScroll.AddHandler(PointerMovedEvent, OnPanMoved, RoutingStrategies.Tunnel);
        ContentScroll.AddHandler(PointerReleasedEvent, OnPanReleased, RoutingStrategies.Tunnel);
        ContentScroll.PointerCaptureLost += (_, _) => EndPan();
    }

    // --- D085 §2: the middle-button pan ------------------------------------------------------------------------------------

    private static readonly Cursor PanCursor = new(StandardCursorType.SizeAll);
    /// <summary>The pointer's last place while panning (viewport coordinates); null when not panning.</summary>
    private Point? _panPointer;

    private void OnPanPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_viewModel is null || _panPointer is not null || !TimelinePan.Starts(e.GetCurrentPoint(ContentScroll).Properties)) return;
        // (A left- or right-button gesture still held makes Starts false: the button is pressed with it.)
        _panPointer = e.GetPosition(ContentScroll);
        _viewModel.SuspendFollowing();                // D058 §1: the user moves the view while playing
        TrackRows.Cursor = null;
        ContentScroll.Cursor = PanCursor;
        e.Pointer.Capture(ContentScroll);
        e.Handled = true;
    }

    private void OnPanMoved(object? sender, PointerEventArgs e)
    {
        if (_panPointer is not { } last) return;
        // A release that never arrived (the capture taken away without its event): the pan ends with the button up.
        if (!e.GetCurrentPoint(ContentScroll).Properties.IsMiddleButtonPressed) { EndPan(); return; }
        var pointer = e.GetPosition(ContentScroll);
        // From the pointer's last place and the current offset: a zoom or a scroll during the drag is kept, not undone.
        ContentScroll.Offset = TimelinePan.Offset(ContentScroll.Offset, last, pointer, ContentScroll.Extent, ContentScroll.Viewport);
        _panPointer = pointer;
        e.Handled = true;
    }

    private void OnPanReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_panPointer is null || e.InitialPressMouseButton != MouseButton.Middle) return;
        e.Handled = true;
        e.Pointer.Capture(null);   // → PointerCaptureLost → EndPan
        EndPan();
    }

    private void EndPan()
    {
        if (_panPointer is null) return;
        _panPointer = null;
        ContentScroll.Cursor = null;
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_viewModel is not null)
        {
            _viewModel.ScrollRequested -= OnScrollRequested;
            _viewModel.TransitionMenuRequested -= OnTransitionMenuRequested;
        }
        _viewModel = DataContext as TimelineViewModel;
        if (_viewModel is not null)
        {
            _viewModel.ScrollRequested += OnScrollRequested;
            _viewModel.TransitionMenuRequested += OnTransitionMenuRequested;
        }
    }

    /// <summary>D044 §6: the menu of the library's types under "Transition".</summary>
    private void OnTransitionMenuRequested(object? sender, EventArgs e) =>
        Avalonia.Controls.Primitives.FlyoutBase.ShowAttachedFlyout(TransitionButton);

    private void OnScrollRequested(object? sender, double offsetX)
    {
        // Content width may change in the same step (zoom) — apply after layout.
        Dispatcher.UIThread.Post(
            () => ContentScroll.Offset = new Vector(offsetX, ContentScroll.Offset.Y),
            DispatcherPriority.Loaded);
    }

    private void SyncViewport()
    {
        // D083 §1: the headers get room for the tracks' horizontal scroll bar, else their scroll stops short at the bottom.
        HeaderScrollPad.Height = HorizontalBarRoom(ContentScroll.Bounds.Height, ContentScroll.Viewport.Height);
        HeaderScroll.Offset = new Vector(0, ContentScroll.Offset.Y);
        _viewModel?.SetViewport(ContentScroll.Offset.X, ContentScroll.Viewport.Width);
        PinRuler(ContentScroll.Offset.Y);
        PinHeaderCorner();
    }

    /// <summary>D083 §1: the height the tracks' scroll viewer gives to its horizontal bar (0 without one).</summary>
    internal static double HorizontalBarRoom(double scrollHeight, double viewportHeight) =>
        double.IsFinite(scrollHeight) && double.IsFinite(viewportHeight) ? Math.Max(0, Math.Round(scrollHeight - viewportHeight)) : 0;

    /// <summary>D083 §1 (the owner: the markers' buttons were drawn over a track's buttons): the corner is moved by the headers'
    /// own offset, so it is always at their top, even while their extent catches up with the tracks'.</summary>
    private void PinHeaderCorner()
    {
        var y = HeaderScroll.Offset.Y;
        HeaderCorner.RenderTransform = y > 0 ? new TranslateTransform(0, y) : null;
    }

    /// <summary>D080 amendment 2 (the owner: with ten tracks the time ruler scrolled away): the ruler, its range bar and the
    /// markers' corner are moved down by the vertical scroll — always at the top, over the tracks, still taking the clicks.</summary>
    internal void PinRuler(double offsetY)
    {
        var shift = offsetY > 0 ? new TranslateTransform(0, offsetY) : null;
        Ruler.RenderTransform = shift;
        RangeBar.RenderTransform = shift;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape && (_viewModel?.IsGestureActive == true || _pressedFollow || _pressedKeyframe || _pressedRouteStart || _pressedVolume is not null || _pressedZone))
        {
            CancelGesture();
            e.Handled = true;
            return;
        }
        if (e.Key == Key.Escape && _marqueeStarted)
        {
            CancelMarquee();
            e.Handled = true;
            return;
        }
        base.OnKeyDown(e);
    }

    // --- Ruler / playhead -------------------------------------------------------

    private void OnRulerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(Ruler).Properties.IsLeftButtonPressed) return;
        if (e.Source is Visual source && source.FindAncestorOfType<TextBox>(includeSelf: true) is not null) return;   // the label field
        // D058 §4: a double click on a marker's flag edits its label.
        if (e.ClickCount == 2 && _viewModel?.BeginMarkerLabelEdit(e.GetPosition(ContentRoot).X) == true)
        {
            _scrubbing = false;
            Dispatcher.UIThread.Post(() => { MarkerLabelBox.Focus(); MarkerLabelBox.SelectAll(); }, DispatcherPriority.Input);
            e.Handled = true;
            return;
        }
        Focus();
        _scrubbing = true;
        _viewModel?.SetScrubbing(true);   // D085 §5: playing holds while the playhead is dragged
        _viewModel?.SetPlayheadFromX(e.GetPosition(ContentRoot).X);
        e.Handled = true;
    }

    private void EndRulerScrub()
    {
        if (!_scrubbing) return;
        _scrubbing = false;
        _viewModel?.SetScrubbing(false);
    }

    private void OnRulerMoved(object? sender, PointerEventArgs e)
    {
        if (_scrubbing && e.GetCurrentPoint(Ruler).Properties.IsLeftButtonPressed)
            _viewModel?.SetPlayheadFromX(e.GetPosition(ContentRoot).X);
    }

    // --- Clips: select / move / trim ---------------------------------------------

    private void OnTracksPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_viewModel is null) return;
        if (e.GetCurrentPoint(TrackRows).Properties.IsRightButtonPressed)
        {
            OnTracksRightPressed(e);
            return;
        }
        if (!e.GetCurrentPoint(TrackRows).Properties.IsLeftButtonPressed) return;
        Focus();

        // D063 §2: a keyframe diamond — selected (the playhead on it) and dragged along the frames.
        if (KeyframeOf(e.Source) is { } keyframe && _viewModel.BeginKeyframeDrag(keyframe.Clip, keyframe.Marker, e.GetPosition(ContentRoot).X))
        {
            _pressedKeyframe = _viewModel.IsKeyframeDragging;
            if (_pressedKeyframe) e.Pointer.Capture(TrackRows);
            e.Handled = true;
            return;
        }

        // D083 §3: the blue mark of the route's start T drags along its clip.
        if (RouteStartMarkOf(e.Source) is { } routeStart && _viewModel.BeginRouteStartDrag(routeStart.Clip, routeStart.Glyph, e.GetPosition(ContentRoot).X))
        {
            _pressedRouteStart = true;
            e.Pointer.Capture(TrackRows);
            e.Handled = true;
            return;
        }

        // D061 amendment 1: an edge of the followed part's strip drags; elsewhere on it the press is the clip's.
        if (FollowStripOf(e.Source) is { } follow &&
            _viewModel.BeginFollowDrag(follow.Clip, e.GetPosition(follow.Strip).X, e.GetPosition(ContentRoot).X))
        {
            _pressedFollow = true;
            e.Pointer.Capture(TrackRows);
            e.Handled = true;
            return;
        }

        // D048 §4.2: the overlay strip's lane above a video clip — its handles drag, a click selects the orange (§3.9).
        if (StripOf(e.Source) is { } strip)
        {
            var handle = _viewModel.StripHandleAt(strip.Clip, e.GetPosition(strip.Lane).X);
            e.Handled = true;
            if (handle is null || !_viewModel.BeginStripDrag(strip.Clip, handle.Value, e.GetPosition(ContentRoot).X))
            {
                _viewModel.OnStripClicked(strip.Clip, handle);
                return;
            }
            _pressedStrip = (strip.Clip, handle.Value);
            _gestureStarted = true;
            e.Pointer.Capture(TrackRows);
            return;
        }

        // D069 amendment 2: a press on an edge of a transition's zone drags its length.
        if (ZoneEdgeAt(e) is { } zone && _viewModel.BeginTransitionResize(zone, e.GetPosition(ContentRoot).X))
        {
            _pressedZone = true;
            TrackRows.Cursor = ResizeCursor;   // kept while the edge is dragged
            e.Pointer.Capture(TrackRows);
            e.Handled = true;
            return;
        }

        // A zone's mark selects its transition, whatever lies under it (a short zone is all trim handles — D4).
        if (MarkOf(e.Source) is { } marked)
        {
            _viewModel.OnTransitionPressed(marked);
            e.Handled = true;
            return;
        }

        var (clip, edge) = HitTestClip(e.Source);

        // Variant B: the part of the orange outside the plate (drawn beside it) is the same strip — its edges and body
        // take the press, measured from the plate's left edge (the overflow's origin).
        if (OverflowOf(e.Source) is { } overflow &&
            _viewModel.TemplatePressAt(overflow.Plate, e.GetPosition(overflow.Panel).X) is { } outside &&
            _viewModel.BeginStripDrag(outside.Owner, outside.Handle, e.GetPosition(ContentRoot).X, pressedOn: overflow.Plate))
        {
            _pressedStrip = (outside.Owner, outside.Handle);
            _pressedTemplate = overflow.Plate;
            _gestureStarted = true;
            e.Pointer.Capture(TrackRows);
            e.Handled = true;
            return;
        }

        // Variant B (D048 §4.2 inside the «Боулдер»): before the template's own trim and move — the plate's edges are the
        // green's start / the lilac's end, the inner boundaries and the orange's body are the strip's (Alt: the lilac's
        // body); the rest of the plate keeps the template's gestures (TimelineViewModel.TemplatePressAt).
        if (clip is not null && !e.KeyModifiers.HasFlag(KeyModifiers.Control) &&
            ClipBorderOf(e.Source) is { } plateBorder &&
            _viewModel.TemplatePressAt(clip, e.GetPosition(plateBorder).X, TimelineGestureModifiers.IsSlip(e.KeyModifiers)) is { } inner &&
            _viewModel.BeginStripDrag(inner.Owner, inner.Handle, e.GetPosition(ContentRoot).X, pressedOn: clip))
        {
            _pressedStrip = (inner.Owner, inner.Handle);
            _pressedTemplate = clip;
            _gestureStarted = true;
            e.Pointer.Capture(TrackRows);
            e.Handled = true;
            return;
        }

        // A dissolve zone is drawn over the clips but never hides their trim handles: only a press on a clip body (no
        // handle, no Ctrl, no Alt — Alt slips the clip) inside a zone selects the dissolve.
        if (edge is null && !e.KeyModifiers.HasFlag(KeyModifiers.Control) && !TimelineGestureModifiers.IsSlip(e.KeyModifiers) &&
            !(clip is not null && TimelineGestureModifiers.IsRange(e.KeyModifiers)) &&
            _viewModel.TransitionAt(TrackAt(e.GetPosition(TrackRows).Y), e.GetPosition(ContentRoot).X) is { } transition)
        {
            _viewModel.OnTransitionPressed(transition);
            e.Handled = true;
            return;
        }

        if (clip is null)
        {
            // D037 §1: an empty place starts a marquee; a press without a drag clears the selection on release (with Ctrl
            // it leaves it).
            _viewModel.BeginMarquee(e.GetPosition(ContentRoot).X, e.GetPosition(TrackRows).Y,
                additive: TimelineGestureModifiers.IsToggle(e.KeyModifiers));
            _marqueeStarted = true;
            e.Pointer.Capture(TrackRows);
            e.Handled = true;
            return;
        }

        _pressedWithToggle = TimelineGestureModifiers.IsToggle(e.KeyModifiers);
        var x = e.GetPosition(ContentRoot).X;

        // D064 §2: on the selected clip, the volume line, a point or a fade handle — before the trim, the slip and the move.
        if (!_pressedWithToggle && clip.IsSelected && ClipBorderOf(e.Source) is { DataContext: TimelineClipViewModel owner } volumeBorder && owner == clip)
        {
            var at = e.GetPosition(volumeBorder);
            if (e.ClickCount == 2 && _viewModel.VolumeDoubleClick(clip, at.X, at.Y, volumeBorder.Bounds.Height))
            {
                e.Handled = true;
                return;
            }
            if (_viewModel.BeginVolumeDrag(clip, at.X, at.Y, volumeBorder.Bounds.Height))
            {
                _pressedVolume = volumeBorder;
                e.Pointer.Capture(TrackRows);
                e.Handled = true;
                return;
            }
        }

        if (edge is { } trimEdge && !_pressedWithToggle)
        {
            _viewModel.BeginTrim(clip, trimEdge, x, ripple: TimelineGestureModifiers.IsRippleTrim(e.KeyModifiers),
                alone: TimelineGestureModifiers.IsTrimAlone(e.KeyModifiers));
        }
        else if (edge is null && TimelineGestureModifiers.IsSlip(e.KeyModifiers))
        {
            if (!_viewModel.BeginSlip(clip, x))
            {
                e.Handled = true;
                return; // not a clip that slips (the status says so): no drag
            }
        }
        else if (edge is null && TimelineGestureModifiers.IsRange(e.KeyModifiers))
        {
            _viewModel.SelectRangeTo(clip);       // D057 §3.5: a range, no drag
            e.Handled = true;
            return;
        }
        else if (!_viewModel.OnClipPressed(clip, _pressedWithToggle))
        {
            e.Handled = true;
            return; // Ctrl-toggle: no drag
        }
        else
        {
            _viewModel.BeginMove(x);
        }

        _pressedClip = clip;
        _gestureStarted = true;
        e.Pointer.Capture(TrackRows);
        e.Handled = true;
    }

    private bool _pressedZone;

    /// <summary>The transition zone whose edge is under the pointer (a clip's trim handle and Ctrl take precedence), or null.</summary>
    private TimelineTransitionViewModel? ZoneEdgeAt(PointerEventArgs e)
    {
        if (_viewModel is null || e.KeyModifiers.HasFlag(KeyModifiers.Control) || HitTestClip(e.Source).Item2 is not null) return null;
        var track = TrackAt(e.GetPosition(TrackRows).Y);
        var x = e.GetPosition(ContentRoot).X;
        var zone = _viewModel.TransitionAt(track, x - TimelineViewModel.TransitionEdgePixels)
                   ?? _viewModel.TransitionAt(track, x + TimelineViewModel.TransitionEdgePixels);
        return zone is not null && _viewModel.IsTransitionEdge(zone, x) ? zone : null;
    }

    /// <summary>D069 amendment 2 (the owner): the horizontal resize cursor over a zone's edge, so it is clear the edge is grabbed.</summary>
    private void UpdateZoneHover(PointerEventArgs e)
    {
        // D078 amendment 6 (the owner): over a followed part's strip the resize cursor too — a press there drags its nearer edge.
        var onEdge = _stripHoverTarget is null && _volumeHoverTarget is null && (ZoneEdgeAt(e) is not null || FollowStripOf(e.Source) is not null);
        TrackRows.Cursor = onEdge ? ResizeCursor : null;
    }

    private void OnTracksMoved(object? sender, PointerEventArgs e)
    {
        if (_viewModel is null) return;
        if (_pressedZone)
        {
            _viewModel.UpdateTransitionResize(e.GetPosition(ContentRoot).X);
            return;
        }
        if (_pressedKeyframe)
        {
            _viewModel.UpdateKeyframeDrag(e.GetPosition(ContentRoot).X);
            return;
        }
        if (_pressedRouteStart)
        {
            _viewModel.UpdateRouteStartDrag(e.GetPosition(ContentRoot).X);
            return;
        }
        if (_pressedFollow)
        {
            _viewModel.UpdateFollowDrag(e.GetPosition(ContentRoot).X);
            return;
        }
        if (_pressedVolume is { } volume)
        {
            var at = e.GetPosition(volume);
            _viewModel.UpdateVolumeDrag(at.X, at.Y, volume.Bounds.Height);
            return;
        }
        if (_marqueeStarted || _gestureStarted)
        {
            _pointerViewportX = e.GetPosition(ContentScroll).X;
            _pointerLanesY = e.GetPosition(TrackRows).Y;
            UpdateAutoScroll();
        }
        if (_marqueeStarted)
        {
            _viewModel.UpdateMarquee(e.GetPosition(ContentRoot).X, e.GetPosition(TrackRows).Y);
            return;
        }
        if (!_gestureStarted)
        {
            UpdateStripHover(e);
            UpdateVolumeHover(e);
            UpdateZoneHover(e);
            return;
        }
        var lanesY = e.GetPosition(TrackRows).Y;
        _viewModel.UpdateGesture(e.GetPosition(ContentRoot).X, TrackAt(lanesY), aboveTracks: lanesY < 0);   // D071 amendment 3
    }

    /// <summary>
    /// Variant B: the pointer over a «Боулдер» (or its overflow) shows the cursor of the strip handle a press there would
    /// take and the tooltip of the segment under it (<see cref="TimelineViewModel.TemplateHoverAt"/>); leaving the plate
    /// restores its own (none). Only feedback — the press and the drag are decided in <c>OnTracksPressed</c> as before.
    /// </summary>
    private void UpdateStripHover(PointerEventArgs e)
    {
        if (_viewModel is null) return;
        var alt = TimelineGestureModifiers.IsSlip(e.KeyModifiers);
        Control? target = null;
        var hover = StripHover.None;
        if (OverflowOf(e.Source) is { } overflow)
        {
            target = overflow.Panel;
            hover = _viewModel.TemplateHoverAt(overflow.Plate, e.GetPosition(overflow.Panel).X, alt, overflow: true);
        }
        else if (ClipBorderOf(e.Source) is { DataContext: TimelineClipViewModel clip } border)
        {
            target = border;
            hover = _viewModel.TemplateHoverAt(clip, e.GetPosition(border).X, alt);
        }
        if (hover == StripHover.None) target = null;   // not a plate with segments: nothing of ours to show
        if (!ReferenceEquals(target, _stripHoverTarget)) ClearStripHover();
        if (target is null) return;
        _stripHoverTarget = target;
        target.Cursor = hover.Cursor switch
        {
            StripCursor.Resize => ResizeCursor,
            StripCursor.Move => MoveCursor,
            _ => null
        };
        if (!Equals(ToolTip.GetTip(target), hover.Tip)) ToolTip.SetTip(target, hover.Tip);
    }

    /// <summary>D064 §2: over the selected clip's volume line or a point the vertical cursor, over a fade handle the horizontal
    /// one, each with its hint — only feedback; the press decides in <c>OnTracksPressed</c>.</summary>
    private void UpdateVolumeHover(PointerEventArgs e)
    {
        if (_viewModel is null) return;
        Control? target = null;
        VolumeHit hit = default;
        if (ClipBorderOf(e.Source) is { DataContext: TimelineClipViewModel { IsSelected: true } clip } border)
        {
            var at = e.GetPosition(border);
            hit = _viewModel.VolumeHitAt(clip, at.X, at.Y, border.Bounds.Height);
            if (hit.Kind != VolumeHitKind.None) target = border;
        }
        if (!ReferenceEquals(target, _volumeHoverTarget) && _volumeHoverTarget is { } previous)
        {
            previous.Cursor = null;
            ToolTip.SetTip(previous, null);
        }
        _volumeHoverTarget = target;
        if (target is null) return;
        target.Cursor = hit.Kind switch
        {
            VolumeHitKind.FadeIn or VolumeHitKind.FadeOut => ResizeCursor,
            VolumeHitKind.Point => HandCursor,
            _ => VerticalCursor
        };
        var tip = _viewModel.VolumeTip(hit);
        if (!Equals(ToolTip.GetTip(target), tip)) ToolTip.SetTip(target, tip);
    }

    private void ClearStripHover()
    {
        if (_stripHoverTarget is not { } target) return;
        _stripHoverTarget = null;
        target.Cursor = null;
        ToolTip.SetTip(target, null);
    }

    private void OnTracksReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_viewModel is null) return;
        _autoScroll.Stop();
        if (_pressedZone)
        {
            _pressedZone = false;
            _viewModel.EndTransitionResize();
            e.Pointer.Capture(null);
            TrackRows.Cursor = null;
            return;
        }
        if (_pressedVolume is not null)
        {
            _pressedVolume = null;
            _viewModel.EndVolumeDrag();
            e.Pointer.Capture(null);
            return;
        }
        if (_pressedKeyframe)
        {
            _pressedKeyframe = false;
            _viewModel.EndKeyframeDrag();
            e.Pointer.Capture(null);
            return;
        }
        if (_pressedRouteStart)
        {
            _pressedRouteStart = false;
            _viewModel.EndRouteStartDrag();
            e.Pointer.Capture(null);
            return;
        }
        if (_pressedFollow)
        {
            _pressedFollow = false;
            _viewModel.EndFollowDrag();
            e.Pointer.Capture(null);
            return;
        }
        if (_marqueeStarted)
        {
            _marqueeStarted = false;
            _viewModel.EndMarquee();
            e.Pointer.Capture(null);
            return;
        }
        if (!_gestureStarted) return;
        var wasDrag = _viewModel.IsGestureActive;
        if (_pressedStrip is { } pressedStrip)
        {
            // Released anywhere (the pointer is captured): the drag's one edit, or a click on the strip.
            var pressedTemplate = _pressedTemplate;
            _gestureStarted = false;
            _pressedStrip = null;
            _pressedTemplate = null;
            _viewModel.EndGesture();
            e.Pointer.Capture(null);
            if (wasDrag) return;
            if (pressedTemplate is not null) _viewModel.OnTemplateStripClicked(pressedTemplate, pressedStrip.Clip, pressedStrip.Handle);
            else _viewModel.OnStripClicked(pressedStrip.Clip, pressedStrip.Handle);
            return;
        }
        var clip = _pressedClip;

        _gestureStarted = false;
        _pressedClip = null;
        _viewModel.EndGesture();
        e.Pointer.Capture(null);

        if (!wasDrag && clip is not null)
            _viewModel.OnClipClicked(clip, _pressedWithToggle);
    }

    private void UpdateAutoScroll()
    {
        var scrolling = (_marqueeStarted || _gestureStarted)
                        && TimelineViewModel.AutoScrollStep(_pointerViewportX, ContentScroll.Viewport.Width) != 0;
        if (scrolling) _autoScroll.Start();
        else _autoScroll.Stop();
    }

    private void AutoScrollTick()
    {
        if (_viewModel is null || !(_marqueeStarted || _gestureStarted))
        {
            _autoScroll.Stop();
            return;
        }
        var step = TimelineViewModel.AutoScrollStep(_pointerViewportX, ContentScroll.Viewport.Width);
        var max = Math.Max(0, ContentScroll.Extent.Width - ContentScroll.Viewport.Width);
        var offset = Math.Clamp(ContentScroll.Offset.X + step, 0, max);
        if (step == 0 || offset == ContentScroll.Offset.X)
        {
            _autoScroll.Stop();
            return;
        }
        ContentScroll.Offset = new Vector(offset, ContentScroll.Offset.Y);
        var contentX = _pointerViewportX + offset;
        if (_marqueeStarted) _viewModel.UpdateMarquee(contentX, _pointerLanesY);
        else _viewModel.UpdateGesture(contentX, TrackAt(_pointerLanesY), aboveTracks: _pointerLanesY < 0);
    }

    private void CancelMarquee()
    {
        _autoScroll.Stop();
        _marqueeStarted = false;
        _viewModel?.CancelMarquee();
    }

    private void CancelGesture()
    {
        _autoScroll.Stop();
        _gestureStarted = false;
        if (_pressedZone)
        {
            _pressedZone = false;
            _viewModel?.CancelTransitionResize();   // D069 amendment 2: the zone as it is, no edit
            TrackRows.Cursor = null;
        }
        _pressedClip = null;
        _pressedStrip = null;
        _pressedTemplate = null;
        if (_pressedFollow)
        {
            _pressedFollow = false;
            _viewModel?.CancelFollowDrag();
        }
        if (_pressedKeyframe)
        {
            _pressedKeyframe = false;
            _viewModel?.CancelKeyframeDrag();
        }
        if (_pressedRouteStart)
        {
            _pressedRouteStart = false;
            _viewModel?.CancelRouteStartDrag();
        }
        if (_pressedVolume is not null)
        {
            _pressedVolume = null;
            _viewModel?.CancelVolumeDrag();
        }
        _viewModel?.CancelGesture();
    }

    /// <summary>D041 §2: a right click on a clip selects it (as a plain click, without a drag) and opens its context menu —
    /// «Заполнить кадр» / «Вписать в кадр» for that clip, unavailable for a clip without a picture or during an export.</summary>
    private void OnTracksRightPressed(PointerPressedEventArgs e)
    {
        if (_viewModel is null || HitTestClip(e.Source).Clip is not { } clip || e.Source is not Control target) return;
        Focus();
        if (!clip.IsSelected) _viewModel.OnClipPressed(clip, toggle: false);
        ClipMenu(_viewModel, clip).Open(target);
        e.Handled = true;
    }

    /// <summary>
    /// The clip's context menu, built for the clicked clip each time it opens (D057 §3.3): the operations of that clip that
    /// have no button or belong to it — Copy, Paste, Split at the playhead (the playhead inside the clip), Trim start / end to
    /// the playhead, Link / Unlink, for a picture Fill / Fit the frame, for a video clip «Разметить зацепки» and «Распознать
    /// прохождения из FIT» (with a training), Delete. Each item runs the command its button or key runs.
    /// </summary>
    internal static ContextMenu ClipMenu(TimelineViewModel viewModel, TimelineClipViewModel clip)
    {
        static MenuItem Item(string name, string header, System.Windows.Input.ICommand command, object? parameter = null, string? gesture = null) => new()
        {
            Name = name, Header = header, Command = command, CommandParameter = parameter,
            InputGesture = gesture is null ? null : KeyGesture.Parse(gesture)
        };

        var items = new List<Control>
        {
            Item("CopyItem", Strings.Menu_Copy, viewModel.CopyCommand, gesture: "Ctrl+C"),
            Item("PasteItem", Strings.Timeline_Paste, viewModel.PasteCommand, gesture: "Ctrl+V"),
            // D068 item 3: the commands that left the tool bar.
            Item("DuplicateItem", Strings.Timeline_Duplicate, viewModel.DuplicateCommand, gesture: "Ctrl+D")
        };
        var playhead = viewModel.Playhead;
        if (clip.Clip.TimelineStart < playhead && playhead < clip.Clip.TimelineEnd)
            items.Add(Item("SplitItem", Strings.Menu_SplitAtPlayhead, viewModel.SplitAtPlayheadCommand, gesture: "S"));
        items.Add(Item("TrimStartItem", Strings.Menu_TrimStartToPlayhead, viewModel.TrimStartToPlayheadCommand, gesture: "Q"));
        items.Add(Item("TrimEndItem", Strings.Menu_TrimEndToPlayhead, viewModel.TrimEndToPlayheadCommand, gesture: "W"));
        if (viewModel.LinkCommand.CanExecute(null)) items.Add(Item("LinkItem", Strings.Timeline_Link, viewModel.LinkCommand));
        if (viewModel.UnlinkCommand.CanExecute(null)) items.Add(Item("UnlinkItem", Strings.Timeline_Unlink, viewModel.UnlinkCommand));
        items.Add(new Separator());
        items.Add(Item("FillFrameItem", Strings.Frame_Fill, viewModel.FillFrameCommand, clip));
        items.Add(Item("FitFrameItem", Strings.Frame_Fit, viewModel.FitFrameCommand, clip));
        if (clip.Clip is VideoClip)
        {
            if (viewModel.MarkHoldsCommand is { } mark) items.Add(Item("MarkHoldsItem", Strings.Holds_MarkHolds, mark));
            if (viewModel.RecognizeFitClimbsCommand is { } fit && fit.CanExecute(null))
                items.Add(Item("RecognizeFitItem", Strings.Inspector_RecognizeFitClimbs, fit));
            // D082 §4: the moments of the clip (the selected clips, else all).
            items.Add(Item("FindMomentsItem", Strings.Moments_Find, viewModel.FindMomentsCommand, TimelineViewModel.MomentsNormal));   // D084 §1 (d)
            items.Add(Item("FindGymMomentsItem", Strings.Moments_FindGym, viewModel.FindMomentsCommand, TimelineViewModel.MomentsGym));
            if (clip.HasHighlights) items.Add(Item("KeepMomentsItem", Strings.Moments_Keep, viewModel.KeepOnlyMomentsCommand));
        }
        if (viewModel.CloseGapCommand.CanExecute(null)) items.Add(Item("CloseGapItem", Strings.Timeline_CloseGap, viewModel.CloseGapCommand));
        items.Add(new Separator());
        items.Add(Item("DeleteItem", Strings.Timeline_Delete, viewModel.DeleteSelectedCommand, gesture: "Delete"));
        items.Add(Item("RippleDeleteItem", Strings.Timeline_RippleDelete, viewModel.RippleDeleteCommand));
        return new ContextMenu { Name = "ClipContextMenu", ItemsSource = items };
    }

    /// <summary>Finds the clip under the pointer and whether a trim handle was hit.</summary>
    private static (TimelineClipViewModel? Clip, ClipEdge? Edge) HitTestClip(object? source)
    {
        ClipEdge? edge = null;
        for (var visual = source as Visual; visual is not null; visual = visual.GetVisualParent())
        {
            if (visual is Control { Tag: "TrimStart" }) edge = ClipEdge.Start;
            else if (visual is Control { Tag: "TrimEnd" }) edge = ClipEdge.End;

            if (visual is StyledElement { DataContext: TimelineClipViewModel clip } && visual is Border { Classes: var classes } && classes.Contains("clip"))
                return (clip, edge);
            if (visual is ItemsControl { Name: "TrackRows" })
                break;
        }
        return (null, null);
    }

    /// <summary>The clip rectangle (<c>Border.clip</c>) <paramref name="source"/> lies in, else null — the press's position
    /// is measured on it (the lanes' canvas has its own offset in the content).</summary>
    private static Border? ClipBorderOf(object? source)
    {
        for (var visual = source as Visual; visual is not null; visual = visual.GetVisualParent())
        {
            if (visual is Border { Classes: var classes } border && classes.Contains("clip")) return border;
            if (visual is ItemsControl { Name: "TrackRows" }) break;
        }
        return null;
    }

    /// <summary>Variant B: the plate's overflow <paramref name="source"/> lies in, with its «Боулдер», else null.</summary>
    private static (TimelineClipViewModel Plate, Control Panel)? OverflowOf(object? source)
    {
        for (var visual = source as Visual; visual is not null; visual = visual.GetVisualParent())
        {
            if (visual is Control { Tag: "PlateOverflow", DataContext: TimelineClipViewModel plate } panel) return (plate, panel);
            if (visual is ItemsControl { Name: "TrackRows" }) break;
        }
        return null;
    }

    /// <summary>D063 §2: the keyframe diamond <paramref name="source"/> is, with its clip, else null.</summary>
    private static (TimelineClipViewModel Clip, KeyframeMarker Marker)? KeyframeOf(object? source)
    {
        if (source is not Control { Tag: "Keyframe", DataContext: KeyframeMarker marker } diamond) return null;
        for (var visual = diamond as Visual; visual is not null; visual = visual.GetVisualParent())
        {
            if (visual is Control { Tag: "KeyframeLane", DataContext: TimelineClipViewModel clip }) return (clip, marker);
            if (visual is ItemsControl { Name: "TrackRows" }) break;
        }
        return null;
    }

    /// <summary>D061 amendment 1: the followed part's strip <paramref name="source"/> lies in, with its clip, else null.</summary>
    private static (TimelineClipViewModel Clip, Control Strip)? FollowStripOf(object? source)
    {
        for (var visual = source as Visual; visual is not null; visual = visual.GetVisualParent())
        {
            if (visual is Control { Tag: "FollowLane", DataContext: TimelineClipViewModel clip } lane) return (clip, lane);
            if (visual is ItemsControl { Name: "TrackRows" }) break;
        }
        return null;
    }

    /// <summary>D083 §3: the blue mark of a route's start under the pointer and the clip it is on.</summary>
    private static (TimelineClipViewModel Clip, RouteStartGlyph Glyph)? RouteStartMarkOf(object? source)
    {
        for (var visual = source as Visual; visual is not null; visual = visual.GetVisualParent())
        {
            if (visual is Control { Tag: "RouteStartMark", DataContext: RouteStartGlyph glyph } mark)
                return FindClipOf(mark) is { } clip ? (clip, glyph) : null;
        }
        return null;
    }

    private static TimelineClipViewModel? FindClipOf(Visual from)
    {
        for (var visual = from.GetVisualParent(); visual is not null; visual = visual.GetVisualParent())
            if (visual is Control { DataContext: TimelineClipViewModel clip }) return clip;
        return null;
    }

    /// <summary>The overlay strip's lane <paramref name="source"/> lies in, with its clip, else null.</summary>
    private static (TimelineClipViewModel Clip, Control Lane)? StripOf(object? source)
    {
        for (var visual = source as Visual; visual is not null; visual = visual.GetVisualParent())
        {
            if (visual is Control { Tag: "StripLane", DataContext: TimelineClipViewModel clip } lane) return (clip, lane);
            if (visual is ItemsControl { Name: "TrackRows" }) break;
        }
        return null;
    }

    /// <summary>The transition whose mark <paramref name="source"/> is (or lies in), else null.</summary>
    private static TimelineTransitionViewModel? MarkOf(object? source)
    {
        for (var visual = source as Visual; visual is not null; visual = visual.GetVisualParent())
        {
            if (visual is Control { Tag: "TransitionMark", DataContext: TimelineTransitionViewModel transition }) return transition;
            if (visual is ItemsControl { Name: "TrackRows" }) break;
        }
        return null;
    }

    private TimelineTrackViewModel? TrackAt(double y)
    {
        if (_viewModel is null || y < 0) return null;
        var index = (int)(y / TimelineTrackViewModel.Height);
        return index < _viewModel.Tracks.Count ? _viewModel.Tracks[index] : null;
    }

    // --- Zoom ---------------------------------------------------------------------

    /// <summary>The distance one notch of the wheel scrolls (D057 §3.11).</summary>
    internal const double WheelStep = 80;

    private void OnWheel(object? sender, PointerWheelEventArgs e)
    {
        if (_viewModel is null) return;
        _viewModel.SuspendFollowing();   // D058 §1: the user scrolls or zooms while playing
        switch (TimelineWheel.ActionFor(e.KeyModifiers, e.Delta))
        {
            case TimelineWheelAction.Zoom:
                _viewModel.ZoomAtPointer(e.Delta.Y > 0 ? 1.25 : 1 / 1.25, e.GetPosition(ContentRoot).X);
                break;
            case TimelineWheelAction.Horizontal:
                ContentScroll.Offset = ContentScroll.Offset.WithX(Math.Max(0, ContentScroll.Offset.X - TimelineWheel.HorizontalDelta(e.Delta) * WheelStep));
                break;
            case TimelineWheelAction.Vertical:
                ContentScroll.Offset = ContentScroll.Offset.WithY(Math.Max(0, ContentScroll.Offset.Y - TimelineWheel.VerticalDelta(e.Delta) * WheelStep));
                break;
            default:
                return;
        }
        e.Handled = true;
    }

    // --- Drag & drop from the Media Browser ---------------------------------------

    private void OnDragOver(object? sender, DragEventArgs e)
    {
        // D080 amendment 1: files from Explorer — the track under the pointer is lit; imported on the drop.
        if (_viewModel is not null && !e.Data.Contains(DragFormats.MediaAssetId) && ExplorerFiles.Of(e.Data) is { Count: > 0 })
        {
            e.DragEffects = DragDropEffects.Copy;
            _viewModel.ShowDropTarget(TrackAt(e.GetPosition(TrackRows).Y));
            return;
        }
        if (_viewModel is null || !e.Data.Contains(DragFormats.MediaAssetId))
        {
            e.DragEffects = DragDropEffects.None;
            return;
        }
        e.DragEffects = DragDropEffects.Copy;
        var track = TrackAt(e.GetPosition(TrackRows).Y);
        // D037 §2: the snap indicator; the owner's acceptance of 2026-11-10: the ghost of the dropped file(s).
        if (DraggedIds(e) is { Count: > 0 } ids)
            _viewModel.ShowDropPreview(ids, track, e.GetPosition(ContentRoot).X);
        else
            _viewModel.ShowDropTarget(track);
    }

    private async void OnDrop(object? sender, DragEventArgs e)
    {
        if (_viewModel is null) return;
        if (!e.Data.Contains(DragFormats.MediaAssetId) && ExplorerFiles.Of(e.Data) is { Count: > 0 } paths)
        {
            await _viewModel.DropFilesAsync(paths, TrackAt(e.GetPosition(TrackRows).Y), e.GetPosition(ContentRoot).X);
            return;
        }
        var ids = DraggedIds(e);
        if (ids.Count > 1)
            _viewModel.DropMediaMany(ids, TrackAt(e.GetPosition(TrackRows).Y), e.GetPosition(ContentRoot).X);
        else if (ids.Count == 1)
            _viewModel.DropMedia(ids[0], TrackAt(e.GetPosition(TrackRows).Y), e.GetPosition(ContentRoot).X);
        else
            _viewModel.ClearDropTargets();
    }

    /// <summary>The dragged files: the group (several selected), else the one.</summary>
    private static IReadOnlyList<Guid> DraggedIds(DragEventArgs e)
    {
        if (e.Data.Get(DragFormats.MediaAssetIds) is string many && DragFormats.ParseIds(many) is { Count: > 0 } ids) return ids;
        return e.Data.Get(DragFormats.MediaAssetId) is string text && Guid.TryParse(text, out var id) ? new[] { id } : Array.Empty<Guid>();
    }
}
