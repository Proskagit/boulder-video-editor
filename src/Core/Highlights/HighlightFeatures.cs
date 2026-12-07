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
/// <para>D086: <see cref="Motion"/> — how much the picture changes, per second of the file: the mean difference of the luma of
/// consecutive key frames (a <see cref="FrameActivity.ThumbLongSide"/>-px thumbnail, 0 … 1 of full scale) per second between them;
/// a cut or a fast pan is high, a still landscape low. The music suggestions' energy; the moments' scoring does not use it.</para>
/// <para>D086 amendment 1: <see cref="Scenes"/> — what the picture shows, per second (the scene model on the first key frame of each
/// second): the music suggestions' energy and genres. The hand-held motion turned out to measure the shake (D086 §6).</para>
/// </summary>
public sealed record HighlightFeatures(
    MediaTime Duration,
    ImmutableArray<byte> People,
    ImmutableArray<float> PersonHeight,
    ImmutableArray<float> LoudnessDb,
    ImmutableArray<float> Flux,
    string ModelId,
    ImmutableArray<byte> Climbing,
    ImmutableArray<float> Motion = default,
    ImmutableArray<float> Scenes = default)
{
    /// <summary>D086 amendment 1: the scenes' probabilities per second (<see cref="Music.SceneCatalog"/>, second after second,
    /// <see cref="SceneCount"/> values each), or none without the scene model.</summary>
    public int SceneCount => Scenes.IsDefaultOrEmpty || Seconds == 0 ? 0 : Scenes.Length / Seconds;

    /// <summary>The scenes' probabilities of second <paramref name="second"/> (empty without them).</summary>
    public ReadOnlySpan<float> SceneAt(int second) =>
        SceneCount == 0 || second < 0 || second >= Seconds ? ReadOnlySpan<float>.Empty : Scenes.AsSpan().Slice(second * SceneCount, SceneCount);

    /// <summary>The analysis's version — part of the cache key; raised whenever the features change meaning.</summary>
    public const int AnalysisVersion = 4;

    /// <summary>The seconds of the file (the arrays' length).</summary>
    public int Seconds => People.Length;

    /// <summary>The number of whole or partial seconds of a file of <paramref name="duration"/> (at least one).</summary>
    public static int SecondsOf(MediaTime duration) =>
        Math.Max(1, (int)Math.Ceiling(Math.Max(0, duration.Ticks) / (double)TimeSpan.TicksPerSecond));

    /// <summary>The arrays all have <see cref="Seconds"/> values (<see cref="Motion"/> may be missing: read as still).</summary>
    public bool IsConsistent =>
        People.Length > 0 && PersonHeight.Length == People.Length && LoudnessDb.Length == People.Length && Flux.Length == People.Length &&
        !Climbing.IsDefault && Climbing.Length == People.Length && (Motion.IsDefault || Motion.Length == People.Length) &&
        (Scenes.IsDefaultOrEmpty || Scenes.Length % People.Length == 0);
}
