using System.Collections.Immutable;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Composition;
using AiVideoEditor.Core.Entities;

namespace AiVideoEditor.Core.Interfaces;

/// <summary>
/// The only entry point for changing the timeline (<see cref="Project.Timeline"/>).
/// Every operation validates the complete result first, then applies it as a
/// single <see cref="IUndoableCommand"/> through <see cref="IUndoRedoService"/> —
/// a rejected operation changes nothing. All positions are kept exactly on the
/// project's frame grid (<see cref="ProjectSettings.FrameRate"/>).
/// </summary>
public interface ITimelineEditService
{
    /// <summary>Current project frame grid.</summary>
    FrameRate FrameRate { get; }

    /// <summary>Null when <paramref name="asset"/> can be added to the timeline now,
    /// otherwise a short user-facing reason (e.g. analysis still running).</summary>
    string? GetAddBlockReason(MediaAsset asset);

    /// <summary>Adds a clip for the asset. <paramref name="trackId"/> null = the first
    /// compatible track (V1 / A1); <paramref name="start"/> null = appended after the
    /// last clip on that track. An explicit start is snapped to the frame grid; the clips the new one overlaps from their
    /// start on make room on the right (D037 §3), one that it would start inside refuses the add.
    /// Adding the first video fixes the project frame rate (see
    /// <see cref="ProjectSettings.IsFrameRateLocked"/>) in the same undo step.</summary>
    /// <remarks>D057 §3.12: with <paramref name="insertOnDrop"/> (a drop from the Media Browser) a start strictly inside a
    /// clip puts the new clip right after that clip; D037 §3 pushes the later ones.</remarks>
    TimelineEditResult AddClip(Guid mediaAssetId, Guid? trackId = null, MediaTime? start = null, bool insertOnDrop = false);

    /// <summary>D057 §3.2: several files at the end of their tracks, one after another in the given order — one Undo step;
    /// nothing is added when one of them cannot be.</summary>
    TimelineEditResult AddClips(IReadOnlyList<Guid> mediaAssetIds);

    /// <summary>The owner's acceptance of 2026-11-10: several files dropped on <paramref name="trackId"/> at
    /// <paramref name="start"/> — those of the track's kind one after another from there, the others at the end of their
    /// kind's track; one Undo step.</summary>
    TimelineEditResult AddClips(IReadOnlyList<Guid> mediaAssetIds, Guid? trackId, MediaTime? start, bool insertOnDrop);

    /// <summary>A dry run of that drop for the drag's ghost: the span of the files on the track and whether other clips would
    /// move; null when the drop would be refused. Information only.</summary>
    DropPreview? PreviewAddClips(IReadOnlyList<Guid> mediaAssetIds, Guid trackId, MediaTime start, bool insertOnDrop);

    /// <summary>How long a clip <see cref="AddClip"/> would make for the asset is (on the grid the add would use — the
    /// asset's own rate when it is the first video, D007); null when it can't be added now. For a drop's snap (D037 §2).</summary>
    MediaTime? AddedClipDuration(Guid mediaAssetId);

    /// <summary>Adds a text clip with the default text properties (D043 §4: "Text", Segoe UI bold, the size of D030,
    /// white, centred alignment, a black 60 % background, «Выезд» from below over a 0.4 s fade in and a 0.3 s fade out)
    /// and a 5 s duration on the topmost video track, starting at <paramref name="start"/> (snapped to the frame grid),
    /// placed at the bottom centre of the canvas (<see cref="Composition.TextPlacement"/>) by its text box as
    /// <paramref name="measureBox"/> measures it — centred when it is not given. Clips it overlaps from their start on make
    /// room on the right (D037 §3). Rejected — nothing changes — when that track is locked, the clip would start inside
    /// another clip there, room can't be made, or the timeline has no video track. One Undo step.</summary>
    TimelineEditResult AddTextClip(MediaTime start, Func<TextProperties, (double Width, double Height)>? measureBox = null);

    /// <summary>D087 §4: puts <paramref name="cues"/> on the timeline as subtitles (text clips) in place of the subtitles starting in
    /// <paramref name="covered"/> — in the look the subtitles have, on their track when it is free there, else on a new top video track.
    /// One Undo step; refused when a replaced subtitle's track is locked.</summary>
    TimelineEditResult SetSubtitles(IReadOnlyList<Subtitles.SubtitleCue> cues, IReadOnlyList<(MediaTime From, MediaTime To)> covered,
        Func<TextProperties, (double Width, double Height)> measureBox);

    /// <summary>D045: adds a template of <paramref name="kind"/> at <paramref name="start"/> on the topmost video track (as a
    /// text, making room as D037 §3), with its default length, fields and appearance / disappearance; one Undo step.</summary>
    TimelineEditResult AddTemplateClip(TemplateKind kind, MediaTime start);

    /// <summary>Moves clips by a whole number of frames. With <paramref name="targetTrackId"/>
    /// all clips must currently be on one track and move to the target track. The clips they then overlap from their start
    /// on make room on the right (D037 §3: on their track only; a partner follows or the move is refused); a moved clip
    /// starting inside another clip refuses the move.</summary>
    /// <remarks>D057 §3.12: with <paramref name="insertOnDrop"/> (a drag) a leading clip that would start inside a clip that
    /// stays goes to that clip's start, which D037 §3 pushes right as far as needed; the nudge keeps Q11.</remarks>
    TimelineEditResult MoveClips(IReadOnlyCollection<Guid> clipIds, long frameDelta, Guid? targetTrackId = null, bool insertOnDrop = false);

    /// <summary>Dry run of <see cref="MoveClips"/> for drag previews: null when the move
    /// would succeed (or change nothing), otherwise the reason it would be rejected.</summary>
    string? CanMoveClips(IReadOnlyCollection<Guid> clipIds, long frameDelta, Guid? targetTrackId = null, bool insertOnDrop = false);

    /// <summary>Dry run of <see cref="MoveClips"/> for the drag's preview (D037 §3): every clip the move would change — the
    /// moved clips, the partners that follow and the clips that make room — at its planned place; nothing applied. Null
    /// when the move would be refused; an empty map when it changes nothing.</summary>
    MovePreview? PreviewMove(IReadOnlyCollection<Guid> clipIds, long frameDelta, Guid? targetTrackId = null, bool insertOnDrop = false);

