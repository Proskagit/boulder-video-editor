using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Composition;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.Core.Subtitles;
using AiVideoEditor.UI.Common;
using AiVideoEditor.UI.Localization;
using AiVideoEditor.UI.Rendering;
using AiVideoEditor.UI.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AiVideoEditor.UI.ViewModels;

/// <summary>A subtitle in the window's list: its time and its text on one line; <see cref="Draft"/> is what is being typed.</summary>
public sealed partial class SubtitleRowViewModel(Guid id) : ObservableObject
{
    public Guid Id { get; } = id;

    public MediaTime Start { get; private set; }

    /// <summary>The clip's text, its lines joined.</summary>
    public string Text { get; private set; } = "";

    [ObservableProperty] private string _time = "";
    [ObservableProperty] private string _draft = "";

    internal void Update(TextClip clip, FrameRate rate)
    {
        Start = clip.TimelineStart;
        Time = TimeFormat.ToTimecode(clip.TimelineStart, rate);
        var text = SubtitlesViewModel.OneLine(clip.Text);
        if (text == Text) return;   // something else changed: what is being typed stays
        Text = text;
        Draft = text;
    }

    public void Revert() => Draft = Text;
}

/// <summary>
/// D087: the «Субтитры» window — recognises the speech of the selected clips (none: of the timeline) into subtitles, lists them for
/// editing, gives one's look to all, saves the .srt. One for the application: a recognition goes on with the window closed (the
/// toolbar's badge shows it). Runs on the UI context.
/// </summary>
public sealed partial class SubtitlesViewModel : ViewModelBase
{
    private readonly IProjectService _projects;
    private readonly ITimelineEditService _edit;
    private readonly ISpeechTranscriber _transcriber;
    private readonly ISpeechModelStore _model;
    private readonly ITextBoxMeasurer _measurer;
    private readonly IDialogService _dialogs;
    private readonly IFilePickerService _picker;
    private readonly EditingLock _lock;
    private readonly ILogger _logger;
    private CancellationTokenSource? _cancel;

    public SubtitlesViewModel(IProjectService projects, ITimelineEditService edit, ISpeechTranscriber transcriber, ISpeechModelStore model,
        ITextBoxMeasurer measurer, IDialogService dialogs, IFilePickerService picker, EditingLock editingLock, ILogger<SubtitlesViewModel>? logger = null)
    {
        _projects = projects;
        _edit = edit;
        _transcriber = transcriber;
        _model = model;
        _measurer = measurer;
        _dialogs = dialogs;
        _picker = picker;
        _lock = editingLock;
        _logger = (ILogger?)logger ?? NullLogger.Instance;
        projects.TimelineChanged += (_, _) => Refresh();
        projects.ProjectChanged += (_, _) =>
        {
            _cancel?.Cancel();
            Rows.Clear();
            Status = "";
            Refresh();
        };
        Refresh();
    }

    /// <summary>The timeline's selection.</summary>
    public Func<IReadOnlyList<Guid>> SelectedClips { get; set; } = () => [];

    /// <summary>Moves the playhead.</summary>
    public Action<MediaTime> Seek { get; set; } = _ => { };

    public ObservableCollection<SubtitleRowViewModel> Rows { get; } = new();

    public IReadOnlyList<string> Languages { get; } = [Strings.Subtitles_LanguageAuto, "Русский", "English"];

    /// <summary>An index of <see cref="Languages"/> (<see cref="SpeechLanguage"/>'s order).</summary>
    [ObservableProperty] private int _language;

