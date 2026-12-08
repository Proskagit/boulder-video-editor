using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Composition;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.Project.Persistence;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AiVideoEditor.Project.Tests;

/// <summary>D088 (format v32): a text background's rounding and «По строкам», the plates' shifts — written only when set, not
/// read from an older file; a saved text style of before D088 keeps its look.</summary>
public sealed class CloudsAndOffsetsPersistenceTests
{
    private const string Folder = @"C:\projects\clouds";

    private static Core.Entities.Project Load(string json) => ProjectSerializer.Deserialize(json, Folder, _ => true);
    private static string Save(Core.Entities.Project project) => ProjectSerializer.Serialize(project, Folder);
    private static JsonObject ClipJson(JsonNode root, int i) => root["timeline"]!["videoTracks"]![0]!["clips"]![i]!.AsObject();

    private static Core.Entities.Project Build(bool set)
    {
        var project = new Core.Entities.Project
        {
            Name = "Clouds",
            Settings = new ProjectSettings { FrameWidth = 1920, FrameHeight = 1080, FrameRate = FrameRate.Fps25, IsFrameRateLocked = true, AudioSampleRate = 48000 }
        };
        var track = new Track { Type = TrackType.Video, Name = "V1" };
        var text = new TextClip { Text = "a", Duration = MediaTime.FromSeconds(1), Background = new TextBackground(true, "#000000", 0.5) };
        var plate = new TemplateClip { Kind = TemplateKind.Boulder, TimelineStart = MediaTime.FromSeconds(1), Duration = MediaTime.FromSeconds(1), Route = "7" };
        if (set)
        {
            text.Background = new TextBackground(true, "#000000", 0.5, 0.45, true);
            (plate.PlateOffset, plate.HeartOffset) = (new PointD(0.125, -0.3), new PointD(0, 0.07));
        }
        track.Clips.Add(text);
        track.Clips.Add(plate);
        project.Timeline.VideoTracks.Add(track);
        project.Timeline.AudioTracks.Add(new Track { Type = TrackType.Audio, Name = "A1" });
        return project;
    }

    [Fact]
    public void They_survive_a_save_open_save_exactly_and_the_defaults_write_nothing()
    {
        var first = Save(Build(set: true));
        var loaded = Load(first);
        var clips = loaded.Timeline.VideoTracks[0].Clips;
        Assert.Equal(new TextBackground(true, "#000000", 0.5, 0.45, true), ((TextClip)clips[0]).Background);
        Assert.Equal((new PointD(0.125, -0.3), new PointD(0, 0.07)), (((TemplateClip)clips[1]).PlateOffset, ((TemplateClip)clips[1]).HeartOffset));
        Assert.Equal(first, Save(loaded));
        Assert.False(ClipJson(JsonNode.Parse(first)!, 1).ContainsKey("heartOffsetX"));

        var plain = Save(Build(set: false));
        foreach (var name in new[] { "\"corner\": 0", "perLine", "Offset" }) Assert.DoesNotContain(name, plain);
    }

    [Fact]
    public void A_version_31_file_ignores_them_and_differs_only_in_the_version()
    {
        var clips = Load(Save(Build(set: true)).Replace("\"formatVersion\": 32", "\"formatVersion\": 31")).Timeline.VideoTracks[0].Clips;
        Assert.Equal(new TextBackground(true, "#000000", 0.5), ((TextClip)clips[0]).Background);
        Assert.Equal(default, ((TemplateClip)clips[1]).PlateOffset);

        var current = Save(Build(set: false));
        Assert.Equal(current, Save(Load(current.Replace("\"formatVersion\": 32", "\"formatVersion\": 31"))), ignoreCase: false);
    }

    [Fact]
    public void A_value_out_of_range_refuses_the_file()
    {
        var root = JsonNode.Parse(Save(Build(set: true)))!;
        ClipJson(root, 1)["plateOffsetX"] = 1.5;
        Assert.Throws<ProjectFileException>(() => Load(root.ToJsonString()));
        root = JsonNode.Parse(Save(Build(set: true)))!;
        ClipJson(root, 0)["background"]!["corner"] = 3;
        Assert.Throws<ProjectFileException>(() => Load(root.ToJsonString()));
    }

    [Fact]
    public void A_saved_text_style_of_before_keeps_the_old_rounding()
    {
        var path = Path.Combine(Path.GetTempPath(), "aive-style-" + Guid.NewGuid().ToString("N"), "settings.json");
        try
        {
            UserSettingsService Settings() => new(path, NullLogger<UserSettingsService>.Instance);
            var text = new TextProperties("a", "Segoe UI", 40, "#FFFFFF", TextAlignment.Center) { Background = new TextBackground(true, "#112233", 0.5, 0.45, true) };
            Settings().Update(s => s with { TextStyles = ImmutableArray.Create(SavedTextStyle.Of("mine", text)) });
            Assert.Equal(text.Background, Settings().Current.TextStyles[0].Background);

            var json = File.ReadAllText(path);
            var root = JsonNode.Parse(json)!;
            var background = Find(root, "background")!.AsObject();
            foreach (var key in background.Select(p => p.Key).Where(k => k.ToLowerInvariant() is "corner" or "perline").ToList()) background.Remove(key);
            Assert.Equal(3, background.Count);
            File.WriteAllText(path, root.ToJsonString());
            Assert.Equal(new TextBackground(true, "#112233", 0.5), Settings().Current.TextStyles[0].Background);
        }
        finally
        {
            if (Directory.Exists(Path.GetDirectoryName(path))) Directory.Delete(Path.GetDirectoryName(path)!, true);
        }
    }

    private static JsonNode? Find(JsonNode? node, string name) => node switch
    {
        JsonObject o => o.FirstOrDefault(p => string.Equals(p.Key, name, StringComparison.OrdinalIgnoreCase)).Value ?? o.Select(p => Find(p.Value, name)).FirstOrDefault(n => n is not null),
        JsonArray a => a.Select(n => Find(n, name)).FirstOrDefault(n => n is not null),
        _ => null
    };
}
