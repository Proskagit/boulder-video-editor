using AiVideoEditor.Audio;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Composition;
using AiVideoEditor.Core.Export;
using AiVideoEditor.Core.Holds;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.Core.Playback;
using AiVideoEditor.Export;
using AiVideoEditor.Infrastructure;
using AiVideoEditor.Infrastructure.Configuration;
using AiVideoEditor.Media;
using AiVideoEditor.Media.Caching;
using AiVideoEditor.Media.Thumbnails;
using AiVideoEditor.Media.Waveforms;
using AiVideoEditor.Project;
using AiVideoEditor.Project.Persistence;
using AiVideoEditor.Timeline;
using AiVideoEditor.Timeline.Playback;
using AiVideoEditor.UI.Rendering;
using AiVideoEditor.UI.Services;
using AiVideoEditor.UI.Views;
using AiVideoEditor.UI.ViewModels;
using AiVideoEditor.UI.ViewModels.Panels;
using AiVideoEditor.Video;
using AiVideoEditor.Vision;
using Microsoft.Extensions.DependencyInjection;

namespace AiVideoEditor.App.Composition;

/// <summary>
/// Single place where the object graph is assembled. Only what actually has an
/// implementation gets registered. As each remaining subsystem (Timeline,
/// Effects, Export, ...) gains a real service in its phase, add its registration
/// here rather than scattering `new` calls around the UI layer.
/// </summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAiVideoEditor(this IServiceCollection services)
    {
        // --- Core / subsystem services -----------------------------------------
        services.AddSingleton<IUndoRedoService, UndoRedoService>();
        // D069 §6 / D074 §6: the application's new projects — the main track's magnet on, the export at the highest quality.
        services.AddSingleton<IProjectService>(sp => new ProjectService(sp.GetRequiredService<IUndoRedoService>(),
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<ProjectService>>(), applicationDefaultsInNewProjects: true));
        services.AddSingleton<IMediaImportService, MediaImportService>();
        services.AddSingleton<ITrainingImportService, TrainingImportService>();   // Phase Coros C1: the FIT training
        services.AddSingleton<IFfprobeLocator, FfprobeLocator>();
        services.AddSingleton<IMediaAnalysisService, FfprobeMediaAnalysisService>();
        services.AddSingleton<IFfmpegLocator, FfmpegLocator>();
        // HDR → SDR (D033): one LUT store for every decoder (the Preview, the thumbnails, the export).
        // Hold tracking (R2 → E, D4): the analysed camera-motion tracks kept between sessions, keyed by the video's content.
        services.AddSingleton<ICameraMotionCache>(sp => new CameraMotionCacheStore(AppPaths.CameraMotionCacheFolder,
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<CameraMotionCacheStore>>()));
        // D061: the people analyses (Follow, Occlusion) kept between sessions, keyed by the video's content and the model.
        services.AddSingleton<IPeopleAnalysisCache>(sp => new PeopleAnalysisCacheStore(AppPaths.PeopleCacheFolder,
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<PeopleAnalysisCacheStore>>()));
        services.AddSingleton<IHdrLutStore>(sp => new HdrLutStore(AppPaths.ColorLutFolder,
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<HdrLutStore>>()));
        services.AddSingleton<IHighlightAnalysisCache>(sp => new HighlightAnalysisCacheStore(AppPaths.HighlightsCacheFolder,
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<HighlightAnalysisCacheStore>>()));
        // D084 §2 (A′): one Preview activity; the background jobs' decodings wait while the Preview plays or seeks.
        services.AddSingleton<PreviewActivity>();
        services.AddSingleton<FfmpegVideoDecoder>();
        services.AddSingleton<FfmpegAudioDecoder>();
        // D085 §3: the Preview's and the export's pictures decoded inside the app (aivedecode beside ffmpeg, the graphics card where it
        // can); everything else — and everything when the library is missing — through ffmpeg.exe as before.
        services.AddSingleton(sp => new AiVideoEditor.Video.InProcess.InProcessVideoDecoder(sp.GetRequiredService<FfmpegVideoDecoder>(),
            sp.GetRequiredService<IFfmpegLocator>(),
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<AiVideoEditor.Video.InProcess.InProcessVideoDecoder>>(),
            luts: sp.GetRequiredService<IHdrLutStore>()));
        services.AddSingleton<IVideoDecoder>(sp => new YieldingVideoDecoder(sp.GetRequiredService<AiVideoEditor.Video.InProcess.InProcessVideoDecoder>(),
            sp.GetRequiredService<PreviewActivity>()));
        // D085 §3: with the decoder inside the app a paused picture is decoded by the graphics card too (its context is made once
        // per open decoder, not per seek — D084 §2's reason for software while paused is gone).
        services.AddSingleton(sp =>
        {
            var inProcess = sp.GetRequiredService<AiVideoEditor.Video.InProcess.InProcessVideoDecoder>();
            var loaded = Task.Run(() => inProcess.EnsureLoadedAsync()).GetAwaiter().GetResult();
            // D085 §5: a new decoder opens in 0.1–0.3 s inside the app (0.5–1 s for a new ffmpeg.exe): the decoder a size change
            // needs starts 0.4 s ahead, so the old one (a followed clip's 4K) stands in for a moment, not 1.5 s (it lagged behind).
            return loaded
                ? new PlaybackSettings
                {
                    // D085 §5 (measured on the owner's split screen): a paused picture, a click, a drag on the graphics card (the
                    // first frame sooner); playing on the processor — inside the app it decodes 200–350 fps against the card's
                    // 75–130 (whose frame goes back and forth serially), so a jump while playing catches up: 2.9–3.5 → 0.9–1.3 s;
                    // Play keeps the paused decoders (no hand-over). D085 §8: except HEVC in tiles, which the processor decodes
                    // at 50–70 fps and the card at ≈ 150.
                    PausedHardware = HardwareDecoding.Auto, Hardware = HardwareDecoding.WhereFaster, KeepDecodersOnPlay = true,
                    HandoverLead = TimeSpan.FromMilliseconds(400), PausedAudioDelay = TimeSpan.FromMilliseconds(300)
                }
                : new PlaybackSettings { PausedHardware = HardwareDecoding.Disabled, PausedAudioDelay = TimeSpan.FromMilliseconds(300) };
        });
        services.AddSingleton<IAudioDecoder>(sp => new YieldingAudioDecoder(sp.GetRequiredService<FfmpegAudioDecoder>(), sp.GetRequiredService<PreviewActivity>()));
        services.AddSingleton<IAudioOutput, WasapiAudioOutput>();
        services.AddSingleton<IReferenceClock, StopwatchReferenceClock>();
        services.AddSingleton<IPlaybackService, PlaybackService>();
        services.AddSingleton<ITimelineEditService, TimelineEditService>();
        // Phase 37 (D051 §5): the FIT mark actions are the edit service's, one instance.
        services.AddSingleton<IFitMarkEditService>(sp => (TimelineEditService)sp.GetRequiredService<ITimelineEditService>());
        services.AddSingleton<IMediaRelinkService, MediaRelinkService>();
        services.AddSingleton(_ => new RecoveryStore(AppPaths.RecoveryFolder));
        services.AddSingleton<IAutosaveService, AutosaveService>();
        // Recent projects (D026 §6): a per-user list in the configuration folder, created only when written.
        services.AddSingleton<IRecentProjectsStore>(sp => new RecentProjectsStore(AppPaths.RecentProjectsFile,
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<RecentProjectsStore>>()));
        // The global start calibration (D051 §6, Step 37.2): the second per-user file, created on its first write; one
        // instance serves the store and the estimate the mark commands read.
        services.AddSingleton<IFitCalibrationStore>(sp => new FitCalibrationStore(AppPaths.FitCalibrationFile,
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<FitCalibrationStore>>()));
        services.AddSingleton<IStartCorrectionSource>(sp => sp.GetRequiredService<IFitCalibrationStore>());
        // Phase 38 (D057 §2): the global settings and the working layout — per-user files, created on their first write.
        services.AddSingleton<IUserSettingsService>(sp => new UserSettingsService(AppPaths.UserSettingsFile,
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<UserSettingsService>>()));
        services.AddSingleton<IUiStateService>(sp => new UiStateService(AppPaths.UiStateFile,
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<UiStateService>>()));
        services.AddSingleton<FitCalibrationSaveSync>();     // Step 37.5: the saves' observations
        services.AddSingleton<IFitSettingsDialog, AvaloniaFitSettingsDialog>();
        services.AddSingleton<IAppSettingsDialog, AvaloniaAppSettingsDialog>();   // D057 §3.8: «Настройки…»
        services.AddSingleton<IHelpWindow, AvaloniaHelpWindow>();                // D068 §3: the in-app help
        services.AddSingleton<IExportDialog, AvaloniaExportDialog>();   // the export dialog with the YouTube timestamps
        services.AddSingleton<FitSettingsWorkflow>();        // Step 37.6: «Настройки FIT…»
        // D057 §3.8: the user's FFmpeg paths (settings.json) win over the application's (appsettings.json); applied at start.
        services.AddOptions<AiVideoEditor.Infrastructure.Configuration.FfmpegOptions>().PostConfigure<IUserSettingsService>((options, settings) =>
        {
            if (settings.Current.FfmpegPath is { } ffmpeg) options.FfmpegPath = ffmpeg;
            if (settings.Current.FfprobePath is { } ffprobe) options.FfprobePath = ffprobe;
        });

        // Export (D023): the service knows only the Core abstractions; the app picks the ffmpeg encoder and
        // the Avalonia offscreen rasterizer (one new instance per export job).
        // D059 §3: which encoders work here (NVENC confirmed by a trial encoding, once); the encoder uses NVENC only then.
        services.AddSingleton<FfmpegEncoderCapabilities>();
        services.AddSingleton<AiVideoEditor.Core.Export.IExportEncoderCapabilities>(sp => sp.GetRequiredService<FfmpegEncoderCapabilities>());
        services.AddSingleton<IExportEncoder, FfmpegExportEncoder>();
        services.AddSingleton<Func<ICompositionRasterizer>>(_ => () => new AvaloniaCompositionRasterizer());
        services.AddSingleton<IExportService, ExportService>();

        // Thumbnails (D024 Step 9.4): the service takes the cache folder from its caller; where that is for the
        // current project (saved: <project>/cache/thumbnails, unsaved: %LOCALAPPDATA%\…\cache\unsaved\<id>\thumbnails)
        // is ThumbnailCacheLocation's.
        services.AddSingleton<IThumbnailService, ThumbnailService>();
        services.AddSingleton<IFilmstripService, FilmstripService>();          // D068 item 10
        services.AddSingleton<IThumbnailCacheLocation>(sp => new ThumbnailCacheLocation(
            sp.GetRequiredService<IProjectService>(), sp.GetRequiredService<RecoveryStore>(), AppPaths.UnsavedCacheRoot,
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<ThumbnailCacheLocation>>()));

        // Waveforms (D024 Step 9.5): the service decodes through the app's audio decoder; the cache follows the
        // thumbnails' model next to them — <project>/cache/waveforms, unsaved …\cache\unsaved\<id>\waveforms.
        services.AddSingleton<IWaveformService, WaveformService>();
        services.AddSingleton<IWaveformCacheLocation>(sp => new WaveformCacheLocation(
            sp.GetRequiredService<IProjectService>(), sp.GetRequiredService<RecoveryStore>(), AppPaths.UnsavedCacheRoot,
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<WaveformCacheLocation>>()));

        // --- UI-only services ---------------------------------------------------
        services.AddSingleton<IFilePickerService, AvaloniaFilePickerService>();
        services.AddSingleton<IDialogService, AvaloniaDialogService>();
        services.AddSingleton<IFontCatalog, AvaloniaFontCatalog>();
        services.AddSingleton<ITextBoxMeasurer, TextBoxMeasure>();     // D043 §3–§4: the text box by the painter's layout
        // AI hold markup (D034): the pinned model from the user's models folder, checked before every first use; the
        // markup frame decoded by the existing decoder.
        services.AddSingleton<IHoldSegmentationService>(sp => new OnnxHoldSegmentationService(
            Path.Combine(AppPaths.ModelsFolder, HoldModel.FolderName),
            sp.GetService<Microsoft.Extensions.Logging.ILogger<OnnxHoldSegmentationService>>()));
        services.AddSingleton<IHoldMarkupFrameSource, HoldMarkupFrameSource>();
        // D061: the people models (Follow, Occlusion) from the user's models folder, verified before the first use.
        services.AddSingleton<AiVideoEditor.Core.Music.ISceneVision>(sp => new AiVideoEditor.Vision.Scenes.OnnxSceneVision(   // D086 amendment 1
            Path.Combine(AppPaths.ModelsFolder, AiVideoEditor.Vision.Scenes.SceneModel.FolderName),
            sp.GetService<Microsoft.Extensions.Logging.ILogger<AiVideoEditor.Vision.Scenes.OnnxSceneVision>>()));
        services.AddSingleton<IPeopleVision>(sp => new AiVideoEditor.Vision.People.OnnxPeopleVision(
            Path.Combine(AppPaths.ModelsFolder, AiVideoEditor.Vision.People.PeopleModel.FolderName),
            sp.GetService<Microsoft.Extensions.Logging.ILogger<AiVideoEditor.Vision.People.OnnxPeopleVision>>()));
        // D064 §4–§5: the audio models (DeepFilterNet3, Silero VAD) from the user's models folder, the clean-up processor, the cache.
        services.AddSingleton(sp => new AiVideoEditor.Vision.Audio.DeepFilterNetEnhancer(
            Path.Combine(AppPaths.ModelsFolder, AiVideoEditor.Vision.Audio.AudioModel.FolderName),
            sp.GetService<Microsoft.Extensions.Logging.ILogger<AiVideoEditor.Vision.Audio.DeepFilterNetEnhancer>>()));
        services.AddSingleton(sp => new AiVideoEditor.Vision.Audio.SileroSpeechModel(
            Path.Combine(AppPaths.ModelsFolder, AiVideoEditor.Vision.Audio.AudioModel.FolderName),
            sp.GetService<Microsoft.Extensions.Logging.ILogger<AiVideoEditor.Vision.Audio.SileroSpeechModel>>()));
        services.AddSingleton<Core.Audio.IAudioCleanupService>(sp => new AiVideoEditor.Media.Audio.AudioCleanupProcessor(
            sp.GetRequiredService<IAudioDecoder>(), sp.GetRequiredService<AiVideoEditor.Vision.Audio.DeepFilterNetEnhancer>(),
            sp.GetRequiredService<AiVideoEditor.Vision.Audio.SileroSpeechModel>(),
            sp.GetService<Microsoft.Extensions.Logging.ILogger<AiVideoEditor.Media.Audio.AudioCleanupProcessor>>()));
        services.AddSingleton<Core.Audio.IAudioAnalysisCache>(sp => new AudioAnalysisCacheStore(AppPaths.AudioCacheFolder,
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<AudioAnalysisCacheStore>>()));
        // D072 §1: D047's proposals and D048's clean-frame selection are no longer used by the application (their Core
        // classes stay for the research suite); the route is searched on the markup frame (HoldMarkupViewModel).
        services.AddSingleton<StatusService>();
        // D070 §3: the Portable package's models (the folder ai-models next to the exe), installed into the models folder on the user's consent.
        services.AddSingleton<IModelInstaller, AiVideoEditor.Vision.Installation.ModelPackageInstaller>();
        services.AddSingleton(sp => new ModelSetupService(sp.GetRequiredService<IModelInstaller>(), AppPaths.ModelsFolder,
            AiVideoEditor.Vision.Installation.ModelPackageInstaller.FindPackage(AppContext.BaseDirectory),
            sp.GetRequiredService<StatusService>(), sp.GetRequiredService<IDialogService>(),
            sp.GetService<Microsoft.Extensions.Logging.ILogger<ModelSetupService>>()));
        services.AddSingleton<EditingLock>();
        services.AddSingleton<InOutRangeService>();   // the session's In / Out range (D030 §8)
        services.AddSingleton<SourceViewerService>();  // the Source viewer's asset and source In / Out (D031)
        services.AddSingleton<IExportProgressDialog, AvaloniaExportProgressDialog>();
        services.AddSingleton<ExportWorkflow>(sp =>
        {
            var workflow = ActivatorUtilities.CreateInstance<ExportWorkflow>(sp);
            workflow.RevealFile = FileReveal.Select;                     // D068 item 13: «Показать в папке»
            workflow.CoverEncoder = new SkiaJpegEncoder();   // D088 §4
            return workflow;
        });
        services.AddSingleton<MediaAnalysisCoordinator>();
        services.AddSingleton<ThumbnailCoordinator>();
        services.AddSingleton<CameraMotionCoordinator>();   // hold tracking (R2 → E): camera motion of clips with holds
        services.AddSingleton<PeopleAnalysisCoordinator>();   // D061: the people of videos with Follow / Occlusion
        services.AddSingleton<AttemptEventsService>();        // D078: the attempt's events refine the FIT's route areas
        services.AddSingleton<ISystemLoadMonitor, AiVideoEditor.Infrastructure.WindowsSystemLoadMonitor>();   // D078 amendment 1
        services.AddSingleton<BackgroundActivityViewModel>();   // D078 amendment 1: the toolbar's load and analyses' badge
        services.AddSingleton<HighlightsCoordinator>();      // D082: «Найти моменты» — the moments of the clips
        // D086: the music suggestions — Jamendo with the application's key (appsettings.Local.json / the release's secret), Openverse
        // as the fallback (and alone without a key); listening streams the track (Media Foundation), nothing is stored.
        services.AddSingleton(_ => new HttpClient { Timeout = TimeSpan.FromSeconds(20), DefaultRequestHeaders = { { "User-Agent", "BoulderVideoEditor" } } });
        services.AddSingleton<AiVideoEditor.Core.Music.IMusicCatalog>(sp =>
        {
            var http = sp.GetRequiredService<HttpClient>();
            var key = sp.GetService<Microsoft.Extensions.Configuration.IConfiguration>()?["Music:JamendoClientId"];
            var jamendo = string.IsNullOrWhiteSpace(key) ? null : new AiVideoEditor.Infrastructure.Music.JamendoMusicCatalog(http, key);
            return new AiVideoEditor.Infrastructure.Music.FallbackMusicCatalog(jamendo,
                new AiVideoEditor.Infrastructure.Music.OpenverseMusicCatalog(http),
                sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<AiVideoEditor.Infrastructure.Music.FallbackMusicCatalog>>());
        });
        services.AddSingleton<AiVideoEditor.Core.Music.IMusicPreviewPlayer, AiVideoEditor.Audio.MediaFoundationMusicPreviewPlayer>();
        services.AddSingleton<IMusicSuggestionsDialog, AvaloniaMusicSuggestionsDialog>();
        services.AddSingleton<AiVideoEditor.Core.Music.IMusicLibrary>(sp => new AiVideoEditor.Infrastructure.Music.MusicLibrary(
            sp.GetRequiredService<HttpClient>(), sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<AiVideoEditor.Infrastructure.Music.MusicLibrary>>()));
        services.AddSingleton<MusicSuggestionsWorkflow>();
        // D087: the subtitles — whisper.cpp in a process of its own (this exe), its model downloaded on the user's consent.
        services.AddSingleton(sp => new AiVideoEditor.Vision.Speech.WhisperModelStore(
            Path.Combine(AppPaths.ModelsFolder, AiVideoEditor.Vision.Speech.WhisperModel.FolderName), sp.GetRequiredService<HttpClient>(),
            sp.GetService<Microsoft.Extensions.Logging.ILogger<AiVideoEditor.Vision.Speech.WhisperModelStore>>()));
        services.AddSingleton<AiVideoEditor.Core.Subtitles.ISpeechModelStore>(sp => sp.GetRequiredService<AiVideoEditor.Vision.Speech.WhisperModelStore>());
        services.AddSingleton<AiVideoEditor.Core.Subtitles.ISpeechTranscriber>(sp => new AiVideoEditor.Media.Audio.SpeechTranscriber(
            sp.GetRequiredService<IAudioDecoder>(), sp.GetRequiredService<AiVideoEditor.Vision.Audio.SileroSpeechModel>(),
            new AiVideoEditor.Vision.Speech.WhisperRecognizer(sp.GetRequiredService<AiVideoEditor.Vision.Speech.WhisperModelStore>().FilePath,
                Environment.ProcessPath!, sp.GetService<Microsoft.Extensions.Logging.ILogger<AiVideoEditor.Vision.Speech.WhisperRecognizer>>()),
            AppPaths.SpeechCacheFolder, sp.GetRequiredService<IHighlightAnalysisCache>().Fingerprint,
            sp.GetService<Microsoft.Extensions.Logging.ILogger<AiVideoEditor.Media.Audio.SpeechTranscriber>>()));
        services.AddSingleton<SubtitlesViewModel>();
        services.AddSingleton<ISubtitlesWindow, AvaloniaSubtitlesWindow>();
        services.AddSingleton<AudioProcessingCoordinator>();  // D064: the clean-ups and the speech of the ducking
        services.AddSingleton<WaveformCoordinator>();
        services.AddSingleton<FilmstripCoordinator>();                         // D068 item 10
        services.AddSingleton<MediaAvailabilityMonitor>();
        services.AddSingleton<MediaImportWorkflow>();
        services.AddSingleton<TrainingSessionService>();   // Phase 35: the project's training, its FIT resolved at runtime (D049)
        services.AddSingleton<TrainingImportWorkflow>();
        services.AddSingleton<MediaRelinkWorkflow>();
        services.AddSingleton<ProjectFileWorkflow>();
        services.AddSingleton<IProjectSettingsDialog, AvaloniaProjectSettingsDialog>();
        services.AddSingleton<IProjectSaveAsDialog, AvaloniaProjectSaveAsDialog>();
        services.AddSingleton<IClipFrameSampler, ClipFrameSampler>();   // D069 §7: «Автоулучшение»
        services.AddSingleton<ProjectSettingsWorkflow>();

        // --- UI view models -------------------------------------------------------
        services.AddTransient<RecentProjectsViewModel>();
        services.AddSingleton<SaveStateViewModel>();                   // D068 item 11
        services.AddTransient<ToolbarViewModel>();
        services.AddTransient<MediaBrowserViewModel>();
        services.AddTransient<PreviewViewModel>();
        services.AddTransient<InspectorViewModel>();
        services.AddTransient<HoldMarkupViewModel>();
        services.AddTransient<PreviewTransformViewModel>();
        services.AddTransient<TimelineViewModel>();
        services.AddTransient<MainWindowViewModel>();
        services.AddTransient<MainWindow>();

        return services;
    }
}
