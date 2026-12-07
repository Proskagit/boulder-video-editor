using System.Collections.Immutable;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Timeline.Commands;

namespace AiVideoEditor.Timeline;

/// <summary>
/// A proposed timeline change, described without touching the model: frame-rate
/// change, clip updates (move/trim/re-grid), inserts and removals, and transition changes (D025). The service
/// validates the resulting "effective" layout via <see cref="EffectiveClips"/> / <see cref="EffectiveTransitions"/>
/// and only then turns the plan into commands — so a rejected edit has no side effects.
/// </summary>
public sealed class EditPlan
{
    private readonly Sequence _sequence;
    private readonly ProjectSettings _settings;
    private readonly Dictionary<Clip, Track> _currentTrack = new();
    private readonly Dictionary<Clip, (Track To, ClipState After)> _updates = new();
    private readonly List<(Track Track, Clip Clip)> _inserts = new();
    private readonly Dictionary<Clip, Track> _removes = new();
    private readonly List<(Clip Clip, ClipPropertyValues After)> _properties = new();
    private readonly Dictionary<Transition, Track> _transitionTrack = new();
    private readonly Dictionary<Transition, TransitionState> _transitionUpdates = new();
    private readonly List<(Track Track, Transition Transition)> _transitionAdds = new();
    private readonly HashSet<Transition> _transitionRemoves = new();
    private readonly Dictionary<MediaBackedClip, ClipLinkState> _links = new();
    private readonly List<MediaBackedClip> _clearedLinks = new();
    private readonly Dictionary<VideoClip, ImmutableArray<HoldMarkup>> _routes = new();
    private readonly Dictionary<TemplateClip, TemplateProperties> _templateFields = new();
    private readonly Dictionary<TemplateClip, Guid?> _anchors = new();
    private readonly HashSet<Clip> _splitLefts = new();

    public EditPlan(Sequence sequence, ProjectSettings settings)
    {
        _sequence = sequence;
        _settings = settings;
        foreach (var track in AllTracks)
        {
            foreach (var clip in track.Clips)
                _currentTrack[clip] = track;
            foreach (var transition in track.Transitions)
                _transitionTrack[transition] = track;
        }
    }

    public FrameRate? NewFrameRate { get; private set; }
    public bool NewFrameRateLocked { get; private set; }

    /// <summary>The frame grid the planned result lives on.</summary>
    public FrameRate Rate => NewFrameRate ?? _settings.FrameRate;

    public IEnumerable<Track> AllTracks => _sequence.VideoTracks.Concat(_sequence.AudioTracks);

    public bool IsEmpty => NewFrameRate is null && _updates.Count == 0 && _inserts.Count == 0 && _removes.Count == 0 && _properties.Count == 0
        && _routes.Count == 0 && _templateFields.Count == 0 && _anchors.Count == 0
        && _transitionUpdates.Count == 0 && _transitionAdds.Count == 0 && _transitionRemoves.Count == 0 && _links.Count == 0;

    /// <summary>Dissolves <see cref="ReconcileTransitions"/> removed because their cut no longer exists.</summary>
    public int AutoRemovedTransitions { get; private set; }

    /// <summary>Of those, the crossfades (audio tracks, D032 R9): the note names them as such.</summary>
    public int AutoRemovedCrossfades { get; private set; }

    /// <summary>The types of the others (video tracks): the note names a library type (D044).</summary>
    public IReadOnlyList<string> AutoRemovedVideoTypes => _autoRemovedVideoTypes;

    private readonly List<string> _autoRemovedVideoTypes = new();

    /// <summary>True when the plan changes a transition.</summary>
    public bool ChangesTransitions => _transitionUpdates.Count > 0 || _transitionAdds.Count > 0 || _transitionRemoves.Count > 0;

    public Track TrackOf(Clip clip) => _currentTrack[clip];

    public void SetFrameRate(FrameRate rate, bool locked)
    {
        NewFrameRate = rate;
        NewFrameRateLocked = locked;
    }

    /// <summary>D078 amendment 3: the canvas the first video gives an empty project (nothing on it to rescale).</summary>
    public (int Width, int Height)? NewCanvas { get; private set; }

    public void SetCanvas(int width, int height) => NewCanvas = (width, height);

    public void Update(Clip clip, Track toTrack, ClipState after) => _updates[clip] = (toTrack, after);

