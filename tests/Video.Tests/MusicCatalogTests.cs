using System.Collections.Immutable;
using System.Net;
using System.Text;
using System.Text.Json;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Music;
using AiVideoEditor.Infrastructure.Music;
using Xunit;

namespace AiVideoEditor.Video.Tests;

/// <summary>D086: the catalogues' addresses, answers and failures — never the network (a fake handler answers).</summary>
public class MusicCatalogTests
{
    private static MusicQuery Query(MusicLicences licences = MusicLicences.All, MusicPopularity popularity = MusicPopularity.Month,
        int count = 2) =>
        new(MusicSpeed.Low, ["calm", "peaceful"], licences, popularity, MediaTime.FromSeconds(60), count);

    private const string JamendoAnswer = """
        {"headers":{"status":"success","code":0,"results_count":4},"results":[
         {"id":"11","name":"Quiet","artist_name":"A","duration":200,"shareurl":"https://www.jamendo.com/track/11","audio":"https://s/11",
          "audiodownload":"https://d/11","audiodownload_allowed":true,"license_ccurl":"http://creativecommons.org/licenses/by/3.0/",
          "musicinfo":{"speed":"medium","tags":{"genres":["ambient"],"vartags":["calm"]}}},
         {"id":"12","name":"NoDerivs","artist_name":"B","duration":200,"audio":"https://s/12","audiodownload_allowed":true,
          "license_ccurl":"http://creativecommons.org/licenses/by-nd/3.0/"},
         {"id":"13","name":"Slow","artist_name":"C","duration":240,"audio":"https://s/13","audiodownload":"","audiodownload_allowed":false,
          "license_ccurl":"http://creativecommons.org/licenses/by-nc-sa/3.0/","musicinfo":{"speed":"low"}},
         {"id":"14","name":"Short","artist_name":"D","duration":30,"audio":"https://s/14","audiodownload_allowed":true,
          "license_ccurl":"http://creativecommons.org/licenses/by/4.0/","musicinfo":{"speed":"low"}},
         {"id":"15","name":"Rock &amp; Roll","artist_name":"Ann&#039;s","duration":180,"audio":"https://s/15","audiodownload":"https://d/15",
          "audiodownload_allowed":true,"license_ccurl":"http://creativecommons.org/licenses/by-nc-sa/3.0/","musicinfo":{"speed":"low"}}]}
        """;

    [Fact]
    public void Jamendo_answer_keeps_the_offered_licences_and_the_allowed_downloads()
    {
        using var doc = JsonDocument.Parse(JamendoAnswer);
        var tracks = JamendoMusicCatalog.Parse(doc.RootElement);
        Assert.Equal(["11", "13", "14", "15"], tracks.Select(t => t.Id));
        Assert.Equal(("Rock & Roll", "Ann's"), (tracks[3].Title, tracks[3].Artist));   // HTML entities decoded
        var quiet = tracks[0];
        Assert.Equal(MusicLicences.By, quiet.Licence);
        Assert.Equal("3.0", quiet.LicenceVersion);
        Assert.Equal("https://d/11", quiet.DownloadUrl);
        Assert.Equal(MusicSpeed.Medium, quiet.Speed);
        Assert.Contains("calm", quiet.Tags);
        Assert.Equal(MediaTime.FromSeconds(200), quiet.Duration);
        Assert.Null(tracks[1].DownloadUrl);                                    // not allowed by Jamendo
        Assert.Equal("https://www.jamendo.com/track/13", tracks[1].PageUrl);
    }

    [Fact]
    public async Task Jamendo_search_puts_the_speed_first_and_drops_short_and_unchosen_tracks()
    {
        var handler = new FakeHandler(_ => (HttpStatusCode.OK, JamendoAnswer));
        var catalog = new JamendoMusicCatalog(new HttpClient(handler), "key");
        var picked = await catalog.SearchAsync(Query(), CancellationToken.None);
        Assert.Equal(["15", "11"], picked.Select(t => t.Id));   // 15 is «low»; 13 may not be downloaded; 14 shorter than 60 s
        var byOnly = await catalog.SearchAsync(Query(MusicLicences.By), CancellationToken.None);
        Assert.Equal(["11"], byOnly.Select(t => t.Id));
    }

