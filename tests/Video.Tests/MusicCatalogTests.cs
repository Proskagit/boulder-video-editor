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
          "license_ccurl":"http://creativecommons.org/licenses/by/4.0/","musicinfo":{"speed":"low"}}]}
        """;

    [Fact]
    public void Jamendo_answer_keeps_the_offered_licences_and_the_allowed_downloads()
    {
        using var doc = JsonDocument.Parse(JamendoAnswer);
        var tracks = JamendoMusicCatalog.Parse(doc.RootElement);
        Assert.Equal(["11", "13", "14"], tracks.Select(t => t.Id));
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
        Assert.Equal(["13", "11"], picked.Select(t => t.Id));                  // 13 is «low»; 14 shorter than 60 s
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
        var answer = JamendoAnswer.Replace("\"id\":\"13\"", "\"id\":\"11b\"");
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

    private sealed class FakeHandler(Func<HttpRequestMessage, (HttpStatusCode Status, string Body)> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var (status, body) = answer(request);
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
        }
    }
}
