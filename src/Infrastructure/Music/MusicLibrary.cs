using System.Collections.Immutable;
using System.Text.Json;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Music;
using AiVideoEditor.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AiVideoEditor.Infrastructure.Music;

/// <summary>D086 step 4: <see cref="IMusicLibrary"/> — the downloads over HTTP (a temporary file moved into place when complete) and
/// the credits files beside them.</summary>
public sealed class MusicLibrary(HttpClient http, ILogger<MusicLibrary>? logger = null, string? userFolder = null) : IMusicLibrary
{
    /// <summary>The project's subfolder of the downloaded music.</summary>
    public const string ProjectSubfolder = "Музыка";

    public const string CreditsSuffix = ".credits.json";

    private readonly ILogger _logger = (ILogger?)logger ?? NullLogger.Instance;

    public string FolderFor(string? projectFolder) => string.IsNullOrWhiteSpace(projectFolder)
        ? userFolder ?? Path.Combine(AppPaths.AppDataRoot, "music")
        : Path.Combine(projectFolder, ProjectSubfolder);

    /// <summary>The file's name: «Artist – Title [jamendo 123].mp3», without the characters Windows refuses.</summary>
    public static string FileNameOf(MusicTrack track)
    {
        ArgumentNullException.ThrowIfNull(track);
        var invalid = Path.GetInvalidFileNameChars();
        string Clean(string s) => new(s.Select(c => invalid.Contains(c) ? '_' : c).ToArray());
        var clean = Clean(string.IsNullOrWhiteSpace(track.Artist) ? track.Title : $"{track.Artist} – {track.Title}").Trim().TrimEnd('.');
        if (clean.Length > 100) clean = clean[..(char.IsHighSurrogate(clean[99]) ? 99 : 100)].TrimEnd();   // never half an emoji
        return $"{clean} [{Clean(track.Source)} {Clean(track.Id)}].mp3";
    }

    /// <summary>A download that brings nothing for this long has failed (tests shorten it).</summary>
    internal TimeSpan IdleTimeout { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>An error or a sign-in page saved as the track (it starts as HTML, XML or JSON), or an empty file.</summary>
    private static bool IsNoSound(string path)
    {
        using var file = File.OpenRead(path);
        var first = file.ReadByte();
        while (first is ' ' or '\r' or '\n' or '\t') first = file.ReadByte();
        return first is -1 or '<' or '{';
    }

    public async Task<string> DownloadAsync(MusicTrack track, string folder, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(track);
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        if (string.IsNullOrWhiteSpace(track.DownloadUrl))
            throw new MusicCatalogException(MusicCatalogFailure.Refused, $"«{track.Title}» may not be downloaded.");

        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, FileNameOf(track));
        if (!File.Exists(path) || IsNoSound(path))
        {
            var temp = path + $".{Guid.NewGuid():N}.part";
            using var idle = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);   // HttpClient's timeout ends with the headers
            idle.CancelAfter(IdleTimeout);
            try
            {
                using var response = await http.GetAsync(track.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, idle.Token)
                    .ConfigureAwait(false);
                if (!response.IsSuccessStatusCode)
                    throw new MusicCatalogException(MusicCatalogFailure.Refused, $"HTTP {(int)response.StatusCode}.");
                await using (var source = await response.Content.ReadAsStreamAsync(idle.Token).ConfigureAwait(false))
                await using (var target = File.Create(temp))
                {
                    var buffer = new byte[81920];
                    int read;
                    while ((read = await source.ReadAsync(buffer, idle.Token).ConfigureAwait(false)) > 0)
                    {
                        idle.CancelAfter(IdleTimeout);
                        await target.WriteAsync(buffer.AsMemory(0, read), idle.Token).ConfigureAwait(false);
                    }
                }
                if (IsNoSound(temp))
                    throw new MusicCatalogException(MusicCatalogFailure.Refused, "Not a sound file.");
                File.Move(temp, path, overwrite: true);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception e) when (e is HttpRequestException or OperationCanceledException or IOException)
            {
                _logger.LogWarning(e, "Music: downloading {Track} failed.", track.Key);
                throw new MusicCatalogException(MusicCatalogFailure.Offline, $"Downloading «{track.Title}» failed.", e);
            }
            finally
            {
                if (File.Exists(temp)) TryDelete(temp);
            }
        }
        WriteCredits(path, track);
        return path;
    }

    public MusicTrack? CreditsOf(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath)) return null;
        var credits = filePath + CreditsSuffix;
        try
        {
            if (!File.Exists(credits)) return null;
            var c = JsonSerializer.Deserialize<Credits>(File.ReadAllText(credits));
            if (c is null || string.IsNullOrWhiteSpace(c.Id) || MusicLicence.FromCode(c.Licence) is not { } licence) return null;
            return new MusicTrack(c.Source ?? "jamendo", c.Id, c.Title ?? c.Id, c.Artist ?? "", MediaTime.FromSeconds(c.Seconds), licence,
                c.LicenceVersion, c.Page ?? "", "", null, null, ImmutableArray<string>.Empty);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            _logger.LogWarning(e, "Music: the credits {File} can't be read.", Path.GetFileName(credits));
            return null;
        }
    }

    private void WriteCredits(string path, MusicTrack t)
    {
        var c = new Credits
        {
            Source = t.Source, Id = t.Id, Title = t.Title, Artist = t.Artist, Seconds = t.Duration.TotalSeconds,
            Licence = CodeOf(t.Licence), LicenceVersion = t.LicenceVersion, Page = t.PageUrl,
        };
        try
        {
            File.WriteAllText(path + CreditsSuffix, JsonSerializer.Serialize(c, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(e, "Music: the credits of {File} can't be written.", Path.GetFileName(path));
        }
    }

    private static string CodeOf(MusicLicences l) => l switch
    {
        MusicLicences.Cc0 => "cc0",
        MusicLicences.By => "by",
        MusicLicences.BySa => "by-sa",
        MusicLicences.ByNc => "by-nc",
        _ => "by-nc-sa",
    };

    private void TryDelete(string path)
    {
        try { File.Delete(path); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { _logger.LogDebug(e, "Music: {File} not deleted.", path); }
    }

    private sealed class Credits
    {
        public string? Source { get; set; }
        public string? Id { get; set; }
        public string? Title { get; set; }
        public string? Artist { get; set; }
        public double Seconds { get; set; }
        public string? Licence { get; set; }
        public string? LicenceVersion { get; set; }
        public string? Page { get; set; }
    }
}
