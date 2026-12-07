using System.Collections.Immutable;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Music;
using AiVideoEditor.UI.Localization;
using AiVideoEditor.UI.ViewModels;
using AiVideoEditor.UI.Views;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Xunit;

namespace AiVideoEditor.UI.Tests;

/// <summary>D086: the music suggestions' window — the segments' rows, the first track picked, «Похожие», listening, the failures,
/// «Применить».</summary>
public class MusicSuggestionsViewModelTests
{
    private static MusicTrack Track(string id, MusicLicences licence = MusicLicences.By) => new("jamendo", id, "T" + id, "A" + id,
        MediaTime.FromSeconds(200), licence, "3.0", "https://www.jamendo.com/track/" + id, "https://s/" + id, "https://d/" + id,
        MusicSpeed.Low, ImmutableArray<string>.Empty);

    private static MusicSegment Segment(double from, double to, MusicSpeed speed = MusicSpeed.Low) =>
        new(MediaTime.FromSeconds(from), MediaTime.FromSeconds(to), 0.3, speed, FootageSegments.MoodTagsOf(speed));

    private sealed class Catalog : IMusicCatalog
    {
        public Func<MusicQuery, IReadOnlyList<MusicTrack>> Search { get; set; } = _ => [Track("1"), Track("2", MusicLicences.ByNcSa)];
        public Func<MusicTrack, IReadOnlyList<MusicTrack>> Similar { get; set; } = t => [t, Track("7"), Track("8")];
        public List<MusicQuery> Queries { get; } = new();
        public string Name => "Fake";

        public Task<IReadOnlyList<MusicTrack>> SearchAsync(MusicQuery query, CancellationToken cancellationToken)
        {
            Queries.Add(query);
            return Task.FromResult(Search(query));
        }

        public Task<IReadOnlyList<MusicTrack>> SimilarAsync(MusicTrack track, MusicQuery query, CancellationToken cancellationToken) =>
            Task.FromResult(Similar(track));

        public List<string> Words { get; } = new();
        public MusicQuery? WordsQuery { get; private set; }

        public Task<IReadOnlyList<MusicTrack>> FindAsync(string text, MusicQuery query, CancellationToken cancellationToken)
        {
            Words.Add(text);
            WordsQuery = query;
            return Task.FromResult<IReadOnlyList<MusicTrack>>([Track("w1"), Track("w2")]);
        }
    }

    private sealed class Player : IMusicPreviewPlayer
    {
        public string? Playing { get; private set; }
        public double Volume { get; set; }
        public TimeSpan Position { get; set; }
        public TimeSpan Length { get; set; } = TimeSpan.FromSeconds(200);
        public TimeSpan? Sought { get; private set; }
        public void Seek(TimeSpan position) => Sought = position;
        public Task<float[]> PeaksAsync(string streamUrl, int count, CancellationToken cancellationToken) =>
            Task.FromResult(Enumerable.Range(0, count).Select(i => i / (float)count).ToArray());
        public event EventHandler? Stopped;
        public Exception? Failure { get; set; }

        public Task PlayAsync(string streamUrl, CancellationToken cancellationToken)
        {
            if (Failure is not null) throw Failure;
            Stop();
            Playing = streamUrl;
            return Task.CompletedTask;
        }

        public void Stop()
        {
            if (Playing is null) return;
            Playing = null;
            Stopped?.Invoke(this, EventArgs.Empty);
        }

        public void Dispose() => Stop();
    }

    private static MusicSuggestionsViewModel Vm(Catalog catalog, Player player, IReadOnlyList<MusicSegment> segments,
        MusicLicences licences = MusicLicences.All) =>
        new((progress, _) =>
        {
            progress.Report((1, 1));
            return Task.FromResult(segments);
        }, catalog, player, licences, MusicPopularity.Week);

