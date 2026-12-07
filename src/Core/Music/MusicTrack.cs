using System.Collections.Immutable;
using System.Text.RegularExpressions;
using AiVideoEditor.Core.Common;

namespace AiVideoEditor.Core.Music;

/// <summary>
/// D086 Q3: the Creative Commons licences a suggested track may carry — each one allows cutting the music and putting it to a
/// picture. The «-ND» licences (no derivatives) are never offered and have no value here. A set of them is the user's choice in
/// the general settings (all by default).
/// </summary>
[Flags]
public enum MusicLicences
{
    None = 0,
    Cc0 = 1,
    By = 2,
    BySa = 4,
    ByNc = 8,
    ByNcSa = 16,
    All = Cc0 | By | BySa | ByNc | ByNcSa,
}

/// <summary>D086 Q8: which popularity of the catalogue weighs in the order of the suggestions.</summary>
public enum MusicPopularity
{
    Month = 0,
    Week = 1,
    None = 2,
}

/// <summary>The tempo / energy class of a track — Jamendo's <c>speed</c> tag (verylow … veryhigh).</summary>
public enum MusicSpeed
{
    VeryLow = 1,
    Low = 2,
    Medium = 3,
    High = 4,
    VeryHigh = 5,
}

/// <summary>D086: the licences — their codes, links and what they ask of the video.</summary>
public static partial class MusicLicence
{
    /// <summary>The single licences in the order they are shown.</summary>
    public static readonly ImmutableArray<MusicLicences> Each =
        [MusicLicences.Cc0, MusicLicences.By, MusicLicences.BySa, MusicLicences.ByNc, MusicLicences.ByNcSa];

    /// <summary>The licence of a Creative Commons code («by», «by-nc-sa», «cc0», «pdm» …), or null for one never offered (any
    /// «-nd», an unknown code).</summary>
    public static MusicLicences? FromCode(string? code) => code?.Trim().ToLowerInvariant() switch
    {
        "cc0" or "zero" or "pdm" or "publicdomain" => MusicLicences.Cc0,
        "by" => MusicLicences.By,
        "by-sa" => MusicLicences.BySa,
        "by-nc" => MusicLicences.ByNc,
        "by-nc-sa" => MusicLicences.ByNcSa,
        _ => null,
    };

    /// <summary>The licence and its version of a Creative Commons link (<c>http://creativecommons.org/licenses/by-nc-sa/3.0/</c>,
    /// <c>…/publicdomain/zero/1.0/</c>), or null.</summary>
    public static (MusicLicences Licence, string? Version)? FromUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        var m = LicenceUrl().Match(url);
        if (!m.Success) return null;
        var licence = m.Groups["kind"].Value.Equals("publicdomain", StringComparison.OrdinalIgnoreCase)
            ? MusicLicences.Cc0                               // …/publicdomain/zero/1.0/, …/publicdomain/mark/1.0/
            : FromCode(m.Groups["code"].Value);
        return licence is { } l ? (l, m.Groups["ver"].Success ? m.Groups["ver"].Value : null) : null;
    }

    [GeneratedRegex(@"creativecommons\.org/(?<kind>licenses|publicdomain)/(?<code>[a-z-]+)(?:/(?<ver>\d+(?:\.\d+)?))?", RegexOptions.IgnoreCase)]
    private static partial Regex LicenceUrl();

    /// <summary>The short name shown and written in the credits («CC BY-NC-SA 3.0»).</summary>
    public static string Name(MusicLicences licence, string? version = null)
    {
        var code = licence switch
        {
            MusicLicences.Cc0 => "CC0",
            MusicLicences.By => "CC BY",
            MusicLicences.BySa => "CC BY-SA",
            MusicLicences.ByNc => "CC BY-NC",
            MusicLicences.ByNcSa => "CC BY-NC-SA",
            _ => throw new ArgumentOutOfRangeException(nameof(licence), licence, "A single offered licence."),
        };
        return string.IsNullOrWhiteSpace(version) ? code : $"{code} {version}";
    }

    /// <summary>The licence's deed link.</summary>
    public static string Url(MusicLicences licence, string? version = null)
    {
        if (licence == MusicLicences.Cc0) return $"https://creativecommons.org/publicdomain/zero/{version ?? "1.0"}/";
        var code = licence switch
        {
            MusicLicences.By => "by",
            MusicLicences.BySa => "by-sa",
            MusicLicences.ByNc => "by-nc",
            MusicLicences.ByNcSa => "by-nc-sa",
            _ => throw new ArgumentOutOfRangeException(nameof(licence), licence, "A single offered licence."),
        };
        return $"https://creativecommons.org/licenses/{code}/{version ?? "4.0"}/";
    }

    /// <summary>D086 Q4: the video must name the track's author (every licence but CC0).</summary>
    public static bool RequiresAttribution(MusicLicences licence) => licence != MusicLicences.Cc0;

    /// <summary>Not for a monetised video (NC).</summary>
    public static bool NonCommercial(MusicLicences licence) => licence is MusicLicences.ByNc or MusicLicences.ByNcSa;

    /// <summary>The video must be released under the same licence (SA).</summary>
    public static bool ShareAlike(MusicLicences licence) => licence is MusicLicences.BySa or MusicLicences.ByNcSa;
}