    /// <summary>Moves one edge of a clip to <paramref name="edgeTime"/> (snapped to the
    /// frame grid), clamped to neighbours, the source media and a one-frame minimum.</summary>
    TimelineEditResult TrimClip(Guid clipId, ClipEdge edge, MediaTime edgeTime, bool alone = false);

    /// <summary>Dry run of <see cref="TrimClip"/> for drag previews: the clamped timing the
    /// clip would get, or null if the trim isn't allowed.</summary>
    (MediaTime Start, MediaTime End)? PreviewTrim(Guid clipId, ClipEdge edge, MediaTime edgeTime, bool alone = false);

    /// <summary>Splits clips at <paramref name="at"/> (snapped to the frame grid). With a
    /// non-empty <paramref name="clipIds"/> only those clips are split; otherwise every
    /// clip under <paramref name="at"/> on an unlocked track.</summary>
    TimelineEditResult Split(MediaTime at, IReadOnlyCollection<Guid>? clipIds = null);

    /// <summary>Trims the start (<see cref="ClipEdge.Start"/>, the keys Q / Shift+Q) or the end (W / Shift+W) of the
    /// selected clips that contain <paramref name="playhead"/>'s frame strictly inside to that frame (D030 §5, Q1): the
    /// frame at the playhead becomes the clip's first frame, or the first frame after it. Plain: the edge trim's rule
    /// (D008 / D022 / D025), the gap stays. <paramref name="ripple"/>: the clip keeps its start and every later clip of
    /// its track moves left by the trimmed frames (other tracks and markers stay; after a ripple trim of the start the
    /// result names the new playhead, <see cref="TimelineEditResult.Playhead"/>, Q5). Dissolves are never removed
    /// (Q4 / Q6): a plain trim does not trim an edge that is a dissolve's cut, and a trim stops where a dissolve needs
    /// the clip's frames, with a message. D074 §1: an empty <paramref name="clipIds"/> takes the video clips the playhead is inside on the
    /// unlocked tracks (and their linked sound). One undo step for all the clips; refused — nothing changes — when no selected
    /// clip contains the playhead, a trimmed clip's track is locked, or no trim is possible because of dissolves.</summary>
    TimelineEditResult TrimToPlayhead(IReadOnlyCollection<Guid> clipIds, ClipEdge edge, MediaTime playhead, bool ripple);

    /// <summary>The Shift + edge drag (D030 §6): a ripple trim of <paramref name="edge"/> to <paramref name="edgeTime"/>'s
    /// nearest frame, inward or outward — the same planner as Shift+Q / Shift+W (an equivalent frame gives an identical
    /// timeline). The clip keeps its start; the later clips of its track move by the frames removed or added (other
    /// tracks, markers and the playhead stay); a dissolve is never removed — the trim stops where a dissolve needs the
    /// clip's frames or source, with a message; the source limits an extension. One undo step;
    /// <see cref="TimelineEditResult.NoChange"/> when nothing would change; refused on a locked track.</summary>
    TimelineEditResult RippleTrimClip(Guid clipId, ClipEdge edge, MediaTime edgeTime);

    /// <summary>What <see cref="RippleTrimClip"/> would do now, for the drag's preview: the planned timing of every clip it
    /// would change (the trimmed one and the moved ones), nothing applied. Null when it would be refused.</summary>
    RippleTrimPreview? PreviewRippleTrim(Guid clipId, ClipEdge edge, MediaTime edgeTime);

    /// <summary>Slips a video or audio clip by <paramref name="frames"/> timeline frames (D030 §7): only its source mapping
    /// changes — <c>SourceIn</c> and <c>SourceOut</c> move together by D022's start-trim amount (positive: later content);
    /// its start, end, duration, speed, fades and dissolves, the other clips, the markers and the playhead stay. Clamped to
    /// the source and to the handles its dissolves need, with a message; one undo step; <see cref="TimelineEditResult.NoChange"/>
    /// for 0 frames; refused for images and text, an unknown source length, a locked track, or a clamp to 0.</summary>
    TimelineEditResult SlipClip(Guid clipId, long frames);

    /// <summary>What <see cref="SlipClip"/> would do now, for the drag's feedback: the clip's planned Source In / Out, the
    /// frames applied after the clamp and its note; nothing applied. Null when it would be refused.</summary>
    SlipPreview? PreviewSlip(Guid clipId, long frames);

    /// <summary>Insert (D031 SQ6): a new clip for the source range [<paramref name="sourceIn"/>,
    /// <paramref name="sourceOut"/>) of a video or audio asset — null In = the asset's start, null Out = its last whole
    /// frame, both snapped to the frame grid — at <paramref name="at"/> (snapped) on <paramref name="trackId"/> (null = the
    /// first track of the asset's kind, V1 / A1). A clip with <paramref name="at"/> strictly inside is split there (the
    /// split rule); its right part and every clip of the track from <paramref name="at"/> on move right by the range's
    /// length (the move rule). Other tracks and the markers stay; a dissolve whose cut is gone is removed with a note;
    /// the new clip plays at 1×, a video with its sound (SQ15); the first video locks the frame rate as
    /// <see cref="AddClip"/> does. One Undo step; refused — nothing changes — for an image, a missing or not analysed
    /// asset, a range shorter than one frame, a locked track, or a point inside a dissolve's zone.
    /// <see cref="TimelineEditResult.ClipIds"/> is the new clip.</summary>
    /// <remarks><paramref name="soundOnly"/> (D032 R7, AQ10): the sound of a video file goes in as an audio clip of that
    /// file, on an audio track (refused for a video without sound); for an audio file it changes nothing.</remarks>
    TimelineEditResult InsertClip(Guid mediaAssetId, MediaTime? sourceIn, MediaTime? sourceOut, MediaTime at, Guid? trackId = null,
        bool soundOnly = false);

    /// <summary>The frame grid a source range of <paramref name="asset"/> lies on (D031 SQ12) — the project rate when it is
    /// locked, the asset's own rate while it is provisional and the asset is a video (Insert / Overwrite would lock it) —
    /// and the asset's whole frames on it: what the Source viewer plays and what <see cref="InsertClip"/> places. Null,
    /// with <paramref name="reason"/>, for an asset that can't be a source (SQ11): an image, a missing asset, one whose
    /// analysis is not complete or that is shorter than one frame.</summary>
    SourceGrid? GetSourceGrid(MediaAsset asset, out string? reason);

