using System.Collections.Immutable;
using AiVideoEditor.Core.Audio;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Composition;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Subtitles;
using Xunit;

namespace AiVideoEditor.Core.Tests;

/// <summary>D087 §3–§4: the pieces given to the speech model, what of its answer is kept, the subtitles made of it and the .srt.</summary>
public class SubtitleRulesTests
{
    private static MediaTime S(double seconds) => MediaTime.FromSeconds(seconds);

    private static SpeechChunk Chunk(double from, double to, params (double From, double To)[] speech) =>
        new((long)(from * 16000), (long)(to * 16000), (speech.Length == 0 ? [(from, to)] : speech).Select(s => ((long)(s.From * 16000), (long)(s.To * 16000))).ToImmutableArray());

    private static RecognizedPhrase Heard(double from, double to, string text, double probability = 0.9, params RecognizedToken[] tokens) => new(from, to, text, probability, tokens);

    [Fact]
    public void Only_the_detected_speech_is_cut_into_pieces_near_ones_joined()
    {
        // 32 ms windows: speech at 1–2 s, 4–5 s (near) and 20–21 s.
        var windows = new float[30 * 16000 / 512];
        foreach (var (from, to) in new[] { (1.0, 2.0), (4.0, 5.0), (20.0, 21.0) })
            for (var i = (int)(from / 0.032); i < (int)(to / 0.032); i++) windows[i] = 0.9f;

        var chunks = SpeechRules.Chunks(new SpeechActivity(windows), 30 * 16000);

        Assert.Equal(2, chunks.Count);
        Assert.Equal(2, chunks[0].Speech.Length);
        Assert.InRange(chunks[0].Start / 16000.0, 0.3, 1.0);
        Assert.InRange(chunks[0].End / 16000.0, 5.0, 6.0);
        Assert.InRange(chunks[1].Start / 16000.0, 19.0, 20.0);
        Assert.Empty(SpeechRules.Chunks(new SpeechActivity(new float[100]), 51200));
    }

    [Theory]
    [InlineData("Субтитры сделал DimaTorzok")]
    [InlineData("Продолжение следует...")]
    [InlineData("*music*")]
    [InlineData("[смех]")]
    [InlineData("...")]
    [InlineData("Thanks for watching!")]
    public void Invented_lines_and_sounds_are_dropped(string text) =>
        Assert.Empty(SpeechRules.Phrases(Chunk(0, 5), [Heard(0, 2, text)]));

    [Fact]
    public void Doubtful_phrases_and_loops_are_dropped_real_ones_kept_inside_the_detected_speech()
    {
        var phrases = SpeechRules.Phrases(Chunk(10, 20, (12, 14), (17, 19)),
            [Heard(0, 3, " Держи верёвку "), Heard(3, 4, "шум", 0.1), Heard(4.5, 6.5, "В тишине"), Heard(7, 7.5, "Давай!"), Heard(7.5, 8, "Давай!"), Heard(8, 8.5, "Давай!")]);

        Assert.Equal(["Держи верёвку", "Давай!", "Давай!"], phrases.Select(p => p.Text));
        Assert.Equal((S(12), S(13)), (phrases[0].Words[0].Start, phrases[0].Words[^1].End));   // stretched back over the silence
    }

    [Fact]
    public void A_lone_thanks_is_the_models_invention()
    {
        Assert.Empty(SpeechRules.Phrases(Chunk(0, 5), [Heard(0, 1, "Спасибо.", 0.9)]));
        Assert.Empty(SpeechRules.Phrases(Chunk(0, 5), [Heard(0, 1, "Thank you.", 0.9)]));
        Assert.Single(SpeechRules.Phrases(Chunk(0, 5), [Heard(0, 1, "- Ой, спасибо. - Ладно.", 0.8)]));
        Assert.Equal(2, SpeechRules.Phrases(Chunk(0, 5), [Heard(0, 1, "Я тебе верю", 0.8), Heard(1, 2, "Спасибо.", 0.6)]).Count);
    }