    /// <summary>D069 §6: drops the updates that leave a clip as it is (the magnet may close a gap an edit opened, so the clip
    /// ends where it was) — a plan left empty is then no edit at all.</summary>
    public void DropNoOpUpdates()
    {
        foreach (var (clip, (to, after)) in _updates.ToList())
            if (to == TrackOf(clip) && after == ClipState.Capture(clip)) _updates.Remove(clip);
    }

    /// <summary>D069 amendment 1: the templates the overlay follow rule (a clip's move, trim or speed) planned — never one an edit
    /// lays out itself (a «Боулдер»'s layout, the FIT areas, an insert's split).</summary>
    public HashSet<Clip> FollowCarried { get; } = new();

    /// <summary>D069 amendment 1: forgets what the follow rule planned for the templates, so they are planned again from the clips'
    /// final places (the magnet may take a move back after the templates were carried). The templates an edit lays out itself
    /// keep their timing.</summary>
    public void ResetCarried()
    {
        foreach (var template in FollowCarried)
        {
            _updates.Remove(template);
            Carried.Remove(template);
        }
        FollowCarried.Clear();
    }

    /// <summary>D069 §6: drops a planned update again (a clip the magnet carried that would collide on its track).</summary>
    public void CancelUpdate(Clip clip) => _updates.Remove(clip);

    /// <summary>D069 §6: the clips of other video tracks the magnet carries with a main track clip.</summary>
    public HashSet<Clip> MagnetCarried { get; } = new();

    /// <summary>The track the plan inserts <paramref name="clip"/> into, or null when it is not a new clip of the plan.</summary>
    public Track? InsertTrackOf(Clip clip)
    {
        foreach (var (track, inserted) in _inserts)
            if (inserted == clip) return track;
        return null;
    }

    /// <summary>The timing the plan gives an existing clip, or null when it doesn't change it.</summary>
    public ClipState? PlannedState(Clip clip) => _updates.TryGetValue(clip, out var u) ? u.After : null;

    // --- Overlays (D048) ---------------------------------------------------------------------------------------------

    /// <summary>The templates whose timing the overlay rules planned (carried with their clip, trimmed, scaled) — told
    /// apart from a template the user edits itself.</summary>
    public HashSet<Clip> Carried { get; } = new();

    /// <summary>Replaces the markup of one route of a video clip as part of the edit (D048: a speed change, a trim, a split;
    /// D053: per route); null deletes it (the route keeps its green, if any).</summary>
    public void SetRoute(VideoClip clip, Guid routeId, HoldMarkup? after) =>
        _routes[clip] = RouteOverlays.Replace(RoutesOf(clip), routeId, after);

    /// <summary>The route markups the plan leaves on <paramref name="clip"/>.</summary>
    public ImmutableArray<HoldMarkup> RoutesOf(VideoClip clip) => _routes.TryGetValue(clip, out var r) ? r : clip.Routes;

    /// <summary>The markup the plan leaves for route <paramref name="routeId"/> of <paramref name="clip"/>, or null.</summary>
    public HoldMarkup? RouteOf(VideoClip clip, Guid routeId) => RouteOverlays.Find(RoutesOf(clip), routeId);

    /// <summary>Sets a template's fields (the status, its moment) as part of the edit; replaces an earlier value.</summary>
    public void SetTemplateFields(TemplateClip clip, TemplateProperties after) => _templateFields[clip] = after;

    /// <summary>The fields the plan leaves on <paramref name="clip"/>.</summary>
    public TemplateProperties TemplateFieldsOf(TemplateClip clip) =>
        _templateFields.TryGetValue(clip, out var p) ? p : TemplateProperties.Of(clip)!.Value;

    /// <summary>Sets the clip an existing template is anchored to (D048 §3.5).</summary>
    public void SetAnchor(TemplateClip clip, Guid? anchor) => _anchors[clip] = anchor;

    /// <summary>The anchor the plan leaves on <paramref name="clip"/>.</summary>
    public Guid? AnchorOf(TemplateClip clip) => _anchors.TryGetValue(clip, out var a) ? a : clip.AnchorClipId;

    /// <summary>Marks the left part of a split: the split's own overlay rule applies to it, not the trim's.</summary>
    public void MarkSplitLeft(Clip clip) => _splitLefts.Add(clip);

    public bool IsSplitLeft(Clip clip) => _splitLefts.Contains(clip);

