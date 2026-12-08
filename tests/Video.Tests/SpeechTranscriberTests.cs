using AiVideoEditor.Core.Audio;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Subtitles;
using AiVideoEditor.Media.Audio;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AiVideoEditor.Video.Tests;

/// <summary>D087 §3 with the real FFmpeg: only the needed speech goes to the model, what was recognised is kept — after a cancel too —
/// and the temporary sound is deleted.</summary>
[Collection(MediaCollection.Name)]
public sealed class SpeechTranscriberTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "aive-speech-tests", Guid.NewGuid().ToString("N"));
    private readonly Recognizer _recognizer = new();

    public SpeechTranscriberTests(TestMedia media)
    {
        _ = media;
        Directory.CreateDirectory(_dir);
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch (IOException) { }
    }

    /// <summary>Says «Слово» over every piece; remembers the pieces, the loudness it got and the sound's file.</summary>
    private sealed class Recognizer : ISpeechRecognizer
    {
        public List<SpeechChunk> Asked { get; } = new();
        public List<double> Peaks { get; } = new();
        public List<(SpeechLanguage Language, int Voice)> Languages { get; } = new();
        public string? Pcm { get; private set; }
        public Action<int>? Before { get; set; }
        public string ModelId => "test";

        public Task RecognizeAsync(string pcmPath, IReadOnlyList<SpeechChunk> chunks, SpeechLanguage language, SpeechLanguage fallback,
            IReadOnlyList<SpeechChunk> voice, Action<SpeechLanguage> found, Action<int, IReadOnlyList<RecognizedPhrase>> recognized, CancellationToken ct)
        {
            Languages.Add((language, voice.Count));
            found(SpeechLanguage.English);
            Pcm = pcmPath;
            var samples = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, float>(File.ReadAllBytes(pcmPath)).ToArray();
            for (var i = 0; i < chunks.Count; i++)
            {
                Before?.Invoke(i);
                ct.ThrowIfCancellationRequested();
                Asked.Add(chunks[i]);
                Peaks.Add(samples[(int)chunks[i].Start..(int)chunks[i].End].Max());
                recognized(i, [new RecognizedPhrase(0, (chunks[i].End - chunks[i].Start) / 16000.0, "Слово", 0.9, [])]);
            }
            return Task.CompletedTask;
        }
    }

    private sealed class Loud : ISpeechModel, ISpeechModelStream
    {
        public int WindowSamples => 512;
        public Task<string?> CheckAsync(CancellationToken ct) => Task.FromResult<string?>(null);
        public ISpeechModelStream Open() => this;
        public float Process(ReadOnlySpan<float> window16k)
        {
            var peak = 0f;
            foreach (var v in window16k) peak = Math.Max(peak, Math.Abs(v));
            return peak > 0.2f ? 0.95f : 0.01f;
        }
        public void Dispose() { }
    }

    /// <summary>Hears only for its first 6 s, as the real detector's memory fades in a long noise.</summary>
    internal sealed class Fading : ISpeechModel
    {
        public int WindowSamples => 512;
        public Task<string?> CheckAsync(CancellationToken ct) => Task.FromResult<string?>(null);
        public ISpeechModelStream Open() => new Stream();

        private sealed class Stream : ISpeechModelStream
        {
            private int _windows;
            public float Process(ReadOnlySpan<float> window16k) => ++_windows * 512 <= 6 * 16000 ? 0.9f : 0.1f;
            public void Dispose() { }
        }
    }

    [Fact]
    public void The_detector_never_listens_long_enough_to_fade()
    {
        using var detector = new FreshDetector(new Fading());

        Assert.All(Enumerable.Range(0, 120 * 16000 / 512), _ => Assert.Equal(0.9f, detector.Process(new float[512])));
    }

    /// <summary>30 s: a 440 Hz tone at 5–7 s and at 20–22 s, silence elsewhere.</summary>
    private string Sound()
    {
        var path = Path.Combine(_dir, "a.wav");
        TestMedia.Run(FfmpegTools.Ffmpeg!, ["-hide_banner", "-loglevel", "error", "-y", "-f", "lavfi", "-i",
            "aevalsrc=exprs='0.5*sin(2*PI*440*t)*(between(t\\,5\\,7)+between(t\\,20\\,22))':s=48000:d=30", "-ac", "2", path]);
        return path;
    }

    private Task<IReadOnlyList<SpokenPhrase>> Run(string file, double from, double to, CancellationToken ct = default) =>
        new SpeechTranscriber(new FfmpegAudioDecoder(FfmpegTools.FfmpegLocator, NullLogger<FfmpegAudioDecoder>.Instance), new Loud(), _recognizer,
            Path.Combine(_dir, "cache"), _ => "content").TranscribeAsync(new SpeechRequest(file, MediaTime.Zero, MediaTime.FromSeconds(30),
                [(MediaTime.FromSeconds(from), MediaTime.FromSeconds(to))], SpeechLanguage.Auto, SpeechLanguage.Russian), null, ct);

    [FfmpegFact]
    public async Task Only_the_needed_speech_is_recognised_and_never_twice()
    {
        var file = Sound();

        var first = await Run(file, 0, 10);
        Assert.InRange(Assert.Single(first).Words[0].Start.TotalSeconds, 4.3, 5.1);
        Assert.Single(_recognizer.Asked);
        Assert.InRange(_recognizer.Peaks[0], 0.34, 0.37);   // 0.5 as FFmpeg spreads mono over two channels (− 3 dB); the 16 kHz conversion keeps it
        Assert.False(File.Exists(_recognizer.Pcm));

        Assert.Equal(2, (await Run(file, 0, 30)).Count);
        Assert.Equal(2, _recognizer.Asked.Count);            // only the second piece was new
        Assert.Equal(2, (await Run(file, 0, 30)).Count);
        Assert.Equal(2, _recognizer.Asked.Count);
        // The language is told from the whole file once, then kept.
        Assert.Equal([(SpeechLanguage.Auto, 2), (SpeechLanguage.English, 2)], _recognizer.Languages);
    }

    [FfmpegFact]
    public async Task A_sound_starting_after_the_picture_keeps_its_time()
    {
        var file = Path.Combine(_dir, "late.mkv");
        TestMedia.Run(FfmpegTools.Ffmpeg!, ["-hide_banner", "-loglevel", "error", "-y", "-f", "lavfi", "-i", "color=s=64x64:r=25:d=30",
            "-itsoffset", "3", "-i", Sound(), "-c:v", "mpeg4", "-c:a", "pcm_s16le", file]);

        Assert.InRange(Assert.Single(await Run(file, 0, 15)).Words[0].Start.TotalSeconds, 7.3, 8.1);   // 5 s of the sound
    }

    [FfmpegFact]
    public async Task What_was_recognised_before_a_cancel_is_kept()
    {
        var file = Sound();
        using var cancel = new CancellationTokenSource();
        _recognizer.Before = i =>
        {
            if (i == 1) cancel.Cancel();
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Run(file, 0, 30, cancel.Token));
        Assert.False(File.Exists(_recognizer.Pcm));
        _recognizer.Before = null;
        Assert.Equal(2, (await Run(file, 0, 30)).Count);
        Assert.Equal(2, _recognizer.Asked.Count);
    }
}
