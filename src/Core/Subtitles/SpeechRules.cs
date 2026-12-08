using System.Collections.Immutable;
using System.Text.RegularExpressions;
using AiVideoEditor.Core.Audio;
using AiVideoEditor.Core.Common;

namespace AiVideoEditor.Core.Subtitles;

/// <summary>
/// D087 §3: what the model hears and what of it is kept. Whisper invents text where nobody speaks («Субтитры сделал …») and may repeat
/// a phrase for minutes, so it only gets the pieces where the speech detector hears a voice, each on its own, and its answer is
/// cleaned. Pure.
/// </summary>
public static partial class SpeechRules
{
    public const int SampleRate = 16_000;

    /// <summary>The detector's probability from which a window is speech — readier than the ducking's 0.55: a missed word is worse here.</summary>
    public const double Threshold = 0.4;

    /// <summary>Pieces closer than this are one chunk (the model's window is 30 s whatever the chunk's length)…</summary>
    private const long JoinGap = 3 * SampleRate;

    /// <summary>… up to this length; longer unbroken speech stays one chunk.</summary>
    private const long MaxJoined = 28 * SampleRate;

    private const long Margin = SampleRate / 4;

    /// <summary>A phrase the model itself doubts.</summary>
    public const double MinProbability = 0.35;

    /// <summary>A phrase longer than this, said slower than <see cref="SparseRate"/> letters a second, is the model's answer to a long
    /// noise (a waterfall) unless it is fairly sure.</summary>
    private const double SparseSeconds = 8;

    private const double SparseRate = 2.5;
    private const double MinSparse = 0.6;

    /// <summary>The longest a word is said, seconds: the model stretches one over the noise beside it.</summary>
    private const double MaxWord = 2;

    /// <summary>The seconds of sure voice the other language needs.</summary>
    private const double MinOtherLanguage = 2;

    /// <summary>The least time a letter takes, seconds (fast speech).</summary>
    private const double Letter = 0.06;

    public static IReadOnlyList<SpeechChunk> Chunks(SpeechActivity activity, long samples)
    {
        var chunks = new List<SpeechChunk>();
        var open = new List<(long Start, long End)>();
        void Close()
        {
            if (open.Count == 0) return;
            chunks.Add(new SpeechChunk(open[0].Start, open[^1].End, open.ToImmutableArray()));
            open.Clear();
        }
        foreach (var (start48, end48) in activity.Intervals(Threshold))
        {
            long start = Math.Max(0, start48 / 3 - Margin), end = Math.Min(samples, end48 / 3 + Margin);
            if (end <= start) continue;
            if (open.Count > 0 && start <= open[^1].End)
            {
                open[^1] = (open[^1].Start, end);
                continue;
            }
            if (open.Count > 0 && (start - open[^1].End > JoinGap || end - open[0].Start > MaxJoined)) Close();
            open.Add((start, end));
        }
        Close();
        return chunks;
    }

    /// <summary>D087 §10: the file's language (Whisper's code) by its pieces' votes, each worth its length: a second of noise sounds
    /// English to the model. Too little of the other language: <paramref name="fallback"/>.</summary>
    public static string Language(IReadOnlyList<(string? Code, double Probability, double Seconds)> votes, string fallback)
    {
        double Weight(string code) => votes.Where(v => v.Code == code).Sum(v => v.Probability * v.Seconds);
        var other = fallback == "ru" ? "en" : "ru";
        return Weight(other) >= MinOtherLanguage && Weight(other) > Weight(fallback) ? other : fallback;
    }

