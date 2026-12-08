using AiVideoEditor.Core.Localization;
using AiVideoEditor.Core.Subtitles;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AiVideoEditor.Vision.Speech;

/// <summary>
/// D087 §2: the pinned speech model — OpenAI's Whisper large-v3-turbo (MIT) as whisper.cpp's q5_0 file. Not part of the models package
/// (D070): <see cref="WhisperModelStore"/> downloads it when the user first asks for subtitles and agrees.
/// </summary>
public static class WhisperModel
{
    public const string Id = "whisper-v1";
    public const string FolderName = "whisper-v1";

    public static readonly HoldModelFile ModelFile =
        new("ggml-large-v3-turbo-q5_0.bin", 574_041_195, "394221709cd5ad1f40c46e6031ca61bce88931e6e088c188294c6d5a55ffa7e2");

    public const string Url =
        "https://huggingface.co/ggerganov/whisper.cpp/resolve/5359861c739e955e79d9a303bcbc70fb988958b1/ggml-large-v3-turbo-q5_0.bin";
}

/// <summary>The model's file in the models folder: downloaded beside its place (<c>.part</c>, continued after a break), checked by its
/// SHA-256, then moved there — a file under the model's name is always a checked one.</summary>
public sealed class WhisperModelStore(string folder, HttpClient http, ILogger<WhisperModelStore>? logger = null, HoldModelFile? file = null) : ISpeechModelStore
{
    private static readonly TimeSpan Stall = TimeSpan.FromSeconds(60);
    private readonly ILogger _logger = (ILogger?)logger ?? NullLogger.Instance;
    private readonly HoldModelFile _file = file ?? WhisperModel.ModelFile;

    public string FilePath => Path.Combine(folder, _file.Name);

    public long Bytes => _file.Length;

    public bool IsInstalled => new FileInfo(FilePath) is { Exists: true } info && info.Length == _file.Length;

    public async Task DownloadAsync(IProgress<double>? progress, CancellationToken ct)
    {
        if (IsInstalled) return;
        var part = FilePath + ".part";
        try
        {
            Directory.CreateDirectory(folder);
            if (new FileInfo(part) is { Exists: true } old && old.Length > _file.Length) old.Delete();
            if (!File.Exists(part) || new FileInfo(part).Length < _file.Length) await FetchAsync(part, progress, ct).ConfigureAwait(false);
            string hash;
            await using (var stream = File.OpenRead(part))
                hash = Convert.ToHexString(await System.Security.Cryptography.SHA256.HashDataAsync(stream, ct).ConfigureAwait(false));
            if (!string.Equals(hash, _file.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                File.Delete(part);
                throw new SpeechRecognitionException(Messages.Speech_ModelDamaged);
            }
            File.Move(part, FilePath, overwrite: true);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or UnauthorizedAccessException ||
                                   (ex is OperationCanceledException && !ct.IsCancellationRequested))
        {
            _logger.LogWarning(ex, "Subtitles: the speech model was not downloaded.");
            throw new SpeechRecognitionException(string.Format(Messages.Speech_DownloadFailed, ex.Message), ex);
        }
    }

    private async Task FetchAsync(string part, IProgress<double>? progress, CancellationToken ct)
    {
        var have = File.Exists(part) ? new FileInfo(part).Length : 0;
        using var request = new HttpRequestMessage(HttpMethod.Get, WhisperModel.Url);
        if (have > 0) request.Headers.Range = new System.Net.Http.Headers.RangeHeaderValue(have, null);
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        if (response.StatusCode != System.Net.HttpStatusCode.PartialContent) have = 0;
        await using var source = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        await using var target = new FileStream(part, have > 0 ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.None);
        var buffer = new byte[1 << 18];
        using var stall = CancellationTokenSource.CreateLinkedTokenSource(ct);
        while (true)
        {
            stall.CancelAfter(Stall);
            var read = await source.ReadAsync(buffer, stall.Token).ConfigureAwait(false);
            if (read == 0) break;
            await target.WriteAsync(buffer.AsMemory(0, read), ct).ConfigureAwait(false);
            have += read;
            progress?.Report(Math.Min(1, have / (double)_file.Length));
        }
        if (have < _file.Length) throw new IOException($"{have} / {_file.Length}");
    }
}
