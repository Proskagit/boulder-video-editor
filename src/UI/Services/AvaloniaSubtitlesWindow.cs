using AiVideoEditor.UI.Common;
using AiVideoEditor.UI.Localization;
using AiVideoEditor.UI.ViewModels;
using AiVideoEditor.UI.Views;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;

namespace AiVideoEditor.UI.Services;

/// <summary>D087: opens the «Субтитры» window.</summary>
public interface ISubtitlesWindow
{
    void Show(SubtitlesViewModel subtitles);
}

/// <summary>One non-modal window over the main one, so the timeline, the Preview and the Inspector stay at hand. Ctrl+Z / Ctrl+Y
/// outside a text field are the editor's.</summary>
public sealed class AvaloniaSubtitlesWindow : ISubtitlesWindow
{
    private Window? _window;

    public void Show(SubtitlesViewModel subtitles)
    {
        if (_window is not null)
        {
            if (_window.WindowState == WindowState.Minimized) _window.WindowState = WindowState.Normal;
            _window.Activate();
            return;
        }
        if (Avalonia.Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime { MainWindow: { IsVisible: true } owner })
            return;

        var view = new SubtitlesView { DataContext = subtitles };
        var window = new Window
        {
            Title = Strings.Subtitles_Title, Width = 620, Height = 640, MinWidth = 480, MinHeight = 320, ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, Icon = owner.Icon, Content = view
        };
        window.Deactivated += (_, _) => view.Commit();   // before the user saves or exports in the main window
        window.Closing += (_, _) => view.Commit();
        window.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape && e.KeyModifiers == KeyModifiers.None) window.Close();
            else if (e.Key is Key.Z or Key.Y && e.KeyModifiers.HasFlag(KeyModifiers.Control) && owner.DataContext is MainWindowViewModel main)
                e.Handled = ShortcutRouter.Handle(main, e.Key, e.KeyModifiers, e.Source, window.FocusManager?.GetFocusedElement());
        };
        window.Closed += (_, _) => _window = null;
        _window = window;
        window.Show(owner);
    }
}