    [Fact]
    public void A_second_of_noise_does_not_make_a_russian_file_english()
    {
        // The owner's files (D087 §10): the pieces' languages, probabilities and lengths.
        Assert.Equal("ru", SpeechRules.Language([("ru", 0.99, 24.5), ("en", 0.8, 2.5), ("ko", 0.45, 1.4), ("en", 0.73, 0.9), ("en", 0.72, 0.9)], "ru"));
        Assert.Equal("ru", SpeechRules.Language([("ru", 0.93, 4.4), ("en", 0.71, 0.8), ("en", 0.85, 0.7)], "en"));
        Assert.Equal("ru", SpeechRules.Language([("en", 0.53, 0.8)], "ru"));
        Assert.Equal("en", SpeechRules.Language([("en", 0.95, 4), ("ru", 0.5, 1)], "ru"));
        Assert.Equal("en", SpeechRules.Language([], "en"));
    }

    [Fact]
    public void A_few_doubtful_words_over_a_long_noise_are_dropped()
    {
        Assert.Empty(SpeechRules.Phrases(Chunk(0, 30), [Heard(0, 29.7, "Вода, вода!", 0.49)]));
        Assert.Single(SpeechRules.Phrases(Chunk(0, 30), [Heard(0, 29.7, "Вода, вода!", 0.8)]));
        Assert.Single(SpeechRules.Phrases(Chunk(0, 30), [Heard(0, 4, "Вода, вода!", 0.49)]));
    }

    [Fact]
    public void A_word_stretched_over_a_noise_is_shown_two_seconds_beside_its_neighbour()
    {
        var phrase = SpeechRules.Phrases(Chunk(0, 20), [Heard(0, 20, "иди попробуй", 0.9, new(" иди", 0, 10), new(" попробуй", 10, 20))]).Single();

        Assert.Equal([(S(8), S(10)), (S(10), S(12))], phrase.Words.Select(w => (w.Start, w.End)));
        var alone = SpeechRules.Phrases(Chunk(0, 5), [Heard(0, 4.6, "Вулкан.", 0.72)]).Single().Words.Single();
        Assert.Equal((S(0), S(2)), (alone.Start, alone.End));
    }

    [Fact]
    public void A_first_phrase_stretched_over_an_earlier_noise_starts_where_it_can_be_said()
    {
        var chunk = Chunk(40, 50, (40, 40.7), (46, 48));

        Assert.Equal(S(46), SpeechRules.Phrases(chunk, [Heard(0, 8, "Ну я правда уток снимаю")]).Single().Words[0].Start);
        // Too long for the last piece alone: the earlier one is a part of it.
        Assert.Equal(S(40), SpeechRules.Phrases(chunk, [Heard(0, 8, "Ну я правда уток снимаю и никуда отсюда не пойду")]).Single().Words[0].Start);
    }

    [Fact]
    public void Words_take_their_tokens_times_also_when_a_token_is_a_part_of_a_word()
    {
        var phrase = SpeechRules.Phrases(Chunk(0, 5), [Heard(0, 4, " Давай руку", 0.9, new(" Да", 0.5, 0.8), new("вай", 0.8, 1), new(" руку", 3, 3.5))]).Single();

        Assert.Equal([(S(0.5), S(1)), (S(3), S(3.5))], phrase.Words.Select(w => (w.Start, w.End)));
    }

    private static VideoClip Clip(Guid asset, double at, double sourceIn, double seconds, ClipSpeed? speed = null) => new()
    {
        MediaAssetId = asset, TimelineStart = S(at), Duration = S(seconds), SourceIn = S(sourceIn),
        SourceOut = S(sourceIn + seconds * (speed?.Numerator ?? 1) / (speed?.Denominator ?? 1)), Speed = speed ?? ClipSpeed.Normal
    };

    private static readonly ClipSpeed Twice = ClipSpeed.TryFromRatio(2, 1, out var twice) ? twice : throw new InvalidOperationException();

    private static SpokenPhrase Said(double from, double each, string text) =>
        new(text.Split(' ').Select((w, i) => new SpokenWord(w, S(from + i * each), S(from + (i + 1) * each))).ToImmutableArray());

    private static IReadOnlyList<SubtitleCue> Cues(IEnumerable<VideoClip> clips, Guid asset, params SpokenPhrase[] phrases) =>
        SubtitleBuilder.Cues(clips, new Dictionary<Guid, IReadOnlyList<SpokenPhrase>> { [asset] = phrases }, 42);

