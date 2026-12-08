using System.Collections.Immutable;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.Core.Subtitles;
using AiVideoEditor.Project;
using AiVideoEditor.Timeline;
using AiVideoEditor.UI.Localization;
using AiVideoEditor.UI.Rendering;
using AiVideoEditor.UI.Services;
using AiVideoEditor.UI.ViewModels;
using AiVideoEditor.UI.Views;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AiVideoEditor.UI.Tests;

/// <summary>D087: the «Субтитры» window — the recognition with its questions, the list's editing, one look for all, the .srt.</summary>
[Collection(AvaloniaControlsCollection.Name)]
public sealed class SubtitlesViewModelTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("aive-subtitles-").FullName;
    private readonly UndoRedoService _undo = new();
    private readonly ProjectService _projects;
    private readonly TimelineEditService _edit;
    private readonly EditingLock _lock = new();
    private readonly ScriptedPicker _picker = new();
    private readonly Transcriber _transcriber = new();
    private readonly Model _model = new();
    private ScriptedDialogs _dialogs = new();

    public SubtitlesViewModelTests()
    {
        _projects = new ProjectService(_undo, NullLogger<ProjectService>.Instance);
        _edit = new TimelineEditService(_projects, _undo, NullLogger<TimelineEditService>.Instance);
    }

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private sealed class Model : ISpeechModelStore
    {
        public bool IsInstalled { get; set; } = true;
        public long Bytes => 574_000_000;
        public Task DownloadAsync(IProgress<double>? progress, CancellationToken ct)
        {
            IsInstalled = true;
            return Task.CompletedTask;
        }
    }

    private sealed class Transcriber : ISpeechTranscriber
    {
        public List<SpeechRequest> Requests { get; } = new();
        public Func<SpeechRequest, IReadOnlyList<SpokenPhrase>> Answer { get; set; } = _ => [Say(1, "Держи"), Say(4, "Давай")];
        public Task<string?> CheckAsync(CancellationToken ct) => Task.FromResult<string?>(null);
        public Task<IReadOnlyList<SpokenPhrase>> TranscribeAsync(SpeechRequest request, IProgress<double>? progress, CancellationToken ct)
        {
            lock (Requests) Requests.Add(request);
            return Task.FromResult(Answer(request));
        }
    }

    private sealed class Measurer : ITextBoxMeasurer
    {
        public (double Width, double Height) Measure(TextProperties text) => (400, text.FontSize * 1.2 * text.Text.Split('\n').Length);
    }

    private static SpokenPhrase Say(double at, string text) =>
        new(ImmutableArray.Create(new SpokenWord(text, MediaTime.FromSeconds(at), MediaTime.FromSeconds(at + 1))));

    private Guid AddVideo(string name)
    {
        var asset = new MediaAsset
        {
            FilePath = Path.Combine(_dir, name), Kind = MediaKind.Video, AnalysisStatus = MediaAnalysisStatus.Completed,
            Metadata = new MediaMetadata { Duration = MediaTime.FromSeconds(10), FrameRate = FrameRate.Fps25, Width = 1920, Height = 1080, AudioCodec = "aac", AudioSampleRate = 48000 }
        };
        _projects.Current.MediaAssets.Add(asset);
        var track = _projects.Current.Timeline.VideoTracks[0];
        var clip = new VideoClip
        {
            MediaAssetId = asset.Id, TimelineStart = track.Clips.Select(c => c.TimelineEnd).DefaultIfEmpty(MediaTime.Zero).Max(),
            Duration = MediaTime.FromSeconds(10), SourceOut = MediaTime.FromSeconds(10)
        };
        track.Clips.Add(clip);
        return clip.Id;
    }

    private SubtitlesViewModel Window(params int?[] answers)
    {
        _dialogs = new ScriptedDialogs(answers);
        return new SubtitlesViewModel(_projects, _edit, _transcriber, _model, new Measurer(), _dialogs, _picker, _lock);
    }

    private IReadOnlyList<TextClip> Subtitles => SubtitleFile.ClipsOf(_projects.Current.Timeline);

    [Fact]
    public async Task The_first_recognition_asks_for_the_model_and_fills_the_list()
    {
        AddVideo("a.mp4");
        _model.IsInstalled = false;

        var refused = Window(1);
        await refused.RecognizeCommand.ExecuteAsync(null);
        Assert.Empty(_transcriber.Requests);

        var vm = Window(0);
        await vm.RecognizeCommand.ExecuteAsync(null);

        Assert.Contains("574", Assert.Single(_dialogs.Asked).Message);
        Assert.Equal(["Держи", "Давай"], vm.Rows.Select(r => r.Draft));
        Assert.Equal(string.Format(Strings.Subtitles_Done, 2), vm.Status);
        Assert.False(vm.IsBusy);
        _undo.Undo();
        Assert.Empty(vm.Rows);
        Assert.False(vm.HasSubtitles);
    }

    [Fact]
    public async Task Existing_subtitles_are_replaced_only_after_a_yes_and_only_under_the_selected_clips()
    {
        AddVideo("a.mp4");
        var second = AddVideo("b.mp4");
        await Window().RecognizeCommand.ExecuteAsync(null);
        Assert.Equal(4, Subtitles.Count);
        var kept = Subtitles.Take(2).Select(c => c.Id).ToList();

        _transcriber.Answer = _ => [Say(2, "Новое")];
        var vm = Window(1, 0);
        vm.SelectedClips = () => [second];
        await vm.RecognizeCommand.ExecuteAsync(null);
        Assert.Equal(4, Subtitles.Count);

        await vm.RecognizeCommand.ExecuteAsync(null);
        Assert.Equal(["Держи", "Давай", "Новое"], Subtitles.Select(c => c.Text));
        Assert.Equal(kept, Subtitles.Take(2).Select(c => c.Id));
    }

    [Fact]
    public async Task An_unreadable_file_is_named_and_its_old_subtitles_stay_no_speech_deletes_nothing()
    {
        AddVideo("a.mp4");
        AddVideo("b.mp4");
        await Window().RecognizeCommand.ExecuteAsync(null);

        _transcriber.Answer = r => r.FilePath.EndsWith("a.mp4") ? throw new IOException("broken") : [Say(2, "Новое")];
        var vm = Window(0, 0);
        await vm.RecognizeCommand.ExecuteAsync(null);
        Assert.Equal(["Держи", "Давай", "Новое"], Subtitles.Select(c => c.Text));
        Assert.Contains("a.mp4", vm.Status);

        _transcriber.Answer = _ => [];
        await vm.RecognizeCommand.ExecuteAsync(null);
        Assert.Equal(3, Subtitles.Count);
        Assert.Equal(Strings.Subtitles_NoSpeech, vm.Status);
    }

    [Fact]
    public async Task A_clip_split_while_recognising_gets_the_subtitles_of_both_halves()
    {
        var clip = AddVideo("a.mp4");
        using var ui = new TestUiThread();
        var vm = Window();
        vm.SelectedClips = () => [clip];
        _transcriber.Answer = _ =>
        {
            Assert.True(_edit.Split(MediaTime.FromSeconds(3), [clip]).Success);
            return [Say(1, "Держи"), Say(4, "Давай")];
        };

        await ui.Run(() => vm.RecognizeCommand.ExecuteAsync(null));

        Assert.Equal(["Держи", "Давай"], Subtitles.Select(c => c.Text));
    }

    /// <summary>The worker in the application's real exe: a model that is not there is its answer, not a hang or a window.</summary>
    [Fact]
    public async Task The_applications_exe_is_the_speech_worker()
    {
        var recognizer = new Vision.Speech.WhisperRecognizer(Path.Combine(_dir, "no-model.bin"), Path.Combine(AppContext.BaseDirectory, "BoulderVideoEditor.exe"));
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(60));

        var error = await Assert.ThrowsAsync<SpeechRecognitionException>(() => recognizer.RecognizeAsync(Path.Combine(_dir, "x.pcm"),
            [new SpeechChunk(0, 16000, [(0, 16000)])], SpeechLanguage.Russian, SpeechLanguage.Russian, [], _ => { }, (_, _) => { }, limit.Token));

        Assert.DoesNotContain("exit code", error.Message);
    }

    [Fact]
    public async Task Another_project_opened_meanwhile_gets_nothing()
    {
        AddVideo("a.mp4");
        using var ui = new TestUiThread();
        var vm = Window();
        _transcriber.Answer = _ =>
        {
            _projects.CreateNew("other");
            return [Say(1, "Держи")];
        };

        await ui.Run(() => vm.RecognizeCommand.ExecuteAsync(null));

        Assert.Empty(Subtitles);
        Assert.False(vm.IsBusy);
    }

    [Fact]
    public async Task A_typed_text_is_wrapped_into_its_clip_with_the_bottom_edge_kept()
    {
        AddVideo("a.mp4");
        var vm = Window();
        await vm.RecognizeCommand.ExecuteAsync(null);
        var clip = Subtitles[0];
        double Bottom() => clip.PositionY + clip.FontSize * 1.2 * clip.Text.Split('\n').Length / 2;
        var bottom = Bottom();

        vm.Rows[0].Draft = "Держи верёвку крепче, я сейчас пойду наверх и всё сниму";
        vm.CommitDrafts();
        Assert.Equal(2, clip.Text.Split('\n').Length);
        Assert.Equal(bottom, Bottom(), 3);

        vm.Rows[0].Draft = "  ";
        vm.CommitDrafts();
        Assert.StartsWith("Держи верёвку", vm.Rows[0].Draft);
        _undo.Undo();
        Assert.Equal("Держи", vm.Rows[0].Draft);

        vm.DeleteCommand.Execute(vm.Rows[0]);
        Assert.Equal("Давай", Assert.Single(vm.Rows).Draft);
    }

    [Fact]
    public async Task The_selected_ones_look_goes_to_all_as_one_undo_and_the_texts_stay()
    {
        AddVideo("a.mp4");
        var vm = Window();
        await vm.RecognizeCommand.ExecuteAsync(null);
        vm.StyleAllCommand.Execute(null);
        Assert.Equal(Strings.Subtitles_SelectOne, vm.Status);

        var model = Subtitles[1];
        vm.SelectedClips = () => [model.Id];
        Assert.True(_edit.SetClipProperties(model.Id, new ClipPropertyChange { Text = TextProperties.Of(model)!.Value with { ColorHex = "#FFCC00" },
            Fade = new FadeProperties(MediaTime.FromSeconds(0.4), MediaTime.Zero) }).Success);
        vm.StyleAllCommand.Execute(null);

        Assert.Equal([("Держи", "#FFCC00"), ("Давай", "#FFCC00")], Subtitles.Select(c => (c.Text, c.ColorHex)));
        Assert.Equal(model.FadeIn, Subtitles[0].FadeIn);
        _undo.Undo();
        Assert.Equal(["#FFFFFF", "#FFCC00"], Subtitles.Select(c => c.ColorHex));
    }

    [Fact]
    public async Task The_srt_is_saved_and_the_view_shows_the_list()
    {
        AddVideo("a.mp4");
        var vm = Window(1, 0);
        await vm.RecognizeCommand.ExecuteAsync(null);
        var path = Path.Combine(_dir, "x.srt");
        File.WriteAllText(path, "mine");

        _picker.SaveFiles.Enqueue(path);
        await vm.SaveSrtCommand.ExecuteAsync(null);
        Assert.Equal("mine", File.ReadAllText(path));
        _picker.SaveFiles.Enqueue(path);
        await vm.SaveSrtCommand.ExecuteAsync(null);
        Assert.Equal(SubtitleFile.Srt(_projects.Current.Timeline), File.ReadAllText(path));

        var view = new SubtitlesView { DataContext = vm };
        var list = view.GetLogicalDescendants().OfType<ListBox>().Single(c => c.Name == "RowList");
        Assert.Equal(2, list.ItemCount);

        // D087 amendment 1: the row itself is built (its template threw when the first subtitles appeared).
        var row = list.ItemTemplate!.Build(vm.Rows[0])!;
        row.DataContext = vm.Rows[0];
        Assert.Equal(2, row.GetLogicalDescendants().OfType<Button>().Count());
        Assert.Equal("Держи", row.GetLogicalDescendants().OfType<TextBox>().Single().Text);
    }
}
