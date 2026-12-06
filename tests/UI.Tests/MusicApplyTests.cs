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
    public void The_tracks_go_on_the_free_audio_track_under_their_segments_with_fades_as_one_undo()
    {
        var f = new Fixture();
        var a = f.Audio(200, "a.mp3");
        var b = f.Audio(40, "b.mp3");                              // shorter than its segment
        var tracksBefore = f.Project.Timeline.AudioTracks.Count;

        var result = MusicPlacement.Place(f.Edit, f.Project, [new(Segment(60, 120), b.Id), new(Segment(0, 60), a.Id)]);

        Assert.True(result.Success, result.Message);
        Assert.Equal(tracksBefore, f.Project.Timeline.AudioTracks.Count);   // amendment 3: the empty A1 takes them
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

    private static Track TrackOf(Fixture f, TimelineEditResult r) =>
        f.Project.Timeline.AudioTracks.Single(t => t.Clips.Any(c => c.Id == r.ClipIds.Single()));

    [Fact]
    public void Music_applied_again_fills_the_free_places_and_adds_a_track_only_over_busy_ones()
    {
        var f = new Fixture();
        var music = f.Audio(300, "a.mp3");
        TimelineEditResult Apply(double from, double to)
        {
            var r = MusicPlacement.Place(f.Edit, f.Project, [new(Segment(from, to), music.Id)]);
            Assert.True(r.Success, r.Message);
            return r;
        }
        var a1 = f.Project.Timeline.AudioTracks[0];
        Assert.Same(a1, TrackOf(f, Apply(0, 60)));
        Assert.Same(a1, TrackOf(f, Apply(60, 90)));                 // touching the first: the same track
        Assert.Same(a1, TrackOf(f, Apply(200, 230)));
        Assert.Single(f.Project.Timeline.AudioTracks);

        var over = TrackOf(f, Apply(30, 70));                        // A1 busy there: a new track, nothing cut
        Assert.NotSame(a1, over);
        Assert.Equal(2, f.Project.Timeline.AudioTracks.Count);
        Assert.Equal([60.0, 30.0, 30.0], a1.Clips.OrderBy(c => c.TimelineStart).Select(c => Math.Round(c.Duration.TotalSeconds, 2)));
        Assert.Same(a1, TrackOf(f, Apply(100, 150)));               // free on both: the nearest
        Assert.Same(over, TrackOf(f, Apply(100, 150)));
        Assert.Equal(2, f.Project.Timeline.AudioTracks.Count);
    }

    [Fact]
    public void Several_pieces_stay_together_when_a_track_is_free_under_all_else_each_takes_its_own()
    {
        var f = new Fixture();
        var music = f.Audio(300, "a.mp3");
        var a1 = f.Project.Timeline.AudioTracks[0];
        Assert.True(f.Edit.AddTrack(TrackType.Audio).Success);
        var a2 = f.Project.Timeline.AudioTracks[1];
        MusicPlacement.Item Piece(double from, double to) => new(Segment(from, to), music.Id);
        Assert.True(MusicPlacement.Place(f.Edit, f.Project, [Piece(70, 80)]).Success);          // on A1

        Assert.True(MusicPlacement.Place(f.Edit, f.Project, [Piece(0, 60), Piece(60, 120)]).Success);
        Assert.Equal((1, 2), (a1.Clips.Count, a2.Clips.Count));                                 // both on A2

        // A1 is free at 200–260 only, A2 at 260–320 only: each piece on its own, no new track.
        Assert.True(f.Edit.OverwriteClip(music.Id, MediaTime.Zero, MediaTime.FromSeconds(60), MediaTime.FromSeconds(260), a1.Id).Success);
        Assert.True(f.Edit.OverwriteClip(music.Id, MediaTime.Zero, MediaTime.FromSeconds(60), MediaTime.FromSeconds(200), a2.Id).Success);
        Assert.True(MusicPlacement.Place(f.Edit, f.Project, [Piece(200, 260), Piece(260, 320)]).Success);
        Assert.Equal((3, 4), (a1.Clips.Count, a2.Clips.Count));
        Assert.Equal(2, f.Project.Timeline.AudioTracks.Count);
    }

    [Fact]
    public void Music_never_goes_on_a_locked_a_muted_or_a_ducking_voice_track()
    {
        var f = new Fixture();
        var music = f.Audio(300, "a.mp3");
        for (var i = 0; i < 3; i++) Assert.True(f.Edit.AddTrack(TrackType.Audio).Success);
        var t = f.Project.Timeline.AudioTracks;
        t[0].IsLocked = true;
        t[1].IsMuted = true;
        t[3].Ducking = new Core.Audio.DuckingSettings(t[2].Id, -15, 250, 500, 50);              // A4 ducks under A3's voice
        Assert.Same(t[3], TrackOf(f, MusicPlacement.Place(f.Edit, f.Project, [new(Segment(0, 60), music.Id)])));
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
