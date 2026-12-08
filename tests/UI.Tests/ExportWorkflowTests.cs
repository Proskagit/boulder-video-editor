using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Composition;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Export;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.Project;
using AiVideoEditor.Timeline;
using AiVideoEditor.UI.Services;
using AiVideoEditor.UI.ViewModels;
using AiVideoEditor.UI.ViewModels.Panels;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using AiVideoEditor.UI.Localization;
using Xunit;

namespace AiVideoEditor.UI.Tests;

/// <summary>
/// Phase 8 Step 7: the Export command through <see cref="ExportWorkflow"/> — preflight (errors stop, warnings may be
/// accepted), the output file picker, the replace question, the progress window fed by the service's
/// <see cref="ExportProgress"/>, cancellation by the token only, the editing lock, the result messages per failure
/// category and <c>LastExportSettings</c>. Real project and timeline services; the export service, the dialogs, the
/// picker and the progress window are scripted.
/// </summary>
public sealed class ExportWorkflowTests : IDisposable
{
    private const int Ok = 0, Continue = 0, Replace = 0, Cancel = 1;

    private readonly string _root = Path.Combine(Path.GetTempPath(), "AiVideoEditorTests", Guid.NewGuid().ToString("N"));
    private readonly UndoRedoService _undo = new();
    private readonly ProjectService _projects;
    private readonly TimelineEditService _edit;
    private readonly StatusService _status = new();
    private readonly EditingLock _lock = new();
    private readonly FakeExportService _export = new();
    private readonly FakeProgressDialog _progressDialog = new();
    private readonly ScriptedPicker _picker = new();
    private readonly RecordingLogger _log = new();
    private ScriptedDialogs _dialogs = new();