    /// <summary>Overwrite (D031 SQ9): as <see cref="InsertClip"/>, but nothing moves — the new clip covers
    /// [<paramref name="at"/>, at + length) of the track: a clip inside it is removed, a clip partly inside is trimmed to
    /// it (the trim rule), a clip covering it is split at its start and trimmed at its end. A dissolve whose cut the range
    /// covers is removed with a note (the trim rule, D025 §5); refused as Insert is, and when the split or a trim would cut
    /// into the frames a dissolve that stays needs.</summary>
    TimelineEditResult OverwriteClip(Guid mediaAssetId, MediaTime? sourceIn, MediaTime? sourceOut, MediaTime at, Guid? trackId = null,
        bool soundOnly = false);

    /// <summary>Unlink Audio (D032 R3, AQ8, AQ11): the sound of a video clip becomes an independent audio clip of the same
    /// file on the first unlocked, unmuted audio track free over the clip's range (otherwise on a new audio track added in
    /// the same step), with the clip's timing, speed, volume, mute (muted when the video track is) and its effective fades;
    /// the video clip plays no sound any more. What is heard does not change. Refused for a clip without sound, a clip
    /// already unlinked or linked, a locked track. One undo step; the result's clips are the video and the audio clip.</summary>
    TimelineEditResult UnlinkAudio(Guid videoClipId);

    /// <summary>Why <see cref="UnlinkAudio"/> would refuse <paramref name="clipId"/>, or null when it can run.</summary>
    string? GetUnlinkAudioBlockReason(Guid clipId);

    /// <summary>Link (D032 R4, AQ9): <paramref name="clipIds"/> must be exactly one video clip and one audio clip, on
    /// unlocked tracks, neither linked; they become one link. Timing never changes. One undo step.</summary>
    TimelineEditResult LinkClips(IReadOnlyCollection<Guid> clipIds);

    /// <summary>Unlink (D032 R4): the links of <paramref name="clipIds"/> are removed (both clips of each link; a locked
    /// partner refuses the whole edit, L5). Unchanged when none is linked. One undo step.</summary>
    TimelineEditResult UnlinkClips(IReadOnlyCollection<Guid> clipIds);

    TimelineEditResult DeleteClips(IReadOnlyCollection<Guid> clipIds);

    /// <summary>Ripple delete (D027 §2): removes the clips, and on each track that loses one every other clip that starts
    /// at or after the end of a removed clip moves left by the length of the removed clips that end at or before its
    /// start — no gap is left where they were, no overlap can arise. Clips on other tracks, the playhead and the markers
    /// stay. A removed clip's dissolves go with it (with D025's status note); every other dissolve keeps its length and
    /// zone; none is created where clips now meet; fades are unchanged. One Undo step. Rejected — nothing changes — when
    /// a clip's track is locked or the result fails the timeline's validation.</summary>
    TimelineEditResult RippleDeleteClips(IReadOnlyCollection<Guid> clipIds);

    /// <summary>Close gap (D027 §2): removes the empty span of <paramref name="trackId"/> that contains
    /// <paramref name="at"/> — between two clips, or before the first one — by moving every clip of that track from the
    /// gap's end on left by the gap's length. Only an existing gap: rejected when <paramref name="at"/> lies in a clip or
    /// after the track's last clip, or the track is locked. Dissolves move with their clips unchanged. One Undo
    /// step.</summary>
    TimelineEditResult CloseGap(Guid trackId, MediaTime at);

    /// <summary><see cref="CloseGap"/> for the gap right before <paramref name="clipId"/> on its track; rejected when the
    /// clip starts at 0 or right where another clip ends.</summary>
    TimelineEditResult CloseGapBefore(Guid clipId);

    /// <summary>Copy (D027 §5): detached copies of the clips — timing, speed, source range, properties, text, fades,
    /// the media they refer to (never the file) and the track each came from; no dissolve. Later edits of the clips
    /// don't change it. Not a project change (no Undo step); allowed from a locked track. Null when nothing could be
    /// copied (no clip given, or one no longer exists).</summary>
    TimelineClipboard? CopyClips(IReadOnlyCollection<Guid> clipIds);

    /// <summary>Paste (D027 §5): new clips (new ids) from <paramref name="clipboard"/>, the earliest starting at
    /// <paramref name="at"/> (snapped to the frame grid) and the others at their copied distances from it, each on the
    /// track it was copied from; the clips the copies overlap from their start on make room on the right (D037 §3).
    /// Rejected as a whole — nothing pasted — when a copy would start inside another clip, room can't be made, or a
    /// rule breaks: its track no longer exists or is locked, its media is no longer in the project, the project frame rate
    /// changed since the copy. Offline media is pasted like any other (the clip refers to the same asset). One Undo
    /// step; <see cref="TimelineEditResult.ClipIds"/> are the new clips.</summary>
    TimelineEditResult PasteClips(TimelineClipboard clipboard, MediaTime at);

    /// <summary>Duplicate (D027 §5): copies the clips and pastes them in one step right after them — the earliest copy
    /// starts where the last of them ends, every copy on its clip's track, the distances kept. Rejected as
    /// <see cref="PasteClips"/> is (a copy starting inside a clip, a locked track); room is made as for a paste. One Undo
    /// step.</summary>
    TimelineEditResult DuplicateClips(IReadOnlyCollection<Guid> clipIds);

    /// <summary>Adds a marker (D027 §6) at <paramref name="at"/>, snapped to the frame grid, with the model's default
    /// label and colour. Rejected when a marker is already on that frame. One Undo step; saved in the project (v3).
    /// <see cref="TimelineEditResult.MarkerId"/> is the new marker.</summary>
    TimelineEditResult AddMarker(MediaTime at);

    /// <summary>Removes the marker on the frame of <paramref name="at"/>. Rejected when there is none. One Undo
    /// step.</summary>
    TimelineEditResult RemoveMarkerAt(MediaTime at);

    /// <summary>D058 §4: a marker's label (<see cref="Marker.Label"/>) — trimmed, at most <see cref="MaxMarkerLabelLength"/>
    /// characters, empty for none; one undo step; the same label is <see cref="TimelineEditResult.NoChange"/>.</summary>
    TimelineEditResult SetMarkerLabel(Guid markerId, string label);

