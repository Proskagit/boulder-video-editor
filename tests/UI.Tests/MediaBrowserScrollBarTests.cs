using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using AiVideoEditor.UI.Views.Panels;
using Xunit;

namespace AiVideoEditor.UI.Tests;

/// <summary>D084 §1 (c), backlog FU-TL.1 (c): a press on the Media Browser's scroll bar is the bar's — it never starts the
/// rubber-band selection; a press on a blank place of the list still does.</summary>
public sealed class MediaBrowserScrollBarTests
{
    [Fact]
    public void A_press_on_the_scroll_bar_is_not_a_blank_place()
    {
        var root = new Panel();
        var bar = new ScrollBar();
        var blank = new Panel();
        root.Children.Add(bar);
        root.Children.Add(blank);

        Assert.False(MediaBrowserView.IsBlank(bar));
        Assert.True(MediaBrowserView.IsBlank(blank));
    }
}