    [Fact]
    public async Task Each_segment_gets_its_tracks_with_the_first_picked()
    {
        var catalog = new Catalog();
        var vm = Vm(catalog, new Player(), [Segment(0, 60, MusicSpeed.VeryLow), Segment(60, 150, MusicSpeed.VeryHigh)]);
        await vm.LoadAsync();
        Assert.False(vm.IsBusy);
        Assert.Equal(2, vm.Segments.Count);
        Assert.Equal("1. 0:00–1:00 · " + Strings.Music_Level1, vm.Segments[0].Header);
        Assert.All(vm.Segments, s => Assert.Equal("1", s.Picked!.Track.Id));
        Assert.Equal([MusicSpeed.VeryLow, MusicSpeed.VeryHigh], catalog.Queries.Select(q => q.Speed));
        Assert.All(catalog.Queries, q => Assert.Equal(MusicPopularity.Week, q.Popularity));
        Assert.Equal(MediaTime.FromSeconds(90), catalog.Queries[1].MinDuration);
        Assert.True(vm.ApplyCommand.CanExecute(null));
        var nc = vm.Segments[0].Tracks[1];
        Assert.Contains(Strings.Music_NonCommercial, nc.LicenceNote);
        Assert.Contains(Strings.Music_ShareAlike, nc.LicenceNote);
        Assert.False(vm.Segments[0].Tracks[0].HasLicenceNote);
    }

    [Fact]
    public async Task Similar_keeps_the_picked_track_first_and_replaces_the_rest()
    {
        var vm = Vm(new Catalog(), new Player(), [Segment(0, 60)]);
        await vm.LoadAsync();
        var row = vm.Segments[0];
        row.Tracks[1].PickCommand.Execute(null);
        Assert.Equal("2", row.Picked!.Track.Id);
        await row.SimilarCommand.ExecuteAsync(null);
        Assert.Equal(["2", "7", "8"], row.Tracks.Select(t => t.Track.Id));
        Assert.Equal("2", row.Picked!.Track.Id);
        Assert.True(row.Tracks[0].IsPicked);
    }

    [Fact]
    public async Task One_track_plays_at_a_time_and_a_second_press_stops_it()
    {
        var player = new Player();
        var vm = Vm(new Catalog(), player, [Segment(0, 60), Segment(60, 120)]);
        await vm.LoadAsync();
        var a = vm.Segments[0].Tracks[0];
        var b = vm.Segments[1].Tracks[1];
        await a.PlayCommand.ExecuteAsync(null);
        Assert.True(a.IsPlaying);
        await b.PlayCommand.ExecuteAsync(null);
        Assert.False(a.IsPlaying);
        Assert.True(b.IsPlaying);
        Assert.Equal("https://s/2", player.Playing);
        await b.PlayCommand.ExecuteAsync(null);
        Assert.False(b.IsPlaying);
        Assert.Null(player.Playing);
        vm.Dispose();
    }

    [Fact]
    public async Task A_track_that_does_not_play_says_why()
    {
        var player = new Player { Failure = new MusicCatalogException(MusicCatalogFailure.Offline, "x") };
        var vm = Vm(new Catalog(), player, [Segment(0, 60)]);
        await vm.LoadAsync();
        await vm.Segments[0].Tracks[0].PlayCommand.ExecuteAsync(null);
        Assert.False(vm.Segments[0].Tracks[0].IsPlaying);
        Assert.Contains(Strings.Music_Offline, vm.Status);
    }

    [Fact]
    public async Task Offline_catalogue_and_nothing_found_are_told()
    {
        var offline = new Catalog { Search = _ => throw new MusicCatalogException(MusicCatalogFailure.Offline, "x") };
        var vm = Vm(offline, new Player(), [Segment(0, 60)]);
        await vm.LoadAsync();
        Assert.Equal(Strings.Music_Offline, vm.Status);
        Assert.Equal(Strings.Music_Offline, vm.Segments[0].Note);
        Assert.False(vm.ApplyCommand.CanExecute(null));

        var empty = Vm(new Catalog { Search = _ => [] }, new Player(), [Segment(0, 60)]);
        await empty.LoadAsync();
        Assert.Equal(Strings.Music_NoTracks, empty.Segments[0].Note);
        Assert.Null(empty.Segments[0].Picked);
    }

