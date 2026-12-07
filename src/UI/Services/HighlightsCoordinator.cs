using System.Collections.Immutable;
using System.Globalization;
using AiVideoEditor.Core.Color;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Highlights;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.Core.Localization;
using AiVideoEditor.Core.Playback;
using AiVideoEditor.UI.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AiVideoEditor.UI.Services;

/// <summary>
/// D082 §3: «Найти моменты» — the video files of the asked clips are
/// analysed in the background one at a time (<see cref="HighlightAnalyzer"/>; cached between sessions), and the moments of the
/// project's analysed files are scored together (<see cref="HighlightScoring"/>). The features are kept in memory by the file (its
/// path, size, last write time) for the session, so a project opened again shows its moments at once. Runs on the UI context.
/// </summary>
public sealed class HighlightsCoordinator : IDisposable
{
    private readonly IProjectService _projects;
    private readonly IVideoDecoder _decoder;
    private readonly IAudioDecoder _audio;
    private readonly IPeopleVision? _vision;
    private readonly IHighlightAnalysisCache? _cache;
    private readonly Core.Music.ISceneVision? _scenes;
    private readonly StatusService _status;
    private readonly ILogger _logger;
    private readonly Dictionary<FileKey, HighlightFeatures> _features = new();
    private readonly List<FileKey> _queue = new();
    private (FileKey File, double Fraction, CancellationTokenSource Cancel)? _running;
    private Task? _worker;
    private bool _disposed;
    private int _failed;
    private int _done;
    private string? _lastFailure;

    public HighlightsCoordinator(IProjectService projects, IVideoDecoder decoder, IAudioDecoder audio, StatusService status,
        IPeopleVision? vision = null, IHighlightAnalysisCache? cache = null, ILogger<HighlightsCoordinator>? logger = null,
        Core.Music.ISceneVision? scenes = null)
    {
        _scenes = scenes;   // D086 amendment 1: the scene model, when installed
        _projects = projects;
        _decoder = decoder;
        _audio = audio;
        _vision = vision;
        _cache = cache;
        _status = status;
        _logger = (ILogger?)logger ?? NullLogger.Instance;
        projects.ProjectChanged += (_, _) =>
        {
            _gymOverride = null;   // another project: the gym mode by its FIT again
            _queue.Clear();
            _running?.Cancel.Cancel();
            Recompute();
        };
        projects.MediaAssetsChanged += (_, _) => Recompute();
    }

    private IReadOnlyDictionary<Guid, ImmutableArray<HighlightMoment>> _best = new Dictionary<Guid, ImmutableArray<HighlightMoment>>();
    private IReadOnlyDictionary<Guid, ImmutableArray<HighlightMoment>> _climbing = new Dictionary<Guid, ImmutableArray<HighlightMoment>>();

    private bool? _gymOverride;

    /// <summary>D082 amendment 2: the gym mode — by default a project with a FIT training attached (amendment 1); the user may switch it
    /// for the session (a gym day without the watch, or a FIT project that is not one). Not stored in the project; another project starts
    /// by its FIT again.</summary>
    public bool IsGymMode
    {
        get => _gymOverride ?? ClipMoments.IsGym(_projects.Current);
        set
        {
            if (value == IsGymMode) return;
            _gymOverride = value;
            MomentsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>The moments of the current project's analysed video files (by asset): in the gym mode the climbing in the centre of the
    /// frame (amendment 1), else the best pieces scored together.</summary>
    public IReadOnlyDictionary<Guid, ImmutableArray<HighlightMoment>> Moments => IsGymMode ? _climbing : _best;

    /// <summary>The moments changed (a file analysed, another project).</summary>
    public event EventHandler? MomentsChanged;

    /// <summary>The queue or the running analysis changed.</summary>
    public event EventHandler? StatusChanged;

    /// <summary>Whether <paramref name="assetId"/>'s file is analysed (its moments, if any, are in <see cref="Moments"/>).</summary>
    public bool IsAnalysed(Guid assetId) => KeyOf(assetId) is { } key && _features.ContainsKey(key);

    /// <summary>D086: the features of <paramref name="assetId"/>'s file, or null while it is not analysed (the music suggestions'
    /// energy).</summary>
    public HighlightFeatures? FeaturesOf(Guid assetId) =>
        KeyOf(assetId) is { } key && _features.TryGetValue(key, out var f) ? f : null;

    /// <summary>D086 amendment 2: the scene model is wired (the files should have their scenes).</summary>
    public bool HasSceneModel => _scenes is not null;

    /// <summary>The files analysed without scenes that the next <see cref="Find"/> analyses again; their features hold until then.</summary>
    private readonly HashSet<FileKey> _rescan = new();

    /// <summary>D086 amendment 7: whether <paramref name="assetId"/>'s file waits for its scenes.</summary>
    public bool IsToRescan(Guid assetId) => KeyOf(assetId) is { } key && _rescan.Contains(key);

    /// <summary>D086 amendments 2, 7: <paramref name="assetIds"/>' files analysed without scenes are analysed again by the next
    /// <see cref="Find"/> — only when the scene model is usable now (without it nothing would change but the time spent).</summary>
    public async Task RescanWithoutScenesAsync(IEnumerable<Guid> assetIds, CancellationToken cancellationToken)
    {
        var keys = assetIds.Select(KeyOf).OfType<FileKey>().Where(k => _features.TryGetValue(k, out var f) && f.SceneCount == 0).ToList();
        if (_scenes is null || keys.Count == 0) return;
        SceneFailure = await Task.Run(() => CheckScenesAsync(cancellationToken), cancellationToken);
        if (SceneFailure is null) _rescan.UnionWith(keys);
    }

    private async Task<string?> CheckScenesAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await _scenes!.CheckAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Moments: the scene model failed to start.");
            return ex.Message;
        }
    }

