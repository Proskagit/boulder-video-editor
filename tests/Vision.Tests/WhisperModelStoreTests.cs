using System.Net;
using System.Security.Cryptography;
using AiVideoEditor.Core.Subtitles;
using AiVideoEditor.Vision;
using AiVideoEditor.Vision.Speech;
using Xunit;

namespace AiVideoEditor.Vision.Tests;

/// <summary>D087 §2: the speech model's download — checked, continued after a break, never installed damaged. And a worker that can't
/// start is a message, not a crash.</summary>
public sealed class WhisperModelStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "aive-whisper-tests", Guid.NewGuid().ToString("N"));
    private readonly byte[] _model = Enumerable.Range(0, 100_000).Select(i => (byte)(i * 7)).ToArray();

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch (IOException) { }
    }

    private sealed class Server(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
    {
        public List<long?> From { get; } = new();

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            From.Add(request.Headers.Range?.Ranges.Single().From);
            return Task.FromResult(answer(request));
        }
    }

    private WhisperModelStore Store(Server server) =>
        new(_dir, new HttpClient(server), file: new HoldModelFile("m.bin", _model.Length, Convert.ToHexString(SHA256.HashData(_model))));

    private static HttpResponseMessage Body(byte[] bytes, HttpStatusCode code = HttpStatusCode.OK) => new(code) { Content = new ByteArrayContent(bytes) };

    [Fact]
    public async Task A_broken_download_continues_where_it_stopped()
    {
        var calls = 0;
        var server = new Server(r => ++calls == 1 ? Body(_model[..40_000]) : Body(_model[(int)r.Headers.Range!.Ranges.Single().From!..], HttpStatusCode.PartialContent));
        var store = Store(server);

        await Assert.ThrowsAsync<SpeechRecognitionException>(() => store.DownloadAsync(null, default));
        Assert.False(store.IsInstalled);
        await store.DownloadAsync(null, default);

        Assert.Equal([null, 40_000L], server.From);
        Assert.True(store.IsInstalled);
        Assert.Equal(_model, File.ReadAllBytes(store.FilePath));
        Assert.Single(Directory.GetFiles(_dir));
    }

    [Fact]
    public async Task A_server_without_ranges_starts_over()
    {
        var calls = 0;
        var store = Store(new Server(_ => Body(++calls == 1 ? _model[..40_000] : _model)));

        await Assert.ThrowsAsync<SpeechRecognitionException>(() => store.DownloadAsync(null, default));
        await store.DownloadAsync(null, default);

        Assert.Equal(_model, File.ReadAllBytes(store.FilePath));
    }

    [Fact]
    public async Task A_damaged_file_is_deleted_and_no_network_is_a_message()
    {
        var store = Store(new Server(_ => Body(new byte[_model.Length])));
        await Assert.ThrowsAsync<SpeechRecognitionException>(() => store.DownloadAsync(null, default));
        Assert.Empty(Directory.GetFiles(_dir));

        await Assert.ThrowsAsync<SpeechRecognitionException>(() => Store(new Server(_ => throw new HttpRequestException("no route"))).DownloadAsync(null, default));
    }

    [Fact]
    public async Task A_worker_that_cannot_start_or_dies_is_a_message()
    {
        foreach (var exe in new[] { Path.Combine(_dir, "missing.exe"), Path.Combine(Environment.SystemDirectory, "where.exe") })
            await Assert.ThrowsAsync<SpeechRecognitionException>(() => new WhisperRecognizer("m", exe)
                .RecognizeAsync("p", [new SpeechChunk(0, 16000, [(0, 16000)])], SpeechLanguage.Auto, SpeechLanguage.Russian, [], _ => { }, (_, _) => { }, default));
    }
}