    /// <summary>The longest marker label (D058 §4).</summary>
    const int MaxMarkerLabelLength = 80;

    /// <summary>The position of the first marker on a frame after the frame of <paramref name="from"/>, or null.</summary>
    MediaTime? NextMarker(MediaTime from);

    /// <summary>The position of the last marker on a frame before the frame of <paramref name="from"/>, or null.</summary>
    MediaTime? PreviousMarker(MediaTime from);

    TimelineEditResult AddTrack(TrackType type);

    /// <summary>Deletes a track together with its clips and dissolves (D027 §3) as one Undo step; Undo puts the same
    /// track back at its place in the list, with its order, name, flags, clips and dissolves. Rejected — nothing
    /// changes — when the track is locked or is the only track of the timeline. Asking the user first when the track
    /// has clips is the caller's part.</summary>
    TimelineEditResult DeleteTrack(Guid trackId);

    /// <summary>Null when <see cref="DeleteTrack"/> would delete the track now, otherwise the reason it would refuse
    /// (so the user is not asked to confirm a deletion that can't happen).</summary>
    string? GetDeleteTrackBlockReason(Guid trackId);

    /// <summary>Moves a track one place among the tracks of its kind (D027 §3) by swapping its
    /// <see cref="Track.Order"/> with the neighbouring track (equal orders: the tracks of that kind are numbered anew
    /// in the new order): <paramref name="direction"/> +1 towards the higher order (video: composited above), −1
    /// towards the lower. Only the order changes — no clip, timing or dissolve.
    /// One Undo step. Rejected when the track or that neighbour is locked; <see cref="TimelineEditResult.NoChange"/>
    /// when there is no neighbour in that direction.</summary>
    TimelineEditResult MoveTrack(Guid trackId, int direction);

    /// <summary>Mutes or unmutes a track (D030 §4): a muted track gives no sound — an audio track's clips, a video track's
    /// video clips — in the Preview and the export; its picture and the sequence length are unchanged. One Undo step;
    /// allowed on a locked track (the lock protects the clips, not the monitoring state);
    /// <see cref="TimelineEditResult.NoChange"/> when the track already has that state.</summary>
    TimelineEditResult SetTrackMuted(Guid trackId, bool muted);

    /// <summary>Hides or shows a video track (D030 §4): a hidden track draws nothing — clips, texts, dissolves — in the
    /// Preview and the export; its video clips still sound unless the track is muted, and the sequence length is
    /// unchanged. One Undo step; allowed on a locked track. Rejected for an audio track (it has no picture).</summary>
    TimelineEditResult SetTrackHidden(Guid trackId, bool hidden);

    /// <summary>Locks or unlocks a track (D030 §4): every edit of a locked track's clips or of the track itself (move,
    /// delete) is refused while it is locked; playback and the export are unchanged. One Undo step. The lock is checked
    /// when an edit is planned — Undo / Redo of earlier steps are not blocked by it.</summary>
    TimelineEditResult SetTrackLocked(Guid trackId, bool locked);

    /// <summary>D064 §1: solo — while any track is solo only the solo tracks sound (the Preview and the export). Monitoring
    /// state: one Undo step, allowed on a locked track.</summary>
    TimelineEditResult SetTrackSolo(Guid trackId, bool solo);

    /// <summary>D064 §1: a track's volume (linear 0–2). The changes of one <paramref name="gesture"/> (a slider's drag) merge
    /// into one Undo step. Allowed on a locked track (monitoring, like mute).</summary>
    TimelineEditResult SetTrackVolume(Guid trackId, double volume, object? gesture = null);

    /// <summary>D064 §4: a track's ducking (null: off). Refused for a speech track that is the track itself or is missing,
    /// or values out of range. One Undo step.</summary>
    TimelineEditResult SetTrackDucking(Guid trackId, Audio.DuckingSettings? ducking, object? gesture = null);

    /// <summary>D064 §1: the master volume (linear 0–2); a gesture's changes merge.</summary>
    TimelineEditResult SetMasterVolume(double volume, object? gesture = null);

    /// <summary>D069 §6: switches the main track's magnet; turning it on closes the main track's gaps in the same Undo step.</summary>
    TimelineEditResult SetMagneticMainTrack(bool on);

    /// <summary>D064 §4 «Закрепить в точки»: the ducking <paramref name="curve"/> (timeline samples) written into the volume
    /// points of the track's clips — multiplied with their own — and the track's ducking turned off; one Undo step. Refused on a
    /// locked track.</summary>
    TimelineEditResult BakeDucking(Guid trackId, Audio.DuckingCurve curve);

    /// <summary>How many clips of the timeline use the media asset (any track, also hidden, muted or locked).</summary>
    int CountClipsUsing(Guid mediaAssetId);

    /// <summary>Null when <see cref="RemoveMedia"/> would remove the asset now, otherwise the reason it would refuse:
    /// the asset is not in the project, or a clip using it is on a locked track.</summary>
    string? GetRemoveMediaBlockReason(Guid mediaAssetId);

    /// <summary>Removes a media asset from the project together with every clip that uses it and their dissolves
    /// (D027 §4), as one Undo step; Undo puts the same asset object back at its place in the media list — with its id,
    /// path, metadata and analysis state — and the clips and dissolves exactly. The file on disk is never touched.
    /// Rejected — nothing changes — for the reasons of <see cref="GetRemoveMediaBlockReason"/>. Asking the user first
    /// when clips use the asset is the caller's part.</summary>
    TimelineEditResult RemoveMedia(Guid mediaAssetId);

    /// <summary>D068 amendment 1: several media assets removed together (the Media Browser's selection), with their clips and
    /// dissolves, as one Undo step; by the rules of <see cref="RemoveMedia"/> — refused whole when any of them is refused.</summary>
    TimelineEditResult RemoveMediaMany(IReadOnlyList<Guid> mediaAssetIds);

    /// <summary>Sets absolute property values of one clip: every group given in
    /// <paramref name="change"/> replaces the clip's current values of that group exactly (no
    /// rounding or recomputation). Rejected when a group doesn't apply to the clip's kind, a value
    /// is out of range (<see cref="ClipPropertyLimits"/>) or the clip's track is locked. Changing
    /// nothing is <see cref="TimelineEditResult.NoChange"/>. Consecutive changes of the same
    /// properties of the same clip are merged into one Undo step.</summary>
    TimelineEditResult SetClipProperties(Guid clipId, ClipPropertyChange change);