    /// <summary>D086 amendment 2: why the last file was analysed without the scenes (the scene model wired but not usable), or null.</summary>
    public string? SceneFailure { get; private set; }

    /// <summary>Whether something is analysed now or waits.</summary>
    public bool IsBusy => _running is not null || _queue.Count > 0;

    /// <summary>The toolbar's badge (D078 amendment 4): the running file with its share, then the waiting ones.</summary>
    public IReadOnlyList<BackgroundActivity> ActivityQueue
    {
        get
        {
            var queue = new List<BackgroundActivity>();
            if (_running is { } r) queue.Add(new BackgroundActivity(Strings.Activity_Moments, r.Fraction, 1, Path.GetFileName(r.File.FilePath)));
            queue.AddRange(_queue.Select(k => new BackgroundActivity(Strings.Activity_Moments, 0, 1, Path.GetFileName(k.FilePath), Running: false)));
            return queue;
        }
    }

    /// <summary>
    /// Asks for the moments of <paramref name="clipIds"/>' video files (none: every video clip of the timeline); files analysed already
    /// or in the queue are not asked again. Returns the number of files queued and of clips whose file is analysed already.
    /// </summary>
    public (int Queued, int Analysed) Find(IReadOnlyCollection<Guid>? clipIds)
    {
        var project = _projects.Current;
        var clips = project.Timeline.VideoTracks.SelectMany(t => t.Clips).OfType<VideoClip>()
            .Where(c => clipIds is not { Count: > 0 } || clipIds.Contains(c.Id)).ToList();
        int queued = 0, analysed = 0;
        foreach (var clip in clips)
        {
            if (KeyOf(clip.MediaAssetId) is not { } key) continue;
            if (_features.ContainsKey(key) && !_rescan.Contains(key))
            {
                analysed++;
                continue;
            }
            if (_queue.Contains(key) || _running?.File == key) continue;
            _queue.Add(key);
            queued++;
        }
        if (_running is null && queued > 0) _failed = _done = 0;   // a new batch: its own summary
        StatusChanged?.Invoke(this, EventArgs.Empty);
        StartWorker();
        return (queued, analysed);
    }

