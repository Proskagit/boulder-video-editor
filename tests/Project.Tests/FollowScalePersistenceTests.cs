using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.Project.Persistence;
using Xunit;

namespace AiVideoEditor.Project.Tests;

/// <summary>
/// D080: <c>project.json</c> v30 stores a followed part's «Динамический масштаб» (written only when on) and the user's share
/// (absent: automatic); a v29 file opens with it off everywhere and is saved as v30 differing only in the version; a share out of
/// its limits refuses the file.
/// </summary>
public class FollowScalePersistenceTests
{
    private const string Folder = @"C:\Projects\FollowScale";

    private static Core.Entities.Project Load(string json) => ProjectSerializer.Deserialize(json, Folder, _ => true);
    private static string Save(Core.Entities.Project project) => ProjectSerializer.Serialize(project, Folder);
    private static JsonArray Parts(JsonNode root) => root["timeline"]!["videoTracks"]![0]!["clips"]![0]!["follow"]!["parts"]!.AsArray();

    private static Core.Entities.Project Build(bool dynamic)
    {
        var project = new Core.Entities.Project { Name = "Follow scale" };
        var asset = new MediaAsset
        {
            FilePath = Folder + @"\media\climb.mp4", Kind = MediaKind.Video, AnalysisStatus = MediaAnalysisStatus.Completed,
            Metadata = new MediaMetadata { Duration = MediaTime.FromSeconds(10), FrameRate = FrameRate.Fps30 }
        };
        project.MediaAssets.Add(asset);
        var track = new Track { Type = TrackType.Video, Name = "V1" };
        track.Clips.Add(new VideoClip
        {
            MediaAssetId = asset.Id, Duration = MediaTime.FromSeconds(4), SourceOut = MediaTime.FromSeconds(4),
            Follow = new FollowSettings(ImmutableArray.Create(
                new FollowPart(null, MediaTime.FromSeconds(1), DynamicScale: dynamic),
                new FollowPart(MediaTime.FromSeconds(2), null, OffsetX: 5, DynamicScale: dynamic, Zoom: dynamic ? 1.375 : null)))
        });
        project.Timeline.VideoTracks.Add(track);
        project.Timeline.AudioTracks.Add(new Track { Type = TrackType.Audio, Name = "A1" });
        return project;
    }

    [Fact]
    public void The_dynamic_scale_and_the_share_survive_a_save_open_save_exactly()
    {
        var first = Save(Build(dynamic: true));
        var parts = Parts(JsonNode.Parse(first)!);
        Assert.True(parts[0]!["dynamicScale"]!.GetValue<bool>());
        Assert.Null(parts[0]!["zoom"]);                                  // automatic: not written
        Assert.Equal(1.375, parts[1]!["zoom"]!.GetValue<double>());

        var loaded = Load(first);
        var follow = loaded.Timeline.VideoTracks[0].Clips.OfType<VideoClip>().Single().Follow!;
        Assert.True(follow.Parts[0].DynamicScale);
        Assert.Null(follow.Parts[0].Zoom);
        Assert.Equal(1.375, follow.Parts[1].Zoom);
        Assert.Equal(first, Save(loaded));
    }

    [Fact]
    public void Off_nothing_is_written()
    {
        var parts = Parts(JsonNode.Parse(Save(Build(dynamic: false)))!);
        Assert.All(parts, p => { Assert.Null(p!["dynamicScale"]); Assert.Null(p!["zoom"]); });
    }

    [Fact]
    public void A_users_share_is_kept_while_the_scale_is_off()
    {
        var project = Build(dynamic: true);
        var clip = project.Timeline.VideoTracks[0].Clips.OfType<VideoClip>().Single();
        clip.Follow = clip.Follow!.WithPart(1, clip.Follow.Parts[1] with { DynamicScale = false });
        var part = Load(Save(project)).Timeline.VideoTracks[0].Clips.OfType<VideoClip>().Single().Follow!.Parts[1];
        Assert.False(part.DynamicScale);
        Assert.Equal(1.375, part.Zoom);
    }

