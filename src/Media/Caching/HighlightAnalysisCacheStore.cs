using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Highlights;
using AiVideoEditor.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace AiVideoEditor.Media.Caching;

/// <summary>
/// D082 §3: the moments' features kept between sessions — the rules of <see cref="AudioAnalysisCacheStore"/>'s speech files: one file
/// per key in a folder of the application's cache (<c>%LOCALAPPDATA%\BoulderVideoEditor\cache\highlights</c>, never the project); the
/// file name is the SHA-256 of the key (the file's content fingerprint, the model, the analysis's version); the file repeats its key
/// and ends with the SHA-256 of its content (a damaged one is deleted and analysed again); written atomically; above the size limit
/// the least recently used files are removed; any failure is logged and treated as "not cached".
/// </summary>
public sealed class HighlightAnalysisCacheStore : IHighlightAnalysisCache
{
    public const string Extension = ".hl";

    /// <summary>About 13 bytes a second of video: thousands of hours.</summary>
    public const long DefaultMaxBytes = 64L * 1024 * 1024;

    private static readonly byte[] Magic = "AIVEHLF3"u8.ToArray();   // D086 amendment 1: + the scenes

    private readonly string _folder;
    private readonly ILogger<HighlightAnalysisCacheStore> _logger;
    private readonly long _maxBytes;
    private readonly CameraMotionCacheStore _fingerprints;

    public HighlightAnalysisCacheStore(string folder, ILogger<HighlightAnalysisCacheStore> logger, long maxBytes = DefaultMaxBytes)
    {
        _folder = Path.GetFullPath(folder);
        _logger = logger;
        _maxBytes = maxBytes;
        _fingerprints = new CameraMotionCacheStore(folder, Microsoft.Extensions.Logging.Abstractions.NullLogger<CameraMotionCacheStore>.Instance);
    }

    public string Folder => _folder;

    public string? Fingerprint(string filePath) => _fingerprints.Fingerprint(filePath);

    public HighlightFeatures? TryLoad(string key)
    {
        var path = PathOf(key);
        try
        {
            if (!File.Exists(path)) return null;
            var value = Decode(File.ReadAllBytes(path), key);
            if (value is null)
            {
                _logger.LogWarning("Moments: the cached file {File} is damaged or stale; analysed again.", Path.GetFileName(path));
                TryDelete(path);
                return null;
            }
            File.SetLastWriteTimeUtc(path, DateTime.UtcNow);
            return value;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Moments: cannot read the cached file {File}.", Path.GetFileName(path));
            return null;
        }
    }

    public void Save(string key, HighlightFeatures features)
    {
        var path = PathOf(key);
        var temp = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllBytes(temp, Encode(features, key));
            File.Move(temp, path, overwrite: true);
            Prune(except: path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Moments: cannot write the cached file {File}.", Path.GetFileName(path));
        }
        finally
        {
            if (File.Exists(temp)) TryDelete(temp);
        }
    }

    private string PathOf(string key) =>
        Path.Combine(_folder, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key))).ToLowerInvariant() + Extension);

    /// <summary>Magic, key, model, duration, count, the arrays (D086: with the motion), then the SHA-256 of everything before it.</summary>
    internal static byte[] Encode(HighlightFeatures f, string key)
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(Magic);
            writer.Write(key);
            writer.Write(f.ModelId);
            writer.Write(f.Duration.Ticks);
            writer.Write(f.Seconds);
            for (var i = 0; i < f.Seconds; i++)
            {
                writer.Write(f.People[i]);
                writer.Write(f.PersonHeight[i]);
                writer.Write(f.LoudnessDb[i]);
                writer.Write(f.Flux[i]);
                writer.Write(f.Climbing[i]);
                writer.Write(f.Motion.IsDefault ? 0f : f.Motion[i]);
            }
            writer.Write(f.SceneCount);                     // D086 amendment 1: the scenes, second after second
            if (f.SceneCount > 0) foreach (var v in f.Scenes) writer.Write(v);
        }
        var body = stream.ToArray();
        return body.Concat(SHA256.HashData(body)).ToArray();
    }

    internal static HighlightFeatures? Decode(byte[] bytes, string key)
    {
        if (bytes.Length < Magic.Length + 32) return null;
        var body = bytes.AsSpan(0, bytes.Length - 32);
        if (!SHA256.HashData(body).AsSpan().SequenceEqual(bytes.AsSpan(bytes.Length - 32))) return null;
        try
        {
            using var reader = new BinaryReader(new MemoryStream(bytes, 0, bytes.Length - 32), Encoding.UTF8);
            if (!reader.ReadBytes(Magic.Length).AsSpan().SequenceEqual(Magic)) return null;
            if (reader.ReadString() != key) return null;
            var model = reader.ReadString();
            var duration = new MediaTime(reader.ReadInt64());
            var count = reader.ReadInt32();
            if (count <= 0 || count > 10_000_000) return null;
            var people = new byte[count];
            var height = new float[count];
            var level = new float[count];
            var flux = new float[count];
            var climbing = new byte[count];
            var motion = new float[count];
            for (var i = 0; i < count; i++)
            {
                people[i] = reader.ReadByte();
                height[i] = reader.ReadSingle();
                level[i] = reader.ReadSingle();
                flux[i] = reader.ReadSingle();
                climbing[i] = reader.ReadByte();
                motion[i] = reader.ReadSingle();
            }
            var sceneCount = reader.ReadInt32();
            if (sceneCount < 0 || sceneCount > 1024) return null;
            var scenes = new float[(long)sceneCount * count];
            for (var i = 0; i < scenes.Length; i++) scenes[i] = reader.ReadSingle();
            return new HighlightFeatures(duration, people.ToImmutableArray(), height.ToImmutableArray(), level.ToImmutableArray(),
                flux.ToImmutableArray(), model, climbing.ToImmutableArray(), motion.ToImmutableArray(),
                sceneCount == 0 ? default : scenes.ToImmutableArray());
        }
        catch (EndOfStreamException)
        {
            return null;
        }
    }

    private void Prune(string except)
    {
        try
        {
            var files = new DirectoryInfo(_folder).GetFiles("*" + Extension).OrderByDescending(f => f.LastWriteTimeUtc).ToList();
            long total = 0;
            foreach (var file in files)
            {
                total += file.Length;
                if (total > _maxBytes && !string.Equals(file.FullName, except, StringComparison.OrdinalIgnoreCase)) TryDelete(file.FullName);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Moments cache: cannot prune {Folder}.", _folder);
        }
    }

    private void TryDelete(string path)
    {
        try { File.Delete(path); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { _logger.LogDebug(ex, "Moments cache: {File} not deleted (in use).", Path.GetFileName(path)); }
    }
}