    [Fact]
    public async Task No_video_and_no_licence_end_at_once()
    {
        var noVideo = Vm(new Catalog(), new Player(), []);
        await noVideo.LoadAsync();
        Assert.Equal(Strings.Music_NoClips, noVideo.Status);
        Assert.False(noVideo.IsBusy);

        var catalog = new Catalog();
        var noLicence = Vm(catalog, new Player(), [Segment(0, 60)], MusicLicences.None);
        await noLicence.LoadAsync();
        Assert.Equal(Strings.Music_NoLicences, noLicence.Status);
        Assert.Empty(catalog.Queries);
    }

    [Fact]
    public async Task Apply_hands_over_each_segments_picked_track_and_stops_listening()
    {
        var player = new Player();
        var vm = Vm(new Catalog(), player, [Segment(0, 60), Segment(60, 120)]);
        await vm.LoadAsync();
        await vm.Segments[0].Tracks[0].PlayCommand.ExecuteAsync(null);
        vm.Segments[1].Tracks[1].PickCommand.Execute(null);
        IReadOnlyList<(MusicSegment Segment, MusicTrack Track)>? handed = null;
        vm.ApplyRequested += (_, picked) => handed = picked;
        vm.ApplyCommand.Execute(null);
        Assert.Null(player.Playing);
        Assert.NotNull(handed);
        Assert.Equal(["1", "2"], handed!.Select(p => p.Track.Id));
        Assert.Equal(MediaTime.FromSeconds(60), handed[1].Segment.Start);
    }

    [Fact]
    public async Task No_track_is_offered_to_two_segments_and_a_scene_is_named()
    {
        // The catalogue honours the exclusions, as both real ones do (MusicHttp.Pick).
        var all = Enumerable.Range(1, 12).Select(i => Track(i.ToString())).ToList();
        var catalog = new Catalog { Search = q => all.Where(t => !q.Excludes(t)).Take(q.Count).ToList() };
        var scene = SceneCatalog.Default.Scenes[1];
        var vm = Vm(catalog, new Player(), [Segment(0, 60) with { Scene = scene }, Segment(60, 120)]);
        await vm.LoadAsync();
        Assert.Equal(["1", "2", "3", "4", "5"], vm.Segments[0].Tracks.Select(t => t.Track.Id));
        Assert.Equal(["6", "7", "8", "9", "10"], vm.Segments[1].Tracks.Select(t => t.Track.Id));
        Assert.EndsWith(" · " + scene.Name, vm.Segments[0].Header);
        Assert.DoesNotContain(" · ", vm.Segments[1].Header[(vm.Segments[1].Header.LastIndexOf('·') + 1)..]);
    }

    [Fact]
    public async Task A_search_by_words_lists_the_matches_and_picks_the_best()
    {
        var catalog = new Catalog();
        var vm = Vm(catalog, new Player(), [Segment(0, 60)]);
        await vm.LoadAsync();
        var row = vm.Segments[0];
        Assert.False(row.FindCommand.CanExecute(null));
        row.SearchText = "  groove city ";
        await row.FindCommand.ExecuteAsync(null);
        Assert.Equal(["groove city"], catalog.Words);
        Assert.Equal(["1", "w1", "w2"], row.Tracks.Select(t => t.Track.Id));   // the picked one kept first
        Assert.Equal("w1", row.Picked!.Track.Id);                             // the best match picked
    }

    [Fact]
    public async Task A_named_song_is_found_even_when_it_was_offered_before()
    {
        var catalog = new Catalog();
        var vm = new MusicSuggestionsViewModel((_, _) => Task.FromResult<IReadOnlyList<MusicSegment>>([Segment(0, 60)]), catalog, new Player(),
            MusicLicences.All, MusicPopularity.Month, recent: [Track("w1").Key]);
        await vm.LoadAsync();
        vm.Segments[0].SearchText = "w";
        await vm.Segments[0].FindCommand.ExecuteAsync(null);
        Assert.False(catalog.WordsQuery!.Excludes(Track("w1")));
        Assert.Equal("w1", vm.Segments[0].Picked!.Track.Id);
    }

