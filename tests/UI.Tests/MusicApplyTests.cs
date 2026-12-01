using System.Collections.Immutable;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Export;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.Core.Music;
using AiVideoEditor.Project;
using AiVideoEditor.Timeline;
using AiVideoEditor.UI.Localization;
using AiVideoEditor.UI.Services;
using AiVideoEditor.UI.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AiVideoEditor.UI.Tests;

/// <summary>D086 step 4: «Применить» puts the picked tracks on a new audio track with fades as one Undo; the export's text ends with
/// the authors; the settings' «Музыка».</summary>
public class MusicApplyTests
{
    private sealed class Fixture
    {
        public UndoRedoService Undo { get; } = new();
        public ProjectService Projects { get; }
        public TimelineEditService Edit { get; }

        public Fixture()
        {
            Projects = new ProjectService(Undo, NullLogger<ProjectService>.Instance);
            Edit = new TimelineEditService(Projects, Undo, NullLogger<TimelineEditService>.Instance);
        }

        public Core.Entities.Project Project => Projects.Current;

        public MediaAsset Audio(double seconds, string name)
        {
            var asset = new MediaAsset
            {
                FilePath = Path.Combine(Path.GetTempPath(), "aive-music-tests", Guid.NewGuid().ToString("N"), name),
                Kind = MediaKind.Audio,
                Metadata = new MediaMetadata { Duration = MediaTime.FromSeconds(seconds), AudioSampleRate = 48000 },
                AnalysisStatus = MediaAnalysisStatus.Completed,
            };
            Project.MediaAssets.Add(asset);
            return asset;
        }
    }

    private static MusicSegment Segment(double from, double to) =>
        new(MediaTime.FromSeconds(from), MediaTime.FromSeconds(to), 0.3, MusicSpeed.Low, ["calm"]);

    [Fact]
    public void The_tracks_go_on_a_new_audio_track_under_their_segments_with_fades_as_one_undo()
    {
        var f = new Fixture();
        var a = f.Audio(200, "a.mp3");
        var b = f.Audio(40, "b.mp3");                              // shorter than its segment
        var tracksBefore = f.Project.Timeline.AudioTracks.Count;

        var result = MusicPlacement.Place(f.Edit, f.Project, [new(Segment(60, 120), b.Id), new(Segment(0, 60), a.Id)]);

        Assert.True(result.Success, result.Message);
        Assert.Equal(tracksBefore + 1, f.Project.Timeline.AudioTracks.Count);
        var track = f.Project.Timeline.AudioTracks.Single(t => t.Clips.Count > 0);
        var clips = track.Clips.OrderBy(c => c.TimelineStart).ToList();
        Assert.Equal(2, clips.Count);
        Assert.Equal((MediaTime.Zero, MediaTime.FromSeconds(60)), (clips[0].TimelineStart, clips[0].TimelineEnd));
        Assert.Equal(MediaTime.FromSeconds(60), clips[1].TimelineStart);
        Assert.InRange((clips[1].Duration - MediaTime.FromSeconds(40)).TotalSeconds, -0.05, 0.05);   // the track's own length
        Assert.InRange(clips[0].FadeIn.TotalSeconds, 0.95, 1.0);                                       // the start
        Assert.InRange(clips[0].FadeOut.TotalSeconds, 1.45, 1.5);                                      // a join
        Assert.InRange(clips[1].FadeIn.TotalSeconds, 1.45, 1.5);
        Assert.InRange(clips[1].FadeOut.TotalSeconds, 2.95, 3.0);                                      // the end
        Assert.Equal(result.ClipIds.OrderBy(i => i), clips.Select(c => c.Id).OrderBy(i => i));

        f.Undo.Undo();
        Assert.Equal(tracksBefore, f.Project.Timeline.AudioTracks.Count);
        Assert.DoesNotContain(f.Project.Timeline.AudioTracks, t => t.Clips.Count > 0);
    }

    [Fact]
    public void A_short_segment_gets_short_fades()
    {
        var f = new Fixture();
        var a = f.Audio(200, "a.mp3");
        var result = MusicPlacement.Place(f.Edit, f.Project, [new(Segment(0, 3), a.Id)]);
        Assert.True(result.Success);
        var clip = f.Project.Timeline.AudioTracks.SelectMany(t => t.Clips).Single();
        Assert.True(clip.FadeIn.TotalSeconds <= 1.0 && clip.FadeOut.TotalSeconds <= 1.0, $"{clip.FadeIn.TotalSeconds} / {clip.FadeOut.TotalSeconds}");
    }

