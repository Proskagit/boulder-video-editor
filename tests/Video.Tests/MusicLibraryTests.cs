using System.Collections.Immutable;
using System.Net;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Music;
using AiVideoEditor.Infrastructure.Music;
using Xunit;

namespace AiVideoEditor.Video.Tests;

/// <summary>D086 step 4: the downloads (complete files only, kept once there), the credits beside them, the file names.</summary>
public sealed class MusicLibraryTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "aive-music-lib", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try { Directory.Delete(_folder, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    private static MusicTrack Track(string? download = "https://d/1") => new("jamendo", "1655687", "Calm: Space?", "Mr \"X\"",
        MediaTime.FromSeconds(290), MusicLicences.ByNcSa, "3.0", "https://www.jamendo.com/track/1655687", "https://s/1", download,
        MusicSpeed.Low, ImmutableArray<string>.Empty);

    private sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(answer(request));
        }
    }

    private static HttpResponseMessage Bytes(int n) => new(HttpStatusCode.OK) { Content = new ByteArrayContent(new byte[n]) };

    [Fact]
    public void The_file_name_has_the_artist_the_title_and_the_id_without_forbidden_characters()
    {
        var name = MusicLibrary.FileNameOf(Track());
        Assert.Equal("Mr _X_ – Calm_ Space_ [jamendo 1655687].mp3", name);
        Assert.DoesNotContain(name, c => Path.GetInvalidFileNameChars().Contains(c));
    }

    [Fact]
    public async Task A_download_is_written_once_with_its_credits()
    {
        var handler = new Handler(_ => Bytes(1000));
        var library = new MusicLibrary(new HttpClient(handler));
        var path = await library.DownloadAsync(Track(), _folder, CancellationToken.None);
        Assert.Equal(1000, new FileInfo(path).Length);
        Assert.Empty(Directory.GetFiles(_folder, "*.part"));
        var credits = library.CreditsOf(path);
        Assert.NotNull(credits);
        Assert.Equal(("1655687", "Calm: Space?", "Mr \"X\"", MusicLicences.ByNcSa, "3.0", "https://www.jamendo.com/track/1655687"),
            (credits!.Id, credits.Title, credits.Artist, credits.Licence, credits.LicenceVersion, credits.PageUrl));
        Assert.Equal(path, await library.DownloadAsync(Track(), _folder, CancellationToken.None));
        Assert.Equal(1, handler.Calls);                                     // there already: not downloaded again
        Assert.Null(library.CreditsOf(Path.Combine(_folder, "other.mp3")));
    }

    [Fact]
    public async Task Refusals_and_failures_leave_no_file()
    {
        var refused = new MusicLibrary(new HttpClient(new Handler(_ => new HttpResponseMessage(HttpStatusCode.Forbidden))));
        Assert.Equal(MusicCatalogFailure.Refused,
            (await Assert.ThrowsAsync<MusicCatalogException>(() => refused.DownloadAsync(Track(), _folder, CancellationToken.None))).Failure);
        Assert.Equal(MusicCatalogFailure.Refused,
            (await Assert.ThrowsAsync<MusicCatalogException>(() => refused.DownloadAsync(Track(download: null), _folder, CancellationToken.None))).Failure);
        var offline = new MusicLibrary(new HttpClient(new Handler(_ => throw new HttpRequestException("no route"))));
        Assert.Equal(MusicCatalogFailure.Offline,
            (await Assert.ThrowsAsync<MusicCatalogException>(() => offline.DownloadAsync(Track(), _folder, CancellationToken.None))).Failure);
        Assert.False(Directory.Exists(_folder) && Directory.EnumerateFiles(_folder).Any());
    }

    [Fact]
    public void The_folder_is_the_projects_music_or_the_users_own()
    {
        var library = new MusicLibrary(new HttpClient(), userFolder: @"C:\u\music");
        Assert.Equal(Path.Combine(@"C:\p", MusicLibrary.ProjectSubfolder), library.FolderFor(@"C:\p"));
        Assert.Equal(@"C:\u\music", library.FolderFor(null));
    }
}
