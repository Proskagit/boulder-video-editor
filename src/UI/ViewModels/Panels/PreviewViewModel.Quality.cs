using AiVideoEditor.Core.Composition;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Playback;
using AiVideoEditor.UI.Localization;

namespace AiVideoEditor.UI.ViewModels.Panels;

/// <summary>D071 §2, §4: the Preview's picture quality on its bar and the bound it gives every video of the snapshot, on the
/// fly (amendment 3: no proxies). The export never takes it.</summary>
public sealed partial class PreviewViewModel
{
    /// <summary>The bar's choices, in the order of <see cref="PreviewQuality"/>.</summary>
    public IReadOnlyList<string> QualityNames { get; } = new[]
    {
        Strings.PreviewQuality_Original, Strings.PreviewQuality_High, Strings.PreviewQuality_Medium, Strings.PreviewQuality_Low
    };

    /// <summary>Amendment 2: the bar's compact button shows the chosen quality short («1080p»).</summary>
    public string QualityShort => Quality switch
    {
        PreviewQuality.Original => Strings.PreviewQuality_ShortOriginal,
        PreviewQuality.High => Strings.PreviewQuality_ShortHigh,
        PreviewQuality.Low => Strings.PreviewQuality_ShortLow,
        _ => Strings.PreviewQuality_ShortMedium
    };

    /// <summary>The button's menu: a quality by its index in <see cref="QualityNames"/>.</summary>
    [CommunityToolkit.Mvvm.Input.RelayCommand]
    private void SetQuality(string index)
    {
        if (int.TryParse(index, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var i)) QualityIndex = i;
    }

    /// <summary>The chosen quality's index in <see cref="QualityNames"/>; saved in the user's settings at once.</summary>
    public int QualityIndex
    {
        get => (int)(_settings?.Current.PreviewQuality ?? _sessionQuality);
        set
        {
            if (value < 0 || value >= QualityNames.Count || value == QualityIndex) return;
            var quality = (PreviewQuality)value;
            if (_settings is null)
            {
                _sessionQuality = quality;   // without the settings (tests): this session only
                OnPropertyChanged();
                OnPropertyChanged(nameof(QualityShort));
                if (!IsSourceMode && !_released) RebuildSnapshot();
                return;
            }
            _settings.Update(s => s with { PreviewQuality = quality });   // Changed rebuilds the snapshot
            OnPropertyChanged();
            OnPropertyChanged(nameof(QualityShort));
        }
    }

    private PreviewQuality _sessionQuality = PreviewDecoding.DefaultQuality;

    private PreviewQuality Quality => (PreviewQuality)QualityIndex;

    /// <summary>D081 §3: the Preview's composition area (units) and the window's render scaling; null until the view reports
    /// it (and in tests without a view) — then no bound of this kind.</summary>
    internal (double Width, double Height, double Scaling)? ViewArea { get; private set; }

    /// <summary>D081 §3: the Preview's composition area changed size (the view debounces it): the videos are decoded again at
    /// the size they are shown at when that changes their bound (a timeline snapshot at once; the source viewer at its next
    /// file, as a new quality, D071 §5).</summary>
    public void SetViewArea(double width, double height, double renderScaling)
    {
        if (PreviewDecodeSizes.ViewScale(width, height, renderScaling, ProjectCanvas()) is null) return;
        if (ViewArea is { } old && Math.Abs(old.Width - width) < 1 && Math.Abs(old.Height - height) < 1 && old.Scaling == renderScaling) return;
        ViewArea = (width, height, renderScaling);
        if (!IsSourceMode && !_released) RebuildSnapshot();
    }

    /// <summary>D081 §5: the last snapshot was built for playing — a Follow camera's zoom not counted in the bounds; on pause (and
    /// while scrubbing) it is, so the frame looked at is sharp.</summary>
    private bool _decodedForPlaying;

    /// <summary>D081 §5: called by every tick — when the transport changed between playing and not, the timeline's videos are
    /// decoded again for the new state (a snapshot whose bounds do not change reopens nothing).</summary>
    private void FollowTransportInDecoding()
    {
        var playing = _playback.State == PlaybackState.Playing;
        if (playing == _decodedForPlaying) return;
        _decodedForPlaying = playing;
        if (!IsSourceMode && ViewArea is not null) RebuildSnapshot();
    }

    /// <summary>The snapshot's assets decoded at the chosen quality (D071 §4) and no larger than they are shown (D081 §3).</summary>
    private PlaybackSnapshot WithPreviewDecoding(PlaybackSnapshot snapshot)
    {
        var quality = Quality;
        var assets = _projectService.Current.MediaAssets.ToDictionary(a => a.Id);
        // The transport as it is now (a pause followed at once by a rebuild builds for the pause, never twice).
        _decodedForPlaying = _playback.State == PlaybackState.Playing || _resumeAfterScrub;
        var screen = ViewArea is { } area && PreviewDecodeSizes.ViewScale(area.Width, area.Height, area.Scaling, snapshot.Canvas) is { } view
            ? PreviewDecodeSizes.For(snapshot, view, _decodedForPlaying) : new Dictionary<Guid, FrameSize>();
        return snapshot.WithAssets(asset =>
        {
            if (asset.Kind != MediaKind.Video) return asset;
            assets.TryGetValue(asset.Id, out var media);
            if (media is null && _source?.Asset is { } shown && shown.Id == asset.Id) media = shown;
            var m = media?.Metadata;
            var (w, h) = (m?.DisplayWidth ?? m?.Width, m?.DisplayHeight ?? m?.Height);
            var bound = PreviewDecoding.Bound(quality, w, h) ?? (w is > 0 && h is > 0 ? new FrameSize(w.Value, h.Value) : (FrameSize?)null);
            if (screen.TryGetValue(asset.Id, out var needed))
                bound = bound is { } b ? Smaller(b, needed) : needed;
            return asset with { DecodeBound = bound };
        });
    }

    /// <summary>The tighter of two bounds: each side the smaller (the decoder keeps the aspect ratio inside the box).</summary>
    private static FrameSize Smaller(FrameSize a, FrameSize b) => new(Math.Min(a.Width, b.Width), Math.Min(a.Height, b.Height));
}
