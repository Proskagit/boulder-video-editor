using Avalonia.Controls;
using Avalonia.Threading;

namespace AiVideoEditor.UI.Views;

/// <summary>The music suggestions window's content (D086); its state is <c>MusicSuggestionsViewModel</c>.</summary>
public partial class MusicSuggestionsView : UserControl
{
    public MusicSuggestionsView()
    {
        InitializeComponent();
        // The panel of the filters closes with its own button, so the new tracks are seen — after the button's command: Click comes
        // first, and a hidden panel has no command left to run (1.19.5: nothing was searched).
        FiltersSearchButton.Click += (_, _) => Dispatcher.UIThread.Post(() => FiltersButton.Flyout?.Hide());
        // Never taller than the screen: the groups scroll.
        FiltersButton.Click += (_, _) =>
        {
            if (TopLevel.GetTopLevel(this) is Window { Screens: { } screens } window && screens.ScreenFromWindow(window) is { } screen)
                FiltersPanel.MaxHeight = Math.Min(740, screen.WorkingArea.Height / screen.Scaling * 0.8);
        };
    }
}