    [Fact]
    public void Jamendo_address_asks_for_the_speed_the_moods_and_the_popularity()
    {
        var catalog = new JamendoMusicCatalog(new HttpClient(), "abc");
        var url = catalog.SearchUrl(Query(popularity: MusicPopularity.Week));
        Assert.StartsWith(JamendoMusicCatalog.BaseUrl + "tracks/?client_id=abc&format=json", url);
        Assert.Contains("&speed=low", url);
        Assert.Contains("&fuzzytags=calm+peaceful", url);
        Assert.Contains("&boost=popularity_week", url);
        Assert.Contains("&durationbetween=60_3600", url);
        Assert.Contains("&order=relevance", catalog.SearchUrl(Query(popularity: MusicPopularity.None)));
    }

    [Fact]
    public void Jamendo_refusal_and_limit_are_told_apart()
    {
        using var suspended = JsonDocument.Parse("""{"headers":{"status":"failed","code":11,"error_message":"Suspended"},"results":[]}""");
        Assert.Equal(MusicCatalogFailure.Refused,
            Assert.Throws<MusicCatalogException>(() => JamendoMusicCatalog.Parse(suspended.RootElement)).Failure);
        using var limited = JsonDocument.Parse("""{"headers":{"status":"failed","code":6,"error_message":"Rate"},"results":[]}""");
        Assert.Equal(MusicCatalogFailure.RateLimited,
            Assert.Throws<MusicCatalogException>(() => JamendoMusicCatalog.Parse(limited.RootElement)).Failure);
    }

    private const string OpenverseAnswer = """
        {"result_count":3,"results":[
         {"id":"uuid-1","title":"Calm Space","creator":"X","source":"jamendo","license":"by","license_version":"3.0",
          "foreign_identifier":"1655687","foreign_landing_url":"https://www.jamendo.com/track/1655687","url":"https://prod/1655687",
          "duration":290000,"tags":[{"name":"instrumental"},{"name":"speed_low"}]},
         {"id":"uuid-2","title":"Wiki","creator":"Y","source":"wikimedia_audio","license":"by","url":"https://w/2","duration":100000},
         {"id":"uuid-3","title":"Nd","creator":"Z","source":"jamendo","license":"by-nc-nd","foreign_identifier":"3","url":"https://prod/3",
          "duration":200000}]}
        """;

    [Fact]
    public void Openverse_answer_gives_jamendo_tracks_with_jamendo_ids()
    {
        using var doc = JsonDocument.Parse(OpenverseAnswer);
        var ids = new Dictionary<string, string>();
        var tracks = OpenverseMusicCatalog.Parse(doc.RootElement, ids);
        var t = Assert.Single(tracks);
        Assert.Equal("jamendo:1655687", t.Key);
        Assert.Equal(MusicSpeed.Low, t.Speed);
        Assert.DoesNotContain("speed_low", t.Tags);
        Assert.Equal(MediaTime.FromSeconds(290), t.Duration);
        Assert.Equal("uuid-1", ids["jamendo:1655687"]);
    }

    [Fact]
    public void Openverse_searches_by_the_speed_and_a_mood_then_the_speed_alone()
    {
        var urls = OpenverseMusicCatalog.SearchUrls(Query(MusicLicences.By | MusicLicences.ByNcSa));
        Assert.Equal(2, urls.Count);
        Assert.Contains("q=speed_low%20calm", urls[0]);
        Assert.Contains("license=by,by-nc-sa", urls[0]);
        Assert.Contains("q=speed_low&", urls[1]);
        Assert.Empty(OpenverseMusicCatalog.SearchUrls(Query(MusicLicences.None)));
    }

    [Fact]
    public async Task Fallback_takes_openverse_when_jamendo_refuses_but_not_when_offline()
    {
        var jamendo = new JamendoMusicCatalog(new HttpClient(new FakeHandler(_ =>
            (HttpStatusCode.OK, """{"headers":{"status":"failed","code":11},"results":[]}"""))), "key");
        var openverse = new OpenverseMusicCatalog(new HttpClient(new FakeHandler(_ => (HttpStatusCode.OK, OpenverseAnswer))));
        var picked = await new FallbackMusicCatalog(jamendo, openverse).SearchAsync(Query(), CancellationToken.None);
        Assert.Equal("1655687", Assert.Single(picked).Id);

        var offline = new JamendoMusicCatalog(new HttpClient(new FakeHandler(_ => throw new HttpRequestException("no route"))), "key");
        var e = await Assert.ThrowsAsync<MusicCatalogException>(() =>
            new FallbackMusicCatalog(offline, openverse).SearchAsync(Query(), CancellationToken.None));
        Assert.Equal(MusicCatalogFailure.Offline, e.Failure);
    }

