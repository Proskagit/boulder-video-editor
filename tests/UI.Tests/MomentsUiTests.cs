using System.Collections.Immutable;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Highlights;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.Core.Telemetry;
using AiVideoEditor.Project;
using AiVideoEditor.Timeline;
using AiVideoEditor.UI.Services;
using AiVideoEditor.UI.ViewModels.Panels;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AiVideoEditor.UI.Tests;

/// <summary>
/// D082 §4 on the timeline: a gym clip shows its FIT area as an attempt's strip; «Оставить только моменты» cuts a clip to its moments
/// (the gym's area stays with its piece; a trip clip's two moments become two pieces of the right source) in one Undo step;
/// «Удалить клипы без моментов» deletes only the clips that were looked at.
/// </summary>
public sealed class MomentsUiTests
{
    private static readonly FrameRate Rate = FrameRate.Fps25;
    private static readonly DateTimeOffset W0 = new(2026, 11, 3, 10, 0, 0, TimeSpan.Zero);
    private readonly UndoRedoService _undo = new();
    private readonly ProjectService _projects;
    private readonly TimelineEditService _edit;
    private readonly StatusService _status = new();

    public MomentsUiTests()
    {
        _projects = new ProjectService(_undo, NullLogger<ProjectService>.Instance);
        _projects.Current.Settings.FrameRate = Rate;
        _edit = new TimelineEditService(_projects, _undo, NullLogger<TimelineEditService>.Instance);
    }

