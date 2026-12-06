using System.Net;
using System.Text.Json;
using AiVideoEditor.Core.Music;

namespace AiVideoEditor.Infrastructure.Music;

/// <summary>D086: one GET of a catalogue's JSON with its failures mapped to <see cref="MusicCatalogException"/>.</summary>
internal static class MusicHttp
{
    public static async Task<JsonDocument> GetJsonAsync(HttpClient http, string url, string catalog, CancellationToken ct)
    {
        HttpResponseMessage response;
        try
        {
            response = await http.GetAsync(url, HttpCompletionOption.ResponseContentRead, ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or TimeoutException)
        {
            throw new MusicCatalogException(MusicCatalogFailure.Offline, $"{catalog}: no connection ({e.Message}).", e);
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                throw new MusicCatalogException(MusicCatalogFailure.RateLimited, $"{catalog}: too many requests.");
            if (!response.IsSuccessStatusCode)
                throw new MusicCatalogException(MusicCatalogFailure.Refused, $"{catalog}: HTTP {(int)response.StatusCode}.");
            try
            {
                var stream = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
                return await JsonDocument.ParseAsync(stream, cancellationToken: ct).ConfigureAwait(false);
            }
            catch (JsonException e)
            {
                throw new MusicCatalogException(MusicCatalogFailure.Refused, $"{catalog}: not a JSON answer.", e);
            }
        }
    }

    public static string? Str(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v)
            ? v.ValueKind switch
            {
                JsonValueKind.String => v.GetString(),
                JsonValueKind.Number => v.GetRawText(),
                _ => null,
            }
            : null;

    /// <summary>A text field with its HTML entities decoded (Jamendo writes «&amp;amp;», «&amp;#039;» into titles and names).</summary>
    public static string? Text(JsonElement e, string name) =>
        Str(e, name) is { } s ? System.Net.WebUtility.HtmlDecode(s).Trim() : null;

    public static double? Num(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v)
            ? v.ValueKind switch
            {
                JsonValueKind.Number => v.GetDouble(),
                JsonValueKind.String when double.TryParse(v.GetString(), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var d) => d,
                _ => null,
            }
            : null;

    public static MusicSpeed? SpeedOf(string? word) => word?.Trim().ToLowerInvariant() switch
    {
        "verylow" => MusicSpeed.VeryLow,
        "low" => MusicSpeed.Low,
        "medium" => MusicSpeed.Medium,
        "high" => MusicSpeed.High,
        "veryhigh" => MusicSpeed.VeryHigh,
        _ => null,
    };

    public static string Word(MusicSpeed speed) => speed switch
    {
        MusicSpeed.VeryLow => "verylow",
        MusicSpeed.Low => "low",
        MusicSpeed.Medium => "medium",
        MusicSpeed.High => "high",
        _ => "veryhigh",
    };

    /// <summary>The downloadable tracks of <paramref name="query"/>'s licences, each once, at most its count; those of its speed first (the
    /// catalogue's own order kept within each group).</summary>
    public static IReadOnlyList<MusicTrack> Pick(IEnumerable<MusicTrack> tracks, MusicQuery query, string? exceptKey = null)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        // A track that may not be downloaded can't be applied (D086 step 4): never offered.
        var allowed = tracks.Where(t => (query.Licences & t.Licence) != 0 && t.Duration >= query.MinDuration && t.DownloadUrl is not null &&
                                        t.Key != exceptKey && !query.Excludes(t) && seen.Add(t.Key)).ToList();
        return allowed.Where(t => t.Speed == query.Speed)
            .Concat(allowed.Where(t => t.Speed != query.Speed))
            .Take(query.Count)
            .ToList();
    }
}
