using Avalonia;
using Avalonia.Input;

namespace AiVideoEditor.UI.Common;

/// <summary>
/// D085 §2 (the owner's choice): the middle mouse button held on the timeline drags it like a canvas — the content follows the
/// pointer one to one, along the time and across the tracks, until the button is released.
/// </summary>
public static class TimelinePan
{
    /// <summary>Whether a press starts the pan: the middle button alone (the left and right buttons keep their gestures).</summary>
    public static bool Starts(PointerPointProperties p) =>
        p.IsMiddleButtonPressed && !p.IsLeftButtonPressed && !p.IsRightButtonPressed;

    /// <summary>The scroll offset while panning: the offset moved against the pointer's travel (the content goes with the
    /// pointer), kept inside the scrollable range. The view applies it move by move (from the pointer's last place and the
    /// current offset), so a zoom or a scroll during the drag is kept.</summary>
    /// <param name="startOffset">The scroll offset at <paramref name="pressedAt"/>.</param>
    /// <param name="pressedAt">The pointer then, in the scroll viewer's own (viewport) coordinates.</param>
    /// <param name="pointer">The pointer now, in the same coordinates.</param>
    /// <param name="extent">The content's size.</param>
    /// <param name="viewport">The visible size.</param>
    public static Vector Offset(Vector startOffset, Point pressedAt, Point pointer, Size extent, Size viewport)
    {
        var maxX = Math.Max(0, extent.Width - viewport.Width);
        var maxY = Math.Max(0, extent.Height - viewport.Height);
        var x = startOffset.X - (pointer.X - pressedAt.X);
        var y = startOffset.Y - (pointer.Y - pressedAt.Y);
        return new Vector(Clamp(x, maxX), Clamp(y, maxY));
    }

    private static double Clamp(double value, double max) => double.IsFinite(value) ? Math.Clamp(value, 0, max) : 0;
}