    private MediaAsset AddAsset(string name, double seconds, bool sound = false)
    {
        var asset = new MediaAsset
        {
            FilePath = Path.Combine(Path.GetTempPath(), "aive-moments", Guid.NewGuid().ToString("N"), name), Kind = MediaKind.Video,
            AnalysisStatus = MediaAnalysisStatus.Completed,
            Metadata = new MediaMetadata
            {
                Duration = MediaTime.FromSeconds(seconds), FrameRate = Rate, AvgFrameRate = Rate, Width = 1920, Height = 1080, AudioCodec = sound ? "aac" : null,
                RecordingTimeProbe = RecordingTimeProbe.Found(W0.AddSeconds(seconds).UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ss.ffffffZ"), RecordingTimeTagOrigin.Format)
            }
        };
        _projects.Current.MediaAssets.Add(asset);
        return asset;
    }

    private void AddTraining() => _projects.SetTraining(new TrainingReference
    {
        FilePath = @"C:\fit\a.fit", FileSizeBytes = 1, Sha256 = new string('a', 64),
        Activity = new TrainingActivity(W0.AddMinutes(-5), W0.AddHours(1), 294, 814),
        Workout = new ClimbingWorkout
        {
            DeviceName = "COROS", Manufacturer = 294, Product = 814, StartUtc = W0.AddMinutes(-5), EndUtc = W0.AddHours(1),
            UtcOffset = TimeSpan.FromHours(3), ElapsedTime = MediaTime.FromSeconds(3900), TimerTime = MediaTime.FromSeconds(3900),
            Sport = 31, SubSport = 69, AverageHeartRate = null, MaxHeartRate = null, HeartRate = [], Pauses = [], Warnings = [],
            Segments = new[] { new WorkoutSegment(0, WorkoutSegmentKind.Climb, 1, W0.AddSeconds(30), W0.AddSeconds(50), MediaTime.FromSeconds(20), null, null) }
        },
        Availability = TrainingAvailability.Available
    });

    private List<VideoClip> Videos => _projects.Current.Timeline.VideoTracks.SelectMany(t => t.Clips).OfType<VideoClip>().OrderBy(c => c.TimelineStart).ToList();

    /// <summary>A gym session (a FIT training) with a 20-s climbing clip analysed by the fakes: someone climbs in the centre from 5 s to
    /// 12 s → one moment of 4–13 s (D082 amendment 1).</summary>
    internal async Task<TimelineViewModel> GymTimeline(EditingLock? editingLock = null)
    {
        var asset = AddAsset("climb.mp4", 20);
        Assert.True(_edit.AddClip(asset.Id).Success);
        AddTraining();
        var highlights = new HighlightsCoordinator(_projects, new HighlightsCoordinatorTests.Decoder(), new HighlightsCoordinatorTests.NoSound(),
            _status, new HighlightsCoordinatorTests.Vision(), new HighlightsCoordinatorTests.Cache());
        var timeline = new TimelineViewModel(_projects, _edit, _status, NullLogger<TimelineViewModel>.Instance, editingLock, highlights: highlights);
        _projects.NotifyTimelineChanged();
        timeline.FindMomentsCommand.Execute(null);
        await highlights.Idle;
        return timeline;
    }

    private TimelineViewModel Timeline()
    {
        var timeline = new TimelineViewModel(_projects, _edit, _status, NullLogger<TimelineViewModel>.Instance);
        _projects.NotifyTimelineChanged();
        return timeline;
    }

    [Fact]
    public async Task The_strips_follow_the_training_being_attached_or_removed_and_ignore_its_file()
    {
        var asset = AddAsset("climb.mp4", 20);
        Assert.True(_edit.AddClip(asset.Id).Success);
        var highlights = new HighlightsCoordinator(_projects, new HighlightsCoordinatorTests.Decoder(), new HighlightsCoordinatorTests.NoSound(),
            _status, new HighlightsCoordinatorTests.Vision(), new HighlightsCoordinatorTests.Cache());
        var timeline = new TimelineViewModel(_projects, _edit, _status, NullLogger<TimelineViewModel>.Instance, highlights: highlights);
        _projects.NotifyTimelineChanged();
        timeline.FindMomentsCommand.Execute(null);
        await highlights.Idle;
        TimelineClipViewModel Vm() => timeline.Tracks.SelectMany(t => t.Clips).Single(c => c.Clip is VideoClip);
        Assert.False(Assert.Single(Vm().HighlightSegments).IsClimbing);           // no training: the best piece

        AddTraining();                                                            // attached (the session service then refreshes the timeline)
        _projects.Current.Training!.Availability = TrainingAvailability.Missing;    // its file not readable: still a gym session
        _projects.NotifyTimelineChanged();
        Assert.True(Assert.Single(Vm().HighlightSegments).IsClimbing);
        var moments = timeline.CurrentMoments();                                  // what the commands cut by is what the strips show
        Assert.Equal(HighlightKind.Climbing, moments.Values.Single().Single().Kind);

        _projects.SetTraining(null);
        _projects.NotifyTimelineChanged();
        Assert.False(Assert.Single(Vm().HighlightSegments).IsClimbing);
    }

    [Fact]
    public async Task The_gym_mode_can_be_switched_on_without_a_FIT_and_resets_with_another_project()
    {
        var asset = AddAsset("climb.mp4", 20);
        Assert.True(_edit.AddClip(asset.Id).Success);
        var highlights = new HighlightsCoordinator(_projects, new HighlightsCoordinatorTests.Decoder(), new HighlightsCoordinatorTests.NoSound(),
            _status, new HighlightsCoordinatorTests.Vision(), new HighlightsCoordinatorTests.Cache());
        var timeline = new TimelineViewModel(_projects, _edit, _status, NullLogger<TimelineViewModel>.Instance, highlights: highlights);
        _projects.NotifyTimelineChanged();
        timeline.FindMomentsCommand.Execute(null);
        await highlights.Idle;
        TimelineClipViewModel Vm() => timeline.Tracks.SelectMany(t => t.Clips).Single(c => c.Clip is VideoClip);
        Assert.False(timeline.IsGymMomentsMode);                                  // no FIT: the best pieces
        Assert.False(Assert.Single(Vm().HighlightSegments).IsClimbing);

        var changed = new List<string?>();
        timeline.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        timeline.IsGymMomentsMode = true;                                         // the owner's gym day without the watch
        Assert.Contains(nameof(TimelineViewModel.IsGymMomentsMode), changed);
        Assert.True(Assert.Single(Vm().HighlightSegments).IsClimbing);            // no edit needed
        Assert.Equal(HighlightKind.Climbing, timeline.CurrentMoments().Values.Single().Single().Kind);

        timeline.IsGymMomentsMode = false;
        Assert.False(Assert.Single(Vm().HighlightSegments).IsClimbing);
        timeline.IsGymMomentsMode = true;
        _projects.CreateNew("other");                                             // another project starts by its FIT again
        Assert.False(timeline.IsGymMomentsMode);
    }

    [Fact]
    public async Task Each_find_item_picks_its_moments_at_once()   // D084 §1 (d), backlog FU-TL.1 (d)
    {
        var asset = AddAsset("climb.mp4", 20);
        Assert.True(_edit.AddClip(asset.Id).Success);
        var highlights = new HighlightsCoordinator(_projects, new HighlightsCoordinatorTests.Decoder(), new HighlightsCoordinatorTests.NoSound(),
            _status, new HighlightsCoordinatorTests.Vision(), new HighlightsCoordinatorTests.Cache());
        var timeline = new TimelineViewModel(_projects, _edit, _status, NullLogger<TimelineViewModel>.Instance, highlights: highlights);
        _projects.NotifyTimelineChanged();
        TimelineClipViewModel Vm() => timeline.Tracks.SelectMany(t => t.Clips).Single(c => c.Clip is VideoClip);

        timeline.FindMomentsCommand.Execute(TimelineViewModel.MomentsGym);       // no FIT: the gym item alone switches the mode
        Assert.True(timeline.IsGymMomentsMode);
        await highlights.Idle;
        Assert.True(Assert.Single(Vm().HighlightSegments).IsClimbing);

        timeline.FindMomentsCommand.Execute(TimelineViewModel.MomentsNormal);    // analysed already: the best pieces at once
        Assert.False(timeline.IsGymMomentsMode);
        Assert.False(Assert.Single(Vm().HighlightSegments).IsClimbing);
    }

    [Fact]
    public async Task The_FIT_areas_stay_with_their_pieces_when_a_gym_clip_is_cut()
    {
        var asset = AddAsset("climb.mp4", 120);
        Assert.True(_edit.AddClip(asset.Id).Success);
        AddTraining();
        Assert.True(_edit.CreateRoutesFromFit().Success);
        var highlights = new HighlightsCoordinator(_projects, new HighlightsCoordinatorTests.Decoder(), new HighlightsCoordinatorTests.NoSound(),
            _status, new HighlightsCoordinatorTests.Vision(), new HighlightsCoordinatorTests.Cache());
        var timeline = new TimelineViewModel(_projects, _edit, _status, NullLogger<TimelineViewModel>.Instance, highlights: highlights);
        _projects.NotifyTimelineChanged();
        timeline.FindMomentsCommand.Execute(null);
        await highlights.Idle;
        Assert.NotEmpty(timeline.CurrentMoments());
        timeline.KeepOnlyMomentsCommand.Execute(null);
        Assert.False(_status.IsWarning, _status.Message);
        var videos = Videos;
        foreach (var area in _projects.Current.Timeline.VideoTracks.SelectMany(t => t.Clips).OfType<TemplateClip>().Where(t => t.FitClimb is not null))
        {
            var anchor = Assert.Single(videos, v => v.Id == area.AnchorClipId);
            Assert.True(area.TimelineStart >= anchor.TimelineStart && area.TimelineEnd <= anchor.TimelineEnd);
        }
    }

    [Fact]
    public async Task A_gym_clip_shows_its_climbing_and_keeps_only_it_in_one_undo_step()
    {
        var timeline = await GymTimeline();
        var vm = timeline.Tracks.SelectMany(t => t.Clips).Single(c => c.Clip is VideoClip);
        var strip = Assert.Single(vm.HighlightSegments);
        Assert.True(strip.IsClimbing);
        Assert.Contains(AiVideoEditor.UI.Localization.Strings.Moments_Climbing, strip.Tip);

        timeline.KeepOnlyMomentsCommand.Execute(null);
        var piece = Assert.Single(Videos);
        Assert.Equal((MediaTime.FromSeconds(4), MediaTime.FromSeconds(9)), (piece.SourceIn, piece.Duration));

        _undo.Undo();
        Assert.Equal(MediaTime.FromSeconds(20), Assert.Single(Videos).Duration);
    }

    [Fact]
    public void A_trip_clip_keeps_its_two_moments_as_two_pieces_of_the_right_source()
    {
        var asset = AddAsset("trip.mp4", 60);
        Assert.True(_edit.AddClip(asset.Id).Success);
        var clip = Videos.Single();
        var moments = new Dictionary<Guid, ImmutableArray<ClipMoment>>
        {
            [clip.Id] = ImmutableArray.Create(
                new ClipMoment(clip.TimelineStart + MediaTime.FromSeconds(10), clip.TimelineStart + MediaTime.FromSeconds(23), HighlightKind.Moment, HighlightReason.People),
                new ClipMoment(clip.TimelineStart + MediaTime.FromSeconds(40), clip.TimelineStart + MediaTime.FromSeconds(53), HighlightKind.Moment, HighlightReason.Sound))
        };
        var (result, clips, _) = MomentEdits.KeepOnlyMoments(_edit, _projects, new[] { clip.Id }, moments);
        Assert.True(result.Success, result.Message);
        Assert.Equal(1, clips);
        var pieces = Videos;
        Assert.Equal(2, pieces.Count);
        Assert.Equal(new[] { MediaTime.FromSeconds(10), MediaTime.FromSeconds(40) }, pieces.Select(p => p.SourceIn));
        Assert.All(pieces, p => Assert.Equal(MediaTime.FromSeconds(13), p.Duration));

        _undo.Undo();
        Assert.Equal(MediaTime.FromSeconds(60), Assert.Single(Videos).Duration);
    }

    [Fact]
    public void Clips_covered_by_their_moments_or_without_any_are_not_cut()
    {
        var asset = AddAsset("short.mp4", 10);
        Assert.True(_edit.AddClip(asset.Id).Success);
        var clip = Videos.Single();
        var whole = new Dictionary<Guid, ImmutableArray<ClipMoment>>
        {
            [clip.Id] = ImmutableArray.Create(new ClipMoment(clip.TimelineStart, clip.TimelineEnd, HighlightKind.Moment, HighlightReason.People))
        };
        var before = _undo.CurrentPosition;
        Assert.True(MomentEdits.KeepOnlyMoments(_edit, _projects, new[] { clip.Id }, whole).Result.NoChange);
        Assert.True(MomentEdits.KeepOnlyMoments(_edit, _projects, new[] { clip.Id }, new Dictionary<Guid, ImmutableArray<ClipMoment>>()).Result.NoChange);
        Assert.Same(before, _undo.CurrentPosition);   // no Undo step
    }

    [Fact]
    public void Only_the_clips_looked_at_without_moments_are_deleted_in_one_step()
    {
        var a = AddAsset("a.mp4", 20);
        var b = AddAsset("b.mp4", 20);
        var c = AddAsset("c.mp4", 20);
        Assert.True(_edit.AddClips(new[] { a.Id, b.Id, c.Id }).Success);
        var clips = Videos;
        var withMoment = clips.Single(x => x.MediaAssetId == a.Id);
        var moments = new Dictionary<Guid, ImmutableArray<ClipMoment>>
        {
            [withMoment.Id] = ImmutableArray.Create(new ClipMoment(withMoment.TimelineStart, withMoment.TimelineStart + MediaTime.FromSeconds(13), HighlightKind.Moment, HighlightReason.People))
        };
        // a and b were looked at (analysed), c was not.
        var (result, deleted, _) = MomentEdits.DeleteClipsWithoutMoments(_edit, _projects.Current, clips.Select(x => x.Id).ToList(), moments,
            x => x.MediaAssetId != c.Id);
        Assert.True(result.Success);
        Assert.Equal(1, deleted);
        Assert.Equal(new[] { a.Id, c.Id }, Videos.Select(x => x.MediaAssetId).OrderBy(id => id == a.Id ? 0 : 1));
        _undo.Undo();
        Assert.Equal(3, Videos.Count);
    }

    private static ImmutableArray<ClipMoment> At(Clip clip, params (double From, double To)[] spans) =>
        spans.Select(x => new ClipMoment(clip.TimelineStart + MediaTime.FromSeconds(x.From), clip.TimelineStart + MediaTime.FromSeconds(x.To),
            HighlightKind.Moment, HighlightReason.People)).ToImmutableArray();

    [Fact]
    public void A_linked_sound_is_cut_with_its_video()
    {
        var asset = AddAsset("trip.mp4", 60, sound: true);
        Assert.True(_edit.AddClip(asset.Id).Success);
        var video = Videos.Single();
        var unlink = _edit.UnlinkAudio(video.Id);
        Assert.True(unlink.Success, unlink.Message);
        var audio = _projects.Current.Timeline.AudioTracks.SelectMany(t => t.Clips).OfType<AudioClip>().Single();
        Assert.True(_edit.LinkClips(new Guid[] { video.Id, audio.Id }).Success);
        var outcome = MomentEdits.KeepOnlyMoments(_edit, _projects, new[] { video.Id }, new Dictionary<Guid, ImmutableArray<ClipMoment>> { [video.Id] = At(video, (10, 23)) });
        Assert.True(outcome.Result.Success, outcome.Result.Message);
        var sound = Assert.Single(_projects.Current.Timeline.AudioTracks.SelectMany(t => t.Clips).OfType<AudioClip>());
        var piece = Assert.Single(Videos);
        Assert.Equal((piece.SourceIn, piece.Duration), (sound.SourceIn, sound.Duration));
        Assert.Equal(MediaTime.FromSeconds(10), sound.SourceIn);
    }

    [Fact]
    public void Several_clips_on_the_magnetic_main_track_are_cut_in_one_step_without_gaps()
    {
        _projects.Current.Timeline.MagneticMainTrack = true;
        var ids = new[] { AddAsset("a.mp4", 30).Id, AddAsset("b.mp4", 30).Id, AddAsset("c.mp4", 30).Id };
        Assert.True(_edit.AddClips(ids).Success);
        var clips = Videos;
        var moments = new Dictionary<Guid, ImmutableArray<ClipMoment>>
        {
            [clips[0].Id] = At(clips[0], (5, 18)),
            [clips[2].Id] = At(clips[2], (0, 13), (17, 30))
        };
        var before = _undo.CurrentPosition;
        var outcome = MomentEdits.KeepOnlyMoments(_edit, _projects, clips.Select(c => c.Id).ToList(), moments);
        Assert.True(outcome.Result.Success, outcome.Result.Message);
        Assert.Equal(2, outcome.Clips);
        var after = Videos;
        Assert.Equal(new[] { ids[0], ids[1], ids[2], ids[2] }, after.Select(c => c.MediaAssetId));
        Assert.Equal(MediaTime.Zero, after[0].TimelineStart);
        for (var i = 1; i < after.Count; i++) Assert.Equal(after[i - 1].TimelineEnd, after[i].TimelineStart);   // no gaps
        Assert.Equal(new[] { 5.0, 0, 0, 17 }, after.Select(c => c.SourceIn.TotalSeconds));
        _undo.Undo();
        Assert.Same(before, _undo.CurrentPosition);                                                             // one step
        Assert.Equal(3, Videos.Count);
    }

    [Fact]
    public void A_clip_at_another_speed_keeps_the_source_of_its_moment()
    {
        var asset = AddAsset("fast.mp4", 60);
        Assert.True(_edit.AddClip(asset.Id).Success);
        var clip = Videos.Single();
        Assert.True(_edit.SetClipSpeed(clip.Id, ClipSpeed.FromSteps(40)).Success);   // 2×: 30 s on the timeline
        var found = new Dictionary<Guid, ImmutableArray<HighlightMoment>>
        {
            [asset.Id] = ImmutableArray.Create(new HighlightMoment(MediaTime.FromSeconds(20), MediaTime.FromSeconds(33), 1, HighlightReason.Sound))
        };
        var moments = ClipMoments.Of(_projects.Current, found);
        Assert.True(MomentEdits.KeepOnlyMoments(_edit, _projects, new[] { clip.Id }, moments).Result.Success);
        var piece = Assert.Single(Videos);
        Assert.Equal(MediaTime.FromSeconds(20), piece.SourceIn);
        Assert.InRange(piece.Duration.TotalSeconds, 6.5 - 0.04, 6.5 + 0.04);   // 13 s of source at 2x, on the 25-fps grid (16.5 s is half a frame)
    }

    [Fact]
    public void A_cut_inside_a_dissolve_refuses_everything_and_a_locked_clip_is_left()
    {
        var ids = new[] { AddAsset("a.mp4", 30).Id, AddAsset("b.mp4", 30).Id };
        Assert.True(_edit.AddClips(ids).Success);
        var clips = Videos;
        Assert.True(_edit.AddTransition(clips[0].Id, clips[1].Id, MediaTime.FromSeconds(2)).Success);
        var before = _undo.CurrentPosition;
        // b's moment starts 0.4 s into b — inside the dissolve's zone at the cut.
        var refused = MomentEdits.KeepOnlyMoments(_edit, _projects, new[] { clips[1].Id },
            new Dictionary<Guid, ImmutableArray<ClipMoment>> { [clips[1].Id] = At(clips[1], (0.4, 13.4)) });
        Assert.False(refused.Result.Success);
        Assert.Same(before, _undo.CurrentPosition);
        Assert.Equal(2, Videos.Count);

        var track = _projects.Current.Timeline.VideoTracks.Single(t => t.Clips.Contains(clips[0]));
        Assert.True(_edit.SetTrackLocked(track.Id, true).Success);
        var lockedPosition = _undo.CurrentPosition;
        var locked = MomentEdits.KeepOnlyMoments(_edit, _projects, new[] { clips[0].Id },
            new Dictionary<Guid, ImmutableArray<ClipMoment>> { [clips[0].Id] = At(clips[0], (5, 18)) });
        Assert.True(locked.Result.NoChange);
        Assert.Equal(1, locked.Locked);
        Assert.Same(lockedPosition, _undo.CurrentPosition);
    }

    [Fact]
    public void An_edge_within_half_a_frame_of_the_clip_is_no_cut()
    {
        var asset = AddAsset("a.mp4", 30);
        Assert.True(_edit.AddClip(asset.Id).Success);
        var clip = Videos.Single();
        // A moment from 0.01 s (less than half a 25-fps frame) to 13.015 s, and one from 16.99 s to 29.99 s (the clip's end): two cuts.
        var moments = new Dictionary<Guid, ImmutableArray<ClipMoment>> { [clip.Id] = At(clip, (0.01, 13.015), (16.99, 29.99)) };
        Assert.Equal(new[] { MediaTime.FromSeconds(13), MediaTime.FromSeconds(17) }, MomentEdits.Cuts(clip, moments[clip.Id], Rate).OrderBy(t => t));
        var outcome = MomentEdits.KeepOnlyMoments(_edit, _projects, new[] { clip.Id }, moments);
        Assert.True(outcome.Result.Success, outcome.Result.Message);
        Assert.Equal(new[] { 0.0, 17 }, Videos.Select(c => c.SourceIn.TotalSeconds));
    }

    [Fact]
    public async Task The_commands_wait_for_the_export_and_the_strips_follow_the_zoom()
    {
        var editingLock = new EditingLock();
        var timeline = await GymTimeline(editingLock);
        Assert.True(timeline.KeepOnlyMomentsCommand.CanExecute(null));
        using (editingLock.Acquire())
        {
            Assert.False(timeline.KeepOnlyMomentsCommand.CanExecute(null));
            Assert.False(timeline.DeleteClipsWithoutMomentsCommand.CanExecute(null));
        }
        Assert.True(timeline.DeleteClipsWithoutMomentsCommand.CanExecute(null));

        var vm = timeline.Tracks.SelectMany(t => t.Clips).Single(c => c.Clip is VideoClip);
        var width = vm.HighlightSegments.Single().Width;
        timeline.ZoomInCommand.Execute(null);
        Assert.True(vm.HighlightSegments.Single().Width > width);
    }
}

/// <summary>D082 §4: the clip's context menu offers «Найти моменты» and, for a clip with moments, «Оставить только моменты».</summary>
[Collection(AvaloniaControlsCollection.Name)]
public sealed class MomentsMenuTests
{
    [Fact]
    public async Task The_clip_menu_offers_the_moments()
    {
        var timeline = await new MomentsUiTests().GymTimeline();
        var vm = timeline.Tracks.SelectMany(t => t.Clips).Single(c => c.Clip is VideoClip);
        var menu = AiVideoEditor.UI.Views.Panels.TimelineView.ClipMenu(timeline, vm).ItemsSource!.Cast<object>().ToList();
        Assert.Contains(menu, i => i is Avalonia.Controls.MenuItem { Name: "FindMomentsItem", CommandParameter: TimelineViewModel.MomentsNormal });
        Assert.Contains(menu, i => i is Avalonia.Controls.MenuItem { Name: "FindGymMomentsItem", CommandParameter: TimelineViewModel.MomentsGym });
        Assert.Contains(menu, i => i is Avalonia.Controls.MenuItem { Name: "KeepMomentsItem" });
    }
}
