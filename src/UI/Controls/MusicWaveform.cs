using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace AiVideoEditor.UI.Controls;

/// <summary>
/// D086 amendment 2 (the owner): a suggested track's outline — its loudness as bars, the played part in the accent colour — and its
/// scrubbing: a press or a drag moves the track there (<see cref="SeekCommand"/> with the fraction 0 … 1). Without the outline yet a thin
/// line stands in.
/// </summary>
public sealed class MusicWaveform : Control
{
    public static readonly StyledProperty<float[]?> PeaksProperty = AvaloniaProperty.Register<MusicWaveform, float[]?>(nameof(Peaks));
    public static readonly StyledProperty<double> ProgressProperty = AvaloniaProperty.Register<MusicWaveform, double>(nameof(Progress));
    public static readonly StyledProperty<ICommand?> SeekCommandProperty = AvaloniaProperty.Register<MusicWaveform, ICommand?>(nameof(SeekCommand));
    public static readonly StyledProperty<IBrush?> PlayedProperty = AvaloniaProperty.Register<MusicWaveform, IBrush?>(nameof(Played), Brushes.LimeGreen);
    public static readonly StyledProperty<IBrush?> RestProperty = AvaloniaProperty.Register<MusicWaveform, IBrush?>(nameof(Rest), Brushes.Gray);

    static MusicWaveform() => AffectsRender<MusicWaveform>(PeaksProperty, ProgressProperty, PlayedProperty, RestProperty);

    public MusicWaveform()
    {
        Cursor = new Cursor(StandardCursorType.Hand);
        Focusable = false;
    }

    public float[]? Peaks { get => GetValue(PeaksProperty); set => SetValue(PeaksProperty, value); }
    public double Progress { get => GetValue(ProgressProperty); set => SetValue(ProgressProperty, value); }
    public ICommand? SeekCommand { get => GetValue(SeekCommandProperty); set => SetValue(SeekCommandProperty, value); }
    public IBrush? Played { get => GetValue(PlayedProperty); set => SetValue(PlayedProperty, value); }
    public IBrush? Rest { get => GetValue(RestProperty); set => SetValue(RestProperty, value); }

    /// <summary>The fraction of the width at <paramref name="x"/> (tested).</summary>
    public static double FractionAt(double x, double width) => width <= 0 ? 0 : Math.Clamp(x / width, 0, 1);

    private bool _dragging;

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        _dragging = true;
        e.Pointer.Capture(this);
        SeekTo(e.GetPosition(this).X);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_dragging) SeekTo(e.GetPosition(this).X);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (!_dragging) return;
        _dragging = false;
        e.Pointer.Capture(null);
    }

    private void SeekTo(double x)
    {
        var fraction = FractionAt(x, Bounds.Width);
        if (SeekCommand is { } command && command.CanExecute(fraction)) command.Execute(fraction);
    }

    public override void Render(DrawingContext context)
    {
        var w = Bounds.Width;
        var h = Bounds.Height;
        if (w <= 0 || h <= 0) return;
        var played = Played ?? Brushes.LimeGreen;
        var rest = Rest ?? Brushes.Gray;
        var split = Math.Clamp(Progress, 0, 1) * w;
        if (Peaks is not { Length: > 0 } peaks)
        {
            context.FillRectangle(rest, new Rect(0, h / 2 - 1, w, 2));
            context.FillRectangle(played, new Rect(0, h / 2 - 1, split, 2));
            return;
        }
        var bar = w / peaks.Length;
        var max = Math.Max(1e-3f, peaks.Max());
        for (var i = 0; i < peaks.Length; i++)
        {
            var height = Math.Max(1, peaks[i] / max * (h - 2));
            var x = i * bar;
            context.FillRectangle(x + bar / 2 <= split ? played : rest, new Rect(x, (h - height) / 2, Math.Max(1, bar - 1), height));
        }
        context.FillRectangle(played, new Rect(Math.Min(w - 1, split), 0, 1, h));
    }
}
