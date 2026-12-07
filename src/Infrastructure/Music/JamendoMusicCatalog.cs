using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Music;

namespace AiVideoEditor.Infrastructure.Music;

/// <summary>
/// D086 Q1 / Q9: Jamendo's API v3 with the application's own <c>client_id</c> (never a user's account). Tags, the speed and the
/// popularity of the week / month; the licence read from each track's Creative Commons link and filtered here (the «-ND» ones never
/// come out); the download link only where Jamendo allows it (<c>audiodownload_allowed</c>). Only search words and track ids are
/// sent.
/// </summary>
public sealed class JamendoMusicCatalog : IMusicCatalog
{
    public const string BaseUrl = "https://api.jamendo.com/v3.0/";

    private readonly HttpClient _http;
    private readonly string _clientId;

    public JamendoMusicCatalog(HttpClient http, string clientId)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentException.ThrowIfNullOrWhiteSpace(clientId);
        _http = http;
        _clientId = clientId.Trim();
    }

    public string Name => "Jamendo";

    public bool HasFilters => true;

    /// <summary>The tracks met that Jamendo does not let be downloaded (<c>audiodownload_allowed</c>): Openverse, which can't tell, must not
    /// bring them back.</summary>
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> _forbidden = new(StringComparer.Ordinal);

    public bool Forbids(MusicTrack track) => _forbidden.ContainsKey(track.Key);

    public async Task<IReadOnlyList<MusicTrack>> SearchAsync(MusicQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        return await SearchAsync(query, null, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Jamendo's largest page and the most pages read for a country (D086 amendment 6).</summary>
    private const int FullPage = 200;

    public const int MaxCountryPages = 4;

    private async Task<IReadOnlyList<MusicTrack>> SearchAsync(MusicQuery query, string? exceptKey, CancellationToken cancellationToken)
    {
        var countries = query.Asked.Countries;
        var byCountry = !countries.IsDefaultOrEmpty;
        var found = new List<MusicTrack>();
        foreach (var step in SearchSteps(query))
        {
            var pages = byCountry ? Math.Max(1, MaxCountryPages / step.Count) : 1;
            for (var page = 0; page < pages; page++)
            {
                // Each combination's best in turn, so every chosen tag is heard.
                var offset = page == 0 ? "" : $"&offset={page * FullPage}";
                var answers = await Task.WhenAll(step.Select(url => byCountry ? PageAsync(url + offset, cancellationToken) : GetTracksAsync(url + offset, cancellationToken))).ConfigureAwait(false);
                var longest = answers.Max(x => x.Count);
                var tracks = new List<MusicTrack>();
                for (var i = 0; i < longest; i++) tracks.AddRange(answers.Where(x => i < x.Count).Select(x => x[i]));
                if (byCountry)
                {
                    await LearnCountriesAsync(tracks, cancellationToken).ConfigureAwait(false);
                    tracks.RemoveAll(t => t.ArtistId is null || !_countries.TryGetValue(t.ArtistId, out var of) || !of.Any(x => countries.Contains(x)));
                }
                found.AddRange(tracks);
                if (MusicHttp.Pick(found, query, exceptKey) is var picked && picked.Count >= query.Count) return picked;
                if (longest == 0) break;
            }
        }
        return MusicHttp.Pick(found, query, exceptKey);
    }

    /// <summary>A country's pages are large and asked again with other exclusions: the last ones are kept in memory.</summary>
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, IReadOnlyList<MusicTrack>> _pages = new(StringComparer.Ordinal);

    private async Task<IReadOnlyList<MusicTrack>> PageAsync(string url, CancellationToken cancellationToken)
    {
        if (_pages.TryGetValue(url, out var known)) return known;
        var page = await GetTracksAsync(url, cancellationToken).ConfigureAwait(false);
        if (_pages.Count >= 40) _pages.Clear();
        if (page.Count > 0) _pages[url] = page;
        return page;
    }

    /// <summary>D086 amendment 6: the countries of the artists met this session.</summary>
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, IReadOnlyList<string>> _countries = new(StringComparer.Ordinal);

    /// <summary>The most ids one Jamendo request takes.</summary>
    private const int MaxIds = 50;

    /// <summary>Jamendo's tracks have no country; its artists do (<c>artists/locations</c>): asked for the artists not met yet.</summary>
    private async Task LearnCountriesAsync(IEnumerable<MusicTrack> tracks, CancellationToken cancellationToken)
    {
        var unknown = tracks.Select(t => t.ArtistId).OfType<string>().Distinct().Where(id => !_countries.ContainsKey(id)).Chunk(MaxIds);
        await Task.WhenAll(unknown.Select(async ids =>
        {
            var url = $"{BaseUrl}artists/locations/?client_id={Uri.EscapeDataString(_clientId)}&format=json&limit={FullPage}&id={string.Join('+', ids)}";
            using var doc = await MusicHttp.GetJsonAsync(_http, url, Name, cancellationToken).ConfigureAwait(false);
            ThrowIfFailed(doc.RootElement);
            if (doc.RootElement.TryGetProperty("results", out var artists) && artists.ValueKind == JsonValueKind.Array)
                foreach (var a in artists.EnumerateArray())
                    if (MusicHttp.Str(a, "id") is { } id && a.TryGetProperty("locations", out var places) && places.ValueKind == JsonValueKind.Array)
                        _countries[id] = places.EnumerateArray().Select(l => MusicHttp.Str(l, "country")).OfType<string>().ToList();
            foreach (var id in ids) _countries.TryAdd(id, []);   // an artist without a place
        })).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<MusicTrack>> FindAsync(string text, MusicQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (string.IsNullOrWhiteSpace(text)) return [];
        var url = FindUrl(text, query);
        return MusicHttp.Pick(await GetTracksAsync(url, cancellationToken).ConfigureAwait(false), query with { MinDuration = Core.Common.MediaTime.Zero });
    }

    /// <summary>The words' search (tested): title, artist, album and tags, the popularity weighing in.</summary>
    public string FindUrl(string text, MusicQuery query) =>
        $"{BaseUrl}tracks/?{Common(query.Count * 4 + (query.Exclude?.Count ?? 0), query.Licences)}&search={Uri.EscapeDataString(text.Trim())}" +
        query.Popularity switch { MusicPopularity.Week => "&boost=popularity_week", MusicPopularity.Month => "&boost=popularity_month", _ => "&order=relevance" };

    public async Task<IReadOnlyList<MusicTrack>> SimilarAsync(MusicTrack track, MusicQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(track);
        ArgumentNullException.ThrowIfNull(query);
        if (query.Asked.Countries.IsDefaultOrEmpty)   // «similar» knows no country
        {
            var url = $"{BaseUrl}tracks/similar/?{Common(query.Count * 4, query.Licences)}&id={Uri.EscapeDataString(track.Id)}" + SoundOf(query.Asked);
            var similar = MusicHttp.Pick(await GetTracksAsync(url, cancellationToken).ConfigureAwait(false), query, track.Key);
            if (similar.Count > 0) return similar;
        }
        // Jamendo's «similar» answers nothing for every track (checked 2026-12-06): the tracks sharing the seed's own tags (genres,
        // moods, instruments) at its speed instead, the seed left out.
        var alike = LikeQuery(track, query);
        return (await SearchAsync(alike, track.Key, cancellationToken).ConfigureAwait(false)).Take(query.Count).ToList();
    }

    /// <summary>The search standing in for «similar» (tested): the seed's tags (at most <see cref="MaxLikeTags"/>) or, without any,
    /// the segment's moods; the seed's speed, else the segment's; one more track asked (the seed may come back).</summary>
    public static MusicQuery LikeQuery(MusicTrack seed, MusicQuery query) => query with
    {
        MoodTags = seed.Tags.IsDefaultOrEmpty ? query.MoodTags : [.. seed.Tags.Take(MaxLikeTags)],
        Speed = seed.Speed ?? query.Speed,
        Count = query.Count + 1,
        Filter = query.Asked.ForSimilar(),
    };

    public const int MaxLikeTags = 6;

    /// <summary>How many times an empty answer without a full count is asked again.</summary>
    public const int EmptyRetries = 2;

    /// <summary>
    /// The tracks of <paramref name="url"/>. Jamendo's search sometimes answers «success» with no tracks and without the full
    /// count it was asked for (its search engine not reached — reported by other clients, and on 2026-12-01 every filtered search
    /// of our key did so): such an answer is asked again up to <see cref="EmptyRetries"/> times; a real «nothing found» carries its
    /// count 0 and is final.
    /// </summary>
    private async Task<IReadOnlyList<MusicTrack>> GetTracksAsync(string url, CancellationToken cancellationToken)
    {
        for (var attempt = 0; ; attempt++)
        {
            using var doc = await MusicHttp.GetJsonAsync(_http, url, Name, cancellationToken).ConfigureAwait(false);
            var tracks = Parse(doc.RootElement);
            foreach (var t in tracks.Where(t => t.DownloadUrl is null)) _forbidden[t.Key] = true;
            if (tracks.Count > 0 || HasFullCount(doc.RootElement) || attempt >= EmptyRetries) return tracks;
            await Task.Delay(RetryDelay, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>The pause before asking again (tests set it to zero).</summary>
    internal TimeSpan RetryDelay { get; init; } = TimeSpan.FromMilliseconds(300);

    private static bool HasFullCount(JsonElement root) =>
        root.TryGetProperty("headers", out var h) && h.ValueKind == JsonValueKind.Object && h.TryGetProperty("results_fullcount", out _);

    /// <summary>The first address of the search (tested).</summary>
    public string SearchUrl(MusicQuery query) => SearchSteps(query)[0][0];

    /// <summary>The most combinations of chosen tags asked at once.</summary>
    public const int MaxCombinations = 6;

    /// <summary>
    /// The searches tried in turn (tested). Without chosen tags: the piece's own. With them (D086 amendment 5): Jamendo's <c>tags</c> must
    /// all match, of its <c>fuzzytags</c> one — so the largest group goes there and the others' combinations each get a request; without
    /// a chosen mood the piece's tags narrow the first step, and are dropped when too little is found.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<string>> SearchSteps(MusicQuery query)
    {
        var chosen = new[] { query.Asked.Genres, query.Asked.Moods, query.Asked.Instruments }.Where(g => !g.IsDefaultOrEmpty).ToList();
        if (chosen.Count == 0) return [[Address(query, [], query.MoodTags)]];
        var plain = Combine(query, chosen);
        return query.Asked.Moods.IsDefaultOrEmpty && !query.MoodTags.IsDefaultOrEmpty ? [Combine(query, [.. chosen, query.MoodTags]), plain] : [plain];
    }

    private List<string> Combine(MusicQuery query, List<System.Collections.Immutable.ImmutableArray<string>> groups)
    {
        var any = groups.MaxBy(g => g.Length);
        IEnumerable<IReadOnlyList<string>> required = [[]];
        foreach (var group in groups.Where(g => g != any)) required = required.SelectMany(r => group.Select(t => (IReadOnlyList<string>)[.. r, t]));
        return required.Take(MaxCombinations).Select(r => Address(query, r, any)).ToList();
    }

    private string Address(MusicQuery query, IReadOnlyList<string> required, System.Collections.Immutable.ImmutableArray<string> any)
    {
        var speeds = query.Asked.Speeds.IsDefaultOrEmpty ? [query.Speed] : query.Asked.Speeds;
        var url = $"{BaseUrl}tracks/?{Common(query.Asked.Countries.IsDefaultOrEmpty ? query.Count * 6 + (query.Exclude?.Count ?? 0) : FullPage, query.Licences)}" +
                  $"&speed={string.Join('+', speeds.Select(MusicHttp.Word))}{SoundOf(query.Asked)}" +
                  $"&durationbetween={(int)Math.Ceiling(query.MinDuration.TotalSeconds)}_3600";
        if (required.Count > 0) url += "&tags=" + string.Join('+', required.Select(Uri.EscapeDataString));
        if (!any.IsDefaultOrEmpty) url += "&fuzzytags=" + string.Join('+', any.Select(Uri.EscapeDataString));
        return url + query.Popularity switch
        {
            MusicPopularity.Week => "&boost=popularity_week",
            MusicPopularity.Month => "&boost=popularity_month",
            _ => "&order=relevance",
        };
    }

    private static string SoundOf(MusicFilter filter) => filter.Voice switch
    {
        MusicVoice.Instrumental => "&vocalinstrumental=instrumental",
        MusicVoice.Vocal => "&vocalinstrumental=vocal",
        MusicVoice.Female => "&vocalinstrumental=vocal&gender=female",
        MusicVoice.Male => "&vocalinstrumental=vocal&gender=male",
        _ => "",
    } + filter.Sound switch
    {
        MusicSound.Acoustic => "&acousticelectric=acoustic",
        MusicSound.Electric => "&acousticelectric=electric",
        _ => "",
    };

    /// <summary>D086 amendment 4: the licences filtered by Jamendo itself — nine answers of ten were «-ND», thrown away here
    /// (2026-12-08): never ND; NC and SA asked or left out when every chosen licence agrees. The exact set is still checked here.</summary>
    private static string LicenceFlags(MusicLicences licences)
    {
        var chosen = MusicLicence.Each.Where(l => (licences & l) != 0).ToList();
        string Flag(string name, Func<MusicLicences, bool> has) =>
            chosen.Count == 0 ? "" : chosen.All(has) ? $"&{name}=true" : chosen.Any(has) ? "" : $"&{name}=false";
        return "&ccnd=false" + Flag("ccnc", MusicLicence.NonCommercial) + Flag("ccsa", MusicLicence.ShareAlike);
    }

    private string Common(int limit, MusicLicences licences) =>
        $"client_id={Uri.EscapeDataString(_clientId)}&format=json&limit={Math.Clamp(limit, 1, 200)}" +
        "&include=musicinfo+licenses&audioformat=mp32&audiodlformat=mp32&fullcount=true" + LicenceFlags(licences);

    private static void ThrowIfFailed(JsonElement root)
    {
        if (root.TryGetProperty("headers", out var headers) && MusicHttp.Str(headers, "status") is { } status &&
            !status.Equals("success", StringComparison.OrdinalIgnoreCase))
        {
            var code = MusicHttp.Num(headers, "code");
            var message = MusicHttp.Str(headers, "error_message") ?? status;
            throw new MusicCatalogException(code == 6 ? MusicCatalogFailure.RateLimited : MusicCatalogFailure.Refused,
                $"Jamendo: {message} (code {code?.ToString(CultureInfo.InvariantCulture) ?? "?"}).");
        }
    }

    /// <summary>The tracks of an answer, the ones never offered left out (tested). An answer with a failed status throws.</summary>
    public static IReadOnlyList<MusicTrack> Parse(JsonElement root)
    {
        ThrowIfFailed(root);
        var tracks = new List<MusicTrack>();
        if (!root.TryGetProperty("results", out var results) || results.ValueKind != JsonValueKind.Array) return tracks;
        foreach (var r in results.EnumerateArray())
        {
            var id = MusicHttp.Str(r, "id");
            var stream = MusicHttp.Str(r, "audio");
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(stream)) continue;
            if (MusicLicence.FromUrl(MusicHttp.Str(r, "license_ccurl")) is not { } licence) continue;

            var allowed = r.TryGetProperty("audiodownload_allowed", out var a) && a.ValueKind == JsonValueKind.True;
            var download = allowed ? MusicHttp.Str(r, "audiodownload") : null;

            MusicSpeed? speed = null;
            var tags = ImmutableArray.CreateBuilder<string>();
            if (r.TryGetProperty("musicinfo", out var info) && info.ValueKind == JsonValueKind.Object)
            {
                speed = MusicHttp.SpeedOf(MusicHttp.Str(info, "speed"));
                if (info.TryGetProperty("tags", out var t) && t.ValueKind == JsonValueKind.Object)
                    foreach (var group in t.EnumerateObject())
                        if (group.Value.ValueKind == JsonValueKind.Array)
                            foreach (var tag in group.Value.EnumerateArray())
                                if (tag.ValueKind == JsonValueKind.String && tag.GetString() is { Length: > 0 } s) tags.Add(s);
            }

            tracks.Add(new MusicTrack(
                Source: "jamendo",
                Id: id,
                Title: MusicHttp.Text(r, "name") ?? id,
                Artist: MusicHttp.Text(r, "artist_name") ?? "",
                Duration: MediaTime.FromSeconds(MusicHttp.Num(r, "duration") ?? 0),
                Licence: licence.Licence,
                LicenceVersion: licence.Version,
                PageUrl: MusicHttp.Str(r, "shareurl") ?? $"https://www.jamendo.com/track/{id}",
                StreamUrl: stream,
                DownloadUrl: string.IsNullOrWhiteSpace(download) ? null : download,
                Speed: speed,
                Tags: tags.ToImmutable(),
                ArtistId: MusicHttp.Str(r, "artist_id")));
        }
        return tracks;
    }
}