    [Fact]
    public void A_cut_and_a_speed_put_each_word_where_it_sounds()
    {
        var asset = Guid.NewGuid();
        // «раз два три четыре» at 10–14 s; the first clip ends in the middle (12 s), the second plays the rest twice as fast.
        var cues = Cues([Clip(asset, 0, 8, 4), Clip(asset, 4, 12, 2, Twice)], asset, Said(10, 1, "раз два три четыре"));

        Assert.Equal([new SubtitleCue(S(2), S(4), "раз два"), new SubtitleCue(S(4), S(5), "три четыре")], cues);
    }

    [Fact]
    public void A_long_phrase_is_split_to_two_lines_and_six_seconds_and_nothing_is_lost()
    {
        var asset = Guid.NewGuid();
        var text = string.Join(' ', Enumerable.Range(0, 60).Select(i => "слово" + i));

        var cues = Cues([Clip(asset, 0, 0, 60)], asset, Said(1, 0.5, text));

        Assert.Equal(text, string.Join(' ', cues.Select(c => c.Text)));
        Assert.All(cues, c =>
        {
            Assert.True((c.End - c.Start).TotalSeconds <= 6.6, c.ToString());
            Assert.True(SubtitleLayout.Wrap(c.Text, 42).Split('\n') is { Length: <= 2 } lines && lines.All(l => l.Length <= 42), c.Text);
        });
        Assert.All(cues.Zip(cues.Skip(1)), p => Assert.True(p.First.End <= p.Second.Start));
    }

    [Fact]
    public void A_short_word_stays_a_second_unless_the_next_one_comes()
    {
        var asset = Guid.NewGuid();
        var cues = Cues([Clip(asset, 0, 0, 20)], asset, Said(1, 0.2, "Да"), Said(5, 0.2, "Нет"), Said(5.5, 2, "Ладно"));

        Assert.Equal([(S(1), S(2)), (S(5), S(5.5)), (S(5.5), S(7.5))], cues.Select(c => (c.Start, c.End)));
    }

    [Fact]
    public void A_short_word_at_the_cut_never_runs_into_the_next_clip()
    {
        var asset = Guid.NewGuid();
        var cue = Assert.Single(Cues([Clip(asset, 0, 0, 10)], asset, Said(9.7, 0.2, "Да!")));

        Assert.Equal((S(9), S(10)), (cue.Start, cue.End));
    }

    [Fact]
    public void Words_the_model_gave_no_time_are_still_shown()
    {
        var asset = Guid.NewGuid();
        var late = new SpokenPhrase([new SpokenWord("Давай!", S(5), S(5))]);

        var cues = Cues([Clip(asset, 0, 0, 20)], asset, Said(3, 1, "Держи крепче"), late);

        Assert.Equal("Держи крепче Давай!", string.Join(' ', cues.Select(c => c.Text)));
        Assert.All(cues, c => Assert.True(c.End > c.Start));
    }

    [Fact]
    public void A_portrait_subtitle_has_two_lines_at_most_and_two_voices_at_once_are_both_kept()
    {
        var asset = Guid.NewGuid();
        var text = string.Join(' ', Enumerable.Repeat("перепрохождение маршрута и ещё одно длинное предложение", 4));
        var phrases = new Dictionary<Guid, IReadOnlyList<SpokenPhrase>> { [asset] = [Said(1, 0.4, text)] };
        Assert.All(SubtitleBuilder.Cues([Clip(asset, 0, 0, 60)], phrases, 24), c => Assert.InRange(SubtitleLayout.Wrap(c.Text, 24).Split('\n').Length, 1, 2));

        var (first, second) = ("один голос говорит свою длинную фразу", "другой голос говорит совсем другую фразу");
        phrases[asset] = [Said(1, 0.5, first), Said(1.1, 0.5, second)];
        var cues = SubtitleBuilder.Cues([Clip(asset, 0, 0, 60)], phrases, 24);
        foreach (var word in (first + " " + second).Split(' ')) Assert.Contains(cues, c => c.Text.Contains(word));
        Assert.All(cues, c => Assert.InRange(SubtitleLayout.Wrap(c.Text, 24).Split('\n').Length, 1, 2));
        Assert.All(cues.Zip(cues.Skip(1)), p => Assert.True(p.First.End <= p.Second.Start));
    }

    [Fact]
    public void A_word_longer_than_the_line_takes_a_line_of_its_own_and_no_other_does() =>
        Assert.Equal("это и есть\nперепрохождение\nтой трассы", SubtitleLayout.Wrap("это и есть перепрохождение той трассы", 12));

