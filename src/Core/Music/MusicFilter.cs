using System.Collections.Immutable;

namespace AiVideoEditor.Core.Music;

/// <summary>D086 amendment 5: the singing asked for.</summary>
public enum MusicVoice
{
    Any = 0,
    Instrumental = 1,
    Vocal = 2,
    Female = 3,
    Male = 4,
}

/// <summary>D086 amendment 5: the instruments' sound asked for.</summary>
public enum MusicSound
{
    Any = 0,
    Acoustic = 1,
    Electric = 2,
}

/// <summary>
/// D086 amendment 5 (the owner): what the user asks of the music beside the licence — Jamendo's own filters. Inside a group any of the
/// chosen tags fits, the groups all hold («rock or jazz» and «happy»). Nothing chosen: the piece's scene and energy decide; without a
/// mood the scene still weighs in, without a tempo the piece's.
/// </summary>
public sealed record MusicFilter(ImmutableArray<string> Genres, ImmutableArray<string> Moods, ImmutableArray<string> Instruments,
    ImmutableArray<MusicSpeed> Speeds, MusicVoice Voice = MusicVoice.Any, MusicSound Sound = MusicSound.Any,
    ImmutableArray<string> Countries = default)
{
    public static readonly MusicFilter None = new([], [], [], []);

    /// <summary>The catalogue's tags offered: those with hundreds of usable tracks (checked 2026-12-08), one of each set of synonyms.</summary>
    public static readonly ImmutableArray<string> AllGenres =
    [
        "pop", "rock", "indie", "electronic", "hiphop", "lofi", "chillout", "lounge", "ambient", "jazz", "blues", "soul", "funk", "disco", "dance",
        "house", "techno", "drumnbass", "reggae", "latin", "folk", "country", "world", "classical", "soundtrack", "punk", "metal",
    ];

    public static readonly ImmutableArray<string> AllMoods =
    [
        "calm", "happy", "positive", "fun", "energetic", "groovy", "uplifting", "motivational", "epic", "dramatic", "romantic", "dreamy",
        "emotional", "melancholic", "sad", "dark", "travel", "adventure", "nature", "summer", "sport", "party",
    ];

    public static readonly ImmutableArray<string> AllInstruments =
    [
        "piano", "acousticguitar", "electricguitar", "ukulele", "synthesizer", "drums", "strings", "violin", "orchestra", "saxophone", "trumpet",
        "flute", "accordion",
    ];

    /// <summary>D086 amendment 6: the artists' countries offered (ISO 3166-1 alpha-3, as Jamendo writes them): those with enough usable tracks.</summary>
    public static readonly ImmutableArray<string> AllCountries =
    [
        "RUS", "UKR", "BLR", "KAZ", "FRA", "USA", "DEU", "ITA", "ESP", "PRT", "GBR", "POL",
        "BGR", "GRC", "SWE", "NLD", "CHE", "ISR", "JPN", "CAN", "BRA", "ARG", "MEX",
    ];

    public bool IsNone => Genres.IsEmpty && Moods.IsEmpty && Instruments.IsEmpty && Speeds.IsEmpty && Voice == MusicVoice.Any && Sound == MusicSound.Any &&
        Countries.IsDefaultOrEmpty;

    /// <summary>What still holds for tracks similar to a chosen one: the singing, the sound and the country (its own tags and tempo lead).</summary>
    public MusicFilter ForSimilar() => None with { Voice = Voice, Sound = Sound, Countries = Countries };
}