    /// <summary>The commands of the overlay changes (markups, template fields, anchors).</summary>
    public List<IUndoableCommand> BuildOverlayCommands()
    {
        var commands = new List<IUndoableCommand>();
        foreach (var (clip, after) in _routes)
        {
            var before = clip.Routes;
            if (before.Length == after.Length && before.Zip(after).All(p => p.First.Id == p.Second.Id && p.First.SameAs(p.Second))) continue;
            commands.Add(new SetRoutesCommand(clip, before, after));
        }
        foreach (var (clip, after) in _templateFields)
        {
            var before = ClipPropertyValues.Capture(clip);
            var full = before with { Template = after };
            var fields = ClipPropertyValues.Diff(before, full);
            if (fields != ClipPropertyFields.None) commands.Add(new SetClipPropertiesCommand(clip, before, full, fields));
        }
        foreach (var (clip, after) in _anchors)
            if (clip.AnchorClipId != after) commands.Add(new SetTemplateAnchorCommand(clip, clip.AnchorClipId, after));
        return commands;
    }

    public void Insert(Track track, Clip clip) => _inserts.Add((track, clip));

    /// <summary>D069 amendment 2: video tracks the step adds (above the others), in order; added before the plan's clip changes.</summary>
    public List<Track> NewTracks { get; } = new();

    /// <summary>D086 amendment 7: audio tracks the step adds — apart from <see cref="NewTracks"/>, where the plates look for a place.</summary>
    public List<Track> NewAudioTracks { get; } = new();

    /// <summary>D071 amendment 2: video tracks the step leaves empty and removes (after every clip change; Undo puts them back).</summary>
    public List<Track> RemovedTracks { get; } = new();

    /// <summary>D069 amendment 2: the templates the step moved to another track so as not to push a clip — the track every later
    /// rule of the step keeps them on.</summary>
    public Dictionary<Clip, Track> Relocated { get; } = new();

    /// <summary>The track a template stays on in this step: where it was relocated, else its own.</summary>
    public Track TrackFor(Clip clip) => Relocated.TryGetValue(clip, out var track) ? track : TrackOf(clip);

    /// <summary>D069 amendment 2: moves a clip the plan inserts to another track.</summary>
    public void MoveInsert(Clip clip, Track track)
    {
        var index = _inserts.FindIndex(i => i.Clip == clip);
        if (index >= 0) _inserts[index] = (track, clip);
    }

    public void Remove(Clip clip) => _removes[clip] = _currentTrack[clip];

    /// <summary>The planned clip changes (move, trim, re-grid, …): each existing clip, its track and its timing after.</summary>
    public IEnumerable<(Clip Clip, Track To, ClipState After)> Updates => _updates.Select(u => (u.Key, u.Value.To, u.Value.After));

    /// <summary>True when the plan changes or removes the existing <paramref name="clip"/>.</summary>
    public bool Changes(Clip clip) => _updates.ContainsKey(clip) || _removes.ContainsKey(clip);

    /// <summary>True when the plan removes the existing <paramref name="clip"/>.</summary>
    public bool Removes(Clip clip) => _removes.ContainsKey(clip);

    /// <summary>Sets non-timing properties of an existing clip as part of the edit (e.g. the fade a split takes off
    /// the left part, D025); only the groups given in <paramref name="after"/> change. Timing validation ignores them.</summary>
    public void SetProperties(Clip clip, ClipPropertyValues after) => _properties.Add((clip, after));

    /// <summary>
    /// Fades never exceed their clip (D025 §2, product owner 2026-09-30): a clip the plan shortens — trim, split, speed,
    /// re-grid — has a stored Fade In / Fade Out longer than its planned frames cut to its length, in the same step
    /// (undo restores them). Inserted clips (a split's right part, not in the model yet) are cut directly.
    /// </summary>
    public void ClampFades()
    {
        var rate = Rate;
        foreach (var (clip, update) in _updates)
        {
            var planned = PlannedFade(clip);
            var clamped = Clamp(planned, Frames(update.After), rate);
            if (clamped != planned) SetFade(clip, clamped);
        }
        foreach (var (_, clip) in _inserts)
        {
            var clamped = Clamp(FadeProperties.Of(clip), Frames(ClipState.Capture(clip)), rate);
            (clip.FadeIn, clip.FadeOut) = (clamped.FadeIn, clamped.FadeOut);
        }

        long Frames(ClipState state) => (state.Start + state.Duration).ToFrameFloor(rate) - state.Start.ToFrameFloor(rate);
    }