    [Fact]
    public void Real_speech_with_an_invented_lines_words_is_kept() =>
        Assert.Single(SpeechRules.Phrases(Chunk(0, 5), [Heard(0, 4, "Ну всё, ребята, спасибо за просмотр, увидимся в зале")]));

    [Fact]
    public void The_lines_fit_a_portrait_canvas_too()
    {
        var portrait = new FrameSize(1080, 1920);
        var line = SubtitleLayout.LineLength(portrait, SubtitleLayout.FontSize(portrait));

        Assert.InRange(line, 20, 30);
        Assert.Equal(42, SubtitleLayout.LineLength(new FrameSize(1920, 1080), 48));
        Assert.Equal("раз два\nтри четыре", SubtitleLayout.Wrap("раз два  три четыре", 10));
        Assert.Equal("коротко", SubtitleLayout.Wrap("коротко", 42));
    }

    [Fact]
    public void Nothing_selected_takes_the_heard_videos_a_music_only_when_selected()
    {
        MediaAsset Asset(MediaKind kind, string? codec = "aac") => new() { FilePath = kind + ".x", Kind = kind, Metadata = new MediaMetadata { Duration = S(60), AudioCodec = codec } };
        var (video, silent, music) = (Asset(MediaKind.Video), Asset(MediaKind.Video, null), Asset(MediaKind.Audio));
        var heard = Clip(video.Id, 0, 0, 5);
        var muted = Clip(video.Id, 5, 0, 5);
        muted.IsMuted = true;
        var song = new AudioClip { MediaAssetId = music.Id, Duration = S(5), SourceOut = S(5) };
        var project = new Entities.Project { Name = "x" };
        project.MediaAssets.AddRange([video, silent, music]);
        project.Timeline.VideoTracks.Clear();
        project.Timeline.AudioTracks.Clear();
        var v = new Track { Type = TrackType.Video, Name = "V1" };
        v.Clips.AddRange([heard, muted, Clip(silent.Id, 10, 0, 5)]);
        var a = new Track { Type = TrackType.Audio, Name = "A1" };
        a.Clips.Add(song);
        project.Timeline.VideoTracks.Add(v);
        project.Timeline.AudioTracks.Add(a);

        Assert.Equal([heard.Id], SubtitleBuilder.ClipsOf(project, []).Select(c => c.Id));
        Assert.Equal([song.Id], SubtitleBuilder.ClipsOf(project, [song.Id]).Select(c => c.Id));
        Assert.Empty(SubtitleBuilder.ClipsOf(project, [muted.Id]));
        heard.Speed = ClipSpeed.FromSteps(81);                      // D089: silent above 4×
        Assert.Empty(SubtitleBuilder.ClipsOf(project, []));
        heard.FastSound = true;
        Assert.Equal([heard.Id], SubtitleBuilder.ClipsOf(project, []).Select(c => c.Id));
        heard.Speed = ClipSpeed.Normal;
        a.IsSolo = true;                                            // only the solo track is heard
        Assert.Empty(SubtitleBuilder.ClipsOf(project, []));
        (a.IsSolo, v.Volume) = (false, 0);
        Assert.Empty(SubtitleBuilder.ClipsOf(project, []));
    }

    [Fact]
    public void The_srt_counts_from_the_exported_part()
    {
        var sequence = new Sequence();
        var track = new Track { Type = TrackType.Video, Name = "V2" };
        track.Clips.Add(new TextClip { Text = "Титр", Duration = S(9) });   // an ordinary text is not a subtitle
        track.Clips.Add(new TextClip { IsSubtitle = true, Text = "Вторая", TimelineStart = S(3661.5), Duration = S(2) });
        track.Clips.Add(new TextClip { IsSubtitle = true, Text = "Первая\nстрока", TimelineStart = S(10), Duration = S(2) });
        sequence.VideoTracks.Add(track);

        Assert.Equal("1\r\n00:00:10,000 --> 00:00:12,000\r\nПервая\r\nстрока\r\n\r\n2\r\n01:01:01,500 --> 01:01:03,500\r\nВторая\r\n\r\n", SubtitleFile.Srt(sequence));
        Assert.Equal("1\r\n00:00:00,000 --> 00:00:00,500\r\nПервая\r\nстрока\r\n\r\n", SubtitleFile.Srt(sequence, S(11), S(11.5)));
        Assert.Equal("", SubtitleFile.Srt(sequence, S(20), S(30)));
    }
}
