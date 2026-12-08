using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AiVideoEditor.Core.Audio;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Playback;
using AiVideoEditor.Core.Subtitles;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AiVideoEditor.Media.Audio;

/// <summary>
/// D087 §3: a file's speech. Its sound is decoded once to 16 kHz mono (a temporary file) while the speech detector listens; the
/// detected pieces (<see cref="SpeechRules.Chunks"/>) that touch the asked ranges go to the model. The pieces and what was heard in them
/// are kept in the application's cache by the file's content, so another cut of the same file recognises only what is new.
/// </summary>
public sealed class SpeechTranscriber(IAudioDecoder decoder, ISpeechModel detector, ISpeechRecognizer recognizer, string cacheFolder,
    Func<string, string?> fingerprint, ILogger<SpeechTranscriber>? logger = null) : ISpeechTranscriber
{
    /// <summary>Changes whenever the same file would give other pieces or raw phrases.</summary>
    public const int Version = 3;

    private readonly ILogger _logger = (ILogger?)logger ?? NullLogger.Instance;

    internal sealed record Entry(string Key, List<Piece> Pieces)
    {
        /// <summary>The file's language once it was found.</summary>
        public SpeechLanguage? Language { get; set; }
    }

    internal sealed record Piece(long Start, long End, long[] Speech)
    {
        public IReadOnlyList<RecognizedPhrase>? Phrases { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        public SpeechChunk Chunk => new(Start, End, [.. Enumerable.Range(0, Speech.Length / 2).Select(i => (Speech[2 * i], Speech[2 * i + 1]))]);
    }

    public Task<string?> CheckAsync(CancellationToken ct) => detector.CheckAsync(ct);

    public async Task<IReadOnlyList<SpokenPhrase>> TranscribeAsync(SpeechRequest request, IProgress<double>? progress, CancellationToken ct)
    {
        var key = fingerprint(request.FilePath) is { } content
            ? string.Join('|', $"speech-v{Version}", recognizer.ModelId, request.Language, request.Fallback, content, request.StartTime.Ticks) : null;
        var entry = key is null ? null : Load(key);
        List<Piece> Needed(Entry e) => e.Pieces.Where(p => request.Ranges.Any(r =>
            p.Start < r.To.TotalSeconds * SpeechRules.SampleRate && p.End > r.From.TotalSeconds * SpeechRules.SampleRate)).ToList();

        if (entry is null || Needed(entry).Any(p => p.Phrases is null))
        {
            if (await detector.CheckAsync(ct).ConfigureAwait(false) is { } unavailable) throw new SpeechRecognitionException(unavailable);
            SweepTemporary();
            var pcm = Path.Combine(Path.GetTempPath(), $"bve-speech-{Guid.NewGuid():N}.pcm");
            try
            {
                var found = await DecodeAsync(request, pcm, new Share(progress, 0, 0.2), ct).ConfigureAwait(false);
                entry ??= new Entry(key ?? "", found.Select(c => new Piece(c.Start, c.End, c.Speech.SelectMany(s => new[] { s.Start, s.End }).ToArray())).ToList());
                var missing = Needed(entry).Where(p => p.Phrases is null).ToList();
                var done = 0;
                try
                {
                    if (missing.Count > 0)
                        await recognizer.RecognizeAsync(pcm, missing.Select(p => p.Chunk).ToList(), entry.Language ?? request.Language, request.Fallback,
                            entry.Pieces.Select(p => p.Chunk).ToList(), found => entry.Language = found, (i, phrases) =>
                        {
                            missing[i].Phrases = phrases;
                            progress?.Report(0.2 + 0.8 * ++done / missing.Count);
                        }, ct).ConfigureAwait(false);
                }
                finally
                {
                    if (key is not null) Save(entry);   // what was heard before a cancel is kept too
                }
            }
            finally
            {
                TryDelete(pcm);
            }
        }
        progress?.Report(1);
        return Needed(entry).SelectMany(p => SpeechRules.Phrases(p.Chunk, p.Phrases ?? [])).ToList();
    }

    private async Task<IReadOnlyList<SpeechChunk>> DecodeAsync(SpeechRequest request, string pcm, IProgress<double> progress, CancellationToken ct)
    {
        await using var stream = await decoder.OpenAsync(new AudioDecodeRequest
        {
            FilePath = request.FilePath, StartTime = request.StartTime, SourcePosition = MediaTime.Zero, Speed = ClipSpeed.Normal, StrictEnd = true,
            Background = true
        }, ct).ConfigureAwait(false);
        await using var output = new FileStream(pcm, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1 << 16);
        using var model = new FreshDetector(detector);
        var filter = new Downsampler();
        var window = new float[detector.WindowSamples];
        var filled = 0;
        var probabilities = new List<float>();
        long samples = 0;
        var block = new List<float>(8192);

        void Take(float mono)
        {
            if (!filter.Push(mono, out var sample)) return;
            samples++;
            block.Add(sample);
            window[filled++] = sample;
            if (filled < window.Length) return;
            filled = 0;
            probabilities.Add(model.Process(window));
        }
        void Flush()
        {
            output.Write(MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(block)));
            block.Clear();
        }

        for (var i = stream.FirstSampleIndex; i > 0; i--)   // a sound starting after the picture
        {
            Take(0);
            if (block.Count >= 8192) Flush();
        }
        var skip = Math.Max(0, -stream.FirstSampleIndex);
        var buffer = new float[16_384 * AudioFormat.Channels];
        var expected = Math.Max(1, request.Duration.TotalSeconds * SpeechRules.SampleRate);
        while (await stream.ReadAsync(buffer, ct).ConfigureAwait(false) is > 0 and var read)
        {
            for (var i = 0; i < read; i += AudioFormat.Channels)
            {
                if (skip > 0) skip--;
                else Take(0.5f * (buffer[i] + buffer[i + 1]));
            }
            Flush();
            progress.Report(Math.Min(1, samples / expected));
        }
        Flush();
        if (filled > 0)
        {
            Array.Clear(window, filled, window.Length - filled);
            probabilities.Add(model.Process(window));
        }
        return SpeechRules.Chunks(new SpeechActivity(probabilities.ToArray()), samples);
    }

    /// <summary>48 → 16 kHz with a low-pass (63 taps, 7.2 kHz), so the hiss above does not fold into the voice.</summary>
    internal sealed class Downsampler
    {
        private static readonly float[] Taps = MakeTaps();
        private readonly float[] _history = new float[Taps.Length];
        private int _at;
        private int _phase;

        private static float[] MakeTaps()
        {
            const int count = 63;
            const double cutoff = 7200.0 / AudioFormat.SampleRate;
            var taps = new double[count];
            for (var i = 0; i < count; i++)
            {
                var x = i - (count - 1) / 2;
                var sinc = x == 0 ? 2 * cutoff : Math.Sin(2 * Math.PI * cutoff * x) / (Math.PI * x);
                taps[i] = sinc * (0.54 - 0.46 * Math.Cos(2 * Math.PI * i / (count - 1)));
            }
            var sum = taps.Sum();
            return taps.Select(t => (float)(t / sum)).ToArray();
        }

        public bool Push(float value, out float sample)
        {
            _history[_at] = value;
            _at = (_at + 1) % _history.Length;
            sample = 0;
            if (++_phase < 3) return false;
            _phase = 0;
            for (var i = 0; i < Taps.Length; i++) sample += Taps[i] * _history[(_at + i) % _history.Length];
            return true;
        }
    }

    private sealed class Share(IProgress<double>? target, double from, double to) : IProgress<double>
    {
        public void Report(double value) => target?.Report(from + (to - from) * value);
    }

    private string PathOf(string key) =>
        Path.Combine(cacheFolder, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key))).ToLowerInvariant() + ".json");

    private Entry? Load(string key)
    {
        try
        {
            var path = PathOf(key);
            return File.Exists(path) && JsonSerializer.Deserialize<Entry>(File.ReadAllText(path)) is { Pieces: not null } entry && entry.Key == key ? entry : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _logger.LogWarning(ex, "Subtitles: a cached speech is not readable; recognised again.");
            return null;
        }
    }

    private void Save(Entry entry)
    {
        var temp = PathOf(entry.Key) + $".{Guid.NewGuid():N}.tmp";
        try
        {
            Directory.CreateDirectory(cacheFolder);
            File.WriteAllText(temp, JsonSerializer.Serialize(entry));
            File.Move(temp, PathOf(entry.Key), overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Subtitles: the speech was not cached.");
            TryDelete(temp);
        }
    }

    /// <summary>The sounds left by an editor closed during a recognition (a day old: never one in use).</summary>
    private void SweepTemporary()
    {
        try
        {
            foreach (var file in Directory.EnumerateFiles(Path.GetTempPath(), "bve-speech-*.pcm"))
                if (File.GetLastWriteTimeUtc(file) < DateTime.UtcNow.AddDays(-1)) TryDelete(file);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { _logger.LogWarning(ex, "Subtitles: the old sounds were not removed."); }
    }

    private void TryDelete(string path)
    {
        try { File.Delete(path); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { _logger.LogWarning(ex, "Subtitles: cannot delete {File}.", path); }
    }
}
