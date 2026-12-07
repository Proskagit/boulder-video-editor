using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Text.Json;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Music;

namespace AiVideoEditor.Infrastructure.Music;

/// <summary>
/// D086 Q1: Openverse's audio search — Jamendo's tracks without a key (anonymous: 100 requests a minute, 1 000 a day per user; no
/// popularity). Its tags carry Jamendo's speed as <c>speed_low</c> …: the query asks for the speed's word and the first mood word
/// (both must match); with too few answers again by the speed alone. The tracks keep Jamendo's id, so the credits and the keys match
/// Jamendo's own.
/// </summary>
public sealed class OpenverseMusicCatalog : IMusicCatalog
{
    public const string BaseUrl = "https://api.openverse.org/v1/audio/";

    /// <summary>The largest page an anonymous client gets.</summary>
    private const int PageSize = 20;

    private readonly HttpClient _http;

    /// <summary>Openverse's own id of each track it returned (its «related» list is asked by it).</summary>
    private readonly ConcurrentDictionary<string, string> _openverseIds = new(StringComparer.Ordinal);

    public OpenverseMusicCatalog(HttpClient http)
    {
        ArgumentNullException.ThrowIfNull(http);
        _http = http;
    }

    public string Name => "Openverse";

    public async Task<IReadOnlyList<MusicTrack>> SearchAsync(MusicQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (!query.Asked.IsNone) return [];   // D086 amendment 5: these are Jamendo's own filters — nothing rather than tracks that do not fit
        var found = new List<MusicTrack>();
        foreach (var url in SearchUrls(query))
        {
            using var doc = await MusicHttp.GetJsonAsync(_http, url, Name, cancellationToken).ConfigureAwait(false);
            found.AddRange(Parse(doc.RootElement, _openverseIds));
            var picked = MusicHttp.Pick(found, query);
            if (picked.Count >= query.Count) return picked;
        }
        return MusicHttp.Pick(found, query);
    }

    public async Task<IReadOnlyList<MusicTrack>> FindAsync(string text, MusicQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (string.IsNullOrWhiteSpace(text)) return [];
        var licences = string.Join(',', MusicLicence.Each.Where(l => (query.Licences & l) != 0).Select(Code));
        if (licences.Length == 0) return [];
        var url = $"{BaseUrl}?q={Uri.EscapeDataString(text.Trim())}&source=jamendo&category=music&license={licences}&page_size={PageSize}&mature=false";
        using var doc = await MusicHttp.GetJsonAsync(_http, url, Name, cancellationToken).ConfigureAwait(false);
        return MusicHttp.Pick(Parse(doc.RootElement, _openverseIds), query with { MinDuration = MediaTime.Zero });
    }

    public async Task<IReadOnlyList<MusicTrack>> SimilarAsync(MusicTrack track, MusicQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(track);
        ArgumentNullException.ThrowIfNull(query);
        if (!query.Asked.ForSimilar().IsNone) return [];
        query = query with { Filter = null };
        if (!_openverseIds.TryGetValue(track.Key, out var id))
        {
            // A track this catalogue never returned (Jamendo's, before a fallback): the same search instead.
            var alike = await SearchAsync(query with { Count = query.Count + 1 }, cancellationToken).ConfigureAwait(false);
            return alike.Where(t => t.Key != track.Key).Take(query.Count).ToList();
        }
        using var doc = await MusicHttp.GetJsonAsync(_http, $"{BaseUrl}{Uri.EscapeDataString(id)}/related/", Name, cancellationToken)
            .ConfigureAwait(false);
        return MusicHttp.Pick(Parse(doc.RootElement, _openverseIds), query with { MinDuration = MediaTime.Zero }, track.Key);
    }

    /// <summary>The searches tried in turn (tested): the speed and the first mood word, then the speed alone.</summary>
    public static IReadOnlyList<string> SearchUrls(MusicQuery query)
    {
        var licences = string.Join(',', MusicLicence.Each.Where(l => (query.Licences & l) != 0).Select(Code));
        if (licences.Length == 0) return [];
        var speed = "speed_" + MusicHttp.Word(query.Speed);
        var common = $"&source=jamendo&category=music&license={licences}&page_size={PageSize}&mature=false";
        var urls = new List<string>();
        if (!query.MoodTags.IsDefaultOrEmpty)
            urls.Add($"{BaseUrl}?q={Uri.EscapeDataString(speed + " " + query.MoodTags[0])}{common}");
        urls.Add($"{BaseUrl}?q={Uri.EscapeDataString(speed)}{common}");
        return urls;
    }

    private static string Code(MusicLicences l) => l switch
    {
        MusicLicences.Cc0 => "cc0",
        MusicLicences.By => "by",
        MusicLicences.BySa => "by-sa",
        MusicLicences.ByNc => "by-nc",
        _ => "by-nc-sa",
    };

    /// <summary>The Jamendo tracks of an answer (tested); <paramref name="ids"/> collects Openverse's own ids.</summary>
    public static IReadOnlyList<MusicTrack> Parse(JsonElement root, IDictionary<string, string>? ids = null)
    {
        var tracks = new List<MusicTrack>();
        if (!root.TryGetProperty("results", out var results) || results.ValueKind != JsonValueKind.Array) return tracks;
        foreach (var r in results.EnumerateArray())
        {
            if (!string.Equals(MusicHttp.Str(r, "source"), "jamendo", StringComparison.OrdinalIgnoreCase)) continue;
            var page = MusicHttp.Str(r, "foreign_landing_url");
            var jamendoId = MusicHttp.Str(r, "foreign_identifier") ?? JamendoIdOf(page);
            var url = MusicHttp.Str(r, "url");
            if (string.IsNullOrWhiteSpace(jamendoId) || string.IsNullOrWhiteSpace(url)) continue;
            if (MusicLicence.FromCode(MusicHttp.Str(r, "license")) is not { } licence) continue;

            var tags = ImmutableArray.CreateBuilder<string>();
            MusicSpeed? speed = null;
            if (r.TryGetProperty("tags", out var t) && t.ValueKind == JsonValueKind.Array)
                foreach (var tag in t.EnumerateArray())
                {
                    if (MusicHttp.Str(tag, "name") is not { Length: > 0 } name) continue;
                    if (name.StartsWith("speed_", StringComparison.OrdinalIgnoreCase)) speed = MusicHttp.SpeedOf(name[6..]);
                    else tags.Add(name);
                }

            var track = new MusicTrack(
                Source: "jamendo",
                Id: jamendoId,
                Title: MusicHttp.Text(r, "title") ?? jamendoId,
                Artist: MusicHttp.Text(r, "creator") ?? "",
                Duration: MediaTime.FromSeconds((MusicHttp.Num(r, "duration") ?? 0) / 1000.0),
                Licence: licence,
                LicenceVersion: MusicHttp.Str(r, "license_version"),
                PageUrl: page ?? $"https://www.jamendo.com/track/{jamendoId}",
                StreamUrl: url,
                DownloadUrl: url,
                Speed: speed,
                Tags: tags.ToImmutable());
            tracks.Add(track);
            if (ids is not null && MusicHttp.Str(r, "id") is { Length: > 0 } openverseId) ids[track.Key] = openverseId;
        }
        return tracks;
    }

    private static string? JamendoIdOf(string? page)
    {
        if (page is null) return null;
        var i = page.IndexOf("/track/", StringComparison.OrdinalIgnoreCase);
        if (i < 0) return null;
        var rest = page[(i + 7)..];
        var end = rest.IndexOfAny(['/', '?', '#']);
        return end < 0 ? rest : rest[..end];
    }
}
