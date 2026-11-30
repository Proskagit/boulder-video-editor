using System.Collections.Immutable;
using AiVideoEditor.Core.Common;

namespace AiVideoEditor.Core.Highlights;

/// <summary>
/// D082 §3: what the moments of one video file are found from, one value per second of the file (second <c>i</c> = source time
/// <c>[i, i + 1)</c> s): the people on its key frames (how many, the tallest one's share of the frame's height; a second without a key
/// frame takes its nearest neighbour's values) and its sound (the loudest 0.25-s window's level in dB, the mean spectral flux up to
/// 8 kHz). Derived from the video, cached between sessions, never in the project.
/// <para>D082 amendment 1: <see cref="Climbing"/> — 1 where someone climbs in the centre of the frame (a person whose box's centre lies
/// in the frame's middle half, at least <see cref="HighlightAnalyzer.MinHeight"/> tall, not standing at the frame's bottom edge) — the
/// gym's moments.</para>
/// </summary>
public sealed record HighlightFeatures(
    MediaTime Duration,
    ImmutableArray<byte> People,
    ImmutableArray<float> PersonHeight,
    ImmutableArray<float> LoudnessDb,
    ImmutableArray<float> Flux,
    string ModelId,
    ImmutableArray<byte> Climbing)
{
    /// <summary>The analysis's version — part of the cache key; raised whenever the features change meaning.</summary>
    public const int AnalysisVersion = 2;

    /// <summary>The seconds of the file (the arrays' length).</summary>
    public int Seconds => People.Length;

    /// <summary>The number of whole or partial seconds of a file of <paramref name="duration"/> (at least one).</summary>
    public static int SecondsOf(MediaTime duration) =>
        Math.Max(1, (int)Math.Ceiling(Math.Max(0, duration.Ticks) / (double)TimeSpan.TicksPerSecond));

    /// <summary>The arrays all have <see cref="Seconds"/> values.</summary>
    public bool IsConsistent =>
        People.Length > 0 && PersonHeight.Length == People.Length && LoudnessDb.Length == People.Length && Flux.Length == People.Length &&
        !Climbing.IsDefault && Climbing.Length == People.Length;
}