    [Fact]
    public async Task The_pieces_failing_end_the_search_with_words()
    {
        var vm = new MusicSuggestionsViewModel((_, _) => throw new InvalidOperationException("x"), new Catalog(), new Player(), MusicLicences.All, MusicPopularity.Month);
        await vm.LoadAsync();
        Assert.Equal((Strings.Music_Failed, false), (vm.Status, vm.IsBusy));
    }

    [Fact]
    public async Task The_playing_track_gets_its_outline_and_can_be_moved()
    {
        var player = new Player();
        var vm = Vm(new Catalog(), player, [Segment(0, 60)]);
        await vm.LoadAsync();
        var t = vm.Segments[0].Tracks[0];
        await t.PlayCommand.ExecuteAsync(null);
        for (var i = 0; i < 50 && t.Peaks is null; i++) await Task.Delay(10);
        Assert.Equal(MusicSuggestionsViewModel.PeakCount, t.Peaks!.Length);
        t.SeekCommand.Execute(0.5);
        Assert.Equal(TimeSpan.FromSeconds(100), player.Sought);
        Assert.Equal(0.5, t.Progress, 6);
        var other = vm.Segments[0].Tracks[1];
        other.SeekCommand.Execute(0.9);                                     // not playing: nothing
        Assert.Equal(TimeSpan.FromSeconds(100), player.Sought);
        vm.Dispose();
    }

    [Fact]
    public async Task The_tracks_of_earlier_windows_are_not_offered_again()
    {
        var all = Enumerable.Range(1, 12).Select(i => Track(i.ToString())).ToList();
        var catalog = new Catalog { Search = q => all.Where(t => !q.Excludes(t)).Take(q.Count).ToList() };
        var first = Vm(catalog, new Player(), [Segment(0, 60)]);
        await first.LoadAsync();
        var second = new MusicSuggestionsViewModel((_, _) => Task.FromResult<IReadOnlyList<MusicSegment>>([Segment(0, 60)]), catalog, new Player(),
            MusicLicences.All, MusicPopularity.Month, recent: first.ShownKeys);
        await second.LoadAsync();
        Assert.Equal(["6", "7", "8", "9", "10"], second.Segments[0].Tracks.Select(x => x.Track.Id));
    }

    [Fact]
    public void The_outline_maps_a_press_to_a_fraction() =>
        Assert.Equal((0.0, 0.25, 1.0), (AiVideoEditor.UI.Controls.MusicWaveform.FractionAt(-5, 200),
            AiVideoEditor.UI.Controls.MusicWaveform.FractionAt(50, 200), AiVideoEditor.UI.Controls.MusicWaveform.FractionAt(500, 200)));

    /// <summary>Twenty tracks, the licences in turn (1 CC0, 2 BY, 3 BY-SA, 4 BY-NC, 5 BY-NC-SA, 6 CC0 …); answers like the real catalogues.</summary>
    private static Catalog ByLicence()
    {
        var all = Enumerable.Range(1, 20).Select(i => Track(i.ToString(), MusicLicence.Each[(i - 1) % 5])).ToList();
        return new Catalog { Search = q => all.Where(t => (t.Licence & q.Licences) != 0 && !q.Excludes(t)).Take(q.Count).ToList() };
    }

    private static IEnumerable<string> Ids(MusicSuggestionsViewModel vm) => vm.Segments[0].Tracks.Select(t => t.Track.Id);

