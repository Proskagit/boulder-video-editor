using System.Globalization;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Highlights;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.Core.Music;
using AiVideoEditor.UI.Localization;
using AiVideoEditor.UI.ViewModels;
using AiVideoEditor.UI.Views;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AiVideoEditor.UI.Services;

/// <summary>D086: the music suggestions' window — shown modal over the main window.</summary>
public interface IMusicSuggestionsDialog
{
    Task ShowAsync(MusicSuggestionsViewModel suggestions);
}

/// <summary>
/// D086: «Моменты ▾ → Подобрать музыку…». The clips (the selected video clips, else every one of the timeline — never the moments)
/// have their files analysed by <see cref="HighlightsCoordinator"/> (the same pass and cache as «Найти моменты», with the motion),
/// cut into segments (<see cref="FootageSegments"/>), and the window asks the catalogue for each segment's top under the user's
/// licences and popularity. Runs on the UI context.
/// </summary>
public sealed class MusicSuggestionsWorkflow(
    IProjectService projects,
    HighlightsCoordinator highlights,
    IMusicCatalog catalog,
    IMusicPreviewPlayer player,
    IUserSettingsService settings,
    IMusicSuggestionsDialog dialog,
    IMusicLibrary library,
    ITimelineEditService edit,
    StatusService status,
    MediaImportWorkflow? import = null,
    ILogger<MusicSuggestionsWorkflow>? logger = null)
{
    private readonly ILogger _logger = (ILogger?)logger ?? NullLogger.Instance;

    /// <summary>Opens the window for <paramref name="selectedClipIds"/> (none: the whole timeline).</summary>
    public async Task ShowAsync(IReadOnlyCollection<Guid>? selectedClipIds)
    {
        var current = settings.Current;
        using var vm = new MusicSuggestionsViewModel((progress, ct) => SegmentsAsync(selectedClipIds, progress, ct), catalog, player,
            current.MusicLicences, current.MusicPopularity, current.MusicPreviewVolume,
            level => settings.Update(s => s with { MusicPreviewVolume = level }));
        var applying = false;
        vm.ApplyRequested += async (_, picked) =>
        {
            if (applying) return;
            applying = true;
            vm.IsBusy = true;
            try
            {
                if (await ApplyAsync(vm, picked)) vm.CloseCommand.Execute(null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Music: «Применить» failed.");
                vm.Status = Strings.Music_ApplyFailed;
            }
            finally
            {
                applying = false;
                vm.IsBusy = false;
            }
        };
        var load = vm.LoadAsync();
        await dialog.ShowAsync(vm);
        try
        {
            await load;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Music: the suggestions failed.");
        }
    }

    /// <summary>
    /// D086 step 4, «Применить»: the picked tracks downloaded (the project's «Музыка» folder; with their credits), imported, and placed
    /// on a new audio track under their segments (<see cref="MusicPlacement"/>, one Undo). A track that can't be downloaded is left
    /// out and named; true when something was placed (the window closes).
    /// </summary>
    private async Task<bool> ApplyAsync(MusicSuggestionsViewModel vm, IReadOnlyList<(MusicSegment Segment, MusicTrack Track)> picked)
    {
        if (import is null || picked.Count == 0) return false;
        var project = projects.Current;
        var folder = library.FolderFor(project.ProjectFolderPath);
        var files = new List<(MusicSegment Segment, string Path)>();
        var failed = new List<string>();
        for (var i = 0; i < picked.Count; i++)
        {
            vm.Status = string.Format(CultureInfo.CurrentCulture, Strings.Music_Downloading, i + 1, picked.Count);
            try
            {
                files.Add((picked[i].Segment, await library.DownloadAsync(picked[i].Track, folder, CancellationToken.None)));
            }
            catch (MusicCatalogException e)
            {
                _logger.LogWarning(e, "Music: {Track} not downloaded.", picked[i].Track.Key);
                failed.Add(picked[i].Track.Title);
            }
        }
        if (!ReferenceEquals(project, projects.Current)) return false;   // another project opened meanwhile
        if (files.Count == 0)
        {
            vm.Status = string.Format(CultureInfo.CurrentCulture, Strings.Music_NotDownloaded, string.Join(", ", failed));
            return false;
        }

        vm.Status = Strings.Music_Importing;
        await import.ImportForTimelineAsync(files.Select(f => f.Path).Distinct(StringComparer.OrdinalIgnoreCase).ToList());
        var byPath = project.MediaAssets.GroupBy(a => a.FilePath, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var items = new List<MusicPlacement.Item>();
        foreach (var (segment, path) in files)
            if (byPath.TryGetValue(Path.GetFullPath(path), out var asset) && asset.AnalysisStatus == MediaAnalysisStatus.Completed)
                items.Add(new MusicPlacement.Item(segment, asset.Id));
            else failed.Add(Path.GetFileNameWithoutExtension(path));
        if (items.Count == 0)
        {
            vm.Status = string.Format(CultureInfo.CurrentCulture, Strings.Music_NotDownloaded, string.Join(", ", failed));
            return false;
        }

        var placed = MusicPlacement.Place(edit, project, items);
        if (!placed.Success)
        {
            vm.Status = placed.Message ?? Strings.Music_ApplyFailed;
            return false;
        }
        var message = string.Format(CultureInfo.CurrentCulture, Strings.Music_Applied, items.Count);
        if (failed.Count > 0)
        {
            status.ReportWarning(message + " " + string.Format(CultureInfo.CurrentCulture, Strings.Music_NotDownloaded, string.Join(", ", failed)));
        }
        else status.Report(message);
        return true;
    }

    /// <summary>The clips' files analysed (those not yet), then the segments.</summary>
    private async Task<IReadOnlyList<MusicSegment>> SegmentsAsync(IReadOnlyCollection<Guid>? selected, IProgress<(int, int)> progress,
        CancellationToken ct)
    {
        var clips = FootageSegments.ClipsOf(projects.Current, selected);
        if (clips.Count == 0) return [];
        var assets = clips.Select(c => c.MediaAssetId).Distinct().ToList();
        int Done() => assets.Count(a => highlights.FeaturesOf(a) is not null);

        highlights.Find(clips.Select(c => c.Id).ToList());
        progress.Report((Done(), assets.Count));
        void OnStatus(object? s, EventArgs e) => progress.Report((Done(), assets.Count));
        highlights.StatusChanged += OnStatus;
        try
        {
            while (highlights.IsBusy && Done() < assets.Count)
            {
                ct.ThrowIfCancellationRequested();
                await Task.WhenAny(highlights.Idle, Task.Delay(500, ct));
            }
        }
        finally
        {
            highlights.StatusChanged -= OnStatus;
        }
        ct.ThrowIfCancellationRequested();
        var features = new Dictionary<Guid, HighlightFeatures>();
        foreach (var a in assets)
            if (highlights.FeaturesOf(a) is { } f) features[a] = f;
        if (features.Count < assets.Count)
            _logger.LogInformation("Music: {Missing} of {All} files not analysed — counted as the middle.", assets.Count - features.Count, assets.Count);
        return FootageSegments.Of(clips, features);
    }
}

/// <summary><see cref="IMusicSuggestionsDialog"/> as a resizable modal window over the main window.</summary>
public sealed class AvaloniaMusicSuggestionsDialog : IMusicSuggestionsDialog
{
    public async Task ShowAsync(MusicSuggestionsViewModel suggestions)
    {
        if (Avalonia.Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime { MainWindow: { IsVisible: true } owner })
            return;

        var window = new Window
        {
            Title = Strings.Music_Title,
            Width = 720,
            Height = 640,
            MinWidth = 520,
            MinHeight = 360,
            ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new MusicSuggestionsView { DataContext = suggestions }
        };

        void Close(object? sender, EventArgs e) => window.Close();
        suggestions.CloseRequested += Close;
        try
        {
            await window.ShowDialog(owner);
        }
        finally
        {
            suggestions.CloseRequested -= Close;
            suggestions.Dispose();   // the analysis and the searches stop, the track stops
        }
    }
}
