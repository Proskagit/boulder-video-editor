using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using AiVideoEditor.UI.Views;
using Microsoft.Extensions.DependencyInjection;

namespace AiVideoEditor.App;

public partial class App : Avalonia.Application
{
    /// <summary>Root DI container, set once by <see cref="Program"/> before the Avalonia
    /// lifetime starts. Views are resolved through it so every window/control gets its
    /// dependencies via constructor injection instead of service-locating ad hoc.</summary>
    public static IServiceProvider Services { get; set; } = null!;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // D057 §3.1: the Inspector's sections and scroll keep their state in the user's layout.
            AiVideoEditor.UI.Controls.InspectorSectionStates.Store = Services.GetRequiredService<AiVideoEditor.Core.Interfaces.IUiStateService>();
            desktop.MainWindow = Services.GetRequiredService<MainWindow>();
            // D080 amendment 4: ONNX Runtime loaded at start, before anything else of the session can get in its way.
            _ = AiVideoEditor.Vision.OnnxRuntimeWarmUp.Start(Services.GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>().CreateLogger("OnnxRuntime"));
            // D059 §3: the NVENC check runs once in the background, so the export dialog knows the encoders when it opens.
            _ = Services.GetRequiredService<AiVideoEditor.Core.Export.IExportEncoderCapabilities>().GetAsync();
            // Phase 37 (D051 §6): the calibration is read at start and every save sends its observations.
            Services.GetRequiredService<AiVideoEditor.Project.FitCalibrationSaveSync>();
#if DEBUG
            DevStartup.OpenProjectFromArguments(desktop);   // development only: --open-project <folder>
            DevStartup.OpenCorosReferenceFromArguments(desktop);   // development only: --coros-reference <study file>
#endif
        }

        base.OnFrameworkInitializationCompleted();
    }
}
