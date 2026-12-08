using System.Collections.Immutable;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Interfaces;

namespace AiVideoEditor.Timeline.Commands;

/// <summary>Keeps <see cref="Track.Clips"/> sorted by start — an invariant every
/// command relies on (and the view renders from).</summary>
internal static class TrackClipList
{
    public static void InsertSorted(Track track, Clip clip)
    {
        var index = track.Clips.FindIndex(c => c.TimelineStart > clip.TimelineStart);
        track.Clips.Insert(index < 0 ? track.Clips.Count : index, clip);
    }

    public static void Remove(Track track, Clip clip)
    {
        if (!track.Clips.Remove(clip))
            throw new InvalidOperationException($"Clip {clip.Id} is not on track '{track.Name}'.");
    }
}

/// <summary>One clip's move/trim/re-grid: possibly to another track, from one absolute state to another.</summary>
public sealed record ClipChange(Clip Clip, Track FromTrack, ClipState Before, Track ToTrack, ClipState After);

/// <summary>Applies a set of <see cref="ClipChange"/>s. All clips are detached first
/// and re-inserted afterwards so intermediate orderings never matter.</summary>
public sealed class UpdateClipsCommand(string description, IReadOnlyList<ClipChange> changes) : IUndoableCommand
{
    public string Description { get; } = description;

    public IReadOnlyList<ClipChange> Changes { get; } = changes;

    public void Execute()
    {
        foreach (var c in Changes) TrackClipList.Remove(c.FromTrack, c.Clip);
        foreach (var c in Changes)
        {
            c.After.ApplyTo(c.Clip);
            TrackClipList.InsertSorted(c.ToTrack, c.Clip);
        }
    }

    public void Undo()
    {
        foreach (var c in Changes) TrackClipList.Remove(c.ToTrack, c.Clip);
        foreach (var c in Changes)
        {
            c.Before.ApplyTo(c.Clip);
            TrackClipList.InsertSorted(c.FromTrack, c.Clip);
        }
    }
}

/// <summary>Adds an already-constructed clip (its Id is fixed at construction, so
/// Redo recreates the very same clip and selections/references stay valid).</summary>
public sealed class InsertClipCommand(Track track, Clip clip, string description = "Add Clip") : IUndoableCommand
{
    public string Description { get; } = description;
    public Track Track { get; } = track;
    public Clip Clip { get; } = clip;

    public void Execute() => TrackClipList.InsertSorted(Track, Clip);
    public void Undo() => TrackClipList.Remove(Track, Clip);
}

/// <summary>Removes a clip; Undo puts the same object back.</summary>
public sealed class RemoveClipCommand(Track track, Clip clip) : IUndoableCommand
{
    public string Description => "Delete Clip";
    public Track Track { get; } = track;
    public Clip Clip { get; } = clip;

    public void Execute() => TrackClipList.Remove(Track, Clip);
    public void Undo() => TrackClipList.InsertSorted(Track, Clip);
}

/// <summary>Sets the project frame rate and its lock flag; Undo restores both.</summary>
public sealed class SetFrameRateCommand(
    ProjectSettings settings, FrameRate oldRate, bool oldLocked, FrameRate newRate, bool newLocked) : IUndoableCommand
{
    public string Description => "Set Project Frame Rate";

    public void Execute()
    {
        settings.FrameRate = newRate;
        settings.IsFrameRateLocked = newLocked;
    }

    public void Undo()
    {
        settings.FrameRate = oldRate;
        settings.IsFrameRateLocked = oldLocked;
    }
}

/// <summary>Sets the project canvas size, width and height together (D028, Step 13.4); Undo restores both.</summary>
public sealed class SetCanvasSizeCommand(ProjectSettings settings, int oldWidth, int oldHeight, int newWidth, int newHeight)
    : IUndoableCommand
{
    public string Description => "Set Frame Size";

    public void Execute() => (settings.FrameWidth, settings.FrameHeight) = (newWidth, newHeight);

    public void Undo() => (settings.FrameWidth, settings.FrameHeight) = (oldWidth, oldHeight);
}

/// <summary>Sets the project's export settings (D028, Step 13.9): one immutable record replaced by another; Undo puts the
/// old one back. Not mergeable: each Apply is one step.</summary>
public sealed class SetExportEncodingCommand(ProjectSettings settings, ExportEncoding oldEncoding, ExportEncoding newEncoding)
    : IUndoableCommand
{
    public string Description => "Change Export Settings";

    public void Execute() => settings.Export = newEncoding;

    public void Undo() => settings.Export = oldEncoding;
}

/// <summary>The training's clock correction W − C (Phase 35, D049 §2).</summary>
public sealed class SetTrainingClockCorrectionCommand(Core.Telemetry.TrainingReference training, MediaTime before, MediaTime after)
    : IUndoableCommand
{
    public string Description => "Change Training Clock Correction";

    public void Execute() => training.ClockCorrection = after;

    public void Undo() => training.ClockCorrection = before;
}

