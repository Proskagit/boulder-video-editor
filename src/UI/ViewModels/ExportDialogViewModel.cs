using System.Globalization;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Composition;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Export;
using AiVideoEditor.UI.Common;
using AiVideoEditor.UI.Localization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AiVideoEditor.UI.ViewModels;

/// <summary>
/// What the export dialog decided: the output file and (D059 §4) the export settings — the profile, the encoder and the
/// «Пользовательский» fields; null = the project's settings unchanged.
/// </summary>
public sealed record ExportDialogResult(string OutputPath)
{
    public ExportEncoding? Encoding { get; init; }

    /// <summary>D087 Q3: the subtitles also as an .srt beside the video.</summary>
    public bool SaveSubtitles { get; init; }

    /// <summary>D088 §4: a cover is wanted; <see cref="Cover"/> is its JPEG, null when it could not be drawn.</summary>
    public bool SaveCover { get; init; }

    public byte[]? Cover { get; init; }
}

/// <summary>D088 §4: the cover offered by the dialog — the frame at the playhead, its time as text, how it is drawn.</summary>
public sealed record ExportCoverSource(string Time, Func<CancellationToken, Task<byte[]>> Render);

/// <summary>
/// The owner's acceptance of 2026-11-10 (Phase 38): the main «Экспорт» opens one dialog — the output folder and file name
/// («Обзор…» opens the save-file picker), a short line about the output (size, frame rate, length, MP4), and the YouTube
/// timestamps of what is exported as a small read-only text to copy (<see cref="YouTubeTimestamps"/>: the whole sequence,
/// or with an In / Out range export the range, its times from In — the timestamps describe the file being made).
/// <para>
/// D076: the preset on top, its every field — the file type, the codec, the resolution (D060 §3) … — in «Подробные
/// настройки» (<see cref="ExportEncodingEditorViewModel"/>); the file's extension follows the file type.
/// </para>
/// </summary>
public sealed partial class ExportDialogViewModel : ViewModelBase
{
    private readonly Func<string, string, Task<string?>>? _browse;

    /// <param name="output">The output's format (<see cref="ExportOutput.For"/>).</param>
    /// <param name="suggestedPath">The path offered first (the last export's, else the project's folder and name).</param>
    /// <param name="browse">Opens the save-file picker at (folder, name); returns the chosen path or null.</param>
    /// <param name="encoding">The project's export settings (D059 §4), shown in the settings editor; null = the default.</param>
    /// <param name="encoders">Which encoders work here (NVENC offered only when confirmed); null = libx264 only.</param>
    public ExportDialogViewModel(Sequence sequence, FrameRate rate, ExportOutput output, string suggestedPath,
        ExportRange? range = null, Func<string, string, Task<string?>>? browse = null, ExportEncoding? encoding = null,
        ExportEncoderAvailability? encoders = null, Core.Interfaces.IUserSettingsService? userSettings = null, string? musicCredits = null, ExportCoverSource? cover = null)
    {
        _cover = cover;
        HasSubtitles = Core.Subtitles.SubtitleFile.ClipsOf(sequence).Count > 0;
        _browse = browse;
        _canvas = output.Size;
        _duration = output.Duration;
        _fps = output.FrameRate.ToDouble().ToString("0.###", CultureInfo.CurrentCulture);
        encoding ??= ExportEncoding.Default;
        // D076: the resolution is the preset's (in the settings editor); the file's extension follows the chosen file type.
        Settings = new ExportEncodingEditorViewModel(encoding, encoders, output, userSettings: userSettings);
        Settings.Changed += OnSettingsChanged;
        _container = Settings.Value.Container;
        IsRange = range is not null;
        Timestamps = range is { } r
            ? YouTubeTimestamps.Text(sequence, rate, MediaTime.FromFrame(r.FirstFrame, rate), MediaTime.FromFrame(r.EndFrame, rate))
            : YouTubeTimestamps.Text(sequence, rate);
        // D086 Q4: the suggested music's authors at the end of the text for the video's description.
        if (!string.IsNullOrEmpty(musicCredits))
            Timestamps = string.IsNullOrEmpty(Timestamps) ? musicCredits : Timestamps + "\n\n" + musicCredits;
        SetPath(suggestedPath);
    }

    private readonly FrameSize _canvas;
    private readonly MediaTime _duration;
    private readonly string _fps;

    /// <summary>The output's line: its size (the chosen resolution), frame rate, length and format.</summary>
    public string Info
    {
        get
        {
            var size = ExportResolutions.SizeFor(Settings.Resolution, _canvas);
            var e = Settings.Value;
            return string.Format(Strings.ExportDialog_Info, size.Width, size.Height, _fps, TimeFormat.ToShortString(_duration),
                    e.Container.ToString().ToUpperInvariant(), ExportEncodingEditorViewModel.CodecOptions.Single(c => c.Value == e.Codec).Label.Split(' ')[0])
                + (IsRange ? " · " + Strings.ExportDialog_InfoRange : "");
        }
    }

    private ExportContainer _container;

