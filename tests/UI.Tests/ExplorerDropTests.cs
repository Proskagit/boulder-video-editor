using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.Project;
using AiVideoEditor.Timeline;
using AiVideoEditor.UI.Common;
using AiVideoEditor.UI.Services;
using AiVideoEditor.UI.ViewModels.Panels;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AiVideoEditor.UI.Tests;

/// <summary>
/// D080 amendment 1 (the owner): files and folders dragged from Explorer — onto the Media Browser they are imported (a folder
/// gives its media files, its subfolders included); onto a timeline track they are imported, analysed and added there as files
/// dropped from the Media Browser are.
/// </summary>
public sealed class ExplorerDropTests : IDisposable
{
    private static readonly FrameRate Rate = FrameRate.Fps25;
    private readonly UndoRedoService _undo = new();
    private readonly ProjectService _projects;
    private readonly StatusService _status = new();
    private readonly string _root = Path.Combine(Path.GetTempPath(), "aive-drop-" + Guid.NewGuid().ToString("N"));

    public ExplorerDropTests()
    {
        _projects = new ProjectService(_undo, NullLogger<ProjectService>.Instance);
        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); } catch (IOException) { }
    }

    private string File(string relative)
    {
        var path = Path.Combine(_root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        System.IO.File.WriteAllText(path, "x");
        return path;
    }

    private MediaImportWorkflow Workflow(RecordingImport import) =>
        new(new NoPicker(), import, _projects, new MediaAnalysisCoordinator(new NoAnalysis(), _projects, NullLogger<MediaAnalysisCoordinator>.Instance),
            _status, NullLogger<MediaImportWorkflow>.Instance, showStatus: () => Task.CompletedTask);

    [Fact]
    public async Task A_dropped_folder_gives_its_media_files_and_a_dropped_file_itself()
    {
        var a = File(@"climbs\a.mp4");
        File(@"climbs\notes.txt");
        var c = File(@"climbs\day2\c.wav");
        var single = File("cover.jpg");
        var import = new RecordingImport();

        var added = await Workflow(import).ImportPathsAsync(new[] { Path.Combine(_root, "climbs"), single });

        Assert.Equal(new[] { a, c, single }, import.Paths);                         // no .txt; the folder's files in order
        Assert.Equal(3, added.Count);
        Assert.Equal(3, _projects.Current.MediaAssets.Count);
    }

    [Fact]
    public async Task Files_for_the_timeline_are_waited_for_until_analysed()
    {
        var import = new RecordingImport();
        var ids = await Workflow(import).ImportForTimelineAsync(new[] { File("a.mp4") }, TimeSpan.FromSeconds(10));
        var asset = Assert.Single(_projects.Current.MediaAssets);
        Assert.Equal(new[] { asset.Id }, ids);
        Assert.NotEqual(MediaAnalysisStatus.Pending, asset.AnalysisStatus);           // the analysis ran (here: no FFprobe → failed)
    }

    [Fact]
    public async Task Files_dropped_on_a_track_are_added_where_they_are_dropped()
    {
        var edit = new TimelineEditService(_projects, _undo, NullLogger<TimelineEditService>.Instance);
        var timeline = new TimelineViewModel(_projects, edit, _status, NullLogger<TimelineViewModel>.Instance) { SnappingEnabled = false };
        var asset = new MediaAsset
        {
            FilePath = File("a.mp4"), Kind = MediaKind.Video, AnalysisStatus = MediaAnalysisStatus.Completed,
            Metadata = new MediaMetadata { Duration = MediaTime.FromSeconds(4), FrameRate = Rate, AvgFrameRate = Rate, Width = 1920, Height = 1080 }
        };
        timeline.ImportFiles = paths =>
        {
            _projects.AddMediaAssets(new[] { asset });
            return Task.FromResult<IReadOnlyList<Guid>>(new[] { asset.Id });
        };
        var x = TimelineCoordinateMapper.TimeToX(MediaTime.FromSeconds(2), timeline.PixelsPerSecond);

        await timeline.DropFilesAsync(new[] { asset.FilePath }, null, x);

        var clip = Assert.Single(_projects.Current.Timeline.VideoTracks.SelectMany(t => t.Clips));
        Assert.Equal(asset.Id, ((VideoClip)clip).MediaAssetId);
    }

    private sealed class RecordingImport : IMediaImportService
    {
        public List<string> Paths { get; } = new();
        public IReadOnlySet<string> SupportedExtensions { get; } = new HashSet<string>();
        public Task<MediaImportBatchResult> ImportManyAsync(IEnumerable<string> filePaths, CancellationToken ct = default)
        {
            Paths.AddRange(filePaths);
            return Task.FromResult(new MediaImportBatchResult
            {
                Imported = Paths.Select(p => new MediaAsset { FilePath = p, Kind = MediaKind.Video }).ToList()
            });
        }
    }

    private sealed class NoPicker : IFilePickerService
    {
        public Task<IReadOnlyList<string>> PickFilesAsync(FilePickerRequest request, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
        public Task<string?> PickFolderAsync(FolderPickerRequest request, CancellationToken ct = default) => Task.FromResult<string?>(null);
        public Task<string?> PickSaveFileAsync(SaveFilePickerRequest request, CancellationToken ct = default) => Task.FromResult<string?>(null);
    }

    private sealed class NoAnalysis : IMediaAnalysisService
    {
        public Task<MediaAnalysisResult> AnalyzeAsync(string filePath, CancellationToken ct = default) =>
            Task.FromResult(MediaAnalysisResult.Failure(MediaAnalysisOutcome.ProbeToolUnavailable, "test"));
    }
}
