using System.Collections.Immutable;
using System.Text.Json;
using AiVideoEditor.Core.Playback;

namespace AiVideoEditor.Core.Music;

/// <summary>D086 amendment 1: one scene the picture can show — its prompt, energy 1–5, the Jamendo tags it asks for and its short names.</summary>
public sealed record Scene(string Prompt, int Energy, ImmutableArray<string> Tags, string NameRu, string NameEn)
{
    /// <summary>The short name in the interface's language.</summary>
    public string Name => System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru" ? NameRu : NameEn;
}

/// <summary>
/// D086 amendment 1: the scenes of «scene-v1» (<c>scenes-v1.json</c>, made by <c>tools/scene-models/make_scene_table.py</c>): the text
/// side of SigLIP 2 base computed once (the application has no tokenizer) — each scene's normalized embedding and the model's logit
/// scale. A picture's embedding gives the scenes' probabilities (a softmax over the scenes); their mean energy is the picture's.
/// Measured on «Сочи» (D086 §6): the dogs, the sea, the cafe, the road, the running named right; the energy 1.0–4.2.
/// </summary>
public sealed class SceneCatalog
{
    private readonly float[][] _embeddings;

    private SceneCatalog(string id, double logitScale, ImmutableArray<Scene> scenes, float[][] embeddings)
    {
        Id = id;
        LogitScale = logitScale;
        Scenes = scenes;
        _embeddings = embeddings;
    }

    /// <summary>The table's id (part of the analysis's cache key).</summary>
    public string Id { get; }

    public double LogitScale { get; }

    public ImmutableArray<Scene> Scenes { get; }

    public int Count => Scenes.Length;

    /// <summary>The embedding's length (768 for SigLIP 2 base).</summary>
    public int Dimensions => _embeddings[0].Length;

    /// <summary>The application's table (embedded in Core).</summary>
    public static SceneCatalog Default { get; } = Load();

    private static SceneCatalog Load()
    {
        using var stream = typeof(SceneCatalog).Assembly.GetManifestResourceStream("AiVideoEditor.Core.Music.scenes-v1.json")
                           ?? throw new InvalidOperationException("The scene table scenes-v1.json is not embedded.");
        return Parse(stream);
    }

    /// <summary>Reads a table (tested).</summary>
    public static SceneCatalog Parse(Stream json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var scenes = ImmutableArray.CreateBuilder<Scene>();
        var embeddings = new List<float[]>();
        foreach (var s in root.GetProperty("scenes").EnumerateArray())
        {
            scenes.Add(new Scene(s.GetProperty("prompt").GetString()!, s.GetProperty("energy").GetInt32(),
                [.. s.GetProperty("tags").EnumerateArray().Select(t => t.GetString()!)],
                s.GetProperty("ru").GetString()!, s.GetProperty("en").GetString()!));
            embeddings.Add([.. s.GetProperty("embedding").EnumerateArray().Select(v => v.GetSingle())]);
        }
        if (scenes.Count == 0 || embeddings.Any(e => e.Length != embeddings[0].Length))
            throw new InvalidDataException("The scene table is empty or its embeddings differ in length.");
        return new SceneCatalog(root.GetProperty("id").GetString()!, root.GetProperty("logitScale").GetDouble(), scenes.ToImmutable(),
            [.. embeddings]);
    }

    /// <summary>The scenes' probabilities of a picture's normalized embedding (they sum to 1).</summary>
    public float[] Probabilities(ReadOnlySpan<float> embedding)
    {
        if (embedding.Length != Dimensions) throw new ArgumentException($"An embedding of {Dimensions} values expected.", nameof(embedding));
        var logits = new double[Count];
        var max = double.NegativeInfinity;
        for (var i = 0; i < Count; i++)
        {
            double dot = 0;
            var e = _embeddings[i];
            for (var k = 0; k < e.Length; k++) dot += e[k] * embedding[k];
            logits[i] = dot * LogitScale;
            max = Math.Max(max, logits[i]);
        }
        double sum = 0;
        for (var i = 0; i < Count; i++) sum += logits[i] = Math.Exp(logits[i] - max);
        var p = new float[Count];
        for (var i = 0; i < Count; i++) p[i] = (float)(logits[i] / sum);
        return p;
    }

    /// <summary>The mean energy (1 … 5) of scene probabilities.</summary>
    public double EnergyOf(ReadOnlySpan<float> probabilities)
    {
        double e = 0, sum = 0;
        for (var i = 0; i < Math.Min(Count, probabilities.Length); i++)
        {
            e += probabilities[i] * Scenes[i].Energy;
            sum += probabilities[i];
        }
        return sum > 0 ? e / sum : 3;
    }
}

/// <summary>
/// D086 amendment 1: the scene model «scene-v1» — SigLIP 2 base's vision tower (Google, Apache-2.0) in ONNX: a picture → its normalized
/// embedding, compared with <see cref="SceneCatalog"/>. Local, pinned, never downloaded by the application.
/// </summary>
public interface ISceneVision
{
    /// <summary>The model's id (part of the analysis's cache key).</summary>
    string ModelId { get; }

    /// <summary>Checks and loads the model once; null when ready, else why not (not installed, damaged…).</summary>
    Task<string?> CheckAsync(CancellationToken cancellationToken);

    /// <summary>The normalized embedding of <paramref name="frame"/> (stretched to the model's square input). After a successful
    /// <see cref="CheckAsync"/> only.</summary>
    float[] Embed(DecodedFrame frame);
}
