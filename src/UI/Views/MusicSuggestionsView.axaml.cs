using Avalonia.Controls;

namespace AiVideoEditor.UI.Views;

/// <summary>The music suggestions window's content (D086); its state is <c>MusicSuggestionsViewModel</c>.</summary>
public partial class MusicSuggestionsView : UserControl
{
    public MusicSuggestionsView()
    {
        InitializeComponent();
        // The panel of the filters closes with its own «Подобрать заново», so the new tracks are seen.
        FiltersSearchButton.Click += (_, _) => FiltersButton.Flyout?.Hide();
    }
}
