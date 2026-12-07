using AiVideoEditor.Core.Music;
using AiVideoEditor.Core.Playback;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace AiVideoEditor.Vision.Scenes;

/// <summary>
/// D086 amendment 1: the pinned scene model «scene-v1» — SigLIP 2 base patch16 224 (Google, Apache-2.0, huggingface.co/google/
/// siglip2-base-patch16-224), its vision tower exported by <c>tools/scene-models/export_siglip2_vision.py</c> and converted to float16
/// (the same embeddings as float32 on 63 frames of «Сочи»: cosine 1.0000; int8 was wrong). Input 1 × 3 × 224 × 224 RGB scaled to
/// [−1, 1], output the normalized 768 embedding. Local, never downloaded by the application.
/// </summary>
public static class SceneModel
{
    public const string Id = "scene-v1";

    /// <summary>The folder name under %LOCALAPPDATA%\BoulderVideoEditor\models.</summary>
    public const string FolderName = "scene-v1";

    public static readonly HoldModelFile Vision =
        new("siglip2_base_vision_fp16.onnx", 186_152_435, "05b5c8afcc2af9d5e1fbf24c0616f2b2cbb66fb3bc7abe6d0a11e13dda943640");

    public const int Input = 224;
    public const int Dimensions = 768;
}

/// <summary>D086 amendment 1: <see cref="ISceneVision"/> on ONNX Runtime (the processor, a few threads: it runs in the background,
/// once a second of video).</summary>
public sealed class OnnxSceneVision : ISceneVision, IDisposable
{
    private readonly HoldModelVerifier _verifier;
    private readonly ILogger _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly object _run = new();
    private InferenceSession? _session;

    public OnnxSceneVision(string folder, ILogger<OnnxSceneVision>? logger = null)
    {
        _verifier = new HoldModelVerifier(folder, new[] { SceneModel.Vision }, SceneModel.Id);
        _logger = (ILogger?)logger ?? NullLogger.Instance;
    }

    public string ModelId => SceneModel.Id;

    public async Task<string?> CheckAsync(CancellationToken cancellationToken)
    {
        if (_session is not null) return null;
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_session is not null) return null;
            var status = await _verifier.VerifyAsync(null, cancellationToken).ConfigureAwait(false);
            if (!status.IsReady) return status.Message;   // not kept: the user may install it meanwhile
            try
            {
                _session = Open(gpu: true) ?? Open(gpu: false);
                return null;
            }
            catch (Exception ex) when (ex is OnnxRuntimeException or OutOfMemoryException or System.Runtime.InteropServices.SEHException
                                           or System.Runtime.InteropServices.COMException)
            {
                // D086 amendment 2: not kept — the next file tries again (the card's or the computer's memory may free).
                _logger.LogError(ex, "The scene model failed to load.");
                return ex.Message;
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>The session on the graphics card (DirectML, adapter 0: ≈ 10× the processor's speed) or on the processor; null when the
    /// card's session can't be made.</summary>
    private InferenceSession? Open(bool gpu)
    {
        var options = new SessionOptions { GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL };
        if (gpu)
        {
            try
            {
                options.EnableMemoryPattern = false;                 // DirectML needs these
                options.ExecutionMode = ExecutionMode.ORT_SEQUENTIAL;
                options.AppendExecutionProvider_DML(0);
                var session = new InferenceSession(_verifier.PathOf(SceneModel.Vision), options);
                _onGpu = true;
                return session;
            }
            catch (Exception ex) when (ex is OnnxRuntimeException or EntryPointNotFoundException or DllNotFoundException
                                           or System.Runtime.InteropServices.SEHException or System.Runtime.InteropServices.COMException)
            {
                _logger.LogWarning(ex, "The scene model can't run on the graphics card; the processor runs it.");
                options.Dispose();
                return null;
            }
        }
        options.IntraOpNumThreads = Math.Clamp(Environment.ProcessorCount / 4, 1, 4);
        options.InterOpNumThreads = 1;
        _onGpu = false;
        return new InferenceSession(_verifier.PathOf(SceneModel.Vision), options);
    }

    private bool _onGpu;

    public float[] Embed(DecodedFrame frame)
    {
        if (_session is null) throw new InvalidOperationException("The scene model is not loaded (CheckAsync first).");
        var input = Preprocess(frame);
        lock (_run)
        {
            var session = _session ?? throw new InvalidOperationException("The scene model is not loaded (CheckAsync first).");
            try
            {
                return Run(session, input);
            }
            catch (Exception ex) when (_onGpu)
            {
                // The card failed (removed, reset, out of memory): the processor from now on.
                _logger.LogWarning(ex, "The scene model failed on the graphics card; the processor runs it from now on.");
                _session = null;   // if the processor can't either, the next CheckAsync starts anew
                session.Dispose();
                _session = Open(gpu: false);
                return Run(_session!, input);
            }
        }
    }

    private static float[] Run(InferenceSession session, float[] input)
    {
        using var results = session.Run(new[]
        {
            NamedOnnxValue.CreateFromTensor("pixel_values", new DenseTensor<float>(input, new[] { 1, 3, SceneModel.Input, SceneModel.Input }))
        });
        return results.First().AsTensor<float>().ToArray();
    }

    /// <summary>The frame stretched to 224 × 224 by area averaging (as the model's own resize, which smooths when shrinking), RGB
    /// planes scaled to [−1, 1] (mean 0.5, std 0.5) — tested.</summary>
    public static float[] Preprocess(DecodedFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        const int S = SceneModel.Input;
        var plane = S * S;
        var output = new float[3 * plane];
        var pixels = frame.Pixels.Span;
        double sx = frame.Width / (double)S, sy = frame.Height / (double)S;
        for (var y = 0; y < S; y++)
        {
            int y0 = (int)Math.Floor(y * sy), y1 = Math.Max(y0 + 1, Math.Min(frame.Height, (int)Math.Ceiling((y + 1) * sy)));
            for (var x = 0; x < S; x++)
            {
                int x0 = (int)Math.Floor(x * sx), x1 = Math.Max(x0 + 1, Math.Min(frame.Width, (int)Math.Ceiling((x + 1) * sx)));
                double r = 0, g = 0, b = 0;
                var n = 0;
                for (var yy = Math.Min(y0, frame.Height - 1); yy < y1; yy++)
                {
                    var row = yy * frame.Stride;
                    for (var xx = Math.Min(x0, frame.Width - 1); xx < x1; xx++)
                    {
                        var o = row + xx * DecodedFrame.BytesPerPixel;
                        b += pixels[o];
                        g += pixels[o + 1];
                        r += pixels[o + 2];
                        n++;
                    }
                }
                var i = y * S + x;
                output[i] = (float)(r / n / 127.5 - 1);
                output[plane + i] = (float)(g / n / 127.5 - 1);
                output[2 * plane + i] = (float)(b / n / 127.5 - 1);
            }
        }
        return output;
    }

    public void Dispose()
    {
        _session?.Dispose();
        _gate.Dispose();
    }
}