/// <summary>A video's recording-zero override Z in camera time C (Phase 35, D049 §2).</summary>
public sealed class SetRecordingZeroOverrideCommand(MediaAsset asset, DateTimeOffset? before, DateTimeOffset? after) : IUndoableCommand
{
    public string Description => "Set Recording Start";

    public void Execute() => asset.RecordingZeroOverrideUtc = after;

    public void Undo() => asset.RecordingZeroOverrideUtc = before;
}

/// <summary>D056 §2: the layouts of FIT areas laid out again (their bounds are the plan's command).</summary>
public sealed class SetFitLayoutsCommand(IReadOnlyList<(TemplateClip Template, FitAreaLayout? Before, FitAreaLayout After)> layouts) : IUndoableCommand
{
    public string Description => "Lay Out FIT Areas Again";

    public void Execute()
    {
        foreach (var (template, _, after) in layouts) template.FitLayout = after;
    }

    public void Undo()
    {
        foreach (var (template, before, _) in layouts) template.FitLayout = before;
    }
}

/// <summary>D056 §4: the computed route starts <c>T</c> of route areas laid out (again).</summary>
public sealed class SetRouteStartsCommand(IReadOnlyList<(TemplateClip Template, MediaTime? Before, MediaTime? After)> starts) : IUndoableCommand
{
    public string Description => "Set Route Start";

    public void Execute()
    {
        foreach (var (template, _, after) in starts) template.RouteStart = after;
    }

    public void Undo()
    {
        foreach (var (template, before, _) in starts) template.RouteStart = before;
    }
}

public sealed class AddTrackCommand(Sequence sequence, Track track) : IUndoableCommand
{
    public string Description => "Add Track";
    public Track Track { get; } = track;

    private List<Track> List => Track.Type == TrackType.Video ? sequence.VideoTracks : sequence.AudioTracks;

    public void Execute() => List.Add(Track);

    public void Undo()
    {
        if (!List.Remove(Track))
            throw new InvalidOperationException($"Track '{Track.Name}' is not in the sequence.");
    }
}

/// <summary>Removes a track with everything on it (D027 §3); Undo puts the same object back at the same place of its
/// list, so its order, name, flags, clips and dissolves come back unchanged.</summary>
public sealed class RemoveTrackCommand(Sequence sequence, Track track) : IUndoableCommand
{
    private int _index = -1;

    public string Description => "Delete Track";
    public Track Track { get; } = track;

    private List<Track> List => Track.Type == TrackType.Video ? sequence.VideoTracks : sequence.AudioTracks;

    public void Execute()
    {
        _index = List.IndexOf(Track);
        if (_index < 0) throw new InvalidOperationException($"Track '{Track.Name}' is not in the sequence.");
        List.RemoveAt(_index);
    }

    public void Undo() => List.Insert(Math.Min(_index, List.Count), Track);
}

/// <summary>Removes a media asset from the project's media list (D027 §4); Undo puts the same object back at the same
/// index, so its id, path, metadata and analysis state come back as they are. Execute and Undo each tell the project
/// (<paramref name="notify"/> — <c>NotifyMediaAssetsChanged</c>), so the Media Browser follows. The file on disk is
/// never touched.</summary>
public sealed class RemoveMediaAssetCommand(List<MediaAsset> assets, MediaAsset asset, Action notify) : IUndoableCommand
{
    private int _index = -1;

    public string Description => "Remove Media";
    public MediaAsset Asset { get; } = asset;

    public void Execute()
    {
        _index = assets.IndexOf(Asset);
        if (_index < 0) throw new InvalidOperationException($"Media '{Asset.FileName}' is not in the project.");
        assets.RemoveAt(_index);
        notify();
    }

    public void Undo()
    {
        assets.Insert(Math.Min(_index, assets.Count), Asset);
        notify();
    }
}

/// <summary>Adds a marker (D027 §6), keeping <see cref="Sequence.Markers"/> sorted by position; Undo takes the same
/// object out again, so Redo brings back the very same marker (id, label, colour).</summary>
/// <summary>D058 §4: a marker's label.</summary>
public sealed class SetMarkerLabelCommand(Marker marker, string before, string after) : IUndoableCommand
{
    public string Description => "Rename Marker";
    public void Execute() => marker.Label = after;
    public void Undo() => marker.Label = before;
}

public sealed class AddMarkerCommand(Sequence sequence, Marker marker) : IUndoableCommand
{
    public string Description => "Add Marker";
    public Marker Marker { get; } = marker;

    public void Execute()
    {
        var index = sequence.Markers.FindIndex(m => m.Position > Marker.Position);
        sequence.Markers.Insert(index < 0 ? sequence.Markers.Count : index, Marker);
    }

    public void Undo()
    {
        if (!sequence.Markers.Remove(Marker))
            throw new InvalidOperationException($"Marker {Marker.Id} is not in the sequence.");
    }
}

/// <summary>Removes a marker; Undo puts the same object back where it was.</summary>
public sealed class RemoveMarkerCommand(Sequence sequence, Marker marker) : IUndoableCommand
{
    private int _index = -1;