    [Fact]
    public async Task The_licence_buttons_start_off_for_all_and_narrow_the_repeated_search()
    {
        var catalog = ByLicence();
        var vm = Vm(catalog, new Player(), [Segment(0, 60)]);
        Assert.Equal(["CC0", "BY", "BY-SA", "BY-NC", "BY-NC-SA"], vm.Licences.Select(l => l.Name));
        Assert.DoesNotContain(vm.Licences, l => l.IsOn);
        Assert.False(vm.SearchAgainCommand.CanExecute(null));
        await vm.LoadAsync();
        Assert.Equal(MusicLicences.All, catalog.Queries[^1].Licences);
        Assert.Equal(["1", "2", "3", "4", "5"], Ids(vm));

        vm.Licences[1].IsOn = vm.Licences[2].IsOn = true;                       // BY and BY-SA
        await vm.SearchAgainCommand.ExecuteAsync(null);
        Assert.Equal(MusicLicences.By | MusicLicences.BySa, catalog.Queries[^1].Licences);
        Assert.Equal(["2", "3", "7", "8", "12"], Ids(vm));                       // those shown that fit stay
        Assert.False(vm.IsBusy);
    }

    [Fact]
    public async Task The_same_search_repeated_brings_other_tracks_and_refills_when_they_run_out()
    {
        var vm = Vm(ByLicence(), new Player(), [Segment(0, 60)]);
        await vm.LoadAsync();
        await vm.SearchAgainCommand.ExecuteAsync(null);
        Assert.Equal(["6", "7", "8", "9", "10"], Ids(vm));
        await vm.SearchAgainCommand.ExecuteAsync(null);
        Assert.Equal(["11", "12", "13", "14", "15"], Ids(vm));
        vm.Licences[1].IsOn = true;                                             // four BY tracks in all: 2, 7, 12, 17
        await vm.SearchAgainCommand.ExecuteAsync(null);
        Assert.Equal(["12", "17", "2", "7"], Ids(vm));
    }

    [Fact]
    public async Task The_filters_go_into_the_repeated_search_and_clear()
    {
        var catalog = ByLicence();
        var vm = Vm(catalog, new Player(), [Segment(0, 60)]);
        await vm.LoadAsync();
        Assert.True(vm.ChosenFilter.IsNone);
        Assert.Equal((Strings.Music_Filters, false), (vm.FiltersText, vm.ClearFiltersCommand.CanExecute(null)));
        MusicFilterOption Option(int group, string name) => vm.Filters[group].Options.Single(o => o.Name == name);

        Option(0, Strings.MusicTag_rock).IsOn = Option(0, Strings.MusicTag_jazz).IsOn = true;
        Option(1, Strings.MusicTag_happy).IsOn = true;
        Option(2, Strings.MusicTag_piano).IsOn = true;
        Option(3, Strings.Music_Tempo4).IsOn = true;
        Option(4, Strings.Music_VoiceFemale).IsOn = true;
        Option(4, Strings.Music_VoiceNone).IsOn = true;                          // one of the group: the female voice is released
        Option(5, Strings.Music_SoundAcoustic).IsOn = true;
        Option(6, Strings.MusicCountry_RUS).IsOn = true;
        Assert.Equal(Strings.Music_Filters + " (8)", vm.FiltersText);
        await vm.SearchAgainCommand.ExecuteAsync(null);
        var asked = catalog.Queries[^1].Asked;
        Assert.Equal(new[] { "rock", "jazz" }, asked.Genres.ToArray());
        Assert.Equal(new[] { "happy", "piano" }, asked.Moods.Concat(asked.Instruments).ToArray());
        Assert.Equal(new[] { MusicSpeed.High }, asked.Speeds.ToArray());
        Assert.Equal((MusicVoice.Instrumental, MusicSound.Acoustic, "RUS"), (asked.Voice, asked.Sound, asked.Countries.Single()));

        vm.ClearFiltersCommand.Execute(null);
        Assert.True(vm.ChosenFilter.IsNone);
        Assert.Equal(Strings.Music_Filters, vm.FiltersText);
    }

    [Fact]
    public void Every_filter_tag_and_country_has_its_name()
    {
        Assert.All(MusicFilter.AllCountries, t => Assert.NotNull(Strings.ResourceManager.GetString("MusicCountry_" + t, Strings.Culture)));
        Assert.All(MusicFilter.AllGenres.Concat(MusicFilter.AllMoods).Concat(MusicFilter.AllInstruments),
            t => Assert.NotNull(Strings.ResourceManager.GetString("MusicTag_" + t, Strings.Culture)));
    }

