using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.Core.Music;
using AiVideoEditor.Core.Playback;
using AiVideoEditor.Project;
using AiVideoEditor.Timeline;
using AiVideoEditor.UI.Services;
using AiVideoEditor.UI.ViewModels;
using AiVideoEditor.UI.ViewModels.Panels;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AiVideoEditor.UI.Tests;

/// <summary>D086 amendment 7: «Применить» from the window to the timeline — a track that fails is left out; a closed window or another
/// project ends it with nothing changed; the command is off while an export holds the editing lock (D023).</summary>
public sealed class MusicWorkflowTests
{
    private readonly UndoRedoService _undo = new();
    private readonly ProjectService _projects;
    private readonly TimelineEditService _edit;
    private readonly StatusService _status = new();
    private readonly Library _library = new();
    private readonly Dialog _dialog = new();
    private readonly MusicSuggestionsWorkflow _workflow;

    public MusicWorkflowTests()
    {
        _projects = new ProjectService(_undo, NullLogger<ProjectService>.Instance);
        _edit = new TimelineEditService(_projects, _undo, NullLogger<TimelineEditService>.Instance);
        for (var i = 0; i < 2; i++)
        {
            var asset = new MediaAsset
            {
                FilePath = Path.Combine(Path.GetTempPath(), $"aive-music-flow-{i}.mp4"), Kind = MediaKind.Video, AnalysisStatus = MediaAnalysisStatus.Completed,
                Metadata = new MediaMetadata { Duration = MediaTime.FromSeconds(40), FrameRate = FrameRate.Fps25, AvgFrameRate = FrameRate.Fps25, Width = 1920, Height = 1080 }
            };
            _projects.Current.MediaAssets.Add(asset);
            Assert.True(_edit.AddClip(asset.Id).Success);
        }
        // A gap between the clips: two pieces.
        Assert.True(_edit.MoveClips([_projects.Current.Timeline.VideoTracks[0].Clips[1].Id], 100).Success);
        var highlights = new HighlightsCoordinator(_projects, new HighlightsCoordinatorTests.Decoder(), new HighlightsCoordinatorTests.NoSound(), _status,
            new HighlightsCoordinatorTests.Vision());
        var import = new MediaImportWorkflow(null!, new Import(), _projects,
            new MediaAnalysisCoordinator(new Analysis(), _projects, NullLogger<MediaAnalysisCoordinator>.Instance), _status,
            NullLogger<MediaImportWorkflow>.Instance, showStatus: () => Task.CompletedTask);
        _workflow = new MusicSuggestionsWorkflow(_projects, highlights, new Catalog(), new Silent(), new Settings(), _dialog, _library, _edit, _status, import);
    }

    private int MusicClips => _projects.Current.Timeline.AudioTracks.Sum(t => t.Clips.Count);

    private static async Task Until(Func<bool> done)
    {
        for (var i = 0; i < 1000 && !done(); i++) await Task.Delay(10);
        Assert.True(done());
    }

    [Fact]
    public async Task The_picked_tracks_land_on_the_timeline_and_a_failed_one_is_left_out()
    {
        _library.Fail = "2";
        _dialog.Shown = vm => { vm.ApplyCommand.Execute(null); return Task.CompletedTask; };
        await _workflow.ShowAsync(null);
        Assert.Equal(1, MusicClips);
        Assert.Contains("T2", _status.Message);
        _undo.Undo();
        Assert.Equal(0, MusicClips);
    }

    [Fact]
    public async Task Closing_the_window_while_it_downloads_leaves_the_timeline_alone()
    {
        _library.Gate = new TaskCompletionSource();
        _dialog.Shown = async vm =>
        {
            vm.ApplyCommand.Execute(null);
            await Until(() => _library.Asked > 0);
            vm.CloseCommand.Execute(null);
        };
        await _workflow.ShowAsync(null);
        _library.Gate.SetResult();
        await Task.Delay(300);
        Assert.Equal((0, 2), (MusicClips, _projects.Current.MediaAssets.Count));
    }

    [Fact]
    public async Task Another_project_opened_meanwhile_gets_no_music()
    {
        _library.Gate = new TaskCompletionSource();
        _dialog.Shown = async vm =>
        {
            vm.ApplyCommand.Execute(null);
            await Until(() => _library.Asked > 0);
            _projects.CreateNew("other");
            _library.Gate.SetResult();
            await Until(() => !vm.IsBusy);
            vm.CloseCommand.Execute(null);
        };
        await _workflow.ShowAsync(null);
        Assert.Equal((0, 0), (MusicClips, _projects.Current.MediaAssets.Count));
    }