    public string Description => "Remove Marker";
    public Marker Marker { get; } = marker;

    public void Execute()
    {
        _index = sequence.Markers.IndexOf(Marker);
        if (_index < 0) throw new InvalidOperationException($"Marker {Marker.Id} is not in the sequence.");
        sequence.Markers.RemoveAt(_index);
    }

    public void Undo() => sequence.Markers.Insert(Math.Min(_index, sequence.Markers.Count), Marker);
}

/// <summary>One track's <see cref="Track.Order"/> before and after a move.</summary>
public readonly record struct TrackOrderChange(Track Track, int Before, int After);

/// <summary>Sets the <see cref="Track.Order"/> of tracks from one absolute state to another (D027 §3): the layer order
/// of the timeline, the Preview and the export. Nothing else changes; Undo writes the captured values back.</summary>
public sealed class SetTrackOrderCommand(IReadOnlyList<TrackOrderChange> changes) : IUndoableCommand
{
    public string Description => "Move Track";
    public IReadOnlyList<TrackOrderChange> Changes { get; } = changes;

    public void Execute()
    {
        foreach (var c in Changes) c.Track.Order = c.After;
    }

    public void Undo()
    {
        foreach (var c in Changes) c.Track.Order = c.Before;
    }
}

/// <summary>One of a track's state flags (D030 §4).</summary>
public enum TrackStateFlag { Muted, Hidden, Locked, Solo }

/// <summary>
/// D064 amendment 1: a video clip's sound and its Follow changed together — a volume point and a followed part's keyframe are one
/// keyframe. One undo step; the steps of one gesture (a drag) merge as their two halves do.
/// </summary>
public sealed class SetSoundAndFollowCommand(SetClipPropertiesCommand properties, SetClipFollowCommand follow) : IMergeableCommand
{
    public SetClipPropertiesCommand Properties { get; } = properties;
    public SetClipFollowCommand Follow { get; } = follow;

    public string Description => Properties.Description;

    public void Execute()
    {
        Properties.Execute();
        Follow.Execute();
    }

    public void Undo()
    {
        Follow.Undo();
        Properties.Undo();
    }

    public bool TryMerge(IUndoableCommand next, out IUndoableCommand? merged)
    {
        merged = null;
        if (next is not SetSoundAndFollowCommand n || Properties.Gesture is null || !ReferenceEquals(Properties.Gesture, n.Properties.Gesture))
            return false;
        if (!Properties.TryMerge(n.Properties, out var props) || !Follow.TryMerge(n.Follow, out var follow)) return false;
        var p = props as SetClipPropertiesCommand ?? new SetClipPropertiesCommand(Properties.Clip, Properties.Before, Properties.Before, Properties.Fields, Properties.Gesture);
        var f = follow as SetClipFollowCommand ?? new SetClipFollowCommand(Follow.Clip, Follow.Before, Follow.Before, Follow.Gesture);
        if (props is null && follow is null) return true;   // the gesture came back to where it started
        merged = new SetSoundAndFollowCommand(p, f);
        return true;
    }
}

/// <summary>D064 §1: a track's mix — its volume and its ducking.</summary>
public readonly record struct TrackMix(double Volume, Core.Audio.DuckingSettings? Ducking)
{
    public static TrackMix Of(Track track) => new(track.Volume, track.Ducking);

    public void ApplyTo(Track track) => (track.Volume, track.Ducking) = (Volume, Ducking);
}

/// <summary>D064 §1: sets a track's volume and ducking; consecutive volume changes of the same track (a slider's drag, the
/// same <paramref name="gesture"/>) merge into one step.</summary>
public sealed class SetTrackMixCommand(Track track, TrackMix before, TrackMix after, object? gesture = null) : IMergeableCommand
{
    public Track Track { get; } = track;
    public TrackMix Before { get; } = before;
    public TrackMix After { get; } = after;
    public object? Gesture { get; } = gesture;

    public string Description => Before.Ducking != After.Ducking ? "Change Ducking" : "Change Track Volume";

    public void Execute() => After.ApplyTo(Track);
    public void Undo() => Before.ApplyTo(Track);

    public bool TryMerge(IUndoableCommand next, out IUndoableCommand? merged)
    {
        merged = null;
        if (next is not SetTrackMixCommand n || n.Track != Track || n.Before != After || Gesture is null || !ReferenceEquals(n.Gesture, Gesture))
            return false;
        if (n.After != Before) merged = new SetTrackMixCommand(Track, Before, n.After, Gesture);
        return true;
    }
}

/// <summary>D080 amendment 4: a clip's «Автоулучшение» values set (with its colour, one step) or cleared.</summary>
public sealed class SetClipColorAutoCommand(VideoClip clip, Core.Color.ColorCorrection? before, Core.Color.ColorCorrection? after) : IUndoableCommand
{
    public string Description => "Change Colour";
    public void Execute() => clip.ColorAuto = after;
    public void Undo() => clip.ColorAuto = before;
}

