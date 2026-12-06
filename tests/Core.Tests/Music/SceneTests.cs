using System.Collections.Immutable;
using System.Text;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Highlights;
using AiVideoEditor.Core.Music;
using Xunit;

namespace AiVideoEditor.Core.Tests.Music;

/// <summary>D086 amendment 1: the scene table, the scenes' probabilities and energy, the segments by the scenes.</summary>
public class SceneTests
{
    [Fact]
    public void The_applications_table_has_twenty_scenes_of_768_values_with_names_and_tags()
    {
        var c = SceneCatalog.Default;
        Assert.Equal("scene-v1", c.Id);
        Assert.Equal(20, c.Count);
        Assert.Equal(768, c.Dimensions);
        Assert.InRange(c.LogitScale, 100, 130);
        Assert.All(c.Scenes, s =>
        {
            Assert.InRange(s.Energy, 1, 5);
            Assert.NotEmpty(s.Tags);
            Assert.False(string.IsNullOrWhiteSpace(s.NameRu));
            Assert.False(string.IsNullOrWhiteSpace(s.NameEn));
        });
    }

    /// <summary>A table of three scenes along the axes.</summary>
    private static SceneCatalog Small() => SceneCatalog.Parse(new MemoryStream(Encoding.UTF8.GetBytes("""
        {"id":"t","logitScale":100,"scenes":[
         {"prompt":"calm","energy":1,"tags":["ambient"],"ru":"тихо","en":"calm","embedding":[1,0,0]},
         {"prompt":"walk","energy":3,"tags":["folk"],"ru":"прогулка","en":"walk","embedding":[0,1,0]},
         {"prompt":"sport","energy":5,"tags":["rock","epic"],"ru":"спорт","en":"sport","embedding":[0,0,1]}]}
        """)));

    [Fact]
    public void Probabilities_follow_the_nearest_scene_and_give_its_energy()
    {
        var c = Small();
        var p = c.Probabilities([0f, 0f, 1f]);
        Assert.Equal(1, p.Sum(), 4);
        Assert.True(p[2] > 0.99);
        Assert.Equal(5, c.EnergyOf(p), 1);
        var half = c.Probabilities([0.7071f, 0f, 0.7071f]);
        Assert.Equal(0.5, half[0], 2);
        Assert.Equal(3, c.EnergyOf(half), 1);
        Assert.Throws<ArgumentException>(() => c.Probabilities([1f, 0f]));
    }

    /// <summary>A file whose seconds show <paramref name="sceneOf"/> (index into <see cref="Small"/>), quiet.</summary>
    private static HighlightFeatures File(int seconds, Func<int, int> sceneOf)
    {
        var scenes = new float[seconds * 3];
        for (var i = 0; i < seconds; i++) scenes[i * 3 + sceneOf(i)] = 1;
        return new HighlightFeatures(MediaTime.FromSeconds(seconds), new byte[seconds].ToImmutableArray(), new float[seconds].ToImmutableArray(),
            Enumerable.Repeat(-60f, seconds).ToImmutableArray(), new float[seconds].ToImmutableArray(), "fake", new byte[seconds].ToImmutableArray(),
            Enumerable.Repeat(0.4f, seconds).ToImmutableArray(),   // a shaking hand: the motion high everywhere — ignored with scenes
            scenes.ToImmutableArray());
    }

    private static (List<VideoClip> Clips, Dictionary<Guid, HighlightFeatures> Features) Clips(params (double Start, double Length, HighlightFeatures F)[] clips)
    {
        var list = new List<VideoClip>();
        var features = new Dictionary<Guid, HighlightFeatures>();
        foreach (var (start, length, f) in clips)
        {
            var c = new VideoClip
            {
                MediaAssetId = Guid.NewGuid(), SourceIn = MediaTime.Zero, SourceOut = MediaTime.FromSeconds(length),
                TimelineStart = MediaTime.FromSeconds(start), Duration = MediaTime.FromSeconds(length)
            };
            list.Add(c);
            features[c.MediaAssetId] = f;
        }
        return (list, features);
    }