    /// <summary>The fades cut to <paramref name="frames"/> whole frames of <paramref name="rate"/>; each one unchanged
    /// when it fits.</summary>
    public static FadeProperties Clamp(FadeProperties fade, long frames, FrameRate rate)
    {
        var max = MediaTime.FromFrame(Math.Max(0, frames), rate);
        return new FadeProperties(
            TransitionRules.Frames(fade.FadeIn, rate) > frames ? max : fade.FadeIn,
            TransitionRules.Frames(fade.FadeOut, rate) > frames ? max : fade.FadeOut);
    }

    /// <summary>The fades the plan leaves on an existing clip.</summary>
    private FadeProperties PlannedFade(Clip clip) =>
        _properties.LastOrDefault(p => p.Clip == clip && p.After.Fade is not null).After.Fade ?? FadeProperties.Of(clip);

    private void SetFade(Clip clip, FadeProperties fade)
    {
        var index = _properties.FindLastIndex(p => p.Clip == clip);
        if (index >= 0) _properties[index] = (clip, _properties[index].After with { Fade = fade });
        else _properties.Add((clip, new ClipPropertyValues(null, null, null, fade)));
    }

    /// <summary>The commands for the property changes alone (<see cref="SetProperties"/>, <see cref="ClampFades"/>).</summary>
    public List<IUndoableCommand> BuildPropertyCommands()
    {
        var commands = new List<IUndoableCommand>();
        foreach (var (clip, after) in _properties)
        {
            var before = ClipPropertyValues.Capture(clip);
            var full = new ClipPropertyValues(after.Visual ?? before.Visual, after.Audio ?? before.Audio, after.Text ?? before.Text,
                after.Fade ?? before.Fade, after.Template ?? before.Template);
            var fields = ClipPropertyValues.Diff(before, full);
            if (fields != ClipPropertyFields.None)
                commands.Add(new SetClipPropertiesCommand(clip, before, full, fields));
        }
        return commands;
    }

    // --- Links (D032 R5) ---------------------------------------------------------------------------------------------

    /// <summary>Sets an existing clip's link state as part of the edit (Link, Unlink, Unlink Audio).</summary>
    public void SetLink(MediaBackedClip clip, ClipLinkState after) => _links[clip] = after;

    /// <summary>The link state the plan leaves on <paramref name="clip"/> (an inserted clip: its own).</summary>
    public ClipLinkState LinkStateOf(MediaBackedClip clip) =>
        _links.TryGetValue(clip, out var after) ? after : ClipLinkState.Capture(clip);

    /// <summary>Existing clips whose link <see cref="ReconcileLinks"/> cleared because their partner is gone.</summary>
    public IReadOnlyList<MediaBackedClip> ClearedLinks => _clearedLinks;

    /// <summary>Every clip the plan would leave on any track (a new track of an insert included), with its planned link.</summary>
    public IEnumerable<(Clip Clip, Guid? LinkId)> EffectiveLinks() =>
        AllTracks.Concat(_inserts.Select(i => i.Track)).Distinct()
            .SelectMany(EffectiveClips)
            .Select(c => (c.Clip, c.Clip is MediaBackedClip m ? LinkStateOf(m).LinkId : null));

    /// <summary>
    /// No half link is ever kept (D032 R5): a link whose other clip the plan removes (or that is left alone for any other
    /// reason) is cleared in the same step — on an existing clip by a planned link change (<see cref="ClearedLinks"/>,
    /// which the service refuses on a locked track, AQ12), on an inserted clip directly.
    /// </summary>
    public void ReconcileLinks()
    {
        var members = EffectiveLinks().Where(c => c.LinkId is not null).GroupBy(c => c.LinkId!.Value);
        foreach (var group in members)
        {
            if (group.Count() != 1) continue;
            var clip = (MediaBackedClip)group.Single().Clip;
            if (_inserts.Any(i => i.Clip == clip))
            {
                clip.LinkId = null;
                continue;
            }
            _links[clip] = LinkStateOf(clip) with { LinkId = null };
            _clearedLinks.Add(clip);
        }
    }

    /// <summary>The commands for the link changes alone.</summary>
    public List<IUndoableCommand> BuildLinkCommands(string description)
    {
        var commands = new List<IUndoableCommand>();
        foreach (var (clip, after) in _links)
        {
            if (_removes.ContainsKey(clip)) continue;
            var before = ClipLinkState.Capture(clip);
            if (before != after) commands.Add(new SetClipLinkCommand(clip, before, after, description));
        }
        return commands;
    }