    /// <summary>D074 amendment 1: the attempts of a route of «Итоги» (<paramref name="plateIds"/> — its attempts' «Боулдер»
    /// plates in order, <see cref="Composition.SummaryAttemptRow.Plates"/>): the last plate states <paramref name="attempts"/>,
    /// the others are cleared; null clears them all (the attempts counted from the video). One undo step; refused out of
    /// <see cref="TemplateRules.MinAttempts"/>…<see cref="TemplateRules.MaxAttempts"/> or on a locked track.</summary>
    TimelineEditResult SetRouteAttempts(IReadOnlyList<Guid> plateIds, int? attempts);

    /// <summary>"Fill frame" / "Fit in frame" (D041 §2): writes the Scale at which the video or image clip's picture, centred,
    /// covers the canvas (<see cref="ClipFraming.Fill"/>) or is wholly visible on it (<see cref="ClipFraming.Fit"/>) —
    /// <c>CompositionMath.FillScale</c> / <c>FitScale</c> from the asset's display size, the crop and the rotation. Only
    /// the scale changes (the position, rotation and crop stay); one undo step that never merges with another. The value
    /// already there is <see cref="TimelineEditResult.NoChange"/> with a message. Refused for a text or audio clip, a clip
    /// whose source size is unknown, a locked track and a scale outside <see cref="ClipPropertyLimits"/>. D063: a video clip
    /// with transform keyframes gets the scale in its keyframe at source time <paramref name="at"/> (added there when none is;
    /// without <paramref name="at"/> at its first keyframe).</summary>
    TimelineEditResult FrameClip(Guid clipId, ClipFraming framing, MediaTime? at = null);

    /// <summary>D057 §3.7: a video clip's background — black or its own picture blurred; one undo step; the value already
    /// there is <see cref="TimelineEditResult.NoChange"/>; refused for another kind of clip or a locked track.</summary>
    TimelineEditResult SetClipBackground(Guid clipId, ClipBackground background);

    /// <summary>D061: a video clip's automatic Follow — its settings, or null to switch it off; with
    /// <paramref name="hideOutlinesBehindPeople"/> also the clip's Occlusion; one undo step; refused for another kind of clip or
    /// a locked track.</summary>
    TimelineEditResult SetClipFollow(Guid clipId, FollowSettings? follow, bool? hideOutlinesBehindPeople = null, ClipPropertyGesture? gesture = null);

    /// <summary>D069 §7: sets a video clip's colour correction — one Undo step; the changes of one <paramref name="gesture"/> (a
    /// slider's drag) merge into one. Refused for a clip without a picture of its own, on a locked track, or out of range.</summary>
    TimelineEditResult SetClipColor(Guid clipId, Color.ColorCorrection color, object? gesture = null);

    /// <summary>D080 amendment 4: the colour and the «Автоулучшение» values together, one Undo step (null: forgotten).</summary>
    TimelineEditResult SetClipColorWithAuto(Guid clipId, Color.ColorCorrection color, Color.ColorCorrection? auto);

    /// <summary>D061: whether a video clip's hold outlines are hidden behind people (Occlusion); one undo step.</summary>
    TimelineEditResult SetClipHidesOutlinesBehindPeople(Guid clipId, bool hides);

    /// <summary>
    /// D058 §3: the edits <paramref name="edits"/> makes through this service (each by its own rules) as <b>one</b> Undo
    /// step. A refused edit undoes the ones made before it and its result is returned; when none changed anything the result
    /// is <see cref="TimelineEditResult.NoChange"/>. Two steps in a row with the same <paramref name="mergeKey"/> merge (a
    /// slider dragged over a group); null never merges. Not nested.
    /// </summary>
    TimelineEditResult EditAsOneStep(string description, string? mergeKey, Func<IReadOnlyList<TimelineEditResult>> edits);

    /// <summary>Adds a confirmed hold to a video clip's markup (D034): one undo step; the Auto colour and the keyline are
    /// recomputed from the stored samples of all holds. Refused for other clips and on a locked track.</summary>
    TimelineEditResult AddHold(Guid clipId, Hold hold, Guid? routeId = null);

    /// <summary>Adds several confirmed holds to a video clip in a single undo step (Phase 31 accept-all). Empty or all-invalid
    /// input is a no-change. Refused for other clips and on a locked track.</summary>
    TimelineEditResult AddHolds(Guid clipId, IEnumerable<Hold> holds, Guid? routeId = null);

    /// <summary>Removes a hold from a video clip's markup: one undo step; the colour recomputed as for <see cref="AddHold"/>.</summary>
    TimelineEditResult RemoveHold(Guid clipId, Guid holdId, Guid? routeId = null);

    /// <summary>Replaces the contour of a confirmed hold with a corrected one (D035): the same hold (id, colour samples,
    /// frame time), one undo step, never merged with another; the route colour and the keyline stay as they are. Refused
    /// for an invalid polygon, for a correction that makes the contour cross itself, for other clips and on a locked
    /// track.</summary>
    TimelineEditResult ReplaceHoldContour(Guid clipId, Guid holdId, ImmutableArray<NormalizedPoint> points, Guid? routeId = null);

    /// <summary>Changes the route outline's style of a video clip (D034 §4, §5): one undo step; consecutive changes of
    /// the same setting merge (D017).</summary>
    TimelineEditResult SetHoldStyle(Guid clipId, HoldStyle style, Guid? routeId = null);

    /// <summary>Sets the appear / disappear animation of a video clip's hold outlines (D036); null switches it off. One undo
    /// step; consecutive changes of the same setting merge (D017), switching on or off is its own step. Refused outside the
    /// limits of <see cref="HoldMarkupRules.ValidateAnimation"/>, for other clips and on a locked track.</summary>
    TimelineEditResult SetHoldAnimation(Guid clipId, HoldAnimation? animation, Guid? routeId = null);

    /// <summary>Hold tracking (R2 → E, K3): whether the clip's contours follow the camera (saved with the project); one undo
    /// step. Fails without a hold markup.</summary>
    TimelineEditResult SetHoldFollowsCamera(Guid clipId, bool follows, Guid? routeId = null);

