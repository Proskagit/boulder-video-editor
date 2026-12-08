using System.Collections.Immutable;
using AiVideoEditor.Core.Common;

namespace AiVideoEditor.Core.Subtitles;

/// <summary>D087: a spoken word with its source time (the file's time, as a clip's SourceIn).</summary>
public readonly record struct SpokenWord(string Text, MediaTime Start, MediaTime End);

/// <summary>D087: what the model heard as one phrase, word by word in time order.</summary>
public sealed record SpokenPhrase(ImmutableArray<SpokenWord> Words)
{
    public string Text => string.Join(' ', Words.Select(w => w.Text));
}

/// <summary>D087 Q5: the language of the speech — found by the model (Russian or English, one per file) or stated.</summary>
public enum SpeechLanguage
{
    Auto,
    Russian,
    English
}

/// <summary>A piece of a file given to the model: the speech <paramref name="Speech"/> found by the detector, with a margin, in 16 kHz
/// samples of the file.</summary>
public sealed record SpeechChunk(long Start, long End, ImmutableArray<(long Start, long End)> Speech);

/// <summary>A token of a recognised phrase (seconds from the chunk's start).</summary>
public readonly record struct RecognizedToken(string Text, double Start, double End);

/// <summary>A phrase as the model gave it (seconds from the chunk's start).</summary>
public sealed record RecognizedPhrase(double Start, double End, string Text, double Probability, IReadOnlyList<RecognizedToken> Tokens);

/// <summary>D087 §3: the speech model itself — recognises chunks of a raw 16 kHz mono float file.</summary>
public interface ISpeechRecognizer
{
    /// <summary>The model's identity (part of the cache key).</summary>
    string ModelId { get; }

    /// <summary><paramref name="recognized"/> gets each chunk's index and phrases as they are done.</summary>
    /// <param name="voice">The whole file's speech: <see cref="SpeechLanguage.Auto"/> is told from it, so it is one for the file.</param>
    /// <param name="found">Gets the language before the first phrases.</param>
    Task RecognizeAsync(string pcmPath, IReadOnlyList<SpeechChunk> chunks, SpeechLanguage language, SpeechLanguage fallback,
        IReadOnlyList<SpeechChunk> voice, Action<SpeechLanguage> found, Action<int, IReadOnlyList<RecognizedPhrase>> recognized, CancellationToken ct);
}

/// <summary>D087 §2: the model's file — downloaded once, on the user's consent.</summary>
public interface ISpeechModelStore
{
    bool IsInstalled { get; }

    long Bytes { get; }

    /// <summary>Downloads (continuing a broken download) and checks the file; throws <see cref="SpeechRecognitionException"/>.</summary>
    Task DownloadAsync(IProgress<double>? progress, CancellationToken ct);
}

/// <summary>D087: the speech of a file's parts, cached between sessions.</summary>
public interface ISpeechTranscriber
{
    /// <summary>Null when the speech detector is ready, else what to tell the user.</summary>
    Task<string?> CheckAsync(CancellationToken ct);

    Task<IReadOnlyList<SpokenPhrase>> TranscribeAsync(SpeechRequest request, IProgress<double>? progress, CancellationToken ct);
}

/// <param name="Ranges">The source ranges whose speech is needed; speech elsewhere in the file is not recognised.</param>
/// <param name="Fallback">The language taken when <see cref="SpeechLanguage.Auto"/> can't tell.</param>
public sealed record SpeechRequest(string FilePath, MediaTime StartTime, MediaTime Duration, IReadOnlyList<(MediaTime From, MediaTime To)> Ranges,
    SpeechLanguage Language, SpeechLanguage Fallback);

/// <summary>A failure with a message for the user.</summary>
public sealed class SpeechRecognitionException(string message, Exception? inner = null) : Exception(message, inner);