    [Fact]
    public void A_version_29_file_opens_with_the_scale_as_before_and_is_saved_as_version_30_differing_only_in_the_version()
    {
        var current = Save(Build(dynamic: false));
        var loaded = Load(current.Replace("\"formatVersion\": 32", "\"formatVersion\": 29"));
        Assert.All(loaded.Timeline.VideoTracks[0].Clips.OfType<VideoClip>().Single().Follow!.Parts, p => Assert.False(p.DynamicScale));
        Assert.Equal(current, Save(loaded));

        // Members a v29 file cannot have are ignored there.
        var root = JsonNode.Parse(Save(Build(dynamic: true)))!;
        root["formatVersion"] = 29;
        var old = Load(root.ToJsonString()).Timeline.VideoTracks[0].Clips.OfType<VideoClip>().Single().Follow!;
        Assert.All(old.Parts, p => { Assert.False(p.DynamicScale); Assert.Null(p.Zoom); });
    }

    [Fact]
    public void A_keyframes_zoom_survives_a_save_open_save()
    {
        // D080 amendment 3: a followed part's keyframe keeps its dynamic scale (its zoom); a static one writes none.
        var project = Build(dynamic: false);
        var clip = project.Timeline.VideoTracks[0].Clips.OfType<VideoClip>().Single();
        var keys = new AiVideoEditor.Core.Composition.TransformKeyframes(ImmutableArray.Create(
            new AiVideoEditor.Core.Composition.TransformKeyframe(Guid.Parse("44444444-4444-4444-4444-444444444444"), MediaTime.FromSeconds(2.5), 0, 0, 1, Zoom: 1.3),
            new AiVideoEditor.Core.Composition.TransformKeyframe(Guid.Parse("55555555-5555-5555-5555-555555555555"), MediaTime.FromSeconds(3.5), 0, 0, 1.1)));
        clip.Follow = clip.Follow!.WithPart(1, clip.Follow.Parts[1] with { Keyframes = keys });
        var first = Save(project);
        var json = Parts(JsonNode.Parse(first)!)[1]!["keyframes"]!.AsArray();
        Assert.Equal(1.3, json[0]!["zoom"]!.GetValue<double>());
        Assert.Null(json[1]!["zoom"]);
        var loaded = Load(first).Timeline.VideoTracks[0].Clips.OfType<VideoClip>().Single().Follow!.Parts[1].Keyframes!;
        Assert.Equal(keys, loaded);
        Assert.Equal(first, Save(Load(first)));
    }

    [Fact]
    public void The_auto_enhance_values_survive_a_save_open_save()
    {
        // D080 amendment 4: the values a colour slider's reset returns to.
        var project = Build(dynamic: false);
        var clip = project.Timeline.VideoTracks[0].Clips.OfType<VideoClip>().Single();
        clip.Color = AiVideoEditor.Core.Color.ColorCorrection.FromValues(new[] { 10, 0, 5, 0, 0, 3, -4, 0 });
        clip.ColorAuto = AiVideoEditor.Core.Color.ColorCorrection.FromValues(new[] { 12, 0, 5, 0, 0, 3, -4, 0 });
        var first = Save(project);
        var loaded = Load(first).Timeline.VideoTracks[0].Clips.OfType<VideoClip>().Single();
        Assert.Equal(clip.ColorAuto, loaded.ColorAuto);
        Assert.Equal(first, Save(Load(first)));
        Assert.Null(JsonNode.Parse(Save(Build(dynamic: false)))!["timeline"]!["videoTracks"]![0]!["clips"]![0]!["colorAuto"]);
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(3.5)]
    public void A_share_out_of_its_limits_refuses_the_file(double share)
    {
        var root = JsonNode.Parse(Save(Build(dynamic: true)))!;
        Parts(root)[1]!["zoom"] = share;
        Assert.ThrowsAny<Exception>(() => Load(root.ToJsonString()));
    }
}