/// <summary>D069 §7: a video clip's colour correction; the changes of one gesture (a slider's drag) merge into one step.</summary>
public sealed class SetClipColorCommand(VideoClip clip, Core.Color.ColorCorrection before, Core.Color.ColorCorrection after, object? gesture = null)
    : IMergeableCommand
{
    public VideoClip Clip { get; } = clip;
    public Core.Color.ColorCorrection Before { get; } = before;
    public Core.Color.ColorCorrection After { get; } = after;
    public object? Gesture { get; } = gesture;

    public string Description => "Change Colour";

    public void Execute() => Clip.Color = After;
    public void Undo() => Clip.Color = Before;

    public bool TryMerge(IUndoableCommand next, out IUndoableCommand? merged)
    {
        merged = null;
        if (next is not SetClipColorCommand n || n.Clip != Clip || n.Before != After || Gesture is null || !ReferenceEquals(n.Gesture, Gesture))
            return false;
        if (n.After != Before) merged = new SetClipColorCommand(Clip, Before, n.After, Gesture);
        return true;
    }
}

/// <summary>D069 §6: switches the main track's magnet.</summary>
public sealed class SetMagneticMainTrackCommand(Sequence sequence, bool before, bool after) : IUndoableCommand
{
    public string Description => "Magnetic Main Track";
    public void Execute() => sequence.MagneticMainTrack = after;
    public void Undo() => sequence.MagneticMainTrack = before;
}

/// <summary>D064 §1: sets the project's master volume; the changes of one gesture (a slider's drag) merge.</summary>
public sealed class SetMasterVolumeCommand(Sequence sequence, double before, double after, object? gesture = null) : IMergeableCommand
{
    public Sequence Sequence { get; } = sequence;
    public double Before { get; } = before;
    public double After { get; } = after;
    public object? Gesture { get; } = gesture;

    public string Description => "Change Master Volume";

    public void Execute() => Sequence.MasterVolume = After;
    public void Undo() => Sequence.MasterVolume = Before;

    public bool TryMerge(IUndoableCommand next, out IUndoableCommand? merged)
    {
        merged = null;
        if (next is not SetMasterVolumeCommand n || n.Sequence != Sequence || !n.Before.Equals(After) || Gesture is null || !ReferenceEquals(n.Gesture, Gesture))
            return false;
        if (!n.After.Equals(Before)) merged = new SetMasterVolumeCommand(Sequence, Before, n.After, Gesture);
        return true;
    }
}

/// <summary>Sets one state flag of a track (D030 §4) — <see cref="Track.IsMuted"/>, <see cref="Track.IsHidden"/> or
/// <see cref="Track.IsLocked"/>; Undo writes the value it found back. Nothing else changes.</summary>
public sealed class SetTrackStateCommand : IUndoableCommand
{
    private readonly bool _before;

    public SetTrackStateCommand(Track track, TrackStateFlag flag, bool value)
    {
        Track = track;
        Flag = flag;
        Value = value;
        _before = Get(track, flag);
    }

    public Track Track { get; }
    public TrackStateFlag Flag { get; }
    public bool Value { get; }

    public string Description => (Flag, Value) switch
    {
        (TrackStateFlag.Muted, true) => "Mute Track",
        (TrackStateFlag.Muted, false) => "Unmute Track",
        (TrackStateFlag.Hidden, true) => "Hide Track",
        (TrackStateFlag.Hidden, false) => "Show Track",
        (TrackStateFlag.Locked, true) => "Lock Track",
        (TrackStateFlag.Solo, true) => "Solo Track",
        (TrackStateFlag.Solo, false) => "Unsolo Track",
        _ => "Unlock Track"
    };

    public void Execute() => Set(Track, Flag, Value);

    public void Undo() => Set(Track, Flag, _before);

    public static bool Get(Track track, TrackStateFlag flag) => flag switch
    {
        TrackStateFlag.Muted => track.IsMuted,
        TrackStateFlag.Hidden => track.IsHidden,
        TrackStateFlag.Locked => track.IsLocked,
        TrackStateFlag.Solo => track.IsSolo,
        _ => throw new ArgumentOutOfRangeException(nameof(flag), flag, null)
    };

    private static void Set(Track track, TrackStateFlag flag, bool value)
    {
        switch (flag)
        {
            case TrackStateFlag.Muted: track.IsMuted = value; break;
            case TrackStateFlag.Hidden: track.IsHidden = value; break;
            case TrackStateFlag.Locked: track.IsLocked = value; break;
            case TrackStateFlag.Solo: track.IsSolo = value; break;
            default: throw new ArgumentOutOfRangeException(nameof(flag), flag, null);
        }
    }
}