    [Fact]
    public void The_command_is_off_while_an_export_runs()
    {
        var editing = new EditingLock();
        var timeline = new TimelineViewModel(_projects, _edit, _status, NullLogger<TimelineViewModel>.Instance, editing,
            highlights: new HighlightsCoordinator(_projects, new HighlightsCoordinatorTests.Decoder(), new HighlightsCoordinatorTests.NoSound(), _status), music: _workflow);
        Assert.True(timeline.SuggestMusicCommand.CanExecute(null));
        var told = 0;
        timeline.SuggestMusicCommand.CanExecuteChanged += (_, _) => told++;
        using (editing.Acquire()) Assert.False(timeline.SuggestMusicCommand.CanExecute(null));
        Assert.True(timeline.SuggestMusicCommand.CanExecute(null));
        Assert.True(told >= 2);
    }

    /// <summary>The window: waits for the tracks, does what the test does, closes when asked.</summary>
    private sealed class Dialog : IMusicSuggestionsDialog
    {
        public Func<MusicSuggestionsViewModel, Task> Shown = _ => Task.CompletedTask;

        public async Task ShowAsync(MusicSuggestionsViewModel suggestions)
        {
            var closed = new TaskCompletionSource();
            suggestions.CloseRequested += (_, _) => closed.TrySetResult();
            await Until(() => !suggestions.IsBusy);
            await Shown(suggestions);
            await closed.Task.WaitAsync(TimeSpan.FromSeconds(20));
            suggestions.Dispose();
        }
    }

    private sealed class Catalog : IMusicCatalog
    {
        private int _next;
        public string Name => "Fake";

        public Task<IReadOnlyList<MusicTrack>> SearchAsync(MusicQuery query, CancellationToken cancellationToken)
        {
            var id = (++_next).ToString(System.Globalization.CultureInfo.InvariantCulture);
            return Task.FromResult<IReadOnlyList<MusicTrack>>(Enumerable.Range(0, query.Count).Select(i => new MusicTrack("jamendo", i == 0 ? id : $"{id}-{i}", "T" + id, "A",
                MediaTime.FromSeconds(100), MusicLicences.By, null, "p", "s" + id + i, "d", MusicSpeed.Low, [])).ToList());
        }

        public Task<IReadOnlyList<MusicTrack>> FindAsync(string text, MusicQuery query, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<IReadOnlyList<MusicTrack>> SimilarAsync(MusicTrack track, MusicQuery query, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class Library : IMusicLibrary
    {
        public string? Fail;
        public TaskCompletionSource? Gate;
        public int Asked;
        public string FolderFor(string? projectFolder) => Path.GetTempPath();
        public MusicTrack? CreditsOf(string filePath) => null;

        public async Task<string> DownloadAsync(MusicTrack track, string folder, CancellationToken cancellationToken)
        {
            Asked++;
            if (Gate is { } gate) await gate.Task.WaitAsync(cancellationToken);
            if (track.Id == Fail) throw new MusicCatalogException(MusicCatalogFailure.Offline, "x");
            return Path.Combine(folder, $"aive-music-flow-{track.Id}.mp3");
        }
    }

    private sealed class Import : IMediaImportService
    {
        public IReadOnlySet<string> SupportedExtensions { get; } = new HashSet<string>();
        public Task<MediaImportBatchResult> ImportManyAsync(IEnumerable<string> filePaths, CancellationToken ct = default) =>
            Task.FromResult(new MediaImportBatchResult { Imported = filePaths.Select(p => new MediaAsset { FilePath = p, Kind = MediaKind.Audio }).ToList() });
    }

    private sealed class Analysis : IMediaAnalysisService
    {
        public Task<MediaAnalysisResult> AnalyzeAsync(string filePath, CancellationToken ct = default) =>
            Task.FromResult(MediaAnalysisResult.Success(new MediaMetadata { Duration = MediaTime.FromSeconds(100), AudioSampleRate = 48000, AudioCodec = "mp3" }));
    }

    private sealed class Silent : IMusicPreviewPlayer
    {
        public string? Playing => null;
        public double Volume { get; set; }
        public TimeSpan Position => default;
        public TimeSpan Length => default;
        public event EventHandler? Stopped { add { } remove { } }
        public void Seek(TimeSpan position) { }
        public Task<float[]> PeaksAsync(string streamUrl, int count, CancellationToken cancellationToken) => Task.FromResult(Array.Empty<float>());
        public Task PlayAsync(string streamUrl, CancellationToken cancellationToken) => Task.CompletedTask;
        public void Stop() { }
        public void Dispose() { }
    }

    private sealed class Settings : IUserSettingsService
    {
        public UserSettings Current { get; private set; } = new();
        public event EventHandler? Changed { add { } remove { } }
        public void Update(Func<UserSettings, UserSettings> change) => Current = change(Current);
    }
}