    [ObservableProperty] private string _status = "";
    [ObservableProperty] private double _progress;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RecognizeCommand))]
    [NotifyCanExecuteChangedFor(nameof(CancelCommand))]
    private bool _isBusy;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveSrtCommand))]
    [NotifyCanExecuteChangedFor(nameof(StyleAllCommand))]
    private bool _hasSubtitles;

    /// <summary>The toolbar's badge (D078).</summary>
    public IReadOnlyList<BackgroundActivity> ActivityQueue => IsBusy ? [new BackgroundActivity(Strings.Subtitles_Title, Progress)] : [];

    public event EventHandler? StatusChanged;

    partial void OnIsBusyChanged(bool value) => StatusChanged?.Invoke(this, EventArgs.Empty);
    partial void OnProgressChanged(double value) => StatusChanged?.Invoke(this, EventArgs.Empty);

    private FrameSize Canvas => new(_projects.Current.Settings.FrameWidth, _projects.Current.Settings.FrameHeight);

    internal static string OneLine(string text) => string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private void Refresh()
    {
        var clips = SubtitleFile.ClipsOf(_projects.Current.Timeline);
        if (!clips.Select(c => c.Id).SequenceEqual(Rows.Select(r => r.Id)))
        {
            var old = Rows.ToDictionary(r => r.Id);
            Rows.Clear();
            foreach (var clip in clips) Rows.Add(old.GetValueOrDefault(clip.Id) ?? new SubtitleRowViewModel(clip.Id));
        }
        for (var i = 0; i < clips.Count; i++) Rows[i].Update(clips[i], _projects.Current.Settings.FrameRate);
        HasSubtitles = clips.Count > 0;
    }

    // --- Recognition ---------------------------------------------------------------

    private bool CanRecognize() => !IsBusy;

    [RelayCommand(CanExecute = nameof(CanRecognize))]
    private async Task Recognize()
    {
        if (IsBusy) return;
        CommitDrafts();
        using var cancel = new CancellationTokenSource();
        _cancel = cancel;
        Progress = 0;
        IsBusy = true;
        try
        {
            Status = await RecognizeAsync(cancel.Token);
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        {
            Status = Strings.Subtitles_Cancelled;
        }
        catch (SpeechRecognitionException ex)
        {
            _logger.LogWarning(ex, "Subtitles: not recognised.");
            Status = ex.Message;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Subtitles: the recognition failed.");
            Status = string.Format(CultureInfo.CurrentCulture, Core.Localization.Messages.Speech_Failed, ex.Message);
        }
        finally
        {
            _cancel = null;
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(IsBusy))]
    private void Cancel() => _cancel?.Cancel();

    /// <summary>What to tell the user at the end.</summary>
    private async Task<string> RecognizeAsync(CancellationToken ct)
    {
        var project = _projects.Current;
        var clips = SubtitleBuilder.ClipsOf(project, SelectedClips());
        if (clips.Count == 0) return Strings.Subtitles_NoClips;
        var before = MediaClips(project).Select(c => c.Id).ToHashSet();
        var parts = clips.Select(c => (Asset: c.MediaAssetId, In: c.SourceIn, Out: c.SourceOut)).ToList();
        if (await _transcriber.CheckAsync(ct) is { } unavailable) return unavailable;

        var spans = clips.Select(c => (c.TimelineStart, c.TimelineEnd)).ToList();
        var replaced = SubtitleFile.Within(project.Timeline, spans).Count;
        if (replaced > 0 && !await AskAsync(Strings.Subtitles_ReplaceTitle,
                string.Format(CultureInfo.CurrentCulture, Strings.Subtitles_ReplaceQuestion, replaced), Strings.Common_Replace)) return "";
        if (!_model.IsInstalled)
        {
            if (!await AskAsync(Strings.Subtitles_ModelTitle, string.Format(CultureInfo.CurrentCulture, Strings.Subtitles_ModelQuestion,
                    _model.Bytes / 1_000_000), Strings.Subtitles_ModelDownload)) return "";
            ct.ThrowIfCancellationRequested();
            Status = Strings.Subtitles_Downloading;
            await _model.DownloadAsync(Report(0, 1, ct), ct);
        }
        ct.ThrowIfCancellationRequested();

        var fallback = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru" ? SpeechLanguage.Russian : SpeechLanguage.English;
        var assets = project.MediaAssets.ToDictionary(a => a.Id);
        var files = clips.GroupBy(c => c.MediaAssetId).Where(g => assets.ContainsKey(g.Key)).ToList();
        var speech = new Dictionary<Guid, IReadOnlyList<SpokenPhrase>>();
        var failed = new List<string>();
        for (var i = 0; i < files.Count; i++)
        {
            var asset = assets[files[i].Key];
            var name = Path.GetFileName(asset.FilePath);
            Status = string.Format(CultureInfo.CurrentCulture, Strings.Subtitles_Recognizing, i + 1, files.Count, name);
            var request = new SpeechRequest(asset.FilePath, asset.Metadata!.StartTime ?? MediaTime.Zero, asset.Metadata.Duration,
                parts.Where(p => p.Asset == asset.Id).Select(p => (p.In, p.Out)).ToList(), (SpeechLanguage)Math.Max(0, Language), fallback);
            var report = Report(i / (double)files.Count, (i + 1.0) / files.Count, ct);
            try
            {
                speech[asset.Id] = await Task.Run(() => _transcriber.TranscribeAsync(request, report, ct), ct);
            }
            catch (Exception ex) when (ex is not (OperationCanceledException or SpeechRecognitionException))
            {
                _logger.LogWarning(ex, "Subtitles: {File} is not readable.", asset.FilePath);   // the other files still get theirs
                failed.Add(name);
            }
        }
        ct.ThrowIfCancellationRequested();
        if (!ReferenceEquals(project, _projects.Current)) return "";
        if (_lock.IsLocked) return Strings.Subtitles_Locked;
        CommitDrafts();

        // The clips as they are now: the user may have edited meanwhile.
        // A new piece of a recognised part (a split, a copy) is one of them.
        var ids = clips.Select(c => c.Id).Concat(MediaClips(project).Where(c => !before.Contains(c.Id) &&
            parts.Any(p => p.Asset == c.MediaAssetId && c.SourceIn >= p.In && c.SourceOut <= p.Out)).Select(c => c.Id)).ToHashSet();
        var now = SubtitleBuilder.ClipsOf(project, ids).Where(c => ids.Contains(c.Id) && speech.ContainsKey(c.MediaAssetId)).ToList();
        var notes = failed.Count > 0 ? " " + string.Format(CultureInfo.CurrentCulture, Strings.Subtitles_FilesFailed, string.Join(", ", failed)) : "";
        var cues = SubtitleBuilder.Cues(now, speech, LineLength());
        if (cues.Count == 0) return Strings.Subtitles_NoSpeech + notes;
        var result = _edit.SetSubtitles(cues, now.Select(c => (c.TimelineStart, c.TimelineEnd)).ToList(), _measurer.Measure);
        return (result.Success ? string.Format(CultureInfo.CurrentCulture, Strings.Subtitles_Done, result.ClipIds.Count) : result.Message ?? "") + notes;
    }

    private static IEnumerable<MediaBackedClip> MediaClips(Core.Entities.Project project) =>
        project.Timeline.VideoTracks.Concat(project.Timeline.AudioTracks).SelectMany(t => t.Clips).OfType<MediaBackedClip>();

    private IProgress<double> Report(double from, double to, CancellationToken ct) => new Progress<double>(value =>
    {
        if (IsBusy && !ct.IsCancellationRequested) Progress = from + (to - from) * Math.Clamp(value, 0, 1);
    });

    private async Task<bool> AskAsync(string title, string message, string yes) =>
        await _dialogs.AskAsync(new DialogRequest { Title = title, Message = message, Buttons = [yes, Strings.Common_Cancel] }) == 0;

    /// <summary>A line of the subtitles as they look now.</summary>
    private int LineLength() => SubtitleFile.ClipsOf(_projects.Current.Timeline).FirstOrDefault() is { } clip
        ? SubtitleLayout.LineLength(Canvas, clip.FontSize * clip.Scale)
        : SubtitleLayout.LineLength(Canvas, SubtitleLayout.FontSize(Canvas));

    // --- Editing -------------------------------------------------------------------

    [RelayCommand]
    private void GoTo(SubtitleRowViewModel row) => Seek(row.Start);

    [RelayCommand]
    private void Delete(SubtitleRowViewModel row)
    {
        if (!_lock.IsLocked) Tell(_edit.DeleteClips([row.Id]));
    }

    /// <summary>The typed texts go to their subtitles; an emptied one gets its text back (✕ deletes).</summary>
    public void CommitDrafts()
    {
        foreach (var row in Rows.Where(r => r.Draft != r.Text).ToList())
        {
            var typed = OneLine(row.Draft);
            if (typed.Length > 0 && typed != row.Text && !_lock.IsLocked &&
                SubtitleFile.ClipsOf(_projects.Current.Timeline).FirstOrDefault(c => c.Id == row.Id) is { } clip)
            {
                var text = TextProperties.Of(clip)!.Value;
                var visual = VisualProperties.Of(clip)!.Value;
                Tell(_edit.SetClipProperties(clip.Id, Change(text, visual, SubtitleLayout.OffsetOf(Canvas, text, visual, _measurer.Measure), typed)));
            }
            row.Revert();   // the clip's text: the new one when it was taken
        }
    }

    private bool CanUseSubtitles() => HasSubtitles;

    /// <summary>The selected subtitle's look and place to every subtitle.</summary>
    [RelayCommand(CanExecute = nameof(CanUseSubtitles))]
    private void StyleAll()
    {
        CommitDrafts();
        if (_lock.IsLocked) return;
        var clips = SubtitleFile.ClipsOf(_projects.Current.Timeline);
        var selected = SelectedClips();
        if (clips.FirstOrDefault(c => selected.Contains(c.Id)) is not { } model)
        {
            Status = Strings.Subtitles_SelectOne;
            return;
        }
        var text = TextProperties.Of(model)!.Value;
        var visual = VisualProperties.Of(model)!.Value;
        var offset = SubtitleLayout.OffsetOf(Canvas, text, visual, _measurer.Measure);
        var result = _edit.EditAsOneStep("Style Subtitles", null, () => clips.Where(c => c != model)
            .Select(c => _edit.SetClipProperties(c.Id, Change(text, visual, offset, OneLine(c.Text)) with
            {
                // The motion runs over the fades (D075); never longer than the subtitle.
                Fade = new FadeProperties(Shorter(model.FadeIn, c.Duration), Shorter(model.FadeOut, c.Duration))
            })).ToList());
        if (result.Success) Status = Strings.Subtitles_Styled;
        else Tell(result);
    }

    /// <summary>The look with <paramref name="content"/> broken into lines anew, its bottom edge at the offset.</summary>
    private ClipPropertyChange Change(TextProperties look, VisualProperties visual, (double X, double Y) offset, string content)
    {
        var text = look with { Text = SubtitleLayout.Wrap(content, SubtitleLayout.LineLength(Canvas, look.FontSize * visual.Scale)) };
        return new ClipPropertyChange { Text = text, Visual = SubtitleLayout.Place(Canvas, text, visual, offset, _measurer.Measure) };
    }

    private static MediaTime Shorter(MediaTime a, MediaTime b) => a < b ? a : b;

    private void Tell(TimelineEditResult result)
    {
        if (!result.Success) Status = result.Message ?? "";
    }

    // --- The .srt file -------------------------------------------------------------

    [RelayCommand(CanExecute = nameof(CanUseSubtitles))]
    private async Task SaveSrt()
    {
        CommitDrafts();
        var project = _projects.Current;
        var text = SubtitleFile.Srt(project.Timeline);
        var path = await _picker.PickSaveFileAsync(new SaveFilePickerRequest
        {
            Title = Strings.Subtitles_SaveTitle, DefaultExtension = "srt", SuggestedFileName = project.Name + ".srt",
            StartFolder = project.LastExportSettings.OutputPath is { Length: > 0 } last ? Path.GetDirectoryName(last) : project.ProjectFolderPath,
            FileTypeFilters = [new FilePickerFileTypeFilter { Name = Strings.Subtitles_SrtType, Patterns = ["*.srt"] }]
        });
        if (path is null) return;
        if (File.Exists(path) && !await AskAsync(Strings.Export_ReplaceTitle,
                string.Format(CultureInfo.CurrentCulture, Strings.Subtitles_ReplaceFile, Path.GetFileName(path)), Strings.Common_Replace)) return;
        try
        {
            await File.WriteAllTextAsync(path, text, new UTF8Encoding(false));
            Status = string.Format(CultureInfo.CurrentCulture, Strings.Subtitles_Saved, path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Subtitles: {Path} not written.", path);
            Status = string.Format(CultureInfo.CurrentCulture, Strings.Subtitles_SaveFailed, ex.Message);
        }
    }
}
