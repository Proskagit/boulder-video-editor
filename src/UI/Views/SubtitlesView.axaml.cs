using AiVideoEditor.UI.ViewModels;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace AiVideoEditor.UI.Views;

/// <summary>The «Субтитры» window's content (D087): a typed text is taken when its field is left or on Enter; Esc gives the old one back.</summary>
public partial class SubtitlesView : UserControl
{
    public SubtitlesView()
    {
        InitializeComponent();
        RowList.AddHandler(LostFocusEvent, (_, e) =>
        {
            if (e.Source is TextBox) Commit();
        }, RoutingStrategies.Bubble);
        RowList.AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Source is not TextBox { DataContext: SubtitleRowViewModel row }) return;
            if (e.Key == Key.Enter)
            {
                Commit();
                TopLevel.GetTopLevel(this)?.FocusManager?.ClearFocus();   // Ctrl+Z is the editor's again
            }
            else if (e.Key == Key.Escape && row.Draft != row.Text) row.Revert();
            else return;
            e.Handled = true;
        }, RoutingStrategies.Tunnel);
    }

    public void Commit() => (DataContext as SubtitlesViewModel)?.CommitDrafts();
}