    /// <summary>D076: a new file type renames the file's extension (.mp4 → .mov / .mkv); the output's line follows the
    /// resolution.</summary>
    private void OnSettingsChanged(object? sender, EventArgs e)
    {
        ExportCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(Info));
        var container = Settings.Value.Container;
        if (container == _container) return;
        _container = container;
        var name = FileName.Trim();
        if (ExportFormat.ContainerOf(name) is not null) FileName = Path.ChangeExtension(name, ExportFormat.ExtensionOf(container));
    }

    /// <summary>The export settings (D059 §4) with the expected file size of the output.</summary>
    public ExportEncodingEditorViewModel Settings { get; }

    public bool IsRange { get; }

    /// <summary>The timeline has subtitles (D087): the .srt is offered.</summary>
    public bool HasSubtitles { get; }

    [ObservableProperty] private bool _saveSubtitles;

    // --- D088 §4: «Обложка» — drawn once when ticked, shown, and exactly that picture is saved ----------------------------

    private readonly ExportCoverSource? _cover;
    private readonly CancellationTokenSource _coverCancellation = new();
    private Task<byte[]?>? _coverTask;

    public bool HasCover => _cover is not null;

    public string CoverText => _cover is null ? "" : string.Format(Strings.ExportDialog_Cover, _cover.Time);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CoverFailed))]
    private bool _saveCover;

    [ObservableProperty] private byte[]? _coverJpeg;

    /// <summary>Why the cover could not be drawn.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CoverFailed))]
    private string? _coverError;

    public bool CoverFailed => SaveCover && CoverError is not null;

    /// <summary>The cover is being drawn (a line says so; «Экспорт» waits for it in the open window, where «Отмена» works).</summary>
    [ObservableProperty] private bool _isDrawingCover;

    /// <summary>How long «Экспорт» waits for a cover at most; then the video is exported without it.</summary>
    internal TimeSpan CoverTimeout { get; set; } = TimeSpan.FromSeconds(20);

    partial void OnSaveCoverChanged(bool value)
    {
        if (value && _cover is not null) _coverTask ??= RenderCoverAsync(_cover);
    }

    private async Task<byte[]?> RenderCoverAsync(ExportCoverSource cover)
    {
        IsDrawingCover = true;
        try
        {
            return CoverJpeg = await cover.Render(_coverCancellation.Token);
        }
        catch (OperationCanceledException)
        {
            return null;
        }
        catch (Exception ex)
        {
            CoverError = string.Format(Strings.ExportDialog_CoverFailed, ex.Message);
            return null;
        }
        finally
        {
            IsDrawingCover = false;
        }
    }

    /// <summary>The dialog closed: a cover still being drawn is given up.</summary>
    public void CancelCover() => _coverCancellation.Cancel();

    /// <summary>The YouTube timestamps of the exported part, one line per route.</summary>
    public string Timestamps { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(OutputPath))]
    [NotifyCanExecuteChangedFor(nameof(ExportCommand))]
    private string _folder = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(OutputPath))]
    [NotifyCanExecuteChangedFor(nameof(ExportCommand))]
    private string _fileName = "";

    /// <summary>The folder and the file name, the chosen file type's extension added when the name has no extension; null while either is empty
    /// or not a usable path.</summary>
    public string? OutputPath
    {
        get
        {
            var name = FileName.Trim();
            var folder = Folder.Trim();
            if (name.Length == 0 || folder.Length == 0) return null;
            var extension = ExportFormat.ExtensionOf(Settings.Value.Container);
            if (!Path.HasExtension(name)) name += extension;
            // D076: the chosen file type wins over another video extension typed or picked (.mp4 / .mov / .mkv).
            else if (ExportFormat.ContainerOf(name) is not null) name = Path.ChangeExtension(name, extension);
            try
            {
                return Path.Combine(folder, name);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }

    /// <summary>The dialog's answer: the result on «Экспортировать», null on «Отмена» / closing the window.</summary>
    public event EventHandler<ExportDialogResult?>? Closed;

    /// <summary>Raised by «Копировать» with the timestamps; the view puts them on the clipboard.</summary>
    public event EventHandler<string>? CopyRequested;

    private void SetPath(string path)
    {
        try
        {
            Folder = Path.GetDirectoryName(path) ?? "";
            FileName = Path.GetFileName(path);
        }
        catch (ArgumentException)
        {
            FileName = path;
        }
    }

    public bool CanBrowse => _browse is not null;

    [RelayCommand]
    private async Task Browse()
    {
        if (_browse is null) return;
        if (await _browse(Folder, FileName) is { } chosen) SetPath(chosen);
    }

    /// <summary>A path, and a codec this computer can encode (D076).</summary>
    private bool CanExport() => OutputPath is not null && Settings.CanEncode;

    [RelayCommand(CanExecute = nameof(CanExport))]
    private async Task Export()
    {
        // D060 §3: a preset of exactly the canvas's size is stored as the canvas — the same output, nothing new in the file.
        if (OutputPath is not { } path) return;
        var result = new ExportDialogResult(path) { Encoding = ExportResolutions.Normalize(Settings.Value, _canvas), SaveSubtitles = SaveSubtitles && HasSubtitles };
        if (SaveCover && _coverTask is { } drawing)
        {
            byte[]? cover = null;
            try
            {
                cover = await drawing.WaitAsync(CoverTimeout, _coverCancellation.Token);
            }
            catch (TimeoutException)
            {
                // a decoder that does not answer: the video goes without the cover, and its end says so
            }
            catch (OperationCanceledException)
            {
                return;     // the window was closed meanwhile
            }
            if (_coverCancellation.IsCancellationRequested) return;
            result = result with { SaveCover = true, Cover = cover };
        }
        Settings.Detach();
        Closed?.Invoke(this, result);
    }

    [RelayCommand]
    private void Cancel()
    {
        CancelCover();
        Settings.Detach();
        Closed?.Invoke(this, null);
    }

    [RelayCommand]
    private void Copy() => CopyRequested?.Invoke(this, Timestamps);
}