/// <summary>
/// Sets a clip's non-timing properties from one absolute snapshot to another. Execute writes
/// <see cref="After"/>, Undo writes <see cref="Before"/> — the captured values themselves, never
/// recomputed. Consecutive changes of the same <see cref="Fields"/> of the same clip merge into
/// one step whose Undo still restores the state before the first of them. The changes of one Preview gesture
/// (<see cref="Gesture"/>, D038 §4) merge with each other whatever fields they change, and never with any other.
/// </summary>
public sealed class SetClipPropertiesCommand(Clip clip, ClipPropertyValues before, ClipPropertyValues after, ClipPropertyFields fields,
    ClipPropertyGesture? gesture = null)
    : IMergeableCommand
{
    public Clip Clip { get; } = clip;
    public ClipPropertyValues Before { get; } = before;
    public ClipPropertyValues After { get; } = after;

    /// <summary>The properties this step changes (fixed by its first edit when merged; a gesture's step: all of them).</summary>
    public ClipPropertyFields Fields { get; } = fields;

    /// <summary>The Preview gesture the step belongs to, or null.</summary>
    public ClipPropertyGesture? Gesture { get; } = gesture;

    public string Description => Gesture?.Description ?? Describe(Fields);

    public void Execute() => After.ApplyTo(Clip);
    public void Undo() => Before.ApplyTo(Clip);

    public bool TryMerge(IUndoableCommand next, out IUndoableCommand? merged)
    {
        merged = null;
        if (next is not SetClipPropertiesCommand n || n.Clip != Clip || n.Before != After || !ReferenceEquals(n.Gesture, Gesture))
            return false;
        if (Gesture is null && n.Fields != Fields) return false;

        if (n.After != Before)
            merged = new SetClipPropertiesCommand(Clip, Before, n.After, Gesture is null ? Fields : Fields | n.Fields, Gesture);
        return true; // merged stays null when the second edit restored the first one's "before"
    }

    private static string Describe(ClipPropertyFields fields) => fields switch
    {
        ClipPropertyFields.PositionX or ClipPropertyFields.PositionY or (ClipPropertyFields.PositionX | ClipPropertyFields.PositionY) => "Change Position",
        ClipPropertyFields.Scale => "Change Scale",
        ClipPropertyFields.Rotation => "Change Rotation",
        ClipPropertyFields.Opacity => "Change Opacity",
        _ when (fields & ~ClipPropertyFields.Crop) == 0 => "Change Crop",
        ClipPropertyFields.Volume => "Change Volume",
        ClipPropertyFields.Mute => "Mute Clip",
        ClipPropertyFields.FastSound => "Sound Above 4×",
        _ when fields != 0 && (fields & ~(ClipPropertyFields.VolumePoints | ClipPropertyFields.VolumePointValues)) == 0 => "Change Volume Points",
        _ when fields != 0 && (fields & ~(ClipPropertyFields.SoundFadeIn | ClipPropertyFields.SoundFadeOut)) == 0 => "Change Sound Fade",
        ClipPropertyFields.Cleanup => "Change Sound Clean-up",
        ClipPropertyFields.Text => "Edit Text",
        ClipPropertyFields.FontFamily => "Change Font",
        ClipPropertyFields.FontSize => "Change Font Size",
        ClipPropertyFields.Color => "Change Text Color",
        ClipPropertyFields.Alignment => "Change Text Alignment",
        ClipPropertyFields.FadeIn => "Change Fade In",
        ClipPropertyFields.FadeOut => "Change Fade Out",
        ClipPropertyFields.FadeIn | ClipPropertyFields.FadeOut => "Change Fades",
        ClipPropertyFields.Bold => "Change Bold",
        ClipPropertyFields.Italic => "Change Italic",
        ClipPropertyFields.Shadow => "Change Shadow",
        ClipPropertyFields.LineSpacing => "Change Line Spacing",
        ClipPropertyFields.BoxWidth => "Change Text Width",
        ClipPropertyFields.OutlineEnabled or ClipPropertyFields.OutlineColor or ClipPropertyFields.OutlineThickness => "Change Outline",
        ClipPropertyFields.BackgroundEnabled or ClipPropertyFields.BackgroundColor or ClipPropertyFields.BackgroundOpacity or
            ClipPropertyFields.BackgroundCorner or ClipPropertyFields.BackgroundPerLine => "Change Text Background",
        _ when (fields & ~(ClipPropertyFields.MotionIn | ClipPropertyFields.FadeIn)) == 0 => "Change Appearance",
        _ when (fields & ~(ClipPropertyFields.MotionOut | ClipPropertyFields.FadeOut)) == 0 => "Change Disappearance",
        _ when (fields & ~ClipPropertyFields.Template) == 0 => "Change Template",
        ClipPropertyFields.Keyframes => "Change Keyframes",
        _ when (fields & ~ClipPropertyFields.KeyframeValues) == 0 => "Change Keyframe",
        _ => "Change Clip Properties"
    };
}