    private sealed class Library(Dictionary<string, MusicTrack> credits) : IMusicLibrary
    {
        public string FolderFor(string? projectFolder) => projectFolder ?? "music";
        public Task<string> DownloadAsync(MusicTrack track, string folder, CancellationToken cancellationToken) => throw new NotSupportedException();
        public MusicTrack? CreditsOf(string filePath) => credits.GetValueOrDefault(filePath);
    }

    private static MusicTrack Track(string id, MusicLicences licence) => new("jamendo", id, "T" + id, "A" + id, MediaTime.FromSeconds(100),
        licence, "3.0", "https://www.jamendo.com/track/" + id, "", null, null, ImmutableArray<string>.Empty);

    [Fact]
    public void The_export_names_the_music_inside_its_range_in_time_order()
    {
        var f = new Fixture();
        var a = f.Audio(200, "a.mp3");
        var b = f.Audio(200, "b.mp3");
        var c = f.Audio(200, "c.mp3");
        Assert.True(MusicPlacement.Place(f.Edit, f.Project, [new(Segment(0, 60), b.Id), new(Segment(60, 120), a.Id), new(Segment(120, 180), c.Id)])
            .Success);
        var library = new Library(new()
        {
            [a.FilePath] = Track("1", MusicLicences.By), [b.FilePath] = Track("2", MusicLicences.ByNcSa), [c.FilePath] = Track("3", MusicLicences.Cc0),
        });

        var all = ExportWorkflow.MusicCredits(f.Project, null, library).Split('\n');
        Assert.Equal(Strings.Music_CreditsHeader, all[0]);
        Assert.Equal(3, all.Length);                                   // CC0 needs no credit
        Assert.StartsWith("«T2»", all[1]);
        Assert.StartsWith("«T1»", all[2]);

        var rate = f.Project.Settings.FrameRate;
        var firstMinute = new ExportRange(0, MediaTime.FromSeconds(50).ToFrameFloor(rate));
        Assert.Equal(2, ExportWorkflow.MusicCredits(f.Project, firstMinute, library).Split('\n').Length);
        Assert.Equal("", ExportWorkflow.MusicCredits(f.Project, null, null));
    }

    [Fact]
    public void The_export_text_ends_with_the_credits()
    {
        var output = ExportOutput.For(Core.Playback.PlaybackSnapshotBuilder.Build(new Core.Entities.Project(), 0), null);
        var dialog = new ExportDialogViewModel(new Sequence(), FrameRate.Fps25, output, @"C:\out\video.mp4", musicCredits: "Музыка:\n«T» — A");
        Assert.EndsWith("Музыка:\n«T» — A", dialog.Timestamps);
        var plain = new ExportDialogViewModel(new Sequence(), FrameRate.Fps25, output, @"C:\out\video.mp4");
        Assert.DoesNotContain("Музыка", plain.Timestamps);
    }

    private sealed class Settings : IUserSettingsService
    {
        public UserSettings Current { get; private set; } = new();
        public event EventHandler? Changed;

        public void Update(Func<UserSettings, UserSettings> change)
        {
            var next = change(Current);
            if (next == Current) return;
            Current = next;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    [Fact]
    public void The_settings_choose_the_licences_and_the_popularity()
    {
        var settings = new Settings();
        var vm = new AppSettingsViewModel(settings, null, AppSettingsSection.Music);
        Assert.True(vm.ShowsMusic);
        Assert.True(vm.MusicCc0 && vm.MusicBy && vm.MusicBySa && vm.MusicByNc && vm.MusicByNcSa);
        vm.MusicByNc = false;
        vm.MusicByNcSa = false;
        Assert.Equal(MusicLicences.Cc0 | MusicLicences.By | MusicLicences.BySa, settings.Current.MusicLicences);
        Assert.Equal(0, vm.MusicPopularityIndex);
        vm.MusicPopularityIndex = 1;
        Assert.Equal(MusicPopularity.Week, settings.Current.MusicPopularity);
        vm.MusicPopularityIndex = 7;                                    // out of range: nothing
        Assert.Equal(MusicPopularity.Week, settings.Current.MusicPopularity);
    }
}
