using System.Text;

namespace AiVideoEditor.Core.Music;

/// <summary>
/// D086 Q4: the credits of the music used — appended at the end of the export window's «Таймкоды для YouTube» text. Only the tracks
/// whose licence asks for the author (every one but CC0); each once, in the order given: «Title» — Artist (licence, its link), the
/// catalogue and the track's page (Jamendo's terms: the artist, Jamendo as the provider, a link to the track). Pure.
/// </summary>
public static class MusicCredits
{
    /// <summary>The credits block, or an empty string when no track needs one. <paramref name="header"/> is the localized first
    /// line («Музыка:»).</summary>
    public static string Text(IEnumerable<MusicTrack> tracks, string header)
    {
        ArgumentNullException.ThrowIfNull(tracks);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var lines = new List<string>();
        foreach (var t in tracks)
        {
            if (t is null || !MusicLicence.RequiresAttribution(t.Licence) || !seen.Add(t.Key)) continue;
            lines.Add($"«{t.Title}» — {t.Artist} ({t.LicenceName}, {t.LicenceUrl}) — {CatalogName(t.Source)}: {t.PageUrl}");
        }
        if (lines.Count == 0) return string.Empty;
        var sb = new StringBuilder(header);
        foreach (var line in lines) sb.Append('\n').Append(line);
        return sb.ToString();
    }

    /// <summary>The provider named in the credits: the tracks of both catalogues are Jamendo's.</summary>
    private static string CatalogName(string source) => source switch
    {
        "jamendo" => "Jamendo",
        _ => source,
    };
}