/// <summary>Top-level wrapper: runs the inner command and then raises one
/// timeline-changed notification, for Execute, Undo and Redo alike. Mergeable when the inner
/// command is: the merged step is wrapped again with the same notification.</summary>
/// <summary>
/// Changes a clip's speed together with the timing it implies (D022): absolute before/after
/// snapshots, the clip stays where it is on its track (same start). Consecutive speed changes of the
/// same clip merge into one Undo step (like property edits, D017); a change back to where the step
/// started removes it.
/// </summary>
/// <remarks>
/// <paramref name="changes"/>: what the speed change does besides the timing — dissolves it removed because their cut
/// opened (D025 §5) and fades it cut to the shorter clip (§2). They belong to the same step: Execute runs them after
/// the clip changes, Undo undoes them (in reverse) before the clip goes back. Merged steps keep every one of them, so
/// one Undo after any chain of speed changes restores the clip, its fades and every dissolve it lost; a chain that
/// returns to the starting speed but made such a change is kept as a step (it would otherwise be left without an undo).
/// </remarks>
public sealed class SetClipSpeedCommand(Clip clip, ClipState before, ClipState after,
    IReadOnlyList<IUndoableCommand>? changes = null) : IMergeableCommand
{
    public Clip Clip { get; } = clip;
    public ClipState Before { get; } = before;
    public ClipState After { get; } = after;
    public IReadOnlyList<IUndoableCommand> Changes { get; } = changes ?? Array.Empty<IUndoableCommand>();

    public string Description => "Change Speed";

    public void Execute()
    {
        After.ApplyTo(Clip);
        foreach (var change in Changes) change.Execute();
    }

    public void Undo()
    {
        for (var i = Changes.Count - 1; i >= 0; i--) Changes[i].Undo();
        Before.ApplyTo(Clip);
    }

    public bool TryMerge(IUndoableCommand next, out IUndoableCommand? merged)
    {
        merged = null;
        if (next is not SetClipSpeedCommand n || n.Clip != Clip || n.Before != After)
            return false;

        var changes = Changes.Concat(n.Changes).ToList();
        if (n.After != Before || changes.Count > 0)
            merged = new SetClipSpeedCommand(Clip, Before, n.After, changes);
        return true;
    }
}

public sealed class NotifyingCommand(IUndoableCommand inner, Action notify) : IMergeableCommand
{
    public string Description => Inner.Description;
    public IUndoableCommand Inner { get; } = inner;

    public bool TryMerge(IUndoableCommand next, out IUndoableCommand? merged)
    {
        merged = null;
        if (Inner is not IMergeableCommand mergeable || next is not NotifyingCommand n
            || !mergeable.TryMerge(n.Inner, out var inner))
            return false;

        merged = inner is null ? null : new NotifyingCommand(inner, notify);
        return true;
    }

    public void Execute()
    {
        Inner.Execute();
        notify();
    }

    public void Undo()
    {
        Inner.Undo();
        notify();
    }
}

/// <summary>Where a transition is and what it joins (D025): its track, the clips left and right of the cut, its length,
/// its type and direction (D044). Commands store absolute before / after states.</summary>
public readonly record struct TransitionState(Track Track, Guid LeftClipId, Guid RightClipId, MediaTime Duration, string TypeId,
    TransitionDirection? Direction)
{
    public static TransitionState Capture(Track track, Transition t) =>
        new(track, t.LeftClipId, t.RightClipId, t.Duration, t.TransitionTypeId, t.Direction);

    public void ApplyTo(Transition t)
    {
        t.LeftClipId = LeftClipId;
        t.RightClipId = RightClipId;
        t.Duration = Duration;
        t.TransitionTypeId = TypeId;
        t.Direction = Direction;
    }
}

/// <summary>Adds an already-constructed transition (its Id is fixed, so Redo recreates the very same one).</summary>
public sealed class AddTransitionCommand(Track track, Transition transition, string description = "Add Dissolve") : IUndoableCommand
{
    public string Description { get; } = description;
    public Track Track { get; } = track;
    public Transition Transition { get; } = transition;

    public void Execute() => Track.Transitions.Add(Transition);

    public void Undo()
    {
        if (!Track.Transitions.Remove(Transition))
            throw new InvalidOperationException($"Transition {Transition.Id} is not on track '{Track.Name}'.");
    }
}

/// <summary>Removes a transition; Undo puts the same object back where it was.</summary>
public sealed class RemoveTransitionCommand(Track track, Transition transition, string description = "Remove Dissolve") : IUndoableCommand
{
    private int _index = -1;

    public string Description { get; } = description;
    public Track Track { get; } = track;
    public Transition Transition { get; } = transition;

    public void Execute()
    {
        _index = Track.Transitions.IndexOf(Transition);
        if (_index < 0) throw new InvalidOperationException($"Transition {Transition.Id} is not on track '{Track.Name}'.");
        Track.Transitions.RemoveAt(_index);
    }

    public void Undo() => Track.Transitions.Insert(Math.Min(_index, Track.Transitions.Count), Transition);
}