    // --- Transitions (D025) ------------------------------------------------------------------------------------------

    public void AddTransition(Track track, Transition transition) => _transitionAdds.Add((track, transition));

    public void RemoveTransition(Transition transition) => _transitionRemoves.Add(transition);

    public void UpdateTransition(Transition transition, TransitionState after) => _transitionUpdates[transition] = after;

    /// <summary>The transition as the plan would leave it (track, anchor, length).</summary>
    public TransitionState StateOf(Transition transition) =>
        _transitionUpdates.TryGetValue(transition, out var after) ? after
        : _transitionTrack.TryGetValue(transition, out var track) ? TransitionState.Capture(track, transition)
        : TransitionState.Capture(_transitionAdds.First(a => a.Transition == transition).Track, transition);

    /// <summary>Every transition the plan would leave, with its state.</summary>
    public IEnumerable<(Transition Transition, TransitionState State)> AllEffectiveTransitions() =>
        _transitionTrack.Keys.Concat(_transitionAdds.Select(a => a.Transition))
            .Where(t => !_transitionRemoves.Contains(t))
            .Select(t => (t, StateOf(t)));

    /// <summary>The transitions <paramref name="track"/> would hold after the plan is applied.</summary>
    public IEnumerable<(Transition Transition, TransitionState State)> EffectiveTransitions(Track track) =>
        AllEffectiveTransitions().Where(t => t.State.Track == track);

    /// <summary>True when the plan creates or changes the transition or changes one of its clips — or changes the frame
    /// rate, which re-derives every zone's frames and their split around the cut even where no clip moves (D028 Step
    /// 13.5, FR-1): its source handles are then checked (D025 §4: only when an edit creates or keeps a dissolve).</summary>
    public bool IsTouched(Transition transition)
    {
        if (NewFrameRate is { } rate && rate != _settings.FrameRate) return true;
        if (_transitionUpdates.ContainsKey(transition) || _transitionAdds.Any(a => a.Transition == transition)) return true;
        var state = StateOf(transition);
        return Changes(state.LeftClipId) || Changes(state.RightClipId);

        bool Changes(Guid clipId) =>
            _updates.Keys.Any(c => c.Id == clipId) || _inserts.Any(i => i.Clip.Id == clipId);
    }

    /// <summary>
    /// Brings every transition in line with the planned clips (D025 §5): a dissolve whose clips were removed, ended up
    /// on different tracks or no longer touch is removed (counted in <see cref="AutoRemovedTransitions"/>); one whose
    /// two clips moved together to another track moves with them. What stays is validated afterwards (zone, handles).
    /// </summary>
    public void ReconcileTransitions()
    {
        var clips = new Dictionary<Guid, (Track Track, ClipState State)>();
        foreach (var track in AllTracks)
            foreach (var (clip, state) in EffectiveClips(track))
                clips[clip.Id] = (track, state);

        foreach (var (transition, state) in AllEffectiveTransitions().ToList())
        {
            if (!clips.TryGetValue(state.LeftClipId, out var left) || !clips.TryGetValue(state.RightClipId, out var right)
                || left.Track != right.Track || left.State.End != right.State.Start)
            {
                _transitionRemoves.Add(transition);
                AutoRemovedTransitions++;
                if (state.Track.Type == TrackType.Audio) AutoRemovedCrossfades++;
                else _autoRemovedVideoTypes.Add(state.TypeId);
            }
            else if (left.Track != state.Track)
            {
                _transitionUpdates[transition] = state with { Track = left.Track };
            }
        }
    }

    /// <summary>Tracks whose transitions the plan may change or that hold clips it changes.</summary>
    public IEnumerable<Track> TransitionTracks =>
        AffectedTracks
            .Concat(_removes.Values)
            .Concat(_transitionAdds.Select(a => a.Track))
            .Concat(_transitionUpdates.Values.Select(s => s.Track))
            .Concat(_transitionUpdates.Keys.Where(_transitionTrack.ContainsKey).Select(t => _transitionTrack[t]))
            .Distinct();

