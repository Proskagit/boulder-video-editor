using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.Core.Localization;
using AiVideoEditor.UI.Localization;
using Avalonia.Threading;
using Microsoft.Extensions.Logging;

namespace AiVideoEditor.UI.Services;

/// <summary>
/// Orchestrates the whole "pick files → validate/import → add to project" action
/// as a single reusable step. Both the Toolbar's and the Media Browser's Import
/// buttons call this, so there is exactly one place that does the work — no logic
/// duplicated between the two view models. <see cref="ViewModels.Panels.MediaBrowserViewModel"/>
/// doesn't get pushed into directly by this class; it picks the result up
/// reactively via <see cref="IProjectService.MediaAssetsChanged"/>, so it doesn't
/// matter which button triggered the import.
/// <para>
/// An import belongs to the project it was started in (D027 §7): the workflow takes the current project before the
/// file picker opens and checks after every await that it is still the current one. If another project became current
/// meanwhile (New, Open, Recover), nothing is added, no analysis is queued, and the status bar says so.
/// </para>
/// </summary>
public sealed class MediaImportWorkflow
{
    private readonly IFilePickerService _filePicker;
    private readonly IMediaImportService _mediaImportService;
    private readonly IProjectService _projectService;
    private readonly MediaAnalysisCoordinator _analysisCoordinator;
    private readonly StatusService _status;
    private readonly ILogger<MediaImportWorkflow> _logger;
    private readonly Func<Task> _showStatus;