/// <summary>
/// Moves a transition from one absolute state to another: another anchor (a split), another track (both clips moved
/// together) or another length. Consecutive length changes of the same transition merge into one Undo step (like clip
/// properties, D017); a change back to where the step started removes it.
/// </summary>
public sealed class UpdateTransitionCommand(Transition transition, TransitionState before, TransitionState after,
    string description = "Change Dissolve Duration") : IMergeableCommand
{
    public string Description { get; } = description;
    public Transition Transition { get; } = transition;
    public TransitionState Before { get; } = before;
    public TransitionState After { get; } = after;

    public void Execute() => Apply(Before, After);
    public void Undo() => Apply(After, Before);

    private void Apply(TransitionState from, TransitionState to)
    {
        if (from.Track != to.Track)
        {
            if (!from.Track.Transitions.Remove(Transition))
                throw new InvalidOperationException($"Transition {Transition.Id} is not on track '{from.Track.Name}'.");
            to.Track.Transitions.Add(Transition);
        }
        to.ApplyTo(Transition);
    }

    private bool IsLengthOnly => Before with { Duration = After.Duration } == After;

    public bool TryMerge(IUndoableCommand next, out IUndoableCommand? merged)
    {
        merged = null;
        if (next is not UpdateTransitionCommand n || n.Transition != Transition || n.Before != After || !IsLengthOnly || !n.IsLengthOnly)
            return false;

        if (n.After != Before)
            merged = new UpdateTransitionCommand(Transition, Before, n.After, Description);
        return true;
    }
}

/// <summary>The link side of a media clip (D032 R1): its <see cref="MediaBackedClip.LinkId"/> and, for a video clip,
/// <see cref="VideoClip.IsAudioDetached"/>.</summary>
public readonly record struct ClipLinkState(Guid? LinkId, bool IsAudioDetached)
{
    public static ClipLinkState Capture(MediaBackedClip clip) => new(clip.LinkId, clip is VideoClip { IsAudioDetached: true });

    public void ApplyTo(MediaBackedClip clip)
    {
        clip.LinkId = LinkId;
        if (clip is VideoClip video) video.IsAudioDetached = IsAudioDetached;
    }
}

/// <summary>Sets a clip's link state from one absolute snapshot to another (Link, Unlink, Unlink Audio, a link a removed
/// partner leaves behind — D032 R3–R5).</summary>
public sealed class SetClipLinkCommand(MediaBackedClip clip, ClipLinkState before, ClipLinkState after, string description) : IUndoableCommand
{
    public MediaBackedClip Clip { get; } = clip;
    public ClipLinkState Before { get; } = before;
    public ClipLinkState After { get; } = after;
    public string Description { get; } = description;

    public void Execute() => After.ApplyTo(Clip);
    public void Undo() => Before.ApplyTo(Clip);
}

/// <summary>What a hold-markup step changes (D034): the holds, or one style setting — the unit of undo merging.</summary>
[Flags]
public enum HoldMarkupFields
{
    None = 0,
    Holds = 1,
    StrokeWidth = 2,
    Color = 4,
    Keyline = 8,

    /// <summary>One hold's contour corrected by hand (D035).</summary>
    Contour = 16,

    /// <summary>The outline animation switched on or off (D036).</summary>
    AnimationOn = 32,
    AnimationOrder = 64,
    AnimationStart = 128,
    AnimationInterval = 256,
    AnimationAppearFade = 512,

    /// <summary>The time after the last hold or "until clip end".</summary>
    AnimationStay = 1024,
    AnimationDisappearFade = 2048,

    /// <summary>The mode or the length of a <c>Duration</c>-mode animation (D048 §3.1).</summary>
    AnimationDuration = 4096,

    /// <summary>Hold tracking switched on or off for the clip ("Follow the camera", R2 → E).</summary>
    FollowsCamera = 8192,

    /// <summary>Any animation setting.</summary>
    Animation = AnimationOn | AnimationOrder | AnimationStart | AnimationInterval | AnimationAppearFade | AnimationStay | AnimationDisappearFade |
                AnimationDuration
}

/// <summary>D053: replaces every route markup of a video clip — the overlay rules of an edit (a split, a trim, a speed
/// change); absolute before / after values.</summary>
public sealed class SetRoutesCommand(VideoClip clip, ImmutableArray<HoldMarkup> before, ImmutableArray<HoldMarkup> after) : IUndoableCommand
{
    public string Description => "Change Routes";
    public void Execute() => clip.Routes = after;
    public void Undo() => clip.Routes = before;
}

/// <summary>Sets the video clip a template is anchored to (D048 §3.5): absolute before / after values.</summary>
public sealed class SetTemplateAnchorCommand(TemplateClip clip, Guid? before, Guid? after) : IUndoableCommand
{
    public string Description => "Anchor Template";
    public void Execute() => clip.AnchorClipId = after;
    public void Undo() => clip.AnchorClipId = before;
}

/// <summary>
/// Replaces the markup of one route of a video clip (D034 §6, D053): absolute before / after values (immutable), written
/// back verbatim on Execute / Undo / Redo — a route not there yet is added, one undone back to nothing removed, each at its
/// own place in the clip's route order. Consecutive changes of the same style or animation setting (D036) of the same route
/// merge into one step (D017); a change back to where the step started removes it. Adding or removing a hold, correcting a
/// contour and switching the animation on or off are always their own steps.
/// </summary>
public sealed class SetHoldMarkupCommand(VideoClip clip, Guid routeId, HoldMarkup? before, HoldMarkup? after, HoldMarkupFields fields) : IMergeableCommand
{
    private readonly int _index = IndexOf(clip, routeId);

