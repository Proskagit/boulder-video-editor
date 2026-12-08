using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using AiVideoEditor.Core.Localization;
using AiVideoEditor.Core.Subtitles;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AiVideoEditor.Vision.Speech;

/// <summary>D087 §3: runs <see cref="WhisperWorker"/> on the graphics card; what it did not finish — on the processor.</summary>
/// <param name="executable">The application's exe.</param>
public sealed class WhisperRecognizer(string modelPath, string executable, ILogger<WhisperRecognizer>? logger = null) : ISpeechRecognizer
{
    private readonly ILogger _logger = (ILogger?)logger ?? NullLogger.Instance;
    /// <summary>The longest pieces the language is told from.</summary>
    private const int LanguagePieces = 5;

    private bool _gpuFailed;

    public string ModelId => WhisperModel.Id;

    public async Task RecognizeAsync(string pcmPath, IReadOnlyList<SpeechChunk> chunks, SpeechLanguage language, SpeechLanguage fallback,
        IReadOnlyList<SpeechChunk> voice, Action<SpeechLanguage> found, Action<int, IReadOnlyList<RecognizedPhrase>> recognized, CancellationToken ct)
    {
        var left = chunks.Select((c, i) => new WhisperPiece(i, c.Start, c.End)).ToDictionary(p => p.Index);
        string? error = null;
        foreach (var gpu in _gpuFailed ? new[] { false } : new[] { true, false })
        {
            if (left.Count == 0) return;
            var job = new WhisperJob(modelPath, pcmPath, gpu, Code(language), Code(fallback), left.Values.OrderBy(p => p.Index).ToList(),
                voice.OrderByDescending(c => c.End - c.Start).Take(LanguagePieces).Select((c, i) => new WhisperPiece(i, c.Start, c.End)).ToList());
            error = await RunAsync(job, code =>
            {
                language = code == "en" ? SpeechLanguage.English : SpeechLanguage.Russian;   // the processor goes on in the same one
                found(language);
            }, (index, phrases) =>
            {
                if (left.Remove(index)) recognized(index, phrases);
            }, ct).ConfigureAwait(false);
            if (left.Count == 0) return;
            _logger.LogWarning("Subtitles: the speech worker ({Device}) stopped with {Left} pieces left: {Error}", gpu ? "GPU" : "CPU", left.Count, error);
            if (gpu) _gpuFailed = true;   // the processor for the rest of the session
        }
        throw new SpeechRecognitionException(string.Format(Messages.Speech_Failed, error));
    }

    /// <summary>Null when the worker finished, else why not.</summary>
    private async Task<string?> RunAsync(WhisperJob job, Action<string> found, Action<int, IReadOnlyList<RecognizedPhrase>> recognized, CancellationToken ct)
    {
        var utf8 = new UTF8Encoding(false);
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo(executable, WhisperWorker.Argument)
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
                StandardInputEncoding = utf8, StandardOutputEncoding = utf8, StandardErrorEncoding = utf8
            }
        };
        var log = new Queue<string>();
        process.ErrorDataReceived += (_, e) =>
        {
            if (string.IsNullOrWhiteSpace(e.Data)) return;
            lock (log)
            {
                log.Enqueue(e.Data);
                if (log.Count > 5) log.Dequeue();
            }
        };
        var started = false;
        try
        {
            started = process.Start();
            process.BeginErrorReadLine();
            try { process.PriorityClass = ProcessPriorityClass.BelowNormal; }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException) { }
            await process.StandardInput.WriteLineAsync(JsonSerializer.Serialize(job).AsMemory(), ct).ConfigureAwait(false);
            await process.StandardInput.FlushAsync(ct).ConfigureAwait(false);
            while (await process.StandardOutput.ReadLineAsync(ct).ConfigureAwait(false) is { } line)
            {
                if (!line.StartsWith('{') || JsonSerializer.Deserialize<WhisperAnswer>(line) is not { } answer) continue;
                if (answer.Error is { } failed) return failed;
                if (answer.Done) return null;
                if (answer.Language is { } code) found(code);
                else recognized(answer.Index, answer.Phrases ?? []);
            }
            await process.WaitForExitAsync(ct).ConfigureAwait(false);
            lock (log) return $"exit code {process.ExitCode}" + (log.Count > 0 ? ": " + string.Join(" | ", log) : "");
        }
        catch (Exception ex) when (ex is Win32Exception or IOException or JsonException)
        {
            return ex.Message;
        }
        finally
        {
            try
            {
                if (started && !process.HasExited)
                {
                    process.Kill();
                    process.WaitForExit(5000);   // the sound's temporary file is free again
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception) { }
        }
    }

    private static string Code(SpeechLanguage language) => language switch
    {
        SpeechLanguage.Russian => "ru",
        SpeechLanguage.English => "en",
        _ => "auto"
    };
}