    /// <summary>
    /// Changes the project canvas (D028, Step 13.4) to <paramref name="width"/> × <paramref name="height"/> as one Undo
    /// step. Refused, changing nothing, when the size breaks <see cref="ProjectSettingsRules.CanvasError"/>; the same
    /// size is <see cref="TimelineEditResult.NoChange"/>. The values kept in canvas pixels follow the canvas (CS-1 B): with
    /// <c>s = min(width / oldWidth, height / oldHeight)</c> — the factor by which D018's "contain" fits the old canvas into
    /// the new one — <c>PositionX / PositionY</c> of every video, image and text clip and the <c>FontSize</c> of every text
    /// clip are multiplied by <c>s</c>, on every track (locked and hidden too); nothing else changes (scale, rotation,
    /// crop, opacity, timing, fades, dissolves, markers). The whole change is refused when a scaled value leaves
    /// <see cref="ClipPropertyLimits"/> (no clamping); the message names the clip and its track. Undo / Redo write back
    /// the stored values. A change of the size and back again need not restore the old values (s is the "contain"
    /// factor both ways) — only Undo does.
    /// </summary>
    TimelineEditResult SetCanvasSize(int width, int height);

    /// <summary>
    /// Changes the project frame rate (D028, Step 13.5) to <paramref name="rate"/> — one of
    /// <see cref="ProjectSettingsRules.SelectableFrameRates"/> — as one Undo step, and locks it
    /// (<see cref="ProjectSettings.IsFrameRateLocked"/>), so a later first video no longer sets it. The timeline is
    /// re-gridded by D007's rule (<c>FrameRateRegrid</c>) on every track, locked and hidden ones too: each clip edge to its
    /// nearest frame of the new grid, a clip that would collapse grows by one frame into free space, a clip past its source
    /// is shortened to the whole frames the source has, a clip with a speed keeps its source range and speed; fades and
    /// dissolves keep their time (their frames are derived anew), markers keep their <see cref="MediaTime"/>, the playhead
    /// goes to its nearest frame of the grid. Refused whole — nothing changed, no Undo step — when the rate is not offered,
    /// or the re-grid or the validation fails (clips that would overlap, a dissolve shorter than two frames, a zone that no
    /// longer fits, source handles that no longer suffice — checked for every dissolve). The current rate of an unlocked
    /// project only locks it (one Undo step); of a locked one it is <see cref="TimelineEditResult.NoChange"/>.
    /// </summary>
    TimelineEditResult SetFrameRate(FrameRate rate);

    /// <summary>
    /// Changes the canvas, the frame rate and the export settings together (D028, Steps 13.6 / 13.9) — the Project Settings
    /// dialog's Apply. <paramref name="rate"/> null keeps the current rate as it is (also a provisional one);
    /// <paramref name="export"/> null keeps the export settings. Every part is checked first
    /// (<see cref="ProjectSettingsRules.CanvasError"/>, the offered rates, <see cref="ExportEncoding.Validate"/>); one part
    /// changing alone goes to its own method: the canvas → <see cref="SetCanvasSize"/>, the rate (a different one, or the
    /// current one of an unlocked project) → <see cref="SetFrameRate"/>, the export settings → <see cref="SetExportSettings"/>;
    /// none → <see cref="TimelineEditResult.NoChange"/>. Several changing are one Undo step with every rule of each, all
    /// checked before the first change: a refusal of any part changes nothing. One notification; Undo / Redo write back the
    /// stored values (the playhead follows the grid).
    /// </summary>
    TimelineEditResult SetProjectSettings(int width, int height, FrameRate? rate, ExportEncoding? export = null);

    /// <summary>Sets the training's clock correction W − C (Phase 35, D049 §2; one value for the whole training) — one
    /// Undo step. Refused without a training.</summary>
    TimelineEditResult SetTrainingClockCorrection(MediaTime correction);

    /// <summary>Sets (or, null, clears) a video's recording-zero override Z in camera time C (Phase 35, D049 §2, D050
    /// amendment B2) — one Undo step. Refused for a media item that is not a video of the project.</summary>
    TimelineEditResult SetRecordingZeroOverride(Guid mediaAssetId, DateTimeOffset? zero);

    /// <summary>
    /// Sets the project's export settings (D028, Step 13.9; EX-1): one Undo step, the project dirty; the same settings are
    /// <see cref="TimelineEditResult.NoChange"/>; settings that are not offered are refused. Exports made afterwards use them
    /// (<c>ExportPreflight</c> takes them into the job); the timeline doesn't change.
    /// </summary>
    TimelineEditResult SetExportSettings(ExportEncoding export);

    /// <summary>Changes the speed of a video or audio clip (D022). The start and the source range
    /// (SourceIn/SourceOut) stay; the duration becomes the whole number of frames the range allows at
    /// the new speed (<see cref="SpeedTiming.FramesFor"/>). Rejected without changes when the clip
    /// would be shorter than one frame, overlap the next clip, or its track is locked. Consecutive
    /// speed changes of the same clip merge into one Undo step.</summary>
    TimelineEditResult SetClipSpeed(Guid clipId, ClipSpeed speed);

    /// <summary>"Lay out intro and final" (D048 §3.4): from <paramref name="t"/> (<c>T</c>, inside the clip or at its end) on a
    /// video clip with holds — the hold animation in the Duration mode ending exactly at <c>T</c> (5 s, shortened 2 : 5 with
    /// less than 7 s before <c>T</c>) and a «Боулдер» anchored to the clip from the plate's start to the clip's end, its status
    /// from the last 5 s but never before <c>T</c>. One Undo step; an explicit action — accepting a route never runs it.</summary>
    TimelineEditResult LayOutIntroAndFinal(Guid videoClipId, MediaTime t, Guid? routeId = null);

    /// <summary>D072 amendment 2: the same layout from the animation's start <paramref name="animationStart"/> (the markup's
    /// frame — the route's animation starts where its holds are marked): the orange on <c>[As, As + 5 s)</c>, <c>T</c> its end, the
    /// «Боулдер» from <c>As − 2 s</c> (not before the clip). One Undo step.</summary>
    TimelineEditResult LayOutIntroAndFinalFrom(Guid videoClipId, MediaTime animationStart, Guid? routeId = null);

    /// <summary>The overlay strip of a video clip (D048 §4.1) in timeline frames, or null when it has neither an anchored
    /// «Боулдер» nor a Duration-mode animation.</summary>
    OverlayStripState? OverlayStripOf(Guid videoClipId, Guid? routeId = null);