    /// <summary>The commands for the transition changes alone (removes, updates, adds, in that order).</summary>
    public List<IUndoableCommand> BuildTransitionCommands(string updateDescription = "Update Dissolve")
    {
        var commands = new List<IUndoableCommand>();
        foreach (var transition in _transitionRemoves.Where(_transitionTrack.ContainsKey))
            commands.Add(new RemoveTransitionCommand(_transitionTrack[transition], transition));
        foreach (var (transition, after) in _transitionUpdates)
        {
            if (_transitionRemoves.Contains(transition) || !_transitionTrack.TryGetValue(transition, out var track)) continue;
            var before = TransitionState.Capture(track, transition);
            if (before != after) commands.Add(new UpdateTransitionCommand(transition, before, after, updateDescription));
        }
        foreach (var (track, transition) in _transitionAdds)
        {
            if (_transitionRemoves.Contains(transition)) continue;
            var target = track;
            if (_transitionUpdates.TryGetValue(transition, out var after))
            {
                after.ApplyTo(transition);   // not in the model yet: its final state is the one added
                target = after.Track;
            }
            commands.Add(new AddTransitionCommand(target, transition));
        }
        return commands;
    }

    /// <summary>Tracks whose contents change (all tracks when the frame rate changes).</summary>
    public IEnumerable<Track> AffectedTracks
    {
        get
        {
            if (NewFrameRate is not null) return AllTracks;
            return _updates.Keys.Select(TrackOf)
                .Concat(_updates.Values.Select(u => u.To))
                .Concat(_inserts.Select(i => i.Track))
                .Distinct();
        }
    }

    /// <summary>What <paramref name="track"/> would contain after the plan is applied.</summary>
    public IEnumerable<(Clip Clip, ClipState State)> EffectiveClips(Track track)
    {
        foreach (var (clip, current) in _currentTrack)
        {
            if (_removes.ContainsKey(clip)) continue;

            if (_updates.TryGetValue(clip, out var update))
            {
                if (update.To == track) yield return (clip, update.After);
            }
            else if (current == track)
            {
                yield return (clip, ClipState.Capture(clip));
            }
        }

        foreach (var (insertTrack, clip) in _inserts)
            if (insertTrack == track)
                yield return (clip, ClipState.Capture(clip));
    }

    /// <summary>Every clip the plan leaves, on any track (also on a track the same step adds), with its planned state.</summary>
    public IEnumerable<(Clip Clip, ClipState State)> AllEffectiveClips()
    {
        foreach (var (clip, _) in _currentTrack)
        {
            if (_removes.ContainsKey(clip)) continue;
            yield return (clip, _updates.TryGetValue(clip, out var update) ? update.After : ClipState.Capture(clip));
        }
        foreach (var (_, clip) in _inserts) yield return (clip, ClipState.Capture(clip));
    }

    /// <summary>Builds the single undoable command that applies this plan.</summary>
    public IUndoableCommand BuildCommand(string description)
    {
        var commands = new List<IUndoableCommand>();

        foreach (var track in NewTracks.Concat(NewAudioTracks)) commands.Add(new AddTrackCommand(_sequence, track));   // D069 amendment 2

        if (NewFrameRate is { } rate)
            commands.Add(new SetFrameRateCommand(_settings, _settings.FrameRate, _settings.IsFrameRateLocked, rate, NewFrameRateLocked));
        if (NewCanvas is { } canvas && (canvas.Width != _settings.FrameWidth || canvas.Height != _settings.FrameHeight))
            commands.Add(new SetCanvasSizeCommand(_settings, _settings.FrameWidth, _settings.FrameHeight, canvas.Width, canvas.Height));

        foreach (var (clip, track) in _removes)
            commands.Add(new RemoveClipCommand(track, clip));

        var changes = _updates
            .Select(u => new ClipChange(u.Key, TrackOf(u.Key), ClipState.Capture(u.Key), u.Value.To, u.Value.After))
            .ToList();
        if (changes.Count > 0)
            commands.Add(new UpdateClipsCommand(description, changes));

        foreach (var (track, clip) in _inserts)
            commands.Add(new InsertClipCommand(track, clip, description));

        commands.AddRange(BuildPropertyCommands());
        commands.AddRange(BuildTransitionCommands());
        commands.AddRange(BuildLinkCommands(description));
        commands.AddRange(BuildOverlayCommands());
        foreach (var track in RemovedTracks) commands.Add(new RemoveTrackCommand(_sequence, track));   // D071 amendment 2

        if (commands.Count == 0)
            throw new InvalidOperationException("Cannot build a command from an empty plan.");

        return commands.Count == 1 ? commands[0] : new CompositeCommand(description, commands);
    }
}