    /// <summary>The kept phrases of <paramref name="chunk"/>, in source time, inside the detected speech.</summary>
    public static IReadOnlyList<SpokenPhrase> Phrases(SpeechChunk chunk, IReadOnlyList<RecognizedPhrase> recognized)
    {
        var result = new List<SpokenPhrase>();
        string? last = null;
        var repeats = 0;
        foreach (var phrase in recognized)
        {
            var text = Spaces().Replace(phrase.Text, " ").Trim();
            if (phrase.Probability < MinProbability || !text.Any(char.IsLetterOrDigit) || Sound().IsMatch(text) || Invented().IsMatch(text)) continue;
            // A piece's only words «Спасибо.» are what the model says over noise, however sure of them (0.6–0.88): a real one is lost too.
            if (recognized.Count == 1 && Thanks().IsMatch(text)) continue;
            if (phrase.End - phrase.Start > SparseSeconds && text.Length < SparseRate * (phrase.End - phrase.Start) && phrase.Probability < MinSparse) continue;
            repeats = string.Equals(text, last, StringComparison.OrdinalIgnoreCase) ? repeats + 1 : 0;
            last = text;
            if (repeats >= 2) continue;   // said twice — possible; more is the model's loop

            var offset = chunk.Start / (double)SampleRate;
            double from = offset + phrase.Start, to = offset + Math.Max(phrase.End, phrase.Start);
            var heard = chunk.Speech.Where(s => s.Start / (double)SampleRate < to && s.End / (double)SampleRate > from).ToList();
            if (heard.Count == 0) continue;
            // The model starts a chunk's first phrase at the chunk's start, also when only a noise was there: the phrase belongs to the
            // last pieces that are long enough to say it.
            while (phrase.Start < 0.1 && heard.Count > 1 && heard[1].Start - heard[0].End > SampleRate &&
                   heard.Skip(1).Sum(s => Math.Min(to, s.End / (double)SampleRate) - s.Start / (double)SampleRate) >= text.Length * Letter)
                heard.RemoveAt(0);
            double start = Math.Max(from, heard[0].Start / (double)SampleRate), end = Math.Min(to, heard[^1].End / (double)SampleRate);
            if (end <= start) continue;
            result.Add(new SpokenPhrase(Shortened(Words(text, phrase, offset, start, end, moved: start - from > 0.5))));
        }
        return result;
    }

    /// <summary>The words with their times: the tokens' when they spell the text (a token may be half a letter), else by the words'
    /// lengths over the phrase.</summary>
    private static ImmutableArray<SpokenWord> Words(string text, RecognizedPhrase phrase, double offset, double start, double end, bool moved)
    {
        var words = text.Split(' ');
        var result = ImmutableArray.CreateBuilder<SpokenWord>(words.Length);
        if (!moved && Spaces().Replace(string.Concat(phrase.Tokens.Select(t => t.Text)), " ").Trim() == text)
        {
            var previous = start;
            var w = 0;
            var spelled = "";
            double? wordStart = null;
            foreach (var token in phrase.Tokens)
            {
                var piece = token.Text.Trim();
                if (piece.Length == 0) continue;
                wordStart ??= offset + token.Start;
                spelled += piece;
                if (w >= words.Length || spelled.Length < words[w].Length) continue;
                if (spelled != words[w]) break;   // a token over two words: by the lengths instead
                var from = Math.Clamp(wordStart.Value, previous, end);
                var to = Math.Clamp(offset + token.End, from, end);
                result.Add(Word(words[w++], from, to));
                (previous, spelled, wordStart) = (to, "", null);
            }
            if (w == words.Length) return result.MoveToImmutable();
            result.Clear();
        }
        double total = words.Sum(x => x.Length + 1), done = 0;
        foreach (var word in words)
        {
            var from = start + (end - start) * done / total;
            done += word.Length + 1;
            result.Add(Word(word, from, start + (end - start) * done / total));
        }
        return result.MoveToImmutable();
    }

    private static SpokenWord Word(string text, double from, double to) => new(text, MediaTime.FromSeconds(from), MediaTime.FromSeconds(to));

    /// <summary>No word longer than <see cref="MaxWord"/>: a phrase's first one sounds just before the next, another one after the
    /// word before it.</summary>
    private static ImmutableArray<SpokenWord> Shortened(ImmutableArray<SpokenWord> words)
    {
        var longest = MediaTime.FromSeconds(MaxWord);
        return [.. words.Select((w, i) => w.End - w.Start <= longest ? w
            : i == 0 && words.Length > 1 ? w with { Start = w.End - longest } : w with { End = w.Start + longest })];
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    /// <summary>A sound, not words: «*music*», «[смех]», «(аплодисменты)», «♪ …».</summary>
    [GeneratedRegex(@"^(\*.*\*|\[.*\]|\(.*\)|♪.*)[.!]?$")]
    private static partial Regex Sound();

    [GeneratedRegex(@"^\W*(спасибо|thank you)\W*$", RegexOptions.IgnoreCase)]
    private static partial Regex Thanks();

    /// <summary>The lines of the model's training subtitles it says over noise.</summary>
    [GeneratedRegex(@"dimatorzok|^субтитры\s+(сделал|создавал|подготов|делал)|редактор субтитров|корректор\s+\p{Lu}|^продолжение следует\W*$|^(всем\s+)?спасибо за просмотр\W*$|"
        + @"amara\.org|subtitles by|^thanks? (you )?for watching\W*$", RegexOptions.IgnoreCase)]
    private static partial Regex Invented();
}