    public ExportWorkflowTests()
    {
        Directory.CreateDirectory(_root);
        _projects = new ProjectService(_undo, NullLogger<ProjectService>.Instance);
        _edit = new TimelineEditService(_projects, _undo, NullLogger<TimelineEditService>.Instance);
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); } catch (IOException) { }
    }

    private ExportWorkflow Workflow(params int?[] answers) => Workflow(null, answers);

    private ExportWorkflow Workflow(InOutRangeService? inOut, params int?[] answers)
    {
        _dialogs = new ScriptedDialogs(answers);
        return new ExportWorkflow(_projects, _export, new Fonts("Segoe UI"), _picker, _dialogs, _progressDialog, _lock, _status, _log, inOut,
            exportDialog: _exportDialog, saveProject: SaveProject);
    }

    /// <summary>What «Сохранить и экспортировать» does here (D060 §2): the project counts as saved, or the save fails.</summary>
    private Task<bool> SaveProject()
    {
        Saves++;
        if (!SaveSucceeds) return Task.FromResult(false);
        _projects.Current.IsDirty = false;
        return Task.FromResult(true);
    }

    private int Saves { get; set; }
    private bool SaveSucceeds { get; set; } = true;

    private ScriptedExportDialog? _exportDialog;

    private string Output(string name = "out.mp4") => Path.Combine(_root, name);

    /// <summary>A project that can be exported: one text clip (no media); saved (D060 §2 asks about unsaved changes).</summary>
    /// <param name="saved">The project has no unsaved changes.</param>
    /// <param name="hasFolder">The project was saved once (it has a folder); D068 Р1: a project never saved is exported
    /// without the «unsaved changes» question.</param>
    private void ExportableProject(bool saved = true, bool hasFolder = true)
    {
        Assert.True(_edit.AddTrack(TrackType.Video).Success);
        Assert.True(_edit.AddTextClip(MediaTime.Zero).Success);
        if (hasFolder) _projects.Current.ProjectFolderPath = Path.Combine(Path.GetTempPath(), "aive-export-project");
        if (saved) _projects.Current.IsDirty = false;
    }

    private TextClip TextClip => _projects.Current.Timeline.VideoTracks.SelectMany(t => t.Clips).OfType<TextClip>().First();

    private static async Task WaitUntil(Func<bool> condition)
    {
        var until = DateTime.UtcNow + TimeSpan.FromSeconds(10);
        while (!condition())
        {
            if (DateTime.UtcNow > until) throw new TimeoutException();
            await Task.Delay(5);
        }
    }

    // --- Command -------------------------------------------------------------------------------

    [Fact]
    public void The_export_command_is_available_while_nothing_is_exported()
    {
        var toolbar = new ToolbarViewModel(_undo, null!, null!, _status, Workflow(), _lock);

        Assert.True(toolbar.ExportCommand.CanExecute(null));
        using (_lock.Acquire())
            Assert.False(toolbar.ExportCommand.CanExecute(null));
        Assert.True(toolbar.ExportCommand.CanExecute(null));
    }

    [Fact]
    public async Task A_new_empty_project_cannot_be_exported()
    {
        // The editor always has a current project; with nothing on the timeline the preflight blocks.
        var outcome = await Workflow(Ok).RunAsync();

        Assert.Equal(ExportOutcomeKind.PreflightFailed, outcome.Kind);
        Assert.Contains("The timeline is empty.", Assert.Single(_dialogs.Asked).Message);
        Assert.Empty(_picker.SaveRequests);
        Assert.Empty(_export.Jobs);
    }

    // --- Preflight ------------------------------------------------------------------------------

    [Fact]
    public async Task Preflight_errors_are_listed_apart_from_warnings_and_nothing_is_encoded()
    {
        ExportableProject();
        TextClip.FontFamily = "No Such Font";                                     // warning
        var asset = new MediaAsset
        {
            FilePath = Path.Combine(_root, "gone.mp4"), Kind = MediaKind.Video, AnalysisStatus = MediaAnalysisStatus.Completed,
            Metadata = new MediaMetadata { Duration = MediaTime.FromSeconds(5), FrameRate = FrameRate.Fps30, Width = 64, Height = 36 }
        };
        _projects.Current.MediaAssets.Add(asset);
        _projects.Current.Timeline.VideoTracks[0].Clips.Add(new VideoClip
        {
            MediaAssetId = asset.Id, TimelineStart = MediaTime.FromSeconds(10), Duration = MediaTime.FromSeconds(1),
            SourceOut = MediaTime.FromSeconds(1)
        });                                                                       // offline media: error

        var outcome = await Workflow(Ok).RunAsync();

        Assert.Equal(ExportOutcomeKind.PreflightFailed, outcome.Kind);
        var message = Assert.Single(_dialogs.Asked).Message;
        var errors = message.IndexOf("Errors:", StringComparison.Ordinal);
        var warnings = message.IndexOf("Warnings:", StringComparison.Ordinal);
        Assert.True(errors >= 0 && warnings > errors, message);
        Assert.Contains("'gone.mp4' is offline", message[errors..warnings]);
        Assert.Contains("No Such Font", message[warnings..]);
        Assert.Empty(_picker.SaveRequests);
        Assert.Empty(_export.Jobs);
        Assert.Contains("Export not possible", _status.Message);
    }

    /// <summary>A text clip (exportable) plus a video clip after it whose file is <paramref name="file"/>.</summary>
    private MediaAsset ProjectWithVideo(string file, bool markedMissing)
    {
        ExportableProject();
        var asset = new MediaAsset
        {
            FilePath = file, Kind = MediaKind.Video, AnalysisStatus = MediaAnalysisStatus.Completed, IsMissing = markedMissing,
            Metadata = new MediaMetadata { Duration = MediaTime.FromSeconds(5), FrameRate = FrameRate.Fps30, Width = 64, Height = 36 }
        };
        _projects.Current.MediaAssets.Add(asset);
        _projects.Current.Timeline.VideoTracks[0].Clips.Add(new VideoClip
        {
            MediaAssetId = asset.Id, TimelineStart = MediaTime.FromSeconds(10), Duration = MediaTime.FromSeconds(1),
            SourceOut = MediaTime.FromSeconds(1)
        });
        return asset;
    }

    [Fact]
    public async Task A_file_gone_since_the_last_check_is_found_offline_before_the_preflight()
    {
        var file = Path.Combine(_root, "clip.mp4");
        File.WriteAllText(file, "x");
        var asset = ProjectWithVideo(file, markedMissing: false);
        File.Delete(file);                                                        // gone, no check since (D026 §2)

        var outcome = await Workflow(Ok).RunAsync();

        Assert.True(asset.IsMissing);                                             // the export re-checked first
        Assert.Equal(ExportOutcomeKind.PreflightFailed, outcome.Kind);
        Assert.Contains("'clip.mp4' is offline", Assert.Single(_dialogs.Asked).Message);
        Assert.Empty(_export.Jobs);
    }

    [Fact]
    public async Task A_file_back_since_the_last_check_is_online_for_the_preflight()
    {
        var file = Path.Combine(_root, "clip.mp4");
        File.WriteAllText(file, "x");
        var asset = ProjectWithVideo(file, markedMissing: true);                 // still marked from before

        var outcome = await Workflow().RunAsync();                               // the save picker is cancelled

        Assert.False(asset.IsMissing);
        Assert.Empty(_dialogs.Asked);                                             // no preflight error
        Assert.Equal(ExportOutcomeKind.NotStarted, outcome.Kind);
        Assert.Single(_picker.SaveRequests);                                      // it got as far as the output file
    }

    [Fact]
    public async Task Warnings_only_can_be_accepted()
    {
        ExportableProject();
        TextClip.FontFamily = "No Such Font";
        _picker.SaveFiles.Enqueue(Output());

        var outcome = await Workflow(Continue, Ok).RunAsync();

        Assert.Equal(ExportOutcomeKind.Succeeded, outcome.Kind);
        Assert.Equal("Export warnings", _dialogs.Asked[0].Title);
        Assert.Contains("No Such Font", _dialogs.Asked[0].Message);
        Assert.Single(_export.Jobs);
    }

    // --- the In / Out range (Phase 15 Step 15.7, D030 §8, Q10 / Q16) -----------------------------------------------------

    private const int RangeChoice = 0, EntireSequence = 1, CancelExport = 2;

    /// <summary>The exportable project (a 150-frame text at 30 fps) with In at 30 and Out after 59: [30, 60).</summary>
    private InOutRangeService WithRange()
    {
        ExportableProject();
        var inOut = new InOutRangeService(_projects);
        inOut.SetIn(MediaTime.FromFrame(30, FrameRate.Fps30));
        inOut.SetOut(MediaTime.FromFrame(59, FrameRate.Fps30));
        Assert.Equal((30L, 60L), inOut.Frames);
        return inOut;
    }

    [Fact]
    public async Task Without_a_range_nothing_is_asked_and_the_whole_sequence_is_exported()
    {
        ExportableProject();
        _picker.SaveFiles.Enqueue(Output());

        var outcome = await Workflow(new InOutRangeService(_projects), Ok).RunAsync();

        Assert.Equal(ExportOutcomeKind.Succeeded, outcome.Kind);
        Assert.Null(Assert.Single(_export.Jobs).Range);
        Assert.Equal(150, _export.Jobs[0].Output.FrameCount);
        Assert.DoesNotContain(_dialogs.Asked, a => a.Buttons.Contains("Entire sequence"));
    }

    [Fact]
    public async Task With_a_range_the_user_chooses_Range_Entire_sequence_or_Cancel()
    {
        var inOut = WithRange();

        _picker.SaveFiles.Enqueue(Output("range.mp4"));
        var range = await Workflow(inOut, RangeChoice, Ok).RunAsync();
        var question = _dialogs.Asked[0];
        Assert.Equal(new[] { "Range", "Entire sequence", "Cancel" }, question.Buttons);
        Assert.Contains("(30 frames)", question.Message);
        Assert.Equal(ExportOutcomeKind.Succeeded, range.Kind);
        var job = _export.Jobs[^1];
        Assert.Equal(new ExportRange(30, 60), job.Range);
        Assert.Equal((30L, 30L), (job.Output.FrameCount, job.Output.FirstFrame));

        _picker.SaveFiles.Enqueue(Output("entire.mp4"));
        var entire = await Workflow(inOut, EntireSequence, Ok).RunAsync();
        Assert.Equal(ExportOutcomeKind.Succeeded, entire.Kind);
        Assert.Null(_export.Jobs[^1].Range);
        Assert.Equal(150, _export.Jobs[^1].Output.FrameCount);

        var requests = _picker.SaveRequests.Count;
        var cancelled = await Workflow(inOut, CancelExport).RunAsync();
        Assert.Equal(ExportOutcomeKind.NotStarted, cancelled.Kind);
        Assert.Equal(2, _export.Jobs.Count);                                            // nothing started
        Assert.Equal(requests, _picker.SaveRequests.Count);                              // no file asked for
        Assert.True(inOut.Range.IsSet);                                                  // the range stays as it was
    }

    [Fact]
    public async Task A_range_export_is_not_blocked_by_media_used_only_outside_the_range()
    {
        var inOut = WithRange();
        var asset = new MediaAsset
        {
            FilePath = Path.Combine(_root, "gone.mp4"), Kind = MediaKind.Video, AnalysisStatus = MediaAnalysisStatus.Completed,
            Metadata = new MediaMetadata { Duration = MediaTime.FromSeconds(5), FrameRate = FrameRate.Fps30, Width = 64, Height = 36 }
        };
        _projects.Current.MediaAssets.Add(asset);
        _projects.Current.Timeline.VideoTracks[0].Clips.Add(new VideoClip
        {
            MediaAssetId = asset.Id, TimelineStart = MediaTime.FromFrame(100, FrameRate.Fps30), Duration = MediaTime.FromFrame(20, FrameRate.Fps30),
            SourceOut = MediaTime.FromFrame(20, FrameRate.Fps30)
        });                                                                              // offline, only at [100, 120)

        var entire = await Workflow(inOut, EntireSequence, Ok).RunAsync();
        Assert.Equal(ExportOutcomeKind.PreflightFailed, entire.Kind);

        _picker.SaveFiles.Enqueue(Output());
        var range = await Workflow(inOut, RangeChoice, Ok).RunAsync();
        Assert.Equal(ExportOutcomeKind.Succeeded, range.Kind);
        Assert.Equal(new ExportRange(30, 60), Assert.Single(_export.Jobs).Range);
    }

    [Fact]
    public async Task Warnings_can_stop_the_export()
    {
        ExportableProject();
        TextClip.FontFamily = "No Such Font";

        var outcome = await Workflow(Cancel).RunAsync();

        Assert.Equal(ExportOutcomeKind.NotStarted, outcome.Kind);
        Assert.Empty(_picker.SaveRequests);
        Assert.Empty(_export.Jobs);
    }

    [Fact]
    public async Task Missing_ffmpeg_is_a_preflight_error()
    {
        ExportableProject();
        _export.Available = false;

        var outcome = await Workflow(Ok).RunAsync();

        Assert.Equal(ExportOutcomeKind.PreflightFailed, outcome.Kind);
        Assert.Contains("ffmpeg could not be found", Assert.Single(_dialogs.Asked).Message);
        Assert.Empty(_export.Jobs);
    }

    // --- The export dialog (the owner's acceptance of 2026-11-10) -------------------------------------------------------

    private void Boulder(double startSeconds, string route)
    {
        Assert.True(_edit.AddTrack(TrackType.Video).Success);
        _projects.Current.Timeline.VideoTracks[^1].Clips.Add(new TemplateClip
        {
            Kind = TemplateKind.Boulder, TimelineStart = MediaTime.FromSeconds(startSeconds), Duration = MediaTime.FromSeconds(2), Route = route
        });
    }

    [Fact]
    public async Task The_export_dialog_offers_the_path_the_output_and_the_timestamps_and_exports_to_its_path()
    {
        ExportableProject();
        Boulder(3, "1");
        _projects.Current.LastExportSettings.OutputPath = Output("last.mp4");
        _exportDialog = new ScriptedExportDialog(async d =>
        {
            Assert.Equal(_root, d.Folder);                                         // D067 §4: the last export's folder
            Assert.Matches(TimestampName, d.FileName);                             // and a new name by the time
            Assert.Equal("00:00 Intro\n00:03 Трасса 1", d.Timestamps);
            Assert.Contains("1920 × 1080", d.Info);
            Assert.False(d.IsRange);

            _picker.SaveFiles.Enqueue(Output("picked.mp4"));                       // «Обзор…»: the picker fills the folder and name
            await d.BrowseCommand.ExecuteAsync(null);
            Assert.Equal("picked.mp4", d.FileName);
            d.FileName = "final";                                                  // the extension is added
            string? copied = null;
            d.CopyRequested += (_, text) => copied = text;
            d.CopyCommand.Execute(null);
            Assert.Equal(d.Timestamps, copied);
            Assert.True(d.ExportCommand.CanExecute(null));
            return new ExportDialogResult(d.OutputPath!);
        });

        var outcome = await Workflow(Ok).RunAsync();

        Assert.Equal(ExportOutcomeKind.Succeeded, outcome.Kind);
        Assert.Equal(Output("final.mp4"), Assert.Single(_export.Jobs).OutputPath);
        var browse = Assert.Single(_picker.SaveRequests);                          // only through «Обзор…»
        Assert.Equal(_root, browse.StartFolder);
        Assert.Matches(TimestampName, browse.SuggestedFileName);
    }

    [Fact]
    public async Task The_export_dialog_offers_the_projects_settings_and_its_choice_reaches_the_job()
    {
        // D059 §4, D076: the dialog shows the project's settings (an old project's: «Пользовательский»); the job takes the chosen preset.
        ExportableProject();
        _projects.Current.LastExportSettings.OutputPath = Output("profile.mp4");
        _exportDialog = new ScriptedExportDialog(d =>
        {
            Assert.Equal(ExportPresetChoiceKind.Custom, d.Settings.SelectedPreset!.Kind);
            Assert.Equal(new[] { ExportVideoEncoder.Software }, d.Settings.Encoders.Select(e => e.Value));   // no NVENC confirmed here
            Assert.NotNull(d.Settings.EstimateText);
            d.Settings.SelectedPreset = d.Settings.Presets.Single(o => o.BuiltIn == Core.Export.ExportPresetKind.High);
            d.ExportCommand.Execute(null);
            return Task.FromResult<ExportDialogResult?>(new ExportDialogResult(d.OutputPath!) { Encoding = d.Settings.Value });
        });

        var outcome = await Workflow(Ok).RunAsync();

        Assert.Equal(ExportOutcomeKind.Succeeded, outcome.Kind);
        var job = Assert.Single(_export.Jobs);
        Assert.Equal(Core.Export.ExportPresetKind.High, Core.Export.ExportPresets.Match(job.Encoding, job.Snapshot.Canvas));
        Assert.Equal(ExportVideoCodec.H264, job.Encoding.Codec);   // D076: «Высокий» is H.264
    }

    [Fact]
    public async Task Cancelling_the_export_dialog_ends_the_flow_and_an_empty_name_cannot_be_exported()
    {
        ExportableProject();
        _exportDialog = new ScriptedExportDialog(d =>
        {
            d.FileName = "  ";
            Assert.Null(d.OutputPath);
            Assert.False(d.ExportCommand.CanExecute(null));
            return Task.FromResult<ExportDialogResult?>(null);
        });

        var outcome = await Workflow().RunAsync();

        Assert.Equal(ExportOutcomeKind.NotStarted, outcome.Kind);
        Assert.Empty(_export.Jobs);
        Assert.Empty(_picker.SaveRequests);
        Assert.Equal(1, _exportDialog.Shown);
    }

    [Fact]
    public async Task With_a_range_export_the_dialog_counts_the_timestamps_from_in()
    {
        ExportableProject();
        Boulder(3, "1");
        var inOut = new InOutRangeService(_projects);
        inOut.SetIn(MediaTime.FromSeconds(1));
        inOut.SetOut(MediaTime.FromSeconds(4));
        _exportDialog = new ScriptedExportDialog(d =>
        {
            Assert.True(d.IsRange);
            Assert.Equal("00:00 Intro\n00:02 Трасса 1", d.Timestamps);
            return Task.FromResult<ExportDialogResult?>(new ExportDialogResult(Output()));
        });

        var outcome = await Workflow(inOut, 0, Ok).RunAsync();

        Assert.Equal(ExportOutcomeKind.Succeeded, outcome.Kind);
        Assert.NotNull(Assert.Single(_export.Jobs).Range);
    }

    [Fact]
    public async Task The_subtitles_of_the_exported_part_are_written_beside_the_video_when_asked()   // D087 Q3
    {
        ExportableProject();
        Assert.True(_edit.SetSubtitles([new Core.Subtitles.SubtitleCue(MediaTime.FromSeconds(2), MediaTime.FromSeconds(3), "Давай")],
            [], _ => (100, 50)).Success);
        _projects.Current.IsDirty = false;
        var inOut = new InOutRangeService(_projects);
        inOut.SetIn(MediaTime.FromSeconds(1));
        inOut.SetOut(MediaTime.FromSeconds(4));
        var ask = false;
        _exportDialog = new ScriptedExportDialog(d =>
        {
            Assert.True(d.HasSubtitles);
            d.Folder = _root;
            d.FileName = "out.mp4";
            d.SaveSubtitles = ask;
            ExportDialogResult? result = null;
            d.Closed += (_, r) => result = r;
            d.ExportCommand.Execute(null);
            return Task.FromResult(result);
        });

        Assert.Equal(ExportOutcomeKind.Succeeded, (await Workflow(inOut, 0, 0, 0, 0).RunAsync()).Kind);
        Assert.False(File.Exists(Output("out.srt")));
        ask = true;
        _projects.Current.IsDirty = false;
        Assert.Equal(ExportOutcomeKind.Succeeded, (await Workflow(inOut, 0, 0, 0, 0).RunAsync()).Kind);
        Assert.Equal("1\r\n00:00:01,000 --> 00:00:02,000\r\nДавай\r\n\r\n", File.ReadAllText(Output("out.srt")));
    }

    /// <summary>D088 §4: the frame at the playhead (the last one past the end), drawn once when ticked, beside the video and
    /// inside an MP4; a failed cover never stops the export and is told at its end.</summary>
    [Fact]
    public async Task The_cover_is_the_frame_at_the_playhead_beside_the_video_and_in_the_mp4()
    {
        ExportableProject();
        var (tick, container) = (false, ExportContainer.Mp4);
        _exportDialog = new ScriptedExportDialog(async d =>
        {
            Assert.True(d.HasCover);
            d.Settings.SelectedContainer = d.Settings.Containers.Single(c => c.Value == container);
            d.Folder = _root;
            d.FileName = "out" + ExportFormat.ExtensionOf(container);
            d.SaveCover = tick;
            ExportDialogResult? result = null;
            d.Closed += (_, r) => result = r;
            await d.ExportCommand.ExecuteAsync(null);
            return result;
        });
        var at = MediaTime.FromFrame(7, _projects.Current.Settings.FrameRate);
        ExportWorkflow WithCover(params int?[] answers)
        {
            _projects.Current.IsDirty = false;
            var workflow = Workflow(answers);
            workflow.Playhead = () => at;
            workflow.CoverEncoder = new FakeJpeg();
            return workflow;
        }

        Assert.Equal(ExportOutcomeKind.Succeeded, (await WithCover(Ok).RunAsync()).Kind);
        Assert.Empty(_export.Rendered);                                            // not ticked: nothing drawn or written
        Assert.False(File.Exists(Output("out.jpg")));

        tick = true;
        Assert.Null((await WithCover(Ok).RunAsync()).Note);
        Assert.Equal((7, new FrameSize(1920, 1080)), _export.Rendered.Single());
        Assert.Equal(new byte[] { 92, 7 }, File.ReadAllBytes(Output("out.jpg")));
        Assert.Equal(new byte[] { 92, 7 }, _export.Jobs[^1].CoverJpeg);

        container = ExportContainer.Mkv;                                           // past the end, the old .jpg replaced, not inside
        _projects.Current.Settings.Export = _projects.Current.Settings.Export with { Container = container };
        at = MediaTime.FromSeconds(3600);
        var replaced = WithCover(0, Ok);
        await replaced.RunAsync();
        Assert.Contains(_dialogs.Asked, a => a.Message.Contains("out.jpg"));
        Assert.Null(_export.Jobs[^1].CoverJpeg);
        var last = _projects.Current.Timeline.Duration().ToFrameCeiling(_projects.Current.Settings.FrameRate) - 1;
        Assert.Equal(last, _export.Rendered[^1].Frame);

        _export.RenderThrows = new ExportException(ExportFailure.DecodeFailed, "broken");
        var failed = await WithCover(Ok).RunAsync();
        Assert.Equal((ExportOutcomeKind.Succeeded, Strings.Export_CoverNotDrawn), (failed.Kind, failed.Note));
        Assert.Contains(Strings.Export_CoverNotDrawn, _dialogs.Asked[^1].Message);
    }

    /// <summary>D088 §4: a file of the project is never replaced by the cover; «no» to replacing another stops before the export;
    /// a cover that can't be written is told at the end.</summary>
    [Fact]
    public async Task The_cover_never_replaces_a_project_file_and_asks_before_another()
    {
        ExportableProject();
        _exportDialog = new ScriptedExportDialog(async d =>
        {
            (d.Folder, d.FileName, d.SaveCover) = (_root, "out.mp4", true);
            ExportDialogResult? result = null;
            d.Closed += (_, r) => result = r;
            await d.ExportCommand.ExecuteAsync(null);
            return result;
        });
        ExportWorkflow WithCover(params int?[] answers)
        {
            _projects.Current.IsDirty = false;
            var workflow = Workflow(answers);
            (workflow.Playhead, workflow.CoverEncoder) = (() => MediaTime.Zero, new FakeJpeg());
            return workflow;
        }
        File.WriteAllText(Output("out.jpg"), "photo");

        Assert.Equal(ExportOutcomeKind.NotStarted, (await WithCover(1).RunAsync()).Kind);      // «no»
        Assert.Empty(_export.Jobs);

        _projects.Current.MediaAssets.Add(new MediaAsset { FilePath = Output("out.jpg") });
        Assert.Null((await WithCover(Ok).RunAsync()).Note);
        Assert.Equal("photo", File.ReadAllText(Output("out.jpg")));
        Assert.True(File.Exists(Output("out-cover.jpg")));

        File.Delete(Output("out-cover.jpg"));
        Directory.CreateDirectory(Output("out-cover.jpg"));                                    // can't be written
        var outcome = await WithCover(Ok).RunAsync();
        Assert.Equal(ExportOutcomeKind.Succeeded, outcome.Kind);
        Assert.NotNull(outcome.Note);
    }

    /// <summary>D088 §4: «Экспорт» waits for the cover in the open window — «Отмена» ends the wait, and a cover that never comes
    /// is given up after the timeout.</summary>
    [Fact]
    public async Task A_cover_that_never_comes_is_cancelled_or_given_up()
    {
        ExportableProject();
        var project = _projects.Current;
        (ExportDialogViewModel Dialog, List<ExportDialogResult?> Closed) Open()
        {
            var dialog = new ExportDialogViewModel(project.Timeline, project.Settings.FrameRate,
                ExportOutput.For(Core.Playback.PlaybackSnapshotBuilder.Build(project, 0), null), Output("out.mp4"), null, null, project.Settings.Export,
                cover: new ExportCoverSource("0", _ => new TaskCompletionSource<byte[]>().Task)) { SaveCover = true };
            var closed = new List<ExportDialogResult?>();
            dialog.Closed += (_, r) => closed.Add(r);
            return (dialog, closed);
        }

        var (cancelled, results) = Open();
        var waiting = cancelled.ExportCommand.ExecuteAsync(null);
        Assert.True(cancelled.IsDrawingCover);
        Assert.Empty(results);
        cancelled.CancelCommand.Execute(null);
        await waiting;
        Assert.Null(Assert.Single(results));

        var (late, given) = Open();
        late.CoverTimeout = TimeSpan.FromMilliseconds(50);
        await late.ExportCommand.ExecuteAsync(null);
        Assert.Equal((true, null), (Assert.Single(given)!.SaveCover, given[0]!.Cover));
    }

    private sealed class FakeJpeg : IJpegEncoder
    {
        public byte[] Encode(RenderedFrame frame, int quality) => new[] { (byte)quality, frame.Pixels[0] };
    }

    /// <summary>D088 §4: the cover's size and weight; the app's own JPEG encoder.</summary>
    [Fact]
    public void The_cover_is_at_most_1920_and_two_megabytes()
    {
        Assert.Equal(new FrameSize(1920, 1080), ExportCover.SizeFor(new FrameSize(3840, 2160)));
        Assert.Equal(new FrameSize(1080, 1920), ExportCover.SizeFor(new FrameSize(2160, 3840)));
        Assert.Equal(new FrameSize(1280, 720), ExportCover.SizeFor(new FrameSize(1280, 720)));

        var noise = new byte[640 * 360 * 4];
        new Random(1).NextBytes(noise);
        var frame = new RenderedFrame(new FrameSize(640, 360), noise);
        var encoder = new AiVideoEditor.App.Composition.SkiaJpegEncoder();
        var best = ExportCover.Jpeg(frame, encoder);
        Assert.Equal(new byte[] { 0xFF, 0xD8, 0xFF }, best[..3]);
        Assert.Equal(encoder.Encode(frame, ExportCover.BestQuality), best);
        Assert.InRange(ExportCover.Jpeg(frame, encoder, best.Length - 1).Length, 1, best.Length - 1);
        Assert.Equal(encoder.Encode(frame, ExportCover.WorstQuality), ExportCover.Jpeg(frame, encoder, 1));
    }

    // --- Output file ------------------------------------------------------------------------------

    [Fact]
    public async Task Cancelling_the_file_picker_ends_the_flow_silently()
    {
        ExportableProject();
        _status.Report("before");

        var outcome = await Workflow().RunAsync();

        Assert.Equal(ExportOutcomeKind.NotStarted, outcome.Kind);
        Assert.Single(_picker.SaveRequests);
        Assert.Empty(_dialogs.Asked);
        Assert.Empty(_export.Jobs);
        Assert.Equal("before", _status.Message);
    }

    [Fact]
    public async Task The_picker_asks_for_an_mp4_named_by_the_date_and_time_in_the_last_exports_folder()
    {
        // D067 §4: yyyyMMdd_HHmm.mp4 — never the project's name or the last file's (a second export would replace it).
        Assert.Equal("20261118_1430.mp4", ExportWorkflow.SuggestedFileName(new DateTime(2026, 11, 18, 14, 30, 59)));
        ExportableProject();
        await Workflow().RunAsync();
        var first = _picker.SaveRequests[^1];
        Assert.Matches(TimestampName, first.SuggestedFileName);
        Assert.Equal("mp4", first.DefaultExtension);
        Assert.Equal(new[] { "*.mp4", "*.mov", "*.mkv" }, first.FileTypeFilters.Select(f => f.Patterns.Single()));   // D076: the chosen type first

        _projects.Current.LastExportSettings.OutputPath = Output("last.mp4");
        await Workflow().RunAsync();
        var second = _picker.SaveRequests[^1];
        Assert.Matches(TimestampName, second.SuggestedFileName);
        Assert.Equal(_root, second.StartFolder);
    }

    private const string TimestampName = @"^\d{8}_\d{4}\.mp4$";

    [Fact]
    public async Task Another_extension_is_not_replaced_but_reported()
    {
        ExportableProject();
        _picker.SaveFiles.Enqueue(Output("clip.mov"));

        var outcome = await Workflow(Ok).RunAsync();

        Assert.Equal(ExportOutcomeKind.PreflightFailed, outcome.Kind);
        Assert.Contains(".mp4", Assert.Single(_dialogs.Asked).Message);
        Assert.Empty(_export.Jobs);
    }

    [Fact]
    public async Task An_existing_file_is_replaced_only_after_confirmation()
    {
        ExportableProject();
        var existing = Output();
        File.WriteAllText(existing, "old");

        _picker.SaveFiles.Enqueue(existing);
        var declined = await Workflow(Cancel).RunAsync();
        Assert.Equal(ExportOutcomeKind.NotStarted, declined.Kind);
        Assert.Equal("Replace file?", Assert.Single(_dialogs.Asked).Title);
        Assert.Empty(_export.Jobs);

        _picker.SaveFiles.Enqueue(existing);
        var accepted = await Workflow(Replace, Ok).RunAsync();
        Assert.Equal(ExportOutcomeKind.Succeeded, accepted.Kind);
        Assert.Equal(existing, Assert.Single(_export.Jobs).OutputPath);
        Assert.Equal("old", File.ReadAllText(existing));                         // the workflow itself never writes it
    }

    // --- Success, progress, session state ------------------------------------------------------------

    [Fact]
    public async Task Success_reports_the_path_and_remembers_it_without_making_the_project_dirty()
    {
        ExportableProject();
        var dirty = _projects.Current.IsDirty;
        var canUndo = _undo.CanUndo;
        var saveStateChanges = 0;
        _projects.SaveStateChanged += (_, _) => saveStateChanges++;
        _picker.SaveFiles.Enqueue(Output());

        var outcome = await Workflow(Ok).RunAsync();

        Assert.Equal(ExportOutcomeKind.Succeeded, outcome.Kind);
        Assert.Equal(Output(), outcome.OutputPath);
        var finished = Assert.Single(_dialogs.Asked);
        Assert.Equal("Export finished", finished.Title);
        Assert.Contains(Output(), finished.Message);
        Assert.Contains(Output(), _status.Message);
        Assert.Equal(Output(), _projects.Current.LastExportSettings.OutputPath);
        Assert.Equal((dirty, canUndo, 0), (_projects.Current.IsDirty, _undo.CanUndo, saveStateChanges));
        Assert.Equal((1, 1, false), (_progressDialog.Shown, _progressDialog.Closed, _progressDialog.IsOpen));
        Assert.False(_lock.IsLocked);
        Assert.Single(_projects.Current.Timeline.VideoTracks.SelectMany(t => t.Clips));        // nothing imported
    }

    [Fact]
    public async Task Progress_shows_the_service_values_stage_by_stage_and_success_only_after_the_task()
    {
        ExportableProject();
        _picker.SaveFiles.Enqueue(Output());
        var steps = _export.Stepwise();
        var workflow = Workflow(Ok);
        var run = workflow.RunAsync();
        await steps.Started;
        var progress = _progressDialog.Current!;
        Assert.Same(progress, workflow.Progress);

        var seen = new List<(ExportStage?, long, long, double, string)>();
        foreach (var report in FakeExportService.Reports(steps.Job))
        {
            await steps.Next(report);
            progress.Refresh();
            seen.Add((progress.Stage, progress.Done, progress.Total, progress.Percent, progress.DetailText));
            Assert.False(run.IsCompleted);
            Assert.True(_progressDialog.IsOpen);
        }
        Assert.Contains(seen, s => s is (ExportStage.Audio, 48_000, 96_000, 50.0, _));
        Assert.Contains((ExportStage.Video, 25L, 100L, 25.0, "25 / 100 frames (25 %)"), seen);
        Assert.Equal(new ExportStage?[] { ExportStage.Preparing, ExportStage.Audio, ExportStage.Video, ExportStage.Finalizing },
            seen.Select(s => s.Item1).Distinct());
        Assert.Equal((ExportStage.Finalizing, 1L, 1L), (seen[^1].Item1, seen[^1].Item2, seen[^1].Item3));
        Assert.Empty(_dialogs.Asked);                                              // Finalizing 1/1 is not success yet

        steps.Complete();
        var outcome = await run;
        Assert.Equal(ExportOutcomeKind.Succeeded, outcome.Kind);
        Assert.Equal("Export finished", Assert.Single(_dialogs.Asked).Title);
        Assert.False(_progressDialog.IsOpen);
        Assert.Null(workflow.Progress);
    }

    [Fact]
    public async Task The_export_uses_the_snapshot_taken_when_it_started()
    {
        ExportableProject();
        var duration = _projects.Current.Timeline.Duration();
        _picker.SaveFiles.Enqueue(Output());
        var steps = _export.Stepwise();
        var run = Workflow(Ok).RunAsync();
        await steps.Started;

        Assert.True(_edit.AddTextClip(duration).Success);                         // a model change (not through the locked UI)

        Assert.Equal(duration, steps.Job.Snapshot.Duration);
        steps.Complete();
        await run;
    }

    // --- Cancellation -------------------------------------------------------------------------------

    [Fact]
    public async Task Cancel_only_cancels_the_token_and_the_window_closes_after_the_export_unwound()
    {
        ExportableProject();
        File.WriteAllText(Output(), "old");
        _picker.SaveFiles.Enqueue(Output());
        var unwind = _export.WaitForCancellation();
        var workflow = Workflow(Replace);
        var toolbar = new ToolbarViewModel(_undo, null!, null!, _status, workflow, _lock);
        var run = workflow.RunAsync();
        await _export.Started;

        _progressDialog.Current!.CancelCommand.Execute(null);
        await WaitUntil(() => _export.Token.IsCancellationRequested);

        // Still unwinding: the window stays, no second export — «Экспорт» shows the running one's window (D060 §5).
        Assert.True(_progressDialog.IsOpen);
        Assert.Equal("Cancelling…", _progressDialog.Current!.StageText);
        Assert.False(_progressDialog.Current.CancelCommand.CanExecute(null));
        Assert.False(_lock.IsLocked);
        Assert.True(toolbar.ExportCommand.CanExecute(null));
        toolbar.ExportCommand.Execute(null);
        Assert.Equal(1, _progressDialog.Activated);
        Assert.Equal(ExportOutcomeKind.NotStarted, (await workflow.RunAsync()).Kind);
        Assert.False(run.IsCompleted);

        unwind.SetResult();
        var outcome = await run;

        Assert.Equal(ExportOutcomeKind.Cancelled, outcome.Kind);
        Assert.False(_progressDialog.IsOpen);
        Assert.False(_lock.IsLocked);
        Assert.DoesNotContain(_dialogs.Asked, d => d.Title == "Export failed");
        Assert.StartsWith("Export cancelled.", _status.Message);
        Assert.Contains("left unchanged", _status.Message);
        Assert.Equal("old", File.ReadAllText(Output()));
        Assert.Equal("", _projects.Current.LastExportSettings.OutputPath);
        Assert.True(toolbar.ExportCommand.CanExecute(null));
        Assert.Single(_export.Jobs);
    }

    /// <summary>«Отменить экспорт» in the window (its command) cancels the export.</summary>
    [Fact]
    public async Task Cancel_in_the_progress_window_cancels_the_export()
    {
        ExportableProject();
        _picker.SaveFiles.Enqueue(Output());
        var unwind = _export.WaitForCancellation();
        var run = Workflow().RunAsync();
        await _export.Started;

        _progressDialog.Current!.Cancel();
        unwind.SetResult();

        Assert.Equal(ExportOutcomeKind.Cancelled, (await run).Kind);
    }

    // --- Background export (D060 §5) ---------------------------------------------------------------------

    [Fact]
    public async Task Editing_stays_available_while_exporting_in_the_background_and_does_not_reach_the_export()
    {
        ExportableProject();
        var workflow = Workflow(Ok);
        var toolbar = new ToolbarViewModel(_undo, null!, null!, _status, workflow, _lock);
        var timeline = new TimelineViewModel(_projects, _edit, _status, NullLogger<TimelineViewModel>.Instance, _lock);
        var inspector = new InspectorViewModel(_edit, _status, null, _lock);
        inspector.ShowClip(new TimelineClipSelection(TextClip, "Text", null, _projects.Current.Settings.FrameRate));
        _picker.SaveFiles.Enqueue(Output());
        var steps = _export.Stepwise();
        var run = workflow.RunAsync();
        await steps.Started;

        Assert.True(workflow.IsExporting);
        Assert.False(_lock.IsLocked);
        Assert.True(timeline.IsEditingAllowed);
        Assert.True(inspector.IsEditingAllowed);
        Assert.True(timeline.AddTextCommand.CanExecute(null));
        Assert.True(toolbar.SaveCommand.CanExecute(null));
        var exported = steps.Job.Snapshot.VideoLayers.SelectMany(l => l.Texts).Single().Visual.Opacity;

        inspector.OpacityPercent = 10;                                              // applied to the project…
        Assert.Equal(0.1, TextClip.Opacity, 3);
        Assert.True(_edit.AddTextClip(MediaTime.FromSeconds(30)).Success);
        // …never to the running export's snapshot.
        Assert.Equal(exported, steps.Job.Snapshot.VideoLayers.SelectMany(l => l.Texts).Single().Visual.Opacity);
        Assert.Single(steps.Job.Snapshot.VideoLayers.SelectMany(l => l.Texts));

        // «Экспорт» during the export opens its window — no second export.
        toolbar.ExportCommand.Execute(null);
        Assert.Equal(1, _progressDialog.Activated);
        Assert.Single(_export.Jobs);

        steps.Complete();
        Assert.Equal(ExportOutcomeKind.Succeeded, (await run).Kind);
        Assert.False(workflow.IsExporting);
        Assert.Null(workflow.Progress);
    }

    [Fact]
    public async Task Progress_changes_are_announced_for_the_compact_indicator()
    {
        ExportableProject();
        var workflow = Workflow(Ok);
        var changes = new List<bool>();
        workflow.ProgressChanged += (_, _) => changes.Add(workflow.IsExporting);
        _picker.SaveFiles.Enqueue(Output());
        var steps = _export.Stepwise();
        var run = workflow.RunAsync();
        await steps.Started;
        await steps.Next(new ExportProgress(ExportStage.Video, 50, 100));
        workflow.Progress!.Refresh();
        Assert.Equal(51, workflow.Progress.OverallPercent, 0);
        Assert.Equal("Export 51 %", workflow.Progress.CompactText);
        Assert.Contains("as it was at", workflow.Progress.SnapshotText);
        steps.Complete();
        await run;
        Assert.Equal(new[] { true, false }, changes);
    }

    [Fact]
    public async Task Cancel_and_wait_ends_the_export_before_returning()
    {
        ExportableProject();
        _picker.SaveFiles.Enqueue(Output());
        var unwind = _export.WaitForCancellation();
        var workflow = Workflow();
        var run = workflow.RunAsync();
        await _export.Started;

        var waiting = workflow.CancelAndWaitAsync();
        await WaitUntil(() => _export.Token.IsCancellationRequested);
        Assert.False(waiting.IsCompleted);                                          // still unwinding
        unwind.SetResult();
        await waiting;
        Assert.False(workflow.IsExporting);
        Assert.Equal(ExportOutcomeKind.Cancelled, (await run).Kind);
        await workflow.CancelAndWaitAsync();                                        // nothing running: returns at once
    }

    // --- Unsaved changes (D060 §2) -------------------------------------------------------------------------

    [Fact]
    public async Task Unsaved_changes_are_saved_first_with_Save_and_export()
    {
        ExportableProject(saved: false);
        _picker.SaveFiles.Enqueue(Output());
        var outcome = await Workflow(0).RunAsync();

        Assert.Equal(ExportOutcomeKind.Succeeded, outcome.Kind);
        var question = _dialogs.Asked[0];
        Assert.Equal("Unsaved changes", question.Title);
        Assert.Equal(new[] { "Save and export", "Cancel" }, question.Buttons);
        Assert.Equal(1, Saves);
        Assert.Single(_export.Jobs);
    }

    [Fact]
    public async Task Cancel_at_the_unsaved_question_exports_nothing_and_saves_nothing()
    {
        ExportableProject(saved: false);
        var outcome = await Workflow(Cancel).RunAsync();

        Assert.Equal(ExportOutcomeKind.NotStarted, outcome.Kind);
        Assert.Equal(0, Saves);
        Assert.True(_projects.Current.IsDirty);
        Assert.Empty(_picker.SaveRequests);
        Assert.Empty(_export.Jobs);
    }

    [Fact]
    public async Task A_save_that_fails_or_is_cancelled_exports_nothing()
    {
        ExportableProject(saved: false);
        SaveSucceeds = false;
        var outcome = await Workflow(0).RunAsync();

        Assert.Equal(ExportOutcomeKind.NotStarted, outcome.Kind);
        Assert.Equal(1, Saves);
        Assert.Empty(_export.Jobs);
    }

    /// <summary>D068 Р1: a new project (never saved, no folder) is exported at once — the job is the export's own snapshot
    /// (D060 §2), nothing needs the project's file; nothing is saved.</summary>
    [Fact]
    public async Task A_project_never_saved_is_exported_without_the_question_and_without_saving()
    {
        ExportableProject(saved: false, hasFolder: false);
        _picker.SaveFiles.Enqueue(Output());
        var outcome = await Workflow().RunAsync();

        Assert.Equal(ExportOutcomeKind.Succeeded, outcome.Kind);
        Assert.DoesNotContain(_dialogs.Asked, d => d.Title == "Unsaved changes");
        Assert.Equal(0, Saves);
        Assert.True(_projects.Current.IsDirty);
        Assert.Single(_export.Jobs);
    }

    /// <summary>D068 R1: the progress window's line never says a project never saved was saved.</summary>
    [Fact]
    public async Task The_snapshot_line_of_a_project_never_saved_says_not_saved()
    {
        ExportableProject(saved: false, hasFolder: false);
        var workflow = Workflow(Ok);
        _picker.SaveFiles.Enqueue(Output());
        var steps = _export.Stepwise();
        var run = workflow.RunAsync();
        await steps.Started;

        Assert.Contains(Strings.Export_SnapshotNotSaved, workflow.Progress!.SnapshotText);
        Assert.DoesNotContain(Strings.Export_SnapshotSaved + ")", workflow.Progress.SnapshotText);
        steps.Complete();
        await run;
    }

    [Fact]
    public async Task A_saved_project_is_exported_without_the_question()
    {
        ExportableProject();
        _picker.SaveFiles.Enqueue(Output());
        await Workflow().RunAsync();

        Assert.DoesNotContain(_dialogs.Asked, d => d.Title == "Unsaved changes");
        Assert.Equal(0, Saves);
        Assert.Single(_export.Jobs);
    }

    // --- Resolution (D060 §3) ------------------------------------------------------------------------------

    [Fact]
    public async Task The_chosen_resolution_reaches_the_job_and_the_canvas_stays()
    {
        ExportableProject();
        _projects.Current.Settings.FrameWidth = 3840;
        _projects.Current.Settings.FrameHeight = 2160;
        _projects.Current.IsDirty = false;
        _exportDialog = new ScriptedExportDialog(dialog =>
        {
            Assert.Equal(ExportResolution.Project, dialog.Settings.SelectedResolution.Value);      // the canvas's own size
            dialog.Settings.SelectedResolution = dialog.Settings.Resolutions.Single(r => r.Value == ExportResolution.FullHd);
            Assert.StartsWith("1920 × 1080", dialog.Info);
            dialog.FileName = "fhd.mp4";
            dialog.Folder = _root;
            ExportDialogResult? result = null;
            dialog.Closed += (_, r) => result = r;
            dialog.ExportCommand.Execute(null);
            return Task.FromResult(result);
        });
        await Workflow().RunAsync();

        var job = Assert.Single(_export.Jobs);
        Assert.Equal(new Core.Composition.FrameSize(1920, 1080), job.Output.Size);
        Assert.Equal(new Core.Composition.FrameSize(3840, 2160), job.Snapshot.Canvas);
        Assert.Equal(3840, _projects.Current.Settings.FrameWidth);
        Assert.Equal(ExportResolution.FullHd, job.Encoding.Resolution);
    }

    [Fact]
    public async Task The_canvas_s_own_preset_keeps_the_project_file_unchanged()
    {
        ExportableProject();                                                       // 1920 × 1080
        _exportDialog = new ScriptedExportDialog(dialog =>
        {
            Assert.Equal(ExportResolution.Project, dialog.Settings.SelectedResolution.Value);
            Assert.DoesNotContain(dialog.Settings.Resolutions, r => r.Value == ExportResolution.FullHd);   // the canvas's size is «Как в проекте»
            dialog.Folder = _root;
            ExportDialogResult? result = null;
            dialog.Closed += (_, r) => result = r;
            dialog.ExportCommand.Execute(null);
            return Task.FromResult(result);
        });
        await Workflow().RunAsync();

        Assert.Equal(new Core.Composition.FrameSize(1920, 1080), Assert.Single(_export.Jobs).Output.Size);
        Assert.Equal(ExportEncoding.Default, _projects.Current.Settings.Export);
        Assert.False(_projects.Current.IsDirty);
    }



    // --- Failures -----------------------------------------------------------------------------------

    public static TheoryData<ExportFailure, string> Failures => new()
    {
        { ExportFailure.EncoderUnavailable, "ffmpeg could not be found" },
        { ExportFailure.DecodeFailed, "A source file could not be read" },
        { ExportFailure.EncodeFailed, "The video could not be encoded" },
        { ExportFailure.OutputFailed, "The output file could not be written" },
    };

    [Theory]
    [MemberData(nameof(Failures))]
    public async Task Each_failure_category_has_its_own_message(ExportFailure failure, string expected)
    {
        ExportableProject();
        _picker.SaveFiles.Enqueue(Output());
        _export.Throw = new ExportException(failure, "detail");

        var outcome = await Workflow(Ok).RunAsync();

        Assert.Equal((ExportOutcomeKind.Failed, (ExportFailure?)failure), (outcome.Kind, outcome.Failure));
        var shown = Assert.Single(_dialogs.Asked);
        Assert.Equal("Export failed", shown.Title);
        Assert.StartsWith(expected, shown.Message);
        Assert.Contains("detail", shown.Message);
        Assert.Equal(outcome.Message, _status.Message);
        Assert.False(_progressDialog.IsOpen);
        Assert.False(_lock.IsLocked);
        Assert.Equal("", _projects.Current.LastExportSettings.OutputPath);
        Assert.Same(_export.Throw, _log.Exceptions.Single());
    }

    [Fact]
    public async Task An_unexpected_error_is_a_generic_failure_and_is_logged_with_the_exception()
    {
        ExportableProject();
        _picker.SaveFiles.Enqueue(Output());
        var thrown = new InvalidOperationException("The render target could not be created.");
        _export.Throw = thrown;

        var outcome = await Workflow(Ok).RunAsync();

        Assert.Equal((ExportOutcomeKind.Failed, (ExportFailure?)null), (outcome.Kind, outcome.Failure));
        var shown = Assert.Single(_dialogs.Asked);
        Assert.Equal("Export failed", shown.Title);
        Assert.Contains("unexpected error", shown.Message);
        Assert.Contains("render target", shown.Message);
        var (level, exception) = Assert.Single(_log.Entries);
        Assert.Equal(LogLevel.Error, level);
        Assert.Same(thrown, exception);
        Assert.False(_progressDialog.IsOpen);
    }

    [Fact]
    public async Task Distinct_messages_per_outcome()
    {
        var messages = new[]
        {
            new ExportException(ExportFailure.EncoderUnavailable, "x"), new ExportException(ExportFailure.DecodeFailed, "x"),
            new ExportException(ExportFailure.EncodeFailed, "x"), new ExportException(ExportFailure.OutputFailed, "x")
        }.Select(ExportWorkflow.FailureMessage).ToList();
        Assert.Equal(messages.Count, messages.Distinct().Count());

        ExportableProject();
        _picker.SaveFiles.Enqueue(Output());
        var unwind = _export.WaitForCancellation();
        var run = Workflow().RunAsync();
        await _export.Started;
        _progressDialog.Current!.Cancel();
        unwind.SetResult();
        var cancelled = await run;
        Assert.DoesNotContain(cancelled.Message, messages);
        Assert.Empty(_log.Exceptions);                                              // cancellation is not logged as a failure
    }

    // --- Fakes --------------------------------------------------------------------------------------

    private sealed class ScriptedExportDialog(Func<ExportDialogViewModel, Task<ExportDialogResult?>> answer) : IExportDialog
    {
        public int Shown { get; private set; }

        public Task<ExportDialogResult?> ShowAsync(ExportDialogViewModel dialog)
        {
            Shown++;
            return answer(dialog);
        }
    }

    private sealed class Fonts(params string[] names) : IFontCatalog
    {
        public IReadOnlyList<string> FamilyNames { get; } = names;
    }

    private sealed class FakeProgressDialog : IExportProgressDialog
    {
        public ExportProgressViewModel? Current { get; private set; }
        public int Shown { get; private set; }
        public int Closed { get; private set; }
        public bool IsOpen => Current is not null;

        public void Show(ExportProgressViewModel progress)
        {
            Assert.Null(Current);
            Current = progress;
            Shown++;
        }

        public int Activated { get; private set; }

        public void Activate()
        {
            if (Current is not null) Activated++;
        }

        public void Close()
        {
            Current = null;
            Closed++;
        }
    }

    private sealed class RecordingLogger : ILogger<ExportWorkflow>
    {
        public List<(LogLevel Level, Exception? Exception)> Entries { get; } = new();
        public IEnumerable<Exception> Exceptions => Entries.Where(e => e.Exception is not null).Select(e => e.Exception!);
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (logLevel >= LogLevel.Warning) Entries.Add((logLevel, exception));
        }
    }

    /// <summary>The export service: succeeds at once, throws <see cref="Throw"/>, waits for cancellation, or is
    /// stepped by the test.</summary>
    private sealed class FakeExportService : IExportService
    {
        private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private Func<ExportJob, IProgress<ExportProgress>?, CancellationToken, Task>? _behaviour;

        public bool Available { get; set; } = true;
        public Exception? Throw { get; set; }
        public List<ExportJob> Jobs { get; } = new();
        public List<(long Frame, FrameSize Size)> Rendered { get; } = new();
        public Exception? RenderThrows { get; set; }

        public Task<RenderedFrame> RenderFrameAsync(ExportJob job, long timelineFrame, FrameSize size, CancellationToken ct = default)
        {
            if (RenderThrows is not null) return Task.FromException<RenderedFrame>(RenderThrows);
            Rendered.Add((timelineFrame, size));
            return Task.FromResult(new RenderedFrame(size, new[] { (byte)timelineFrame }));
        }

        public CancellationToken Token { get; private set; }
        public Task Started => _started.Task;

        public Task<bool> IsAvailableAsync(CancellationToken ct = default) => Task.FromResult(Available);

        public async Task ExportAsync(ExportJob job, IProgress<ExportProgress>? progress, CancellationToken ct = default)
        {
            Jobs.Add(job);
            Token = ct;
            _started.TrySetResult();
            await Task.Yield();                                                      // like the real service: off the caller
            if (Throw is not null) throw Throw;
            if (_behaviour is not null) await _behaviour(job, progress, ct);
            else foreach (var report in Reports(job)) progress?.Report(report);
        }

        /// <summary>The service's report sequence for <paramref name="job"/>'s kind of output (fixed totals here).</summary>
        public static IEnumerable<ExportProgress> Reports(ExportJob? job)
        {
            yield return new ExportProgress(ExportStage.Preparing, 0, 1);
            yield return new ExportProgress(ExportStage.Audio, 0, 96_000);
            yield return new ExportProgress(ExportStage.Audio, 48_000, 96_000);
            yield return new ExportProgress(ExportStage.Audio, 96_000, 96_000);
            yield return new ExportProgress(ExportStage.Video, 0, 100);
            yield return new ExportProgress(ExportStage.Video, 25, 100);
            yield return new ExportProgress(ExportStage.Video, 100, 100);
            yield return new ExportProgress(ExportStage.Finalizing, 0, 1);
            yield return new ExportProgress(ExportStage.Finalizing, 1, 1);
        }

        /// <summary>Waits for cancellation, then keeps "unwinding" until the returned source is completed.</summary>
        public TaskCompletionSource WaitForCancellation()
        {
            var unwind = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _behaviour = async (_, progress, ct) =>
            {
                progress?.Report(new ExportProgress(ExportStage.Video, 3, 100));
                try { await Task.Delay(Timeout.Infinite, ct); }
                finally { await unwind.Task; }
            };
            return unwind;
        }

        public Steps Stepwise()
        {
            var steps = new Steps(this);
            _behaviour = steps.RunAsync;
            return steps;
        }

        public sealed class Steps(FakeExportService owner)
        {
            private readonly SemaphoreSlim _next = new(0);
            private readonly SemaphoreSlim _done = new(0);
            private readonly TaskCompletionSource _finish = new(TaskCreationOptions.RunContinuationsAsynchronously);
            private ExportProgress _report;
            private IProgress<ExportProgress>? _progress;

            public Task Started => owner.Started;
            public ExportJob Job => owner.Jobs[^1];

            public async Task RunAsync(ExportJob job, IProgress<ExportProgress>? progress, CancellationToken ct)
            {
                _progress = progress;
                while (!_finish.Task.IsCompleted)
                {
                    var next = _next.WaitAsync(ct);
                    if (await Task.WhenAny(next, _finish.Task) != next) break;
                    _progress?.Report(_report);
                    _done.Release();
                }
            }

            /// <summary>Lets the service report <paramref name="report"/> and waits until it did.</summary>
            public async Task Next(ExportProgress report)
            {
                await Started;
                _report = report;
                _next.Release();
                await _done.WaitAsync(TimeSpan.FromSeconds(10));
            }

            public void Complete() => _finish.TrySetResult();
        }
    }
}