/// <summary>
/// D086: a track of a free catalogue — what the suggestion list shows, plays and the credits name. <see cref="StreamUrl"/> is for
/// listening only; <see cref="DownloadUrl"/> is null where the catalogue does not allow the file to be taken.
/// </summary>
public sealed record MusicTrack(
    string Source,
    string Id,
    string Title,
    string Artist,
    MediaTime Duration,
    MusicLicences Licence,
    string? LicenceVersion,
    string PageUrl,
    string StreamUrl,
    string? DownloadUrl,
    MusicSpeed? Speed,
    ImmutableArray<string> Tags,
    string? ArtistId = null)
{
    /// <summary>The track's licence's short name.</summary>
    public string LicenceName => MusicLicence.Name(Licence, LicenceVersion);

    /// <summary>The track's licence's link.</summary>
    public string LicenceUrl => MusicLicence.Url(Licence, LicenceVersion);

    /// <summary>The key of a track across catalogues (Openverse serves Jamendo's tracks: the same Jamendo id).</summary>
    public string Key => $"{Source}:{Id}";
}

/// <summary>D086: what a segment of the footage asks of the catalogue.</summary>
public sealed record MusicQuery(
    MusicSpeed Speed,
    ImmutableArray<string> MoodTags,
    MusicLicences Licences,
    MusicPopularity Popularity,
    MediaTime MinDuration,
    int Count = 5,
    ImmutableHashSet<string>? Exclude = null,
    MusicFilter? Filter = null)
{
    /// <summary>D086 amendment 5: the user's filter (none: the piece decides).</summary>
    public MusicFilter Asked => Filter ?? MusicFilter.None;

    /// <summary>D086 amendment 1: the tracks never offered again (the window's other segments already show them) — by <see cref="MusicTrack.Key"/>.</summary>
    public bool Excludes(MusicTrack track) => Exclude is { } e && e.Contains(track.Key);
}

/// <summary>Why a catalogue could not answer.</summary>
public enum MusicCatalogFailure
{
    /// <summary>No connection, a timeout.</summary>
    Offline,

    /// <summary>The service refused (a suspended key, an error answer).</summary>
    Refused,

    /// <summary>Too many requests for now.</summary>
    RateLimited,
}

public sealed class MusicCatalogException(MusicCatalogFailure failure, string message, Exception? inner = null)
    : Exception(message, inner)
{
    public MusicCatalogFailure Failure { get; } = failure;
}

/// <summary>D086: a free music catalogue (Jamendo, Openverse).</summary>
public interface IMusicCatalog
{
    /// <summary>The catalogue's name, as the credits and the log write it.</summary>
    string Name { get; }

    /// <summary>D086 amendment 7: the catalogue knows <see cref="MusicFilter"/>.</summary>
    bool HasFilters => false;

    /// <summary>D086 amendment 7: the catalogue said that <paramref name="track"/> may not be downloaded.</summary>
    bool Forbids(MusicTrack track) => false;

    /// <summary>The tracks fitting <paramref name="query"/>, best first, only of its licences. Throws
    /// <see cref="MusicCatalogException"/>.</summary>
    Task<IReadOnlyList<MusicTrack>> SearchAsync(MusicQuery query, CancellationToken cancellationToken);

    /// <summary>D086 amendment 2: the tracks matching the user's words (a title, an artist), best first, only of
    /// <paramref name="query"/>'s licences (its speed and moods are not asked). Throws <see cref="MusicCatalogException"/>.</summary>
    Task<IReadOnlyList<MusicTrack>> FindAsync(string text, MusicQuery query, CancellationToken cancellationToken);

    /// <summary>Tracks similar to <paramref name="track"/>, only of <paramref name="query"/>'s licences, without the track itself.
    /// Throws <see cref="MusicCatalogException"/>.</summary>
    Task<IReadOnlyList<MusicTrack>> SimilarAsync(MusicTrack track, MusicQuery query, CancellationToken cancellationToken);
}
