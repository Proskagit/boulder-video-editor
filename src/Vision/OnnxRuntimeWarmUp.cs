using Microsoft.Extensions.Logging;
using Microsoft.ML.OnnxRuntime;

namespace AiVideoEditor.Vision;

/// <summary>
/// D080 amendment 4 (the owner's 1.14.2: «анализ не удался: The type initializer for 'Microsoft.ML.OnnxRuntime.NativeMethods' threw
/// an exception», Windows 0x8007045A — onnxruntime.dll found but its initialization failed, the first time ONNX was used in that
/// session, after files had been dragged in from Explorer). Not reproducible outside the app; the failure sticks to the process. The
/// runtime is now loaded once in the background right at start, before any other component of the session (Explorer's drag and drop
/// loads shell extensions — Windows ships its own older onnxruntime.dll for Windows ML), so the analyses find it ready.
/// </summary>
public static class OnnxRuntimeWarmUp
{
    public static Task Start(ILogger logger) => Task.Run(() =>
    {
        try
        {
            using var options = new SessionOptions();   // loads onnxruntime.dll and its API
            logger.LogInformation("ONNX Runtime loaded at start.");
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "ONNX Runtime could not be loaded at start; the people and holds analyses will report it.");
        }
    });
}