    [Fact]
    public void With_scenes_the_energy_is_the_scenes_not_the_shaky_motion()
    {
        var c = Small();
        var calm = File(10, _ => 0);
        Assert.InRange(FootageSegments.EnergyAt(calm, 3, c), 0, 0.05);           // a calm scene, quiet: very low despite the motion
        Assert.InRange(FootageSegments.EnergyAt(File(10, _ => 2), 3, c), 0.8, 0.9);
        var noScenes = calm with { Scenes = default };
        Assert.True(FootageSegments.EnergyAt(noScenes, 3, c) > 0.5);               // without them the motion counts again
    }

    [Fact]
    public void Segments_follow_the_scenes_and_ask_for_their_tags()
    {
        var c = Small();
        var (clips, features) = Clips((0, 60, File(60, _ => 0)), (60, 60, File(60, _ => 2)));
        var s = FootageSegments.Of(clips, features, c);
        Assert.Equal(2, s.Count);
        Assert.Equal(("calm", MusicSpeed.VeryLow), (s[0].Scene!.Prompt, s[0].Speed));
        Assert.Equal(new[] { "ambient" }, s[0].MoodTags.ToArray());
        Assert.Equal("sport", s[1].Scene!.Prompt);
        Assert.Equal(new[] { "rock", "epic" }, s[1].MoodTags.ToArray());
    }

    [Fact]
    public void A_long_clip_is_split_where_its_scene_changes_for_long_even_at_one_level()
    {
        var c = Small();
        // Two scenes of one energy: 0 «calm» (1) and a copy… use calm → walk → calm, each 40 s: the walk differs in scene and level.
        var (clips, features) = Clips((0, 120, File(120, i => i is >= 40 and < 80 ? 1 : 0)));
        var s = FootageSegments.Of(clips, features, c);
        Assert.Equal(3, s.Count);
        Assert.Equal(["calm", "walk", "calm"], s.Select(x => x.Scene!.Prompt));
    }

    [Fact]
    public void Neighbours_of_one_level_but_different_scenes_stay_apart()
    {
        // Two clips, both «walk»-energy 3, but scenes «walk» and a 50/50 calm/sport (also energy 3): two segments.
        var c = Small();
        var mixed = File(40, _ => 0);
        var probs = new float[40 * 3];
        for (var i = 0; i < 40; i++) { probs[i * 3] = 0.45f; probs[i * 3 + 2] = 0.55f; }
        mixed = mixed with { Scenes = probs.ToImmutableArray() };
        var (clips, features) = Clips((0, 40, File(40, _ => 1)), (40, 40, mixed));
        var s = FootageSegments.Of(clips, features, c);
        Assert.Equal(2, s.Count);
        Assert.Equal(s[0].Speed, s[1].Speed);
        Assert.NotEqual(s[0].Scene!.Prompt, s[1].Scene!.Prompt);
    }

    [Fact]
    public void The_query_carries_the_exclusions()
    {
        var seg = new MusicSegment(MediaTime.Zero, MediaTime.FromSeconds(60), 0.1, MusicSpeed.VeryLow, ["calm"]);
        var q = seg.Query(MusicLicences.All, MusicPopularity.Month, exclude: ["jamendo:1"]);
        var t = new MusicTrack("jamendo", "1", "T", "A", MediaTime.FromSeconds(100), MusicLicences.By, null, "p", "s", "d", null, []);
        Assert.True(q.Excludes(t));
        Assert.False(seg.Query(MusicLicences.All, MusicPopularity.Month).Excludes(t));
    }

    [Fact]
    public void The_features_give_each_seconds_scenes()
    {
        var f = File(5, i => i % 3);
        Assert.Equal(3, f.SceneCount);
        Assert.Equal(new[] { 0f, 0f, 1f }, f.SceneAt(2).ToArray());
        Assert.True(f.SceneAt(9).IsEmpty);
        Assert.True(f.IsConsistent);
        Assert.Equal(0, (f with { Scenes = default }).SceneCount);
    }
}