    /// <summary>A strip handle dragged by <paramref name="frameDelta"/> frames (D048 §4.2): one Undo step; the limits stop
    /// the value, an overlap of the lilac with the green or the orange is refused with a message; no change → no step.</summary>
    TimelineEditResult EditOverlayStrip(Guid videoClipId, OverlayStripHandle handle, long frameDelta, Guid? routeId = null);

    /// <summary>D083 §3: the start <c>T</c> of an anchored route area moved by its blue mark to the timeline frame <paramref name="t"/>
    /// (stopped inside the clip and the area's green); only <c>T</c> moves, with an orange its end. One Undo step.</summary>
    TimelineEditResult MoveRouteStart(Guid videoClipId, Guid templateId, MediaTime t);

    /// <summary>What <see cref="EditOverlayStrip"/> would do now, for the drag's preview: the planned segments and, when
    /// the release would be refused, why. Null when there is nothing to drag (no such segment, not a video clip).</summary>
    OverlayStripPreview? PreviewOverlayStrip(Guid videoClipId, OverlayStripHandle handle, long frameDelta, Guid? routeId = null);

    /// <summary>D048 §3.9, Delete on the selected orange segment: the clip's whole hold markup removed (the holds, the
    /// animation) — one Undo step that restores it; the templates and the clip stay. No markup → no change.</summary>
    TimelineEditResult DeleteHoldMarkup(Guid videoClipId, Guid? routeId = null);

    /// <summary>Adds the track's default transition — a cross dissolve on a video track, a crossfade on an audio track —
    /// of <paramref name="duration"/> (whole frames, within the type's range: D044 §5) on the cut between two touching
    /// clips of one unlocked track (D025 §3–§5). Rejected, with nothing created, when the clips don't touch, the cut
    /// already has one, or the zone or the source handles can't hold it — the message then names the longest that fits.
    /// <see cref="TimelineEditResult.TransitionId"/> is the new transition.</summary>
    TimelineEditResult AddTransition(Guid leftClipId, Guid rightClipId, MediaTime duration);

    /// <summary>Adds a transition of <paramref name="typeId"/> (<see cref="TransitionRules.VideoTypes"/> on a video track,
    /// the crossfade on an audio track) on the cut (D044 §6): its default duration, or the longest that fits when that is
    /// shorter (never below the type's minimum, never another type); a push from the right. Rejected, with nothing
    /// created, when not even the type's minimum fits — for a type needing source handles the message names the types
    /// that need none — or the fill transitions would come closer than 1 s (D044 §4).</summary>
    TimelineEditResult AddTransition(Guid leftClipId, Guid rightClipId, string typeId);

    /// <summary>Removes a dissolve (one Undo step).</summary>
    TimelineEditResult RemoveTransition(Guid transitionId);

    /// <summary>Changes a transition's length (whole frames, within its type's range: D044 §5), within what the zone and
    /// the handles allow. Consecutive changes of the same transition merge into one Undo step.</summary>
    TimelineEditResult SetTransitionDuration(Guid transitionId, MediaTime duration);

    /// <summary>Changes a video transition's type (D044 §6): its duration kept when it lies in the new type's range, else
    /// clamped to the nearest allowed value; a push gets the default direction. One Undo step, never merged. Rejected when
    /// nothing of the type fits or D044 §4 would break.</summary>
    TimelineEditResult SetTransitionType(Guid transitionId, string typeId);

    /// <summary>Changes the direction of a push (one Undo step, never merged); rejected for every other type.</summary>
    TimelineEditResult SetTransitionDirection(Guid transitionId, TransitionDirection direction);

    /// <summary>The longest dissolve, in frames, the cut between <paramref name="leftClipId"/> and
    /// <paramref name="rightClipId"/> can take now (its own dissolve, if any, not counted); null when the two aren't
    /// touching clips of one video track. Below 2 no dissolve fits.</summary>
    long? MaxTransitionFrames(Guid leftClipId, Guid rightClipId);

    /// <summary>The longest transition of <paramref name="typeId"/>, in frames, the cut can take now — the zone, the source
    /// handles when the type needs them, and the type's maximum (D044 §3, §5); the cut's own transition not counted. Null
    /// when the two aren't touching clips of one track or the track doesn't take the type.</summary>
    long? MaxTransitionFrames(Guid leftClipId, Guid rightClipId, string typeId);

    /// <summary>Finds the snap target nearest to any of <paramref name="candidates"/>
    /// within <paramref name="tolerance"/>. Targets: time zero, the playhead, every marker (D027 §6) and every
    /// clip edge except those of <paramref name="excludedClipIds"/>. With <paramref name="accept"/> the nearest snap it
    /// accepts (the others skipped — D037 §2: a snap that would make an overlap), or none.</summary>
    SnapResult Snap(IReadOnlyList<MediaTime> candidates, MediaTime tolerance, IReadOnlyCollection<Guid> excludedClipIds,
        Func<SnapResult, bool>? accept = null);
}

public enum ClipEdge
{
    Start,
    End
}

/// <summary>The route outline's style for <see cref="ITimelineEditService.SetHoldStyle"/> (D034 §4, §5): the stroke per
/// 1080 px of the canvas's short side, the colour mode with the manual colour (<c>#RRGGBB</c>; null keeps the colour in
/// use) and the keyline mode.</summary>
public sealed record HoldStyle(double StrokeWidth1080, HoldColorMode ColorMode, string? ManualColorHex, KeylineMode Keyline)
{
    public static HoldStyle Of(HoldMarkup markup) =>
        new(markup.StrokeWidth1080, markup.ColorMode, markup.ColorMode == HoldColorMode.Manual ? markup.ColorHex : null, markup.Keyline);
}

/// <summary>How <see cref="ITimelineEditService.FrameClip"/> fits a picture to the canvas (D041 §2).</summary>
public enum ClipFraming
{
    /// <summary>The picture covers the canvas; what goes past the canvas edges is not seen.</summary>
    Fill,

    /// <summary>The whole picture is visible; bars may remain.</summary>
    Fit
}

/// <summary>New values for <see cref="ITimelineEditService.SetClipProperties"/>. A null group is
/// left as it is; a given group is applied as a whole (read the current values with
/// <see cref="VisualProperties.Of"/> etc. and change the fields that should change).</summary>
public sealed record ClipPropertyChange
{
    /// <summary>Video, image and text clips.</summary>
    public VisualProperties? Visual { get; init; }