    [Fact]
    public async Task Fallback_takes_openverse_when_jamendo_finds_nothing()
    {
        var jamendo = new JamendoMusicCatalog(new HttpClient(new FakeHandler(_ =>
            (HttpStatusCode.OK, """{"headers":{"status":"success","code":0,"results_count":0},"results":[]}"""))), "key") { RetryDelay = TimeSpan.Zero };
        var openverse = new OpenverseMusicCatalog(new HttpClient(new FakeHandler(_ => (HttpStatusCode.OK, OpenverseAnswer))));
        var picked = await new FallbackMusicCatalog(jamendo, openverse).SearchAsync(Query(), CancellationToken.None);
        Assert.Equal("1655687", Assert.Single(picked).Id);
    }

    [Fact]
    public async Task Jamendo_asks_again_an_empty_answer_without_a_full_count_but_not_a_counted_one()
    {
        var calls = 0;
        var catalog = new JamendoMusicCatalog(new HttpClient(new FakeHandler(_ => ++calls < 3
            ? (HttpStatusCode.OK, """{"headers":{"status":"success","code":0,"results_count":0},"results":[]}""")
            : (HttpStatusCode.OK, JamendoAnswer))), "key") { RetryDelay = TimeSpan.Zero };
        Assert.NotEmpty(await catalog.SearchAsync(Query(), CancellationToken.None));
        Assert.Equal(3, calls);

        calls = 0;
        var counted = new JamendoMusicCatalog(new HttpClient(new FakeHandler(_ =>
        {
            calls++;
            return (HttpStatusCode.OK, """{"headers":{"status":"success","code":0,"results_count":0,"results_fullcount":0},"results":[]}""");
        })), "key") { RetryDelay = TimeSpan.Zero };
        Assert.Empty(await counted.SearchAsync(Query(), CancellationToken.None));
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task Too_many_requests_is_a_limit()
    {
        var openverse = new OpenverseMusicCatalog(new HttpClient(new FakeHandler(_ => (HttpStatusCode.TooManyRequests, "{}"))));
        var e = await Assert.ThrowsAsync<MusicCatalogException>(() => openverse.SearchAsync(Query(), CancellationToken.None));
        Assert.Equal(MusicCatalogFailure.RateLimited, e.Failure);
    }

    [Fact]
    public async Task Similar_tracks_leave_out_the_track_itself()
    {
        var answer = JamendoAnswer.Replace("\"id\":\"15\"", "\"id\":\"11b\"");
        var catalog = new JamendoMusicCatalog(new HttpClient(new FakeHandler(r =>
        {
            Assert.Contains("tracks/similar/", r.RequestUri!.ToString());
            return (HttpStatusCode.OK, answer);
        })), "key");
        var self = new MusicTrack("jamendo", "11", "Quiet", "A", MediaTime.FromSeconds(200), MusicLicences.By, "3.0", "p", "s", null,
            MusicSpeed.Low, ImmutableArray<string>.Empty);
        var similar = await catalog.SimilarAsync(self, Query(), CancellationToken.None);
        Assert.DoesNotContain(similar, t => t.Id == "11");
        Assert.Contains(similar, t => t.Id == "11b");
    }

    [Fact]
    public async Task Jamendo_similar_falls_back_to_the_seeds_tags_when_its_similar_list_is_empty()
    {
        var urls = new List<string>();
        var catalog = new JamendoMusicCatalog(new HttpClient(new FakeHandler(r =>
        {
            var url = r.RequestUri!.ToString();
            urls.Add(url);
            return url.Contains("tracks/similar/")
                ? (HttpStatusCode.OK, """{"headers":{"status":"success","code":0,"results_count":0,"results_fullcount":0},"results":[]}""")
                : (HttpStatusCode.OK, JamendoAnswer);
        })), "key") { RetryDelay = TimeSpan.Zero };
        var seed = new MusicTrack("jamendo", "11", "Quiet", "A", MediaTime.FromSeconds(200), MusicLicences.By, "3.0", "p", "s", "d",
            MusicSpeed.Medium, ["ambient", "calm"]);
        var similar = await catalog.SimilarAsync(seed, Query(), CancellationToken.None);
        Assert.Equal(2, urls.Count);
        Assert.Contains("fuzzytags=ambient+calm", urls[1]);
        Assert.Contains("speed=medium", urls[1]);
        Assert.DoesNotContain(similar, t => t.Id == "11");
        Assert.Contains(similar, t => t.Id == "15");
        Assert.True(similar.Count <= Query().Count);
    }

    [Fact]
    public void The_like_query_takes_the_seeds_tags_and_speed_or_the_segments()
    {
        var q = Query();
        var tagged = new MusicTrack("jamendo", "1", "T", "A", MediaTime.FromSeconds(200), MusicLicences.By, null, "p", "s", "d", MusicSpeed.High,
            ["a", "b", "c", "d", "e", "f", "g"]);
        var like = JamendoMusicCatalog.LikeQuery(tagged, q);
        Assert.Equal(new[] { "a", "b", "c", "d", "e", "f" }, like.MoodTags.ToArray());
        Assert.Equal((MusicSpeed.High, q.Count + 1), (like.Speed, like.Count));
        var bare = JamendoMusicCatalog.LikeQuery(tagged with { Tags = [], Speed = null }, q);
        Assert.Equal(q.MoodTags.ToArray(), bare.MoodTags.ToArray());
        Assert.Equal(q.Speed, bare.Speed);
    }

    private sealed class Fixed(string name, Func<IReadOnlyList<MusicTrack>> answer) : IMusicCatalog
    {
        public string Name => name;
        public Task<IReadOnlyList<MusicTrack>> SearchAsync(MusicQuery query, CancellationToken cancellationToken) => Task.FromResult(answer());
        public Task<IReadOnlyList<MusicTrack>> SimilarAsync(MusicTrack track, MusicQuery query, CancellationToken cancellationToken) =>
            Task.FromResult(answer());
        public Task<IReadOnlyList<MusicTrack>> FindAsync(string text, MusicQuery query, CancellationToken cancellationToken) =>
            Task.FromResult(answer());
    }

    [Theory]
    [InlineData(MusicLicences.All, "&ccnd=false")]
    [InlineData(MusicLicences.By, "&ccnd=false&ccnc=false&ccsa=false")]
    [InlineData(MusicLicences.By | MusicLicences.BySa, "&ccnd=false&ccnc=false")]
    [InlineData(MusicLicences.ByNc | MusicLicences.ByNcSa, "&ccnd=false&ccnc=true")]
    [InlineData(MusicLicences.ByNcSa, "&ccnd=false&ccnc=true&ccsa=true")]
    [InlineData(MusicLicences.By | MusicLicences.ByNcSa, "&ccnd=false")]
    public void Jamendo_filters_the_licences_itself_and_never_sends_no_derivatives(MusicLicences licences, string flags)
    {
        var catalog = new JamendoMusicCatalog(new HttpClient(), "k");
        foreach (var url in new[] { catalog.SearchUrl(Query(licences)), catalog.FindUrl("x", Query(licences)) })
            Assert.Equal(flags, string.Concat(url.Split('&').Where(p => p.StartsWith("cc", StringComparison.Ordinal)).Select(p => "&" + p)));
    }

    private static string Tags(string url) =>
        string.Join('&', url.Split('&').Where(p => p.StartsWith("tags=", StringComparison.Ordinal) || p.StartsWith("fuzzytags=", StringComparison.Ordinal)));

    [Fact]
    public void Jamendo_filters_any_tag_of_a_group_and_every_group_and_drops_the_scene_last()
    {
        var catalog = new JamendoMusicCatalog(new HttpClient(), "k");
        string[][] Steps(MusicFilter f) => catalog.SearchSteps(Query() with { Filter = f }).Select(s => s.Select(Tags).ToArray()).ToArray();

        Assert.Equal([["fuzzytags=calm+peaceful"]], Steps(MusicFilter.None));                       // the piece's own
        // A genre, no mood: the piece's tags first, then the genre alone.
        Assert.Equal([["tags=rock&fuzzytags=calm+peaceful"], ["fuzzytags=rock"]], Steps(MusicFilter.None with { Genres = ["rock"] }));
        // (rock or jazz) and (happy, epic or sad): the larger group in one request, the other's tags each in theirs.
        Assert.Equal([["tags=rock&fuzzytags=happy+epic+sad", "tags=jazz&fuzzytags=happy+epic+sad"]],
            Steps(MusicFilter.None with { Genres = ["rock", "jazz"], Moods = ["happy", "epic", "sad"] }));
        Assert.Equal(JamendoMusicCatalog.MaxCombinations,
            Steps(MusicFilter.None with { Genres = MusicFilter.AllGenres, Moods = ["happy", "epic", "sad"], Instruments = ["piano", "drums", "flute"] })[0].Length);
    }

    [Fact]
    public void Jamendo_filters_the_tempo_the_singing_and_the_sound()
    {
        var catalog = new JamendoMusicCatalog(new HttpClient(), "k");
        var filter = MusicFilter.None with { Speeds = [MusicSpeed.High, MusicSpeed.VeryHigh], Voice = MusicVoice.Female, Sound = MusicSound.Acoustic };
        var url = catalog.SearchUrl(Query() with { Filter = filter });
        Assert.Contains("&speed=high+veryhigh&vocalinstrumental=vocal&gender=female&acousticelectric=acoustic", url);
        Assert.Contains("&fuzzytags=calm+peaceful", url);
        var like = JamendoMusicCatalog.LikeQuery(T("1"), Query() with { Filter = filter with { Genres = ["rock"] } });
        Assert.Equal((MusicVoice.Female, MusicSound.Acoustic, true, true), (like.Asked.Voice, like.Asked.Sound, like.Asked.Genres.IsEmpty, like.Asked.Speeds.IsEmpty));
    }

    [Fact]
    public async Task A_country_is_looked_up_by_the_artists_in_fifties_once_and_the_next_page_read_when_too_few()
    {
        var urls = new List<string>();
        var catalog = new JamendoMusicCatalog(new HttpClient(new FakeHandler(r =>
        {
            var url = r.RequestUri!.ToString();
            lock (urls) urls.Add(url);
            if (url.Contains("artists/locations"))
            {
                // Artist n lives in Russia when n ends in 99, else in France; artist 5 has no place.
                var ids = url.Split("&id=")[1].Split('+');
                return (HttpStatusCode.OK, $"{{\"headers\":{{\"status\":\"success\"}},\"results\":[{string.Join(',', ids.Where(i => i != "5").Select(i =>
                    $"{{\"id\":\"{i}\",\"locations\":[{{\"country\":\"{(i.EndsWith("99", StringComparison.Ordinal) ? "RUS" : "FRA")}\"}}]}}"))}]}}");
            }
            var first = url.Contains("&offset=200") ? 100 : 0;
            return (HttpStatusCode.OK, $"{{\"headers\":{{\"status\":\"success\",\"results_fullcount\":999}},\"results\":[{string.Join(',', Enumerable.Range(first, 100).Select(i =>
                $"{{\"id\":\"{i}\",\"artist_id\":\"{i}\",\"duration\":200,\"audio\":\"s\",\"audiodownload\":\"d\",\"audiodownload_allowed\":true,\"license_ccurl\":\"http://creativecommons.org/licenses/by/3.0/\"}}"))}]}}");
        })), "k") { RetryDelay = TimeSpan.Zero };
        var russia = Query() with { Filter = MusicFilter.None with { Countries = ["RUS"] } };
        Assert.False(russia.Asked.IsNone);
        Assert.Equal(["99", "199"], (await catalog.SearchAsync(russia, CancellationToken.None)).Select(t => t.Id));
        Assert.Equal(2, urls.Count(u => u.Contains("/tracks/?") && u.Contains("&limit=200")));
        Assert.Equal(4, urls.Count(u => u.Contains("artists/locations")));                        // 200 artists, 50 at a time

        var france = russia with { Filter = MusicFilter.None with { Countries = ["FRA"] } };
        Assert.Equal(["0", "1"], (await catalog.SearchAsync(france, CancellationToken.None)).Select(t => t.Id));
        Assert.Equal(4, urls.Count(u => u.Contains("artists/locations")));                        // remembered
    }

    [Fact]
    public async Task Openverse_never_brings_back_a_track_jamendo_forbids_to_download()
    {
        var jamendo = new JamendoMusicCatalog(new HttpClient(new FakeHandler(_ => (HttpStatusCode.OK, JamendoAnswer))), "k");   // 13 may not be downloaded
        var picked = await new FallbackMusicCatalog(jamendo, new Fixed("O", () => [T("13"), T("77")])).SearchAsync(Query(count: 5), CancellationToken.None);
        Assert.Equal(["15", "11", "77"], picked.Select(t => t.Id));
        Assert.True(new FallbackMusicCatalog(jamendo, new Fixed("O", () => [])).HasFilters);
        Assert.False(new FallbackMusicCatalog(null, new Fixed("O", () => [])).HasFilters);
    }

    [Fact]
    public async Task With_a_filter_openverse_offers_nothing_and_jamendos_failure_is_told()
    {
        var query = Query() with { Filter = MusicFilter.None with { Genres = ["rock"] } };
        var openverse = new OpenverseMusicCatalog(new HttpClient(new FakeHandler(_ => throw new InvalidOperationException("not asked"))));
        Assert.Empty(await openverse.SearchAsync(query, CancellationToken.None));
        var refusing = new Fixed("J", () => throw new MusicCatalogException(MusicCatalogFailure.Refused, "x"));
        await Assert.ThrowsAsync<MusicCatalogException>(() => new FallbackMusicCatalog(refusing, openverse).SearchAsync(query, CancellationToken.None));
    }

    [Fact]
    public void Jamendo_finds_by_the_words_with_the_popularity()
    {
        var catalog = new JamendoMusicCatalog(new HttpClient(), "k");
        var url = catalog.FindUrl("  Groove City ", Query(popularity: MusicPopularity.Week));
        Assert.Contains("&search=Groove%20City", url);
        Assert.Contains("&boost=popularity_week", url);
        Assert.DoesNotContain("speed=", url);
    }

    [Fact]
    public async Task The_words_search_keeps_the_licences_and_drops_none_by_length()
    {
        var catalog = new JamendoMusicCatalog(new HttpClient(new FakeHandler(_ => (HttpStatusCode.OK, JamendoAnswer))), "k") { RetryDelay = TimeSpan.Zero };
        var found = await catalog.FindAsync("x", Query(MusicLicences.By), CancellationToken.None);
        Assert.Equal(["11"], found.Select(t => t.Id));   // the BY ones that may be downloaded (14 has no download link)
        Assert.Empty(await catalog.FindAsync("  ", Query(), CancellationToken.None));
    }

    private static MusicTrack T(string id) => new("jamendo", id, id, "A", MediaTime.FromSeconds(200), MusicLicences.By, null, "p", "s", "d",
        MusicSpeed.Low, []);

    [Fact]
    public async Task Too_few_from_jamendo_are_topped_up_from_openverse_each_once()
    {
        var few = new Fixed("J", () => [T("1"), T("2")]);
        var more = new Fixed("O", () => [T("2"), T("3"), T("4"), T("5"), T("6")]);
        var picked = await new FallbackMusicCatalog(few, more).SearchAsync(Query(count: 5), CancellationToken.None);
        Assert.Equal(["1", "2", "3", "4", "5"], picked.Select(t => t.Id));

        var failing = new Fixed("O", () => throw new MusicCatalogException(MusicCatalogFailure.RateLimited, "x"));
        Assert.Equal(["1", "2"], (await new FallbackMusicCatalog(few, failing).SearchAsync(Query(count: 5), CancellationToken.None)).Select(t => t.Id));

        var enough = new Fixed("J", () => [T("1"), T("2"), T("3")]);
        Assert.Equal(["1", "2", "3"],
            (await new FallbackMusicCatalog(enough, failing).SearchAsync(Query(count: 3), CancellationToken.None)).Select(t => t.Id));
    }

    private sealed class FakeHandler(Func<HttpRequestMessage, (HttpStatusCode Status, string Body)> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var (status, body) = answer(request);
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
        }
    }
}