    [Fact]
    public async Task A_chosen_track_stays_while_its_licence_fits()
    {
        var vm = Vm(ByLicence(), new Player(), [Segment(0, 60)]);
        await vm.LoadAsync();
        vm.Segments[0].Tracks[3].PickCommand.Execute(null);                     // 4: BY-NC
        vm.Licences[3].IsOn = true;
        await vm.SearchAgainCommand.ExecuteAsync(null);
        Assert.Equal("4", vm.Segments[0].Picked!.Track.Id);
        vm.Licences[3].IsOn = false;
        vm.Licences[1].IsOn = true;
        await vm.SearchAgainCommand.ExecuteAsync(null);
        Assert.Equal("2", vm.Segments[0].Picked!.Track.Id);
        Assert.All(vm.Segments[0].Tracks, t => Assert.Equal(MusicLicences.By, t.Track.Licence));
    }

    [Fact]
    public async Task The_settings_licences_show_as_pressed_and_nothing_found_clears_the_list_and_the_sound()
    {
        var player = new Player();
        var catalog = ByLicence();
        var vm = Vm(catalog, player, [Segment(0, 60)], MusicLicences.By | MusicLicences.ByNc);
        Assert.Equal(["BY", "BY-NC"], vm.Licences.Where(l => l.IsOn).Select(l => l.Name));
        await vm.LoadAsync();
        Assert.All(vm.Segments[0].Tracks, t => Assert.True(t.Track.Licence is MusicLicences.By or MusicLicences.ByNc));
        await vm.Segments[0].Tracks[0].PlayCommand.ExecuteAsync(null);
        Assert.True(vm.IsListening);
        catalog.Search = _ => [];
        await vm.SearchAgainCommand.ExecuteAsync(null);
        Assert.Empty(vm.Segments[0].Tracks);
        Assert.Equal(Strings.Music_NoTracks, vm.Segments[0].Note);
        Assert.Null(player.Playing);
        Assert.False(vm.IsListening);
        Assert.False(vm.ApplyCommand.CanExecute(null));
        vm.Dispose();
    }

    [Fact]
    public void The_volume_slider_sets_the_players_volume_and_is_kept()
    {
        var player = new Player();
        double? kept = null;
        var vm = new MusicSuggestionsViewModel((_, _) => Task.FromResult<IReadOnlyList<MusicSegment>>([]), new Catalog(), player,
            MusicLicences.All, MusicPopularity.Month, 0.4, v => kept = v);
        Assert.Equal(40, vm.Volume, 6);
        Assert.Equal(0.4, player.Volume, 6);
        vm.Volume = 85;
        Assert.Equal(0.85, player.Volume, 6);
        Assert.Equal(0.85, kept!.Value, 6);
    }

    /// <summary>The window's view loads and shows the state (the real XAML, its bindings).</summary>
    [Collection(AvaloniaControlsCollection.Name)]
    public sealed class View
    {
        [Fact]
        public async Task The_view_shows_the_status_and_enables_apply_when_a_track_is_picked()
        {
            var vm = Vm(new Catalog(), new Player(), [Segment(0, 60)]);
            var view = new MusicSuggestionsView { DataContext = vm };
            var status = view.GetLogicalDescendants().OfType<TextBlock>().Single(t => t.Name == "StatusText");
            var apply = view.GetLogicalDescendants().OfType<Button>().Single(b => b.Name == "ApplyButton");
            Assert.Equal(Strings.Music_Analysing0, status.Text);
            Assert.False(apply.Command!.CanExecute(null));
            await vm.LoadAsync();
            Assert.Equal(vm.Status, status.Text);
            Assert.True(apply.Command!.CanExecute(null));
            Assert.Same(vm.Segments, view.GetLogicalDescendants().OfType<ItemsControl>().Single(i => i.Name == "SegmentsList").ItemsSource);
        }
    }
}