    public MediaImportWorkflow(
        IFilePickerService filePicker,
        IMediaImportService mediaImportService,
        IProjectService projectService,
        MediaAnalysisCoordinator analysisCoordinator,
        StatusService status,
        ILogger<MediaImportWorkflow> logger,
        Func<Task>? showStatus = null)
    {
        _filePicker = filePicker;
        _mediaImportService = mediaImportService;
        _projectService = projectService;
        _analysisCoordinator = analysisCoordinator;
        _status = status;
        _logger = logger;
        // The picked files are checked on the UI thread; let the window render the "Importing…" status first.
        _showStatus = showStatus ?? (() => Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background).GetTask());
    }

    /// <summary>Status message when the project changed while the import ran (D027 §7).</summary>
    public static string ProjectChangedMessage => Strings.Import_ProjectChanged;

    /// <summary>D068 item 7: the ids of the files an import added (the Media Browser selects them).</summary>
    public event EventHandler<IReadOnlyList<Guid>>? Imported;

    public async Task RunAsync(CancellationToken ct = default)
    {
        // The import belongs to this project (D027 §7); checked after every await below.
        var project = _projectService.Current;

        var request = new FilePickerRequest
        {
            Title = Strings.Import_PickerTitle,
            AllowMultiple = true,
            FileTypeFilters = new[]
            {
                new FilePickerFileTypeFilter { Name = Strings.FileFilter_Video, Patterns = new[] { "*.mp4", "*.mov", "*.mkv", "*.webm", "*.avi" } },
                new FilePickerFileTypeFilter { Name = Strings.FileFilter_Audio, Patterns = new[] { "*.mp3", "*.wav", "*.flac", "*.aac", "*.m4a" } },
                new FilePickerFileTypeFilter { Name = Strings.FileFilter_Image, Patterns = new[] { "*.png", "*.jpg", "*.jpeg", "*.webp", "*.bmp" } },
                new FilePickerFileTypeFilter
                {
                    Name = Strings.FileFilter_AllMedia,
                    Patterns = new[]
                    {
                        "*.mp4", "*.mov", "*.mkv", "*.webm", "*.avi",
                        "*.mp3", "*.wav", "*.flac", "*.aac", "*.m4a",
                        "*.png", "*.jpg", "*.jpeg", "*.webp", "*.bmp"
                    }
                }
            }
        };

        var paths = await _filePicker.PickFilesAsync(request, ct);
        if (paths.Count == 0)
        {
            // User cancelled the dialog — a normal outcome, not an error. No status
            // spam; just note it in the log.
            _logger.LogInformation("Import Media: file picker was cancelled.");
            return;
        }
        if (ProjectChanged(project)) return;
        await ImportCoreAsync(project, paths, ct);
    }

    /// <summary>The media files an import from Explorer takes from a dropped folder (its files and subfolders).</summary>
    public static readonly IReadOnlySet<string> MediaExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        ".mp4", ".mov", ".mkv", ".webm", ".avi", ".mp3", ".wav", ".flac", ".aac", ".m4a", ".png", ".jpg", ".jpeg", ".webp", ".bmp"
    };

    /// <summary>D080 amendment 1 (the owner): files dragged from Explorer — a dropped folder gives its media files. The same
    /// import as «Импорт» (duplicates, unsupported and missing files reported); returns the added files (in the drop's order).</summary>
    public async Task<IReadOnlyList<MediaAsset>> ImportPathsAsync(IReadOnlyList<string> dropped, CancellationToken ct = default)
    {
        var project = _projectService.Current;
        var paths = new List<string>();
        foreach (var path in dropped)
        {
            if (Directory.Exists(path))
            {
                // A folder Windows does not let us read (a system folder inside) is skipped, never a crash.
                var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true };
                var known = _mediaImportService.SupportedExtensions is { Count: > 0 } supported ? supported : MediaExtensions;
                paths.AddRange(Directory.EnumerateFiles(path, "*", options)
                    .Where(f => known.Contains(Path.GetExtension(f))).Order(StringComparer.OrdinalIgnoreCase));
            }
            else paths.Add(path);
        }
        if (paths.Count == 0) return Array.Empty<MediaAsset>();
        return await ImportCoreAsync(project, paths, ct);
    }

    /// <summary>D080 amendment 1: files dropped on the timeline — imported, then waited for until analysed (a clip needs its
    /// duration), at most <paramref name="timeout"/>; returns the ids ready to be added.</summary>
    public async Task<IReadOnlyList<Guid>> ImportForTimelineAsync(IReadOnlyList<string> dropped, TimeSpan? timeout = null, CancellationToken ct = default)
    {
        var project = _projectService.Current;
        var added = await ImportPathsAsync(dropped, ct);
        if (!ReferenceEquals(project, _projectService.Current)) return Array.Empty<Guid>();
        var until = DateTime.UtcNow + (timeout ?? TimeSpan.FromMinutes(2));
        while (added.Any(a => a.AnalysisStatus is MediaAnalysisStatus.Pending or MediaAnalysisStatus.Analyzing) && DateTime.UtcNow < until)
            await Task.Delay(100, ct);
        // A dropped file the project already has (a duplicate of the import) is added to the timeline too.
        var byPath = project.MediaAssets.GroupBy(a => a.FilePath, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var ids = added.Select(a => a.Id).ToList();
        foreach (var path in dropped.Where(File.Exists))
            if (byPath.TryGetValue(Path.GetFullPath(path), out var existing) && !ids.Contains(existing.Id)) ids.Add(existing.Id);
        return ids;
    }

    private async Task<IReadOnlyList<MediaAsset>> ImportCoreAsync(Core.Entities.Project project, IReadOnlyList<string> paths, CancellationToken ct)
    {

        // Feedback only (D024 Step 9.8): the import itself is unchanged; the result message below replaces this one.
        _status.Report(Plural.Format(paths.Count, Strings.Import_Importing));
        await _showStatus();
        if (ProjectChanged(project)) return Array.Empty<MediaAsset>();

        MediaImportBatchResult importResult;
        try
        {
            importResult = await _mediaImportService.ImportManyAsync(paths, ct);
        }
        catch
        {
            _status.ReportError(Strings.Import_DidntFinish);
            throw;
        }
        if (ProjectChanged(project)) return Array.Empty<MediaAsset>();

        var addResult = _projectService.AddMediaAssets(importResult.Imported);

        // Fire-and-forget on purpose: analysis runs in the background and updates
        // each asset in place as it completes (see MediaAnalysisCoordinator).
        // Import itself must finish immediately — never block on analysis here.
        _analysisCoordinator.QueueAnalysis(addResult.Added);
        if (addResult.Added.Count > 0) Imported?.Invoke(this, addResult.Added.Select(a => a.Id).ToList());

        _status.Report(BuildStatusMessage(
            addResult.Added.Count,
            addResult.DuplicateCount,
            importResult.UnsupportedFiles.Count,
            importResult.MissingFiles.Count));
        return addResult.Added;
    }

    /// <summary>True — with the status message — when <paramref name="project"/>, the project the import started in, is no
    /// longer the current one: its files must not go into another project (D027 §7).</summary>
    private bool ProjectChanged(Core.Entities.Project project)
    {
        if (ReferenceEquals(project, _projectService.Current)) return false;
        _logger.LogInformation("Import Media: another project became current while importing; nothing was added.");
        _status.Report(ProjectChangedMessage);
        return true;
    }

    private static string BuildStatusMessage(int imported, int duplicates, int unsupported, int missing)
    {
        if (imported == 0 && duplicates == 0 && missing == 0 && unsupported > 0)
            return Strings.Import_NoSupported;

        var parts = new List<string>();

        if (imported > 0)
            parts.Add(Plural.Format(imported, Strings.Import_Imported));

        if (duplicates > 0)
            parts.Add(Plural.Format(duplicates, Strings.Import_Duplicates));

        if (unsupported > 0)
            parts.Add(Plural.Format(unsupported, Strings.Import_Unsupported));

        if (missing > 0)
            parts.Add(Plural.Format(missing, Strings.Import_Missing));

        return parts.Count > 0 ? string.Join("; ", parts) : Strings.Import_Nothing;
    }
}
