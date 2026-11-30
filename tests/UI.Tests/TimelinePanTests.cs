using AiVideoEditor.UI.Common;
using Avalonia;
using Avalonia.Input;
using Xunit;

namespace AiVideoEditor.UI.Tests;

/// <summary>D085 §2: the middle button held drags the timeline like a canvas, one to one, inside the scrollable range.</summary>
public class TimelinePanTests
{
    private static readonly Size Extent = new(5000, 800);
    private static readonly Size Viewport = new(1000, 300);

    [Fact]
    public void The_content_follows_the_pointer_one_to_one()
    {
        // The pointer moves 120 px left and 40 px up: the view scrolls 120 px later in time and 40 px further down the tracks.
        var offset = TimelinePan.Offset(new Vector(1000, 100), new Point(500, 150), new Point(380, 110), Extent, Viewport);
        Assert.Equal(new Vector(1120, 140), offset);
    }

    [Fact]
    public void Moving_back_to_the_press_restores_the_offset()
    {
        var start = new Vector(700, 50);
        Assert.Equal(start, TimelinePan.Offset(start, new Point(10, 10), new Point(10, 10), Extent, Viewport));
    }

    [Theory]
    [InlineData(5000, 5000, 0, 0)]        // dragged far right / down: the start of the timeline and the top track
    [InlineData(-9000, -9000, 4000, 500)] // dragged far left / up: the end and the bottom
    public void The_offset_stays_in_range(double dx, double dy, double expectedX, double expectedY)
    {
        var offset = TimelinePan.Offset(new Vector(1000, 100), new Point(0, 0), new Point(dx, dy), Extent, Viewport);
        Assert.Equal(new Vector(expectedX, expectedY), offset);
    }

    [Fact]
    public void Content_smaller_than_the_view_does_not_move()
    {
        var offset = TimelinePan.Offset(Vector.Zero, new Point(0, 0), new Point(-300, -300), new Size(800, 200), Viewport);
        Assert.Equal(Vector.Zero, offset);
    }

    [Fact]
    public void Only_the_middle_button_alone_starts_the_pan()
    {
        Assert.True(TimelinePan.Starts(Props(middle: true)));
        Assert.False(TimelinePan.Starts(Props(left: true)));
        Assert.False(TimelinePan.Starts(Props(right: true)));
        Assert.False(TimelinePan.Starts(Props(left: true, middle: true)));
        Assert.False(TimelinePan.Starts(Props()));
    }

    private static PointerPointProperties Props(bool left = false, bool middle = false, bool right = false)
    {
        var modifiers = RawInputModifiers.None;
        if (left) modifiers |= RawInputModifiers.LeftMouseButton;
        if (middle) modifiers |= RawInputModifiers.MiddleMouseButton;
        if (right) modifiers |= RawInputModifiers.RightMouseButton;
        return new PointerPointProperties(modifiers, PointerUpdateKind.Other);
    }
}
