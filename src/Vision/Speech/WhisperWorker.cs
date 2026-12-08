using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using AiVideoEditor.Core.Subtitles;
using Microsoft.Win32.SafeHandles;
using Whisper.net;
using Whisper.net.LibraryLoader;

namespace AiVideoEditor.Vision.Speech;

/// <summary>The worker's job: one JSON line on its standard input. Languages are Whisper's codes; <c>auto</c>: found from
/// <paramref name="Voice"/>.</summary>
public sealed record WhisperJob(string ModelPath, string PcmPath, bool Gpu, string Language, string Fallback, IReadOnlyList<WhisperPiece> Pieces,
    IReadOnlyList<WhisperPiece> Voice);

public sealed record WhisperPiece(int Index, long Start, long End);

/// <summary>A JSON line of the worker's standard output: the language, a recognised piece, or <see cref="Done"/> at the end.</summary>
public sealed record WhisperAnswer(int Index, IReadOnlyList<RecognizedPhrase>? Phrases, bool Done = false, string? Error = null,
    string? Language = null);

/// <summary>
/// D087 §3: whisper.cpp in a process of its own — the application's exe started with <see cref="Argument"/>. A failure inside the native
/// library (a graphics card out of memory) ends that process, never the editor; its memory goes with it. It ends when the editor does
/// (its standard input closes).
/// </summary>
public static class WhisperWorker
{
    public const string Argument = "--speech-worker";

    public static async Task<int> RunAsync()
    {
        using var input = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false));
        await using var output = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true };
        void Answer(WhisperAnswer answer) => output.WriteLine(JsonSerializer.Serialize(answer));
        if (await input.ReadLineAsync().ConfigureAwait(false) is not { } line || JsonSerializer.Deserialize<WhisperJob>(line) is not { } job) return 2;
        _ = Task.Run(async () =>
        {
            while (await input.ReadLineAsync().ConfigureAwait(false) is not null) { }
            Environment.Exit(3);   // the editor is gone, or gave up
        });
        try
        {
            RuntimeOptions.RuntimeLibraryOrder = job.Gpu ? [RuntimeLibrary.Vulkan] : [RuntimeLibrary.Cpu];
            using var factory = WhisperFactory.FromPath(job.ModelPath, new WhisperFactoryOptions { UseGpu = job.Gpu, UseFlashAttention = true });
            using var pcm = File.OpenHandle(job.PcmPath);
            var language = job.Language == "auto" ? FindLanguage(factory, pcm, job) : job.Language;
            Answer(new WhisperAnswer(-1, null, Language: language));
            // No text carried from window to window: that is how one phrase is repeated for minutes.
            await using var processor = Builder(factory).WithLanguage(language).WithNoContext().WithMaxLastTextTokens(0)
                .WithTokenTimestamps().WithProbabilities().Build();
            foreach (var piece in job.Pieces)
            {
                var phrases = new List<RecognizedPhrase>();
                await foreach (var s in processor.ProcessAsync(Read(pcm, piece)).ConfigureAwait(false))
                    phrases.Add(new RecognizedPhrase(s.Start.TotalSeconds, s.End.TotalSeconds, s.Text, s.Probability,
                        s.Tokens.Where(t => t.Text is { } text && !text.StartsWith("[_", StringComparison.Ordinal))
                            .Select(t => new RecognizedToken(t.Text!, t.Start / 100.0, t.End / 100.0)).ToList()));
                Answer(new WhisperAnswer(piece.Index, phrases));
            }
            Answer(new WhisperAnswer(-1, null, Done: true));
            return 0;
        }
        catch (Exception ex)
        {
            Answer(new WhisperAnswer(-1, null, Error: ex.Message));
            return 1;
        }
    }

    private static WhisperProcessorBuilder Builder(WhisperFactory factory) =>
        factory.CreateBuilder().WithThreads(Math.Clamp(Environment.ProcessorCount / 2, 2, 12));

    /// <summary>Russian or English by the pieces' votes.</summary>
    private static string FindLanguage(WhisperFactory factory, SafeFileHandle pcm, WhisperJob job)
    {
        using var processor = Builder(factory).WithLanguageDetection().Build();
        return SpeechRules.Language(job.Voice.Select(piece =>
        {
            var (language, probability) = processor.DetectLanguageWithProbability(Read(pcm, piece));
            return (language, (double)probability, (piece.End - piece.Start) / (double)SpeechRules.SampleRate);
        }).ToList(), job.Fallback);
    }

    /// <summary>The piece's samples, at least a second long (the model refuses less).</summary>
    private static float[] Read(SafeFileHandle pcm, WhisperPiece piece)
    {
        var samples = new float[Math.Max(piece.End - piece.Start, SpeechRules.SampleRate * 11 / 10)];
        var bytes = MemoryMarshal.AsBytes(samples.AsSpan(0, (int)(piece.End - piece.Start)));
        var done = 0;
        while (done < bytes.Length && RandomAccess.Read(pcm, bytes[done..], piece.Start * sizeof(float) + done) is > 0 and var read) done += read;
        return samples;
    }
}