    /// <summary>Video and audio clips.</summary>
    public AudioProperties? Audio { get; init; }

    /// <summary>Text clips.</summary>
    public TextProperties? Text { get; init; }

    /// <summary>Templates (D045 §6): their fields.</summary>
    public TemplateProperties? Template { get; init; }

    /// <summary>D063: a video clip's transform keyframes as a whole (<see cref="KeyframeValues.Keys"/> null: none — the
    /// static Position X / Y and Scale again).</summary>
    public KeyframeValues? Keyframes { get; init; }

    /// <summary>Every clip kind (D025). Each value is a whole number of frames of the project rate, at most the clip's
    /// length; it is stored as exactly that many frames.</summary>
    public FadeProperties? Fade { get; init; }

    /// <summary>The Preview gesture this change belongs to (D038 §4), or null (the Inspector). The changes of one gesture
    /// merge into one undo step whatever properties they change; they never merge with a change of another gesture or
    /// with one without a gesture.</summary>
    public ClipPropertyGesture? Gesture { get; init; }
}

/// <summary>One Preview gesture (a drag from press to release, D038 §4): its identity keeps its property changes in one
/// undo step and apart from every other step. Compared by reference.</summary>
public sealed class ClipPropertyGesture
{
    public ClipPropertyGesture(string description)
    {
        Description = description;
    }

    /// <summary>The undo step's name ("Move Clip", "Scale Clip", "Crop Clip").</summary>
    public string Description { get; }
}

/// <summary>What <see cref="ITimelineEditService.CopyClips"/> took (D027 §5): detached copies of clips — never part of a
/// project — with the track each came from, and the project frame rate they were copied at. Only the edit service reads
/// the copies; the UI keeps the clipboard for the session of one project.</summary>
public sealed class TimelineClipboard
{
    public TimelineClipboard(FrameRate frameRate, FrameSize canvas, IReadOnlyList<TimelineClipboardEntry> entries)
    {
        FrameRate = frameRate;
        Canvas = canvas;
        Entries = entries;
    }

    public FrameRate FrameRate { get; }

    /// <summary>The project canvas when the clips were copied: their positions and font sizes are pixels of it, so a paste
    /// after a canvas change is refused (D028, Step 13.4 B-4), as one after a frame-rate change (D027 §5).</summary>
    public FrameSize Canvas { get; }
    public IReadOnlyList<TimelineClipboardEntry> Entries { get; }
    public int Count => Entries.Count;
}

/// <summary>One copied clip (a detached copy, never inserted itself) and the id of the track it was copied from.</summary>
public sealed record TimelineClipboardEntry(Clip Clip, Guid TrackId);

/// <summary>A slip's preview (D030 §7): the planned source range, the frames applied (clamped) and the limit's note.</summary>
public sealed record SlipPreview(MediaTime SourceIn, MediaTime SourceOut, long Frames, string? Note);

/// <summary>A ripple drag's preview (D030 §6): the planned start and end of each clip the release would change, and
/// whether a dissolve stopped the trim.</summary>
/// <summary>A planned move (<see cref="ITimelineEditService.PreviewMove"/>): the clips it changes, by id, at their new times.</summary>
/// <summary>D071 amendment 3: the move's target «a new video track above every other» (a clip dragged above the top track).</summary>
public static class MoveTargets
{
    public static readonly Guid NewVideoTrack = new("6e3c0f1a-52d0-4b71-9a40-0d071a3c0001");
}

public sealed record MovePreview(IReadOnlyDictionary<Guid, (MediaTime Start, MediaTime End)> Clips);

public sealed record RippleTrimPreview(IReadOnlyDictionary<Guid, (MediaTime Start, MediaTime End)> Clips, bool Stopped);

/// <summary>A source asset on the frame grid of <see cref="ITimelineEditService.GetSourceGrid"/> (D031 SQ12):
/// <paramref name="Frames"/> whole frames of <paramref name="Rate"/>, frame 0 at the asset's start.</summary>
public sealed record SourceGrid(FrameRate Rate, long Frames)
{
    /// <summary>The end of the last whole frame.</summary>
    public MediaTime Duration => MediaTime.FromFrame(Frames, Rate);
}

/// <summary>Outcome of a timeline edit. <see cref="Message"/> is safe to show in the
/// status bar; on success it may carry an informational note (e.g. frame rate fixed).</summary>
public sealed class TimelineEditResult
{
    public required bool Success { get; init; }

    /// <summary>True when the operation was valid but changed nothing (no undo step).</summary>
    public bool NoChange { get; init; }

    public string? Message { get; init; }

    /// <summary>Clips created or changed by the operation (e.g. the new clip after Add,
    /// both halves after Split).</summary>
    public IReadOnlyList<Guid> ClipIds { get; init; } = Array.Empty<Guid>();

    /// <summary>The dissolve created or changed by the operation, if any.</summary>
    public Guid? TransitionId { get; init; }

    /// <summary>The marker created or removed by the operation, if any.</summary>
    public Guid? MarkerId { get; init; }

    /// <summary>Where the playhead goes after the operation, when the operation moves it (a ripple trim of the start to the
    /// playhead, D030 Q5); null: it stays. The playhead is session state — not part of the undo step.</summary>
    public MediaTime? Playhead { get; init; }

    public static TimelineEditResult Ok(IReadOnlyList<Guid>? clipIds = null, string? message = null) =>
        new() { Success = true, ClipIds = clipIds ?? Array.Empty<Guid>(), Message = message };

    public static TimelineEditResult Unchanged() => new() { Success = true, NoChange = true };

    public static TimelineEditResult Fail(string message) => new() { Success = false, Message = message };
}

/// <param name="Snapped">False when no target was within tolerance.</param>
/// <param name="Offset">What to add to the candidate to land on <paramref name="Target"/>.</param>
public readonly record struct SnapResult(bool Snapped, MediaTime Offset, MediaTime Target)
{
    public static SnapResult None => new(false, MediaTime.Zero, MediaTime.Zero);
}

/// <summary>A planned drop from the Media Browser (<see cref="ITimelineEditService.PreviewAddClips"/>): the span the dropped
/// files take on the track and whether the drop moves other clips (D037 §3).</summary>
public sealed record DropPreview(MediaTime Start, MediaTime End, bool MovesOthers);