    /// <summary>Stops the running analysis and empties the queue (what is done stays).</summary>
    public void Cancel()
    {
        _queue.Clear();
        _running?.Cancel.Cancel();
        StatusChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>The background work now (completed when idle) — for the tests and a clean shutdown.</summary>
    public Task Idle => _worker ?? Task.CompletedTask;

    private void StartWorker()
    {
        if (_worker is { IsCompleted: false } || _disposed || _queue.Count == 0) return;
        _worker = RunAsync();
    }

    private async Task RunAsync()
    {
        await Task.Yield();   // the caller has set _worker before this runs on (and the finally clears it after)
        try
        {
            while (!_disposed && _queue.Count > 0)
            {
                var file = _queue[0];
                _queue.RemoveAt(0);
                using var cancel = new CancellationTokenSource();
                _running = (file, 0, cancel);
                StatusChanged?.Invoke(this, EventArgs.Empty);
                var progress = new Progress<double>(p =>
                {
                    if (_running is not { } r || r.File != file || (p - r.Fraction < 0.01 && p < 1)) return;
                    _running = r with { Fraction = p };
                    StatusChanged?.Invoke(this, EventArgs.Empty);
                });
                HighlightFeatures? features = null;
                try
                {
                    features = await Task.Run(() => AnalyseAsync(file, progress, cancel.Token), cancel.Token);
                }
                catch (OperationCanceledException) when (cancel.IsCancellationRequested)
                {
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Moments: the analysis of {File} failed.", file.FilePath);
                    _failed++;
                    _lastFailure = string.Format(CultureInfo.CurrentCulture, Strings.Moments_Failed, Path.GetFileName(file.FilePath),
                        ex is PeopleModelException ? ex.Message : Strings.Moments_ReadError);
                }
                _running = null;
                if (!cancel.IsCancellationRequested) _rescan.Remove(file);
                if (features is not null)
                {
                    _done++;
                    _features[file] = features;
                    Recompute();
                }
                StatusChanged?.Invoke(this, EventArgs.Empty);
                if (_queue.Count == 0 && !cancel.IsCancellationRequested) ReportEnd();
            }
        }
        catch (Exception ex)
        {
            // Never leave the worker stuck: the next «Найти моменты» starts a new one.
            _logger.LogError(ex, "Moments: the background work stopped.");
            _running = null;
            _queue.Clear();
            StatusChanged?.Invoke(this, EventArgs.Empty);
        }
        finally
        {
            _worker = null;
        }
    }

    /// <summary>The batch's summary: found; found but some files failed; or only the failure (never «found» when nothing was).</summary>
    private void ReportEnd()
    {
        if (_failed == 0) _status.Report(Strings.Moments_Done);
        else if (_done == 0) _status.ReportWarning(_lastFailure ?? Strings.Moments_ReadError);
        else _status.ReportWarning(string.Format(CultureInfo.CurrentCulture, Strings.Moments_DonePartly, _failed, _lastFailure));
        _failed = _done = 0;
    }

    private async Task<HighlightFeatures> AnalyseAsync(FileKey file, IProgress<double> progress, CancellationToken cancellationToken)
    {
        if (_vision is null) throw new PeopleModelException(string.Format(Messages.People_ModelLoadFailed, nameof(IPeopleVision)));
        // D086 amendment 1: the scenes too when the scene model is there (else none: the music's energy falls back to the sound);
        // the key names it, so installing the model analyses the files again.
        string? sceneFailure = null;
        if (_scenes is not null)
        {
            sceneFailure = await CheckScenesAsync(cancellationToken);
            if (sceneFailure is not null) _logger.LogWarning("Moments: {File} analysed without the scenes: {Reason}", file.FilePath, sceneFailure);
        }
        SceneFailure = sceneFailure;
        var scenes = _scenes is not null && sceneFailure is null ? _scenes : null;
        var fingerprint = _cache?.Fingerprint(file.FilePath);
        string? KeyWith(bool withScenes) => fingerprint is null ? null : file.CacheKey(fingerprint, _vision.ModelId + "|" +
            (withScenes ? $"{_scenes!.ModelId}+{Core.Music.SceneCatalog.Default.Id}" : "noscene"));
        var key = KeyWith(scenes is not null);
        if (key is not null && _cache!.TryLoad(key) is { IsConsistent: true } cached) return cached;
        var analyzer = new HighlightAnalyzer(_decoder, _audio, _vision, scenes);
        var features = await analyzer.AnalyzeAsync(file.Source, progress, cancellationToken);
        if (analyzer.SceneError is { } broken)
        {
            SceneFailure = broken.Message;
            _logger.LogWarning(broken, "Moments: the scene model failed on {File}; analysed without the scenes.", file.FilePath);
        }
        // D086 amendment 7: without the scenes too (amendment 2 did not, so everyone without the scene model analysed every file in every
        // session) — under its own key, so the scenes are still looked for once the model works.
        if (KeyWith(scenes is not null && analyzer.SceneError is null) is { } save) _cache!.Save(save, features);
        return features;
    }

    /// <summary>The moments of the current project's analysed files, scored together.</summary>
    private void Recompute()
    {
        var files = new Dictionary<Guid, HighlightFeatures>();
        foreach (var asset in _projects.Current.MediaAssets)
            if (KeyOf(asset.Id) is { } key && _features.TryGetValue(key, out var f)) files[asset.Id] = f;
        _best = HighlightScoring.Moments(files);
        _climbing = files.ToDictionary(f => f.Key, f => HighlightScoring.Climbing(f.Value));
        MomentsChanged?.Invoke(this, EventArgs.Empty);
    }

    private FileKey? KeyOf(Guid assetId)
    {
        var asset = _projects.Current.MediaAssets.FirstOrDefault(a => a.Id == assetId);
        if (asset is null || asset.IsMissing || asset.Kind != MediaKind.Video || asset.Metadata is not { } metadata) return null;
        long length = 0, written = 0;
        try
        {
            var info = new FileInfo(asset.FilePath);
            if (info.Exists) (length, written) = (info.Length, info.LastWriteTimeUtc.Ticks);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
        return new FileKey(asset.FilePath, length, written, metadata.StartTime ?? MediaTime.Zero,
            HdrColor.Classify(asset.Kind, metadata).Conversion, SourceFrameSelector.NominalRate(metadata), metadata.Duration);
    }

    public void Dispose()
    {
        _disposed = true;
        _queue.Clear();
        _running?.Cancel.Cancel();
    }

    /// <summary>A video file: its path, size, last write time, start, HDR rule, nominal rate and duration.</summary>
    private sealed record FileKey(string FilePath, long FileLength, long FileWriteTicks, MediaTime FileStart, HdrConversion? Hdr,
        FrameRate? NominalRate, MediaTime Duration)
    {
        public HighlightAnalyzer.Source Source => new(FilePath, FileStart, Hdr, NominalRate, Duration);

        /// <summary>The key between sessions: the file's content instead of its path, the model, the analysis.</summary>
        public string CacheKey(string fingerprint, string modelId) => string.Join('|',
            $"highlights-v{HighlightFeatures.AnalysisVersion}", modelId, fingerprint, FileStart.Ticks.ToString(CultureInfo.InvariantCulture),
            Hdr?.ToString() ?? "sdr", HighlightAnalyzer.AnalysisLongSide.ToString(CultureInfo.InvariantCulture));
    }
}