    public VideoClip Clip { get; } = clip;
    public Guid RouteId { get; } = routeId;
    public HoldMarkup? Before { get; } = before;
    public HoldMarkup? After { get; } = after;
    public HoldMarkupFields Fields { get; } = fields;

    private static int IndexOf(VideoClip clip, Guid routeId)
    {
        for (var i = 0; i < clip.Routes.Length; i++)
            if (clip.Routes[i].Id == routeId) return i;
        return clip.Routes.Length;
    }

    public string Description => Fields switch
    {
        HoldMarkupFields.Holds => ((After?.Holds.Length ?? 0) - (Before?.Holds.Length ?? 0)) switch
        {
            > 1 => "Add Holds",
            > 0 => "Add Hold",
            _ => "Remove Hold"
        },
        HoldMarkupFields.StrokeWidth => "Change Outline Width",
        HoldMarkupFields.Color => "Change Outline Colour",
        HoldMarkupFields.Keyline => "Change Keyline",
        HoldMarkupFields.Contour => "Edit Hold Outline",
        HoldMarkupFields.AnimationOn => After?.Animation is null ? "Turn Off Hold Animation" : "Animate Holds",
        HoldMarkupFields.FollowsCamera => After?.FollowsCamera == false ? "Stop Following the Camera" : "Follow the Camera",
        _ when (Fields & HoldMarkupFields.Animation) != 0 => "Change Hold Animation",
        _ => "Change Outline"
    };

    public void Execute() => Clip.Routes = RouteOverlays.Replace(Clip.Routes, RouteId, After, _index);
    public void Undo() => Clip.Routes = RouteOverlays.Replace(Clip.Routes, RouteId, Before, _index);

    public bool TryMerge(IUndoableCommand next, out IUndoableCommand? merged)
    {
        merged = null;
        // Adding or removing a hold, a contour correction (one gesture each, D035), switching the animation on or off
        // (D036) and switching the hold tracking on or off are always their own steps.
        if ((Fields & (HoldMarkupFields.Holds | HoldMarkupFields.Contour | HoldMarkupFields.AnimationOn | HoldMarkupFields.FollowsCamera)) != 0 ||
            next is not SetHoldMarkupCommand n || n.Clip != Clip || n.RouteId != RouteId || n.Fields != Fields
            || !ReferenceEquals(n.Before, After))
            return false;

        if (n.After is null || Before is null || !n.After.SameAs(Before))
            merged = new SetHoldMarkupCommand(Clip, RouteId, Before, n.After, Fields);
        return true; // merged stays null when the second edit restored the first one's "before"
    }
}

/// <summary>D057 §3.7: a video clip's background.</summary>
public sealed class SetClipBackgroundCommand(VideoClip clip, ClipBackground before, ClipBackground after) : IUndoableCommand
{
    public string Description => "Set Background";

    public void Execute() => clip.Background = after;

    public void Undo() => clip.Background = before;
}

/// <summary>D061: a video clip's Follow (null — off). The changes of one Preview gesture (<paramref name="gesture"/>: a drag
/// of the person's place in the frame, D061 amendment 1) merge into one step, and never with any other.</summary>
public sealed class SetClipFollowCommand(VideoClip clip, FollowSettings? before, FollowSettings? after, ClipPropertyGesture? gesture = null)
    : IMergeableCommand
{
    public VideoClip Clip { get; } = clip;
    public FollowSettings? Before { get; } = before;
    public FollowSettings? After { get; } = after;
    public ClipPropertyGesture? Gesture { get; } = gesture;

    public string Description => Gesture?.Description ?? (After is null ? "Follow Off" : Before is null ? "Follow On" : "Change Follow");

    public void Execute() => Clip.Follow = After;

    public void Undo() => Clip.Follow = Before;

    public bool TryMerge(IUndoableCommand next, out IUndoableCommand? merged)
    {
        merged = null;
        if (Gesture is null || next is not SetClipFollowCommand n || n.Clip != Clip || !ReferenceEquals(n.Gesture, Gesture) || !Equals(n.Before, After))
            return false;
        if (!Equals(n.After, Before)) merged = new SetClipFollowCommand(Clip, Before, n.After, Gesture);
        return true; // merged stays null when the gesture came back to where it started
    }
}

/// <summary>D061: a video clip's hold outlines hidden behind people.</summary>
public sealed class SetClipOcclusionCommand(VideoClip clip, bool after) : IUndoableCommand
{
    public string Description => after ? "Hide Outlines Behind People" : "Show Outlines Over People";

    public void Execute() => clip.HidesOutlinesBehindPeople = after;

    public void Undo() => clip.HidesOutlinesBehindPeople = !after;
}
