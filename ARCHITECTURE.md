# Architecture

This document describes the verified architecture of the Boulder Video Editor.

## Current known stack

- .NET 8
- C#
- Avalonia
- CommunityToolkit.Mvvm
- Serilog
- FFmpeg / FFprobe

## Solution

The solution contains 11 application projects under `src/` plus nine test
projects (`tests/Core.Tests`, `tests/Project.Tests`, `tests/Timeline.Tests`, `tests/UI.Tests`,
`tests/Export.Tests`, `tests/Rendering.Tests`, `tests/Video.Tests`, `tests/ExportEndToEnd.Tests`, `tests/Vision.Tests`
— Vision.Tests checks the AI service with a test double of the ONNX session, no weights; `tests/Vision.ModelTests`, the
local suite with the real model weights and the E1 reference data, is deliberately outside the solution — Video.Tests runs
ffmpeg integration tests and skips without ffmpeg; Export.Tests uses the Preview's pipeline and fakes as the oracle of
the export contract; Rendering.Tests initialises Avalonia like the app and checks pixels of the Preview control and the
export rasterizer; ExportEndToEnd.Tests runs whole exports — preflight → `ExportService` → real decoders, Avalonia
rasterizer, ffmpeg encoder → MP4 checked with ffprobe — and skips without ffmpeg).

| Project | Responsibility | State |
|---|---|---|
| App | Composition root: `Program.Main`, Generic Host, Serilog, DI (`Composition/ServiceCollectionExtensions.cs`), `appsettings.json` | Implemented |
| UI | Avalonia Views + ViewModels, UI services (file/folder/save pickers, dialogs, status, import / project file / export workflows, analysis / thumbnail / waveform coordinators, `EditingLock`), `ShortcutRouter`, the Avalonia rasterizer (`UI/Rendering`). References Core only | Implemented |
| Core | Domain entities, service interfaces, `MediaTime`, `IUndoableCommand` / `UndoRedoService`. No infra dependencies | Implemented |
| Infrastructure | Serilog setup, `AppPaths` (incl. the recovery folder and the unsaved projects' cache root), `FfprobeLocator` / `FfmpegLocator` + `FfmpegOptions`; the music catalogues and downloads (`Music/`, D086) — the application's only network access, on the user's command; only search words and track ids are sent | Implemented |
| Video | `FfprobeMediaAnalysisService` (ffprobe process + JSON parsing); `FfmpegVideoDecoder` (ffmpeg CLI → BGRA frames + PTS); `FfmpegAudioDecoder` (ffmpeg CLI → 48 kHz stereo float); `FfmpegExportEncoder`; shared `FfmpegProcess` | Probe, video/audio decode, export encoder |
| Media | `MediaImportService` (extension validation, file size); `ThumbnailService` / `WaveformService` and their cache files (Phase 9) | Implemented |
| Project | `ProjectService` (current project, duplicate detection, New/Open/Save/Save As, dirty tracking, missing media, recovery restore); `Persistence/` (`ProjectFileDto`, `ProjectSerializer`, `ProjectFileStore`, `RecoveryStore`); `AutosaveService`; `MediaCacheLocation` / `ThumbnailCacheLocation` / `WaveformCacheLocation` (Phase 9) | Implemented (Phase 6; format v2 since Phase 7, D022; v3 since Phase 10, D025; v4 since Phase 17, D032; v5 since Phase 19, D034; v6 since Phase 21, D036; v7 since Phase 27, D043) |
| Timeline | `TimelineEditService` (add/move/trim/split/delete/add track, snapping; clip properties, text clips, speed), `EditPlan`, `TimelineValidator`, `FrameRateRegrid`, undoable commands; the playback engine (`Playback/`) | Implemented (Phases 4, 5, 7) |
| Audio | `WasapiAudioOutput` (NAudio.Wasapi 2.2.1, WASAPI shared mode) | Playback output |
| Vision | The AI hold segmentation (Phase 19, D034): `OnnxHoldSegmentationService` over ONNX Runtime with DirectML (CPU fallback), `HoldModelVerifier` (size + SHA-256 of the pinned files), SAM 2 pre- / postprocessing. The people models (Phase 42, D061): `People/OnnxPeopleVision` — RF-DETR-M + RTMPose-m (`PersonDetectorSessions`), the SAM 2.1 tiny video segmenter (`Sam2VideoSegmenter`, the memory loop in C#). References Core only | Implemented |
| Export | Offline export orchestration (Phase 8, D023): renders an `ExportJob` with the Core rules and hands frames/audio to an encoder. References Core only; no FFmpeg or UI types | `ExportService` over `ExportFrameSource` / `ExportPictureReader`, `ExportAudioSource` / `ExportAudioReader`; `ExportMediaLease` holds the job's source files while it runs (D060) |

The Phase 10 fades and cross dissolve live in Core (`FadeRule`, `TransitionRules`, the snapshot), Timeline (edits) and UI;
`Effect` / `Clip.Effects` (Core) are only persisted (Project) and copied with a clip (Timeline). An empty `Effects`
project reserved by the Phase 0 skeleton for a generic effect stack was removed in Phase 14 Step 14.7 (D029 §6).

Dependencies flow one way: App → UI / Infrastructure / subsystems → Core.

## Core domain

Domain types (`src/Core/Entities`):
- `Project` — root aggregate: `MediaAssets`, `Timeline`, `Settings`, `LastExportSettings`, `IsDirty`
- `Sequence` — the editable timeline. There is no class named `Timeline`:
  `Project.Timeline` is a property of type `Sequence` (defined in `Timeline.cs`
  together with `Track`). Holds `VideoTracks`, `AudioTracks`, `Markers`,
  `PlayheadPosition`, `ZoomPixelsPerSecond`, `SnappingEnabled`
- `Track` — lane of clips (`Type`, `Order`, mute/hide/lock)
- `Clip` → `MediaBackedClip` (`SourceIn`/`SourceOut`/`Speed` — exact `ClipSpeed`, timing rule `SpeedTiming`, D022) → `VideoClip`, `AudioClip`, `ImageClip`; plus `TextClip`
- `MediaAsset` + `MediaMetadata` + `MediaAnalysisStatus`
- `ExportSettings` (last output path + fixed format enums; session state, D023), `ProjectSettings` (canvas, frame
  rate, and since Phase 13 `Export` — an `ExportEncoding`: quality level → CRF, libx264 preset, AAC bitrate, saved with
  the project, D028; the user limits in `ProjectSettingsRules`; not used by the encoder yet), `Effect`,
  `Transition`, `Marker` (`Clip.Effects` is stored but neither played nor exported; transitions are cross dissolves, below)
- Phase 10 (D025): `Clip.FadeIn` / `FadeOut` (durations; frames derived with `ToNearestFrame`);
  `Transition` anchored on a cut (`LeftClipId` / `RightClipId`, type `crossDissolve`), structural rules in
  `TransitionRules` (zone `⌊F/2⌋` before / `⌈F/2⌉` after the cut). Stored and validated since Step 10.3.
  Fades (Step 10.4): `Core/Playback/FadeRule` — ramp `(k+1)/(F+1)`, effective frames clamped to the clip, none on an
  edge with a dissolve (PO-8); `PlaybackSnapshotBuilder` puts the effective frames on picture, text and audio spans
  (presentation only); `LayersAt` multiplies the layer opacity by the fade (so a fading layer never occludes) and
  `NextPictureChange` counts ramp edges (prefetch); `AudioFadeEnvelope` + `AudioMix.Add(…, envelope, firstSample)`
  apply the per-sample gain in the Preview's mixer and the export alike; edits through `SetClipProperties`
  (`ClipPropertyChange.Fade`, merged undo), split moves the fades to the outer edges (`EditPlan.SetProperties`).
  UI (Step 10.5): the Inspector's FADES section (`FadeInFrames` / `FadeOutFrames` in whole frames, the time as
  timecode, the maximum never below the stored value, PO-8 notes from `TimelineClipSelection.DissolveAtStart` /
  `DissolveAtEnd`, disabled by the `EditingLock`); the timeline clip draws each effective ramp as a gradient band
  (`TimelineClipViewModel.FadeInWidth` / `FadeOutWidth`, computed by `TimelineViewModel.RefreshFades`).
  Dissolve edits (Step 10.6): `ITimelineEditService.AddTransition` / `RemoveTransition` / `SetTransitionDuration` /
  `MaxTransitionFrames`; `Timeline/DissolveHandles` (source handles = the trim limits, images / text unlimited);
  `EditPlan` carries transition adds / removes / updates and `ReconcileTransitions` (every edit: removed where the cut
  is gone, moved with both clips) before `TimelineEditService.Validate` checks zones (`TransitionRules.Validate` on the
  planned state) and the handles of touched dissolves; commands `AddTransitionCommand` / `RemoveTransitionCommand` /
  `UpdateTransitionCommand`. Split re-anchors and rejects inside a zone; a far-edge trim is clamped to the zone.
  Dissolve composition (Step 10.7): `PlaybackSnapshotBuilder` puts the zones on `VideoLayer.Dissolves`
  (`DissolveZone`: `[c − ⌊F/2⌋, c + ⌈F/2⌉)`) and the shown range on the pictures (`ExtendedStart` / `ExtendedEnd`);
  `LayersAt` returns A below B in a zone (B × `(j+1)/(F+1)`), `NextPictureChange` counts the zone edges, the export's
  picture reader serves the shown range; the sound is untouched.
  Dissolve UI (Step 10.8): `TimelineViewModel.AddDissolveCommand` (two selected clips; 1 s or the service's
  `MaxTransitionFrames` when shorter), `TimelineTrackViewModel.Transitions` / `TimelineTransitionViewModel` (the zone
  in pixels, drawn over the clips and not hit-testable: the view hit-tests a clip and its trim handles first, and only
  a press on a clip body inside a zone selects the dissolve — `TransitionAt` / `OnTransitionPressed` —, exclusive with
  the clip selection; a drag or trim preview lays the zones out as the release will leave them),
  `TransitionSelectionChanged` → `InspectorViewModel.ShowTransition` (DISSOLVE: `DissolveFrames`, the time, the longest
  that fits, `RemoveDissolveCommand`); Delete removes a selected dissolve; the `EditingLock` disables all of it.
  `SetClipSpeedCommand` carries the dissolves a speed change removes (one step with the speed, merged with the clip's
  next speed changes); `IUndoRedoService.NextUndo` lets a speed typed back to the step's start undo that step.
  Transition library (Phase 28, D044): `Transition.TransitionTypeId` ∈ `TransitionRules.VideoTypes` (crossDissolve,
  dipToBlack, flash, zoom, push) on a video track, `crossfade` on an audio track; `Transition.Direction` for a push only;
  `project.json` v8. `TransitionRules` holds the per-type defaults and input ranges in whole frames, `RequiresHandles`
  (Dissolve, Push, crossfade), `ClampFrames` and `ValidateFillPeaks` (1.0 s between Flash / Dip to black peaks, checked
  by `TimelineEditService.Validate` on every edit and on load). Rendering: `TransitionPresentation` (the curves), the
  zone's type on `DissolveZone`, the shown range extended only for Dissolve and Push, `LayersAt`'s library branch beside
  the unchanged dissolve code, `CompositionLayer.Motion` (`CanvasMotion`: Zoom's scale about the canvas centre, Push's
  whole-pixel shift, applied by the draw plan after the layer's transform to the frame, text and hold outline) and
  `SolidLayer` / `SolidDraw` for the fills; one painter for the Preview and the export. UI: «Переход» in the timeline
  header (`OpenTransitionMenuCommand` → the `MenuFlyout`, `AddTransitionCommand(typeId)`), the Inspector's TRANSITION
  section (`InspectorViewModel.Transition.cs`: type and direction buttons, `TransitionSeconds` on whole frames, its spinner
  through `StepTransitionSecondsCommand` / `CommitNumericUpDown.StepCommand`); the audio crossfade keeps `DissolveFrames`.
  Export of a Dissolve / Push without the source frames its zone needs (D025 §4 as changed in Phase 28): refused —
  `ExportTransitionSourceCheck` probes the decoder for each zone's farthest extended frames before the encoder starts,
  and `ExportPictureReader` fails on any extended frame it could only hold (`SourceFrameSelector.EndsAfter`); the failure
  is `ExportFailure.TransitionSourceMissing` with `ExportException.MissingSource`, worded by `ExportWorkflow.FailureMessage`.
  Templates (Phase 29, D045): `TemplateClip` — a generated clip on a video track (REC, VHS, «Боулдер», «Хайлайт»;
  `TemplateKind`) with typed fields (`TemplateProperties`: date, route, grade, `BoulderStatus`, accent, title, subtitle) and
  `CounterStart`; no picture properties, sound or speed; its appearance / disappearance are the clip's fades (so Split
  keeps them on the outer edges, D025) and Split continues the counter in the right part; `TemplateRules` (defaults,
  limits, validation, the words drawn on the plate); a template takes no transition; `project.json` v9 (`"type":
  "template"`, every field required; a v9-only kind). Rendering: `PlaybackSnapshotBuilder` → `TemplateSpan` on
  `VideoLayer.Templates` (no `AudioSpan`) → `LayersAt` gives a `TemplateLayer` with its `TemplateClock` (seconds since
  the start and to the end, the effective fades, the counter, the seconds since «Боулдер»'s status moment `StatusAt` on
  the counter's clock — whole frames) that never occludes → `TemplateDraw` →
  `CompositionPainter`: `TemplatePainter` draws the graphics (immutable brushes, text, rectangles under transforms — no
  geometry objects, so off the UI thread too); a kind with a treatment (`TemplateRules.HasTreatment`: VHS) makes the painter
  draw everything before it offscreen (`TreatmentSurface`: the canvas bounds at the render scaling — exactly the canvas
  for the export), read it back, run `TemplateTreatment.Vhs` (deterministic, parallel by rows) and draw the result back
  before the remaining operations; a plan without such a template is painted exactly as before. UI: «Шаблон» in the
  timeline header (`TemplateMenu` → `AddTemplateCommand(kind)`), the Inspector's TEMPLATE section
  (`InspectorViewModel.Template.cs`: the kind's own fields; a status and a route colour one step each).
  **«Итоги» (Phase 54, D073; format v27):** `TemplateKind.Summary` — its rows are not stored: `PlaybackSnapshotBuilder` computes
  `SummaryBoard.Of` (Core, `Composition/SummaryBoard.cs`: the «Боулдер» routes started before it and after the previous «Итоги»,
  attempts grouped by number + grade, the climb time `S − Ae` in the anchored clip's source time via `RouteOverlays.OrangeEndOf`,
  the heart rate of the FIT samples in that window through the video's `HeartRateBinding`, the totals) into
  `TemplateSpan.Summary` → `TemplateDraw.Summary` → `SummaryPainter` (UI, the same immutable-brush / text / rectangle rules,
  with clips for the scroll) — so the Preview and the export draw the same board. `TemplateClip.Language` (the drawn words,
  `TemplateWords`), `Attempts` («Боулдер»'s stated attempts), `OwnBackground` («Итоги» as a full-frame card) and
  `BoulderStatus.Flash` (drawn by `TemplatePainter.FlashBlock`) are v27 fields.
- `MediaTime`

New projects get tracks V1 and A1. Clips are created only by `ITimelineEditService`.

## Timeline (Phase 4)

- Time: `MediaTime` ticks + rational `FrameRate`; exact integer frame grid (DECISIONS D006).
  Every clip edge lies exactly on the project grid.
- Project frame rate: provisional 30 FPS until the first video fixes it (D007).
- Editing: `ITimelineEditService` (Core) / `TimelineEditService` (Timeline). Each
  operation builds an `EditPlan` in frame indices, validates all affected tracks with
  `TimelineValidator` (type/track match, grid, ≥ 1 frame, no overlap, source limits),
  then executes one `IUndoableCommand` wrapped in `NotifyingCommand`, which calls
  `IProjectService.NotifyTimelineChanged()` on Execute and Undo (raises `TimelineChanged`;
  dirty state follows the undo save point, D015). Rules: D008.
- Inspector (Phase 7): audio (volume 0–200 %, mute), transform (position, scale %, rotation,
  opacity %), crop (per edge %) and text (content, font from the installed fonts via
  `IFontCatalog`, size, `#RRGGBB` color with a swatch, alignment); edits go to `SetClipProperties`
  one field at a time, the fields are refreshed from the model under a sync guard (no echo edits).
  Numeric text rules: `NumericInput`; text clips: D021.
- Speed (Phase 7, D022): `ITimelineEditService.SetClipSpeed` (start and source range kept, frames
  from `SpeedTiming.FramesFor`, merged undo via `SetClipSpeedCommand`); speed is part of `ClipState`
  so every timing command restores it; playback maps timeline → source with the speed (video sample
  points, audio `AudioTiming`), the FFmpeg audio decoder adds `apad` + `atempo` and compensates its
  latency; `project.json` v2.
- Text clips (Phase 7, D021): `ITimelineEditService.AddTextClip(start)` — topmost video track,
  frame-grid start, 5 s, one "Add Text" step; "+ Text" in the timeline header adds at the playhead
  and selects the clip. The timeline label of a text clip is its first line (`(empty text)` for
  blank text), recomputed on every timeline refresh. Since Phase 15 Step 15.8 (D030 §9) a new text's font size is
  `ProjectSettingsRules.NewTextFontSize(canvasHeight)` = `48 × canvasHeight / 1080` (exact `double`, no clamp — within
  1 … 1000 for every canvas the settings accept); copies keep their size, a canvas change scales existing text by D028.
- Clip properties (Phase 7, D017): `SetClipProperties` with typed `VisualProperties` /
  `AudioProperties` / `TextProperties` (Core/Entities/ClipProperties.cs, limits in
  `ClipPropertyLimits`), validated by `ClipPropertyValidator` (Core; also used on load), applied by
  `SetClipPropertiesCommand` (absolute `ClipPropertyValues` before/after). Consecutive changes of
  the same properties of one clip merge into one undo step (`IMergeableCommand`), never into the
  save point and never right after an Undo.
- Canvas size (Phase 13 Step 13.4, D028): `SetCanvasSize(width, height)` — `ProjectSettingsRules.CanvasError` first, the
  same size a no-op; one "Set Frame Size" step (`SetCanvasSizeCommand` + a `SetClipPropertiesCommand` per changed clip in
  a `CompositeCommand`, one `TimelineChanged`) that multiplies `PositionX / PositionY` of every picture / text clip and
  `FontSize` of every text clip by `s = min(W'/W, H'/H)` (locked and hidden tracks too); refused whole when a scaled value
  leaves `ClipPropertyLimits`. A clipboard copied at another canvas is refused on paste (`TimelineClipboard.Canvas`).
- Project settings together (Phase 13 Steps 13.6 / 13.9, D028): `SetProjectSettings(width, height, rate?, export?)` — one
  part changing goes to `SetCanvasSize` / `SetFrameRate` / `SetExportSettings`; several: `PlanFrameRate` + `PlanCanvas` on
  the unchanged model, then one "Change Project Settings" step (the rate command, the canvas commands that carry only the
  picture / text groups, `SetExportEncodingCommand`). The dialog's EXPORT section (quality, encoding speed, audio
  bitrate) is part of the same draft. UI:
  toolbar "Project Settings…" → `ProjectSettingsWorkflow` (UI/Services; `EditingLock`) → `IProjectSettingsDialog` /
  `AvaloniaProjectSettingsDialog` hosting `Views/ProjectSettingsView` over `ProjectSettingsViewModel` (a draft; Apply
  calls the service, a refusal stays in the dialog, Cancel changes nothing).
- Frame rate (Phase 13 Step 13.5, D028): `SetFrameRate(rate)` — one of `ProjectSettingsRules.SelectableFrameRates`; the
  current rate only locks an unlocked project (FR-4); otherwise one "Set Frame Rate" step: `EditPlan.SetFrameRate(rate,
  locked: true)` + `FrameRateRegrid.Plan` (D007's rule, every track) + `Validate`; fades, dissolves and markers keep their
  time; the playhead snaps to the grid in the command's notification. `EditPlan.IsTouched` treats every dissolve as
  touched on a rate change, so all source handles are checked (FR-1, also for the first video's lock).
- Editing essentials (Phase 12, D027) — all in `ITimelineEditService` / `TimelineEditService`, each one undoable step
  through the existing commands, `project.json` v3 unchanged:
  - Tracks: `DeleteTrack` (`RemoveTrackCommand`: the same track object with its clips and dissolves back at its list
    index on Undo; refused for a locked track and for the last track of the timeline; `GetDeleteTrackBlockReason` lets
    the UI skip its confirmation) and `MoveTrack(±1)` (`SetTrackOrderCommand`: only `Track.Order` changes — swapped with
    the neighbour of the same kind, equal orders numbered anew; refused for a locked track or past a locked
    neighbour). `Track.Order` stays the only layer order: the playback snapshot (Preview and export) and the timeline
    rows (video by descending order, equal orders by list place as the snapshot draws them) follow it.
  - Media removal: `RemoveMedia` (with `CountClipsUsing`, `GetRemoveMediaBlockReason`) — the clips of every track that
    use the asset through an `EditPlan` (their dissolves by `ReconcileTransitions`), then `RemoveMediaAssetCommand` (the
    same asset object back at its index on Undo), one `CompositeCommand`; refused when a clip of it is on a locked
    track; the file on disk is never touched. The thumbnail / waveform coordinators keep results per asset id, so
    Undo shows them again without making them anew; a running analysis completes into the removed asset.
  - Ripple delete and close gap: `RippleDeleteClips` (per track, every clip after a removed one moves left by the
    removed frames before it; other tracks, the playhead and markers stay) and `CloseGap(track, at)` /
    `CloseGapBefore(clip)` (one existing empty span). The move's per-clip timing rule is shared: `PlanShift` /
    `ShiftedState` (frame count, speed and source range go along). Dissolves: a removed clip's goes, the others keep
    their clips and length, none is created (D027 §2).
  - Copy / paste / duplicate: `CopyClips` → `TimelineClipboard` (detached `CloneClip` copies, their track ids, the frame
    rate), `PasteClips(clipboard, at)` and `DuplicateClips` through `PasteInto` (track, lock, media and rate checks, new
    ids, `ShiftedState`, `Insert`, `Validate`) — rejected whole on any problem; no dissolve copied. The clipboard is
    `TimelineViewModel.Clipboard`, emptied when another project becomes current.
  - Markers: `AddMarker` (frame grid, one per frame), `RemoveMarkerAt`, `NextMarker` / `PreviousMarker` over the
    persisted `Sequence.Markers` (`AddMarkerCommand` keeps them sorted, `RemoveMarkerCommand`); markers are snap
    targets; no edit moves them.
  - UI: ▲ / ▼ / ✕ in each track header (84 px column), ✕ on the selected Media Browser row, Ripple Delete / Close Gap /
    Paste / Duplicate in the timeline header (Copy by Ctrl+C only; Ctrl+C / Ctrl+V / Ctrl+D in `ShortcutRouter`), the
    marker block ◀ ◆+ ◆− ▶ left of the ruler and the markers drawn on it; every command that changes the project is off
    during an export (`EditingLock`).
- Track state (Phase 15 Step 15.3, D030 §4): `SetTrackMuted` / `SetTrackHidden` / `SetTrackLocked` — one
  `SetTrackStateCommand` each (one flag, its old value back on Undo), refused only for a missing track and for hiding an
  audio track; mute / hide are allowed on a locked track. The flags are `Track.IsMuted` / `IsHidden` / `IsLocked` of
  `project.json` v3; `PlaybackSnapshotBuilder` already reads them (hidden: no layer, no dissolve zones, the sound kept;
  muted: no audio spans), so the Preview and the export follow, and `Sequence.Duration` ignores them. The lock is checked
  where an edit is planned (`CheckEditable` and the track / media checks), not by Undo / Redo. UI: M / 👁 / 🔒 next to
  the track name in the header (audio: M / 🔒), coloured when on; a locked lane tinted, a hidden lane's clips dimmed;
  off during an export.
- Trim to the playhead (Phase 15 Step 15.4, D030 §5): `TrimToPlayhead(clipIds, edge, playhead, ripple)` — the selected
  clips with the playhead's frame strictly inside, one `EditPlan` / undo step. Each clip's timing is the edge trim's
  rule (`TrimmedState`, shared with `PlanTrim`); the per-clip limit keeps every dissolve (the zone fit of
  `DissolveParts`; a plain trim leaves a cut edge alone). Ripple: the clip back at its start (`ShiftedState` over the
  planned state), the later clips of its track moved by `PlanShift`; other tracks and markers stay.
  `TimelineEditResult.Playhead` tells the view where the playhead goes after a ripple of the start. Keys Q / W /
  Shift+Q / Shift+W in `ShortcutRouter`; off during an export.
- Ripple trim by dragging (Phase 15 Step 15.5, D030 §6): one planner, `PlanRippleTrim`, for Shift+Q / Shift+W and the
  Shift + edge drag — `PreviewRippleTrim` (planned clip timings, nothing applied) on every pointer move,
  `RippleTrimClip` (one undo step) on release; inward and outward, the source and the dissolves limiting it.
  `TrimmedState` / `PlanTrimAtSpeed` take a clip state and a neighbour list (none for a ripple). The press's modifiers
  are read by `TimelineGestureModifiers` (Ctrl toggle, Shift ripple); Esc / a lost capture rebuild the layout from the
  model. The ordinary drag is unchanged.
- Slip (Phase 15 Step 15.6, D030 §7): `SlipClip` / `PreviewSlip` over `PlanSlipOf` — video and audio clips; `SourceIn`
  and `SourceOut` moved together by D022's start-trim amount (`SlippedState`), the timing untouched; the allowed range
  from the source and the dissolve handles (`DissolveHandles`), clamped with a note; one undo step. The view starts it on
  an Alt press on a clip's body (`TimelineGestureModifiers.IsSlip`, `BeginSlip`), shows the planned Source In / Out on
  the clip (`TimelineClipViewModel.SlipText`) and commits on release.
- Selection, snapping and making room (Phase 22, D037): the placement edits (`MoveClips`, `AddClip` at a position,
  `PasteClips` / `DuplicateClips`, `AddTextClip`) plan their clips, then `MakeRoom` (`TimelineEditService.MakeRoom.cs`)
  pushes the clips they overlap from their start on, on the same track, by the overlap (a gap absorbs it); a placed clip
  starting inside another one, a push into a placed clip, a pushed partner without room or a dissolve of an unmoved clip
  the push would open refuses the edit; the partners follow by `PlanPartnerShifts`. `PreviewMove` returns every clip a
  move changes for the drag preview. `Snap(…, accept)` / `SnapEngine.FindAll` skip a target that would make an overlap;
  `AddedClipDuration` sizes a drop's snap. The view-model's `TimelineViewModel.Selection.cs` holds Select All, Escape,
  the marquee, the nudges and the auto-scroll rule; the view draws the marquee and runs the auto-scroll timer.
- In / Out range (Phase 15 Step 15.7, D030 §8): session state in `InOutRangeService` (UI.Services, one instance for the
  timeline, the Preview and the export; rules in Core `InOutRange`), never in the project. Loop with a range:
  `IPlaybackService.SetPlaybackRange` (Play outside starts at In, the end of playing is Out, the `AudioMixer` silent from
  Out). Range export: `ExportRange` on the `ExportJob`, `ExportOutput.FirstFrame` / `FirstSample` offset the frame and
  audio sources (the same pipeline), `ExportPreflight.Check(…, range)` checks the range's media only.
- Insert / Overwrite (Phase 16 Step 16.3, D031 SQ6–SQ9): `InsertClip` / `OverwriteClip(asset, sourceIn, sourceOut, at,
  track)` in `TimelineEditService.Insert.cs` (a `partial` file), one `EditPlan` built only from the existing rules — the
  per-clip split `PlanSplitClip` (extracted from `Split`, taking the planned state), the trim rule `TrimmedState`, the move
  rule `ShiftedState`, the first video's rate lock `PlanFirstVideoRate` (extracted from `AddClip`) — then `Validate` /
  `Commit`. Insert ripples the target track only; Overwrite removes / trims / splits on it; a dissolve whose cut is gone
  is reconciled away, an edit point inside a zone is refused. `GetSourceGrid(asset)` is the source's frame grid (SQ12),
  shared by the Source viewer and the placement.
- Source viewer (Phase 16 Steps 16.4–16.6, D031 SQ1–SQ5, SQ8, SQ10, SQ14, SQ16): `SourceViewerService` (UI.Services,
  session state: the open asset, its grid, the last position, a source In / Out per asset with `InOutRange`'s rules;
  closed on another project or when the asset leaves the project / goes missing). The Source mode lives in
  `PreviewViewModel.Source.cs`; Insert / Overwrite commands in `TimelineViewModel.Source.cs` (target: the track of the
  latest selected clip of the source's kind, else V1 / A1); `ShortcutRouter` maps the transport and I / O keys to the
  source while it is shown, `,` / `.` to Insert / Overwrite in both modes.
- Links and the sound of a video (Phase 17, D032): `MediaBackedClip.LinkId` joins one `VideoClip` and one `AudioClip`
  (Core `LinkRules`, checked by `TimelineValidator.ValidateSequence` and on load); `VideoClip.IsAudioDetached` marks a video
  clip whose sound was unlinked into an `AudioClip` of the same file (an `AudioClip` may hold a video file's sound).
  `UnlinkAudio` / `LinkClips` / `UnlinkClips` in `TimelineEditService.Links.cs` change the link state through
  `EditPlan.SetLink` (`SetClipLinkCommand`); `EditPlan.ReconcileLinks` (in `Validate`, and Remove Media; `DeleteTrack` in
  its own command) clears a link left without its other clip, refused on a locked track. Linked editing
  (`TimelineEditService.Linked.cs`) adds no rule: the partner is planned by the rule the edit applies — `PlanPartnerShifts`
  in `Validate` gives every clip the plan moves its partner (move rule), the trim (clamped as one; `alone` for Alt + edge),
  ripple trim (`RippleTrimmedState`), split (`LinkSplitParts`), speed, slip, delete, Insert / Overwrite (the same rule on
  the partner alone) and copy / paste take the partner explicitly; a locked partner refuses the whole edit. Transitions:
  `TransitionRules.TypeFor` — a dissolve on a video track, a crossfade on an audio track, the same zone / handle /
  reconciliation rules (`DissolveHandles` for audio clips too). Sound-only Insert / Overwrite: `soundOnly` on
  `InsertClip` / `OverwriteClip`, the Source viewer's "Sound only" (`SourceViewerService.SoundOnly`, session state). UI:
  `TimelineViewModel.Links.cs` (Unlink / Unlink Audio, Link), the linked selection (`SelectionGroup`), Alt + edge
  (`TimelineGestureModifiers.IsTrimAlone`), the "🔗" mark (`TimelineClipViewModel.Label`).
- Import (Phase 12 Step 12.8, D027 §7): `MediaImportWorkflow` keeps the project the import started in and adds nothing
  (and queues no analysis) when another project is current after the picker, the status yield or the file check.
- UI: `TimelineViewModel` projects the `Sequence` (clip view models reused by Id),
  owns view state (zoom, playhead, selection, drag previews using the service's
  dry-run `CanMoveClips` / `PreviewTrim`) and never mutates the model directly.
  `TimelineView` code-behind only converts pointer/wheel/drag-drop events to
  content coordinates. Pixel ↔ time math: `TimelineCoordinateMapper`; all times sent
  to the domain are snapped to the frame grid first.
- Cross-panel wiring (selection → Inspector, Add to Timeline, playhead ↔ Preview/playback)
  lives in `MainWindowViewModel`. Keyboard shortcuts: one table in `UI/Common/ShortcutRouter` (key with exact
  modifiers → an existing command; D024 Step 9.6), called from `MainWindow.OnKeyDown` (bubbling, only keys no
  focused control consumed); nothing fires while a `TextBox` (also inside a `NumericUpDown`) has focus; a known
  shortcut whose command can't run (e.g. during an export) is consumed and does nothing. Loop (session state) is the
  Preview's: a playback update that reached the end is followed by Play (D011: from 0).
- Threading: the project model is mutated on the UI thread only.

## Playback (Phase 5)

- Which source frame a timeline frame shows: `Core/Playback/SourceFrameSelector`
  (pure, exact Int128; DECISIONS D009). Decoded frames carry `SourceTimestamp`
  (`Pts` + `TimeBase`); source time is measured from `MediaMetadata.StartTime`.
- Decoding: `IVideoDecoder` / `IVideoFrameStream` / `DecodedFrame` (Core/Playback,
  backend-neutral) implemented by `FfmpegVideoDecoder` (Video). ffmpeg is found by
  `IFfmpegLocator` / `FfmpegLocator` (`Ffmpeg:FfmpegPath`, then PATH). The decoder seeks a
  bounded preroll before the first sample point and retries with a larger preroll until the
  first frame is at or before it; `showinfo` PTS parsing stays internal to Video.
- Playback core (D011): `PlaybackSnapshotBuilder` (UI thread) → immutable `PlaybackSnapshot`
  → `IPlaybackService` / `PlaybackService` (Timeline/Playback). `PlaybackClock` = anchor +
  elapsed of an `IReferenceClock`: the audio device's played-samples clock (`WasapiAudioOutput.Clock`) is the
  master while audio plays, `StopwatchReferenceClock` the fallback (D013). `VideoPipeline` keeps a
  `SpanReader` for the visible clip plus the next one within the prefetch window (since Phase 7:
  one per visible layer, D019); each reader
  decodes in the background into a bounded buffer and returns a frame only when certain.
  The UI polls `Update()` each tick; nothing is pushed to the UI thread.
- UI (D011, D020): `PreviewView`'s `DispatcherTimer` → `PreviewViewModel.Tick()` → `Update()`;
  the layers go to `CompositionView` (UI/Rendering), which draws a `PreviewDrawPlan` — the shared Core
  `CompositionDrawPlan` (canvas → control viewport, per-layer transform/opacity/crop, text) plus placeholders —
  with `CompositionPainter` (`DrawingContext`, also used by the export), one pair of straight-alpha
  `WriteableBitmap`s per layer. Playhead ↔ playback wiring lives in
  `MainWindowViewModel`: `TimelineViewModel.SeekRequested` (user moves only) → `SeekAsync`;
  `PreviewViewModel.PlaybackPositionChanged` → `TimelineViewModel.ShowPlaybackPosition` (no
  seek). Snapshots are rebuilt by `PreviewViewModel` on project/timeline/media events; after a timeline change that
  makes the sequence longer while playback is paused at its end, it seeks to the timeline playhead (PR #16: a playhead
  parked past the end is shown there, or clamped to the new end). The "Playing without sound: no
  audio output is available." status is about the audio output only (never a muted clip or track); since Phase 15 Step
  15.7 (D030 Q15) `PreviewViewModel` sets "Ready." again when sound is available while playing, if that message is still
  shown, and re-arms the report for a later loss. Phase 16 (D031 SQ2): the same `PlaybackService` also plays the Source
  mode — `PlaybackSnapshotBuilder.BuildSource` builds one asset's snapshot with `Build` from a transient one-clip
  project; while Source is shown, playback positions go to `SourceViewerService` (never `PlaybackPositionChanged`),
  timeline seeks and timeline changes do not reach playback, and Timeline mode rebuilds the timeline snapshot and seeks
  to the playhead on the way back; one snapshot version counter for both modes.
- Audio (D013): `PlaybackSnapshot.AudioSpans` → `AudioPipeline` (UI thread; look-ahead window,
  reader reuse on snapshot updates) → `AudioSpanReader` per clip (placement: Core `AudioPlacement`, shared with the export) (background ffmpeg decode into
  a bounded ring buffer, aligned by the stream's real first sample) → `AudioMixer`
  (`IAudioSampleSource`, device thread, never blocks) → `IAudioOutput` = `WasapiAudioOutput`
  (Audio project, NAudio). The output's played-frames clock is the playback master while it
  runs; Stopwatch otherwise. Core holds only backend-neutral contracts (`AudioContracts.cs`,
  `AudioTiming`). Phase 17 (D032 R9, R10): a video clip with `IsAudioDetached` adds no `AudioSpan`; an audio clip with a
  crossfade carries `CrossfadeIn` / `CrossfadeOut` zones, plays `[PlayStart, PlayEnd)` (`AudioPlacement.Of(span)` over
  that range with the source offset of its own start) and is weighted by the crossfade ramps in `AudioFadeEnvelope` —
  the same for `AudioPipeline` (window and reader key by the played range), the readers, `ExportAudioSource` and
  `ExportPreflight`.
- Volume/mute (Phase 7, D013 refinement): muted clips stay as silent spans (`AudioSpan.IsMuted`,
  mixed at `EffectiveGain` 0). A snapshot that `DiffersOnlyInPresentation` (D018) from the current one keeps the
  video pipeline, seek generation, picture and every reader; only `AudioPipeline.UpdateMix`
  republishes the gains.

### MediaTime

MediaTime uses 100-nanosecond ticks.

This is a deliberate precision decision and should be preserved unless an explicit architectural decision changes it.

## Composition (Phase 7, D018)

- `Core/Composition`: `CompositionMath.Layout(canvas, sourceSize, VisualProperties)` → `LayerGeometry`
  (source rect in pixels and normalized, fit, `Affine2D` crop-local → canvas, centre, opacity, bounds,
  `CoversCanvas`), `CompositionMath.TextTransform`, `FrameSize` / `RectD` / `PointD` / `Affine2D`;
  exact coverage via an internal BigInteger rational. Order: crop → fit (contain) → scale → rotation
  (clockwise, around the centre) → position (centre offset from the canvas centre, canvas px, Y down)
  → opacity. Canvas = project `FrameWidth × FrameHeight` — a user setting since Phase 13 (D028; changed through
  `ITimelineEditService.SetCanvasSize`, a presentation-only change for playback).
- `PlaybackSnapshot.LayersAt(time)` → `CompositionLayer`s bottom to top (`PictureLayer` with
  `PictureSpan` + geometry, `TextLayer` with renderer-neutral `TextProperties` + transform); culls below
  an opaque video that provably covers the canvas.
- Playback of layers (D019): `VideoPipeline` decodes every layer `LayersAt` returns (readers keyed by
  clip, prefetch at the next edge, `UpdatePresentation` for presentation-only snapshots — no new seek
  generation, newly uncovered layers Pending); `PlaybackFrame.Layers` = `LayerPicture`s bottom to top
  (Frame/Text/Pending/Offline/Unsupported/DecodeError, per-layer late flag, placeholder area);
  the Preview renders the layers (D020). `IsBuffering` holds from a seek until the topmost picture
  layer is settled (its current frame or a placeholder; black when there is none). The former
  single-picture view `PlaybackFrame.Picture` / `IsPictureCurrent` was removed in Step 9.8 (D024);
  the playback tests read the layers.
- Orientation (D019): metadata keeps the coded `Width/Height` and adds `DisplayRotation` /
  `DisplayWidth/Height` (what the decoder delivers with `-autorotate`); composition uses the display size.
- Export (D023): renders the same snapshot, layers and geometry offline — no second implementation of
  these rules and no ffmpeg filtergraph; text is rasterized like the Preview (a missing font falls back
  the same way and is a preflight warning); clip speed follows D022 (exact mapping, pitch kept).

## Media pipeline

Import → analysis flow:
`MediaImportWorkflow` (UI) → `IMediaImportService` (Media) →
`IProjectService.AddMediaAssets` (Project) → `MediaAnalysisCoordinator` (UI,
background) → `IMediaAnalysisService` (Video, ffprobe) → metadata written onto
the same `MediaAsset` → `IProjectService.MediaAssetsChanged`.

Metadata comes from ffprobe via `IMediaAnalysisService`;
`IFfprobeLocator` resolves it from `Ffmpeg:FfprobePath` or PATH, `IFfmpegLocator` does the
same for ffmpeg (playback decoding). A configured path is absolute or relative to the application folder
(`AppContext.BaseDirectory`, never the current directory — D046 §1.2, Phase 30) and is used when the file exists; otherwise
the plain name on PATH. Both resolve once per app run; a PATH tool must answer `-version` within
`ExecutableLocator.DefaultProbeTimeout` (5 s) or counts as not found for the run (tests whose subject is not that limit
use a longer one through an internal seam, D029 Step 14.4). After Open only media without saved metadata that is
present on disk is analysed (`MediaAnalysisCoordinator.QueueWhereNeeded`); missing files are
never probed. Thumbnails use `IThumbnailService`, waveforms `IWaveformService` (below); the export is
`IExportService` (D023).

## HDR → SDR (Phase 18, D033)

One rule for every picture consumer (the Preview, the Source viewer, the thumbnails, the export), so they stay alike.
- Core.Color: `HdrToSdr` — the rule S1 of D033 §3 (Revision R1, rule version 2) in double precision: scene light (HLG
  inverse OETF, no OOTF; PQ EOTF ÷ 1000 and the inverse BT.2100 OOTF on luminance), BT.2020 → BT.709, ACES RGC, exposure
  k, mobius j 0.375 on max RGB with the peak k · P, the BT.709 OETF; `HdrColor` — which assets take the
  HDR path (HLG / PQ, BT.2020, BT.2020 NCL, ≥ 10 bit; never from missing metadata), the PQ peak, the Inspector text;
  `HdrLut` — the 65³ `.cube` of the rule (`DOMAIN_MAX 1.1`), deterministic, named by rule version and key.
- Metadata: ffprobe's colour properties and HDR side data on `MediaMetadata` (optional `MediaMetadataDto` properties,
  `project.json` v4); video metadata without a pixel format (saved before Phase 18) is probed again in the background by
  `MediaAnalysisCoordinator` (not dirty; `MediaAsset.IsMetadataRefreshing` meanwhile — the export preflight waits).
- Decoding: the asset's `HdrConversion` travels in `PlaybackAsset.Hdr` / `VideoDecodeRequest.Hdr`;
  `FfmpegVideoDecoder` builds the HDR graph (scale with even sizes → `zscale` Y'CbCr → R'G'B' float only → `lut3d`
  tetrahedral → BGRA) from the LUT of `IHdrLutStore` (`HdrLutStore`, `%LOCALAPPDATA%\BoulderVideoEditor\cache\color-luts`,
  one file per key, verified per session); without it the open fails — never a silent SDR decode. Requests without
  `Hdr` take the SDR graph, unchanged since Phase 17. A colour change rebuilds the Preview (`AssetState.Hdr`) and
  remakes the thumbnail (`ThumbnailCoordinator`).
- Export preflight: `HdrNotConverted` warns about an HDR file in an unsupported combination (D033 OQ1).
- Accuracy (D033 §5, §8): the 65³ LUT is exact to the rule where it is smooth; its error sits at the rule's kinks (the
  max(R, G, B) ridge, the clamps) — on the product owner's HLG footage ≤ 3.8 codes, ΔE76 ≤ 1.65, measured on 39 frames
  (three per clip of 13 clips), not every frame; ΔE76 < 2.3 is a bench threshold, not a guarantee of invisibility. PQ is
  not verified on real PQ footage.

## AI hold markup (Phase 19, D034)

The product's main AI function: the route's holds outlined on a video clip, one colour for the route.
- Model: SAM 2.1 Large as ONNX (`sam2.1-large-v1`), placed by hand in `%LOCALAPPDATA%\BoulderVideoEditor\models\sam2.1-large\`
  (`AppPaths.ModelsFolder`), never downloaded or replaced; `docs/AI_MODEL.md` (files, checksums, licences, the export
  recipe). Missing or mismatching files disable only the markup.
- Core: `HoldMarkup` / `Hold` (normalized outer contour, `SurfaceLab` / `WallLab` OKLab samples, `SourceTime`) on
  `VideoClip`; `RouteColor` (palette of 12 saturated + white + black; Auto = the maximin over the saturated colours when it reaches T,
  else white / black, else the maximin over all with the keyline; from the stored samples; keyline threshold T = 0.16);
  `IHoldSegmentationService` / `IHoldFrame` (three masks per prompt); `Holds/` — `HoldCandidateRules` (masks up to 2 %
  of the frame offered, 2–20 % only with score ≥ 0.9, larger hidden; best score first), `MaskContour` (largest component, Moore outer contour, Douglas–Peucker),
  `HoldColorSampler` (eroded surface, wall ring without the other holds, trimmed medians).
- Timeline: `AddHold` / `RemoveHold` / `SetHoldStyle` — one `SetHoldMarkupCommand` each (style changes merge); the
  colour is recomputed only when the set of holds changes, never from a frame; Split / Duplicate / Paste copy the markup.
- Rendering: the snapshot's `PictureSpan.Outline` → `CompositionDrawPlan.OutlineDraw` (layer-local, clipped to the crop,
  the layer's opacity, stroke `StrokeWidth1080 × short side / 1080`, keyline 25 / 50 / 25) → `CompositionPainter` — the
  same path for the Preview (1 px minimum) and the export. Without hold tracking a contour keeps its normalized place on
  every frame of the clip.
- Hold tracking — camera motion compensation (R2 → E; merged in PR #31, completed by DECISIONS.md D052 — K1–K3, D4
  and the accuracy bound of 3 px at 1920 approved 2026-11-08; research and decisions: `docs/PHASE_HOLD_TRACKING.md` §19). Occlusion
  is not part of it (R-7, a separate future stage).
  - Core `Motion/`: `WallTransform` (3 × 3 projective transform of normalized source coordinates); `CameraMotionTrack`
    (samples by **source time** in ticks: reference frame → frame transform + reliability; `At` blends two reliable
    samples ≤ 0.25 s apart, `Hidden` next to an unreliable sample or across a longer gap, `NoData` outside the range;
    `Map(markedAt, frameTime) = T(frame) · T(marked)⁻¹`, so each hold is carried from its own `SourceTime`);
    `CameraMotionEstimator` (Shi–Tomasi corners of the reference frame, pyramidal Lucas–Kanade **from the reference frame**
    with the previous estimate as the start — no drift accumulates along the clip — the reference window sampled through
    the guess's local Jacobian, or, when the track is lost, from a coarse shift and then a coarse zoom-and-shift search;
    RANSAC similarity and homography — the climber is an outlier; the clip's model is the similarity when its error on the
    wall points stays ≤ 3 px median / ≤ 6 px p95 (1920-px scale) on every frame, otherwise the homography; an estimate is
    made (`Estimate`) and then committed (`Commit`), with its diagnostics — inliers, residuals, the coverage of the textured
    grid cells, the wall's speed); `CameraMotionReliability` (E-2: ≥ 30 consistent points, ≥ 30 % of the tracked ones,
    the model's median residual ≤ the approved bound `ErrorBound1920` = 3 px and p95 ≤ 6 px, coverage ≥ 0.75, speed
    ≤ 2000 px/s — all at 1920, scaled by analysis width / 1920); `CameraMotionSampler` (E-1: a frame every 0.1 s; the frames in between analysed too when the wall moved
    more than 2 px (1920) or the track was lost there (a long lost stretch is searched frame by frame only where it began) —
    so a short jolt never puts a blended contour off its hold;
    `AnalysisVersion` names the whole analysis for the cache); `CameraMotionMath`; `CameraMotionRange` (the clip's contour
    window: the D036 animation's span or the clip's source range, widened to the holds' marking times; the reference = the
    first hold's `SourceTime`; the window may begin before it). Pure C#, no new dependency.
  - Data flow: derived from the video — never in `project.json`, never an Undo step.
    `UI/Services/CameraMotionCoordinator` (singleton) analyses every video clip with holds that follows the camera, in the
    background (software decode at 960 px with the D033 HDR rule, through `CameraMotionSampler`, one analysis at a time),
    kept in memory by the file (path, size, last write time), range and reference, and between sessions in
    `ICameraMotionCache` (D4; `Media/Caching/CameraMotionCacheStore`, `%LOCALAPPDATA%\BoulderVideoEditor\cache\camera-motion`, keyed
    by the video's content fingerprint, the request and `AnalysisVersion`; checksummed, atomic, ≤ 512 MB LRU; a damaged or
    stale entry is analysed again) → `PlaybackSnapshotBuilder.Build(project, version, motion)` puts the track on
    `HoldOutline.Motion` → `CompositionDrawPlan.Outline(…, frameTimestamp)` maps each contour by the **shown frame's own
    PTS** (`LayerOperations` for the export, `PreviewDrawPlan` for the Preview), leaves a contour out where the motion is
    `Hidden` and draws it as marked where there is `NoData`. Pixel parity with a track: `ExportHoldTrackingEndToEndTests`.
  - States (K2): `CameraMotionStatus` — analysing, tracked, partly unreliable, unreliable (≥ 50 % hidden), failed, off.
    The export takes the Preview's tracks and the states through `ExportPreflightEnvironment.CameraMotion`
    (`ExportCameraMotion`: tracks, pending, failed, unreliable): a clip still analysed is `HoldTrackingPending` (blocking);
    a failed one `HoldTrackingFailed` and an unreliable one `HoldTrackingUnreliable` — warnings, the user cancels or goes on
    (a failed clip then exports its contours as marked, said so). The Preview names the problem of the outlines shown now
    (`PreviewViewModel.TrackingNotice`: failed, unreliable, hidden on this frame, analysing).
  - Inspector ("Holds", `HoldMarkupViewModel.Tracking.cs`): the state (a problem in the warning colour) and the manual
    correction: "Follow the camera" — `HoldMarkup.FollowsCamera` (K3: saved, `project.json` v14 written only when off; one
    Undo step through `ITimelineEditService.SetHoldFollowsCamera`; split / duplicate keep it) — off drops the clip's track
    from the Preview and the export alike and nothing waits for it; "Retry" analyses a failed clip again (no edit).
  - Not yet: a correction by key frames (K1, deferred), occlusion (R-7).
- UI: `HoldMarkupViewModel` (the Inspector's "Holds" section and the markup mode), `HoldMarkupFrameSource` (the Preview's
  frame under the playhead at full display size through `IVideoDecoder`, the D033 HDR rule), `HoldMarkupOverlay` over
  the Preview's `CompositionView` (clicks mapped through the viewport and `LayerGeometry`, the candidate, the selected
  hold, the loupe); the mode's keys (Enter, Esc, Delete, Tab) come first in `ShortcutRouter`.
- Contour correction (Phase 20, D035): `Core/Holds/ContourEditing` (pure geometry — the handles of a contour: every
  vertex up to 32, else a Douglas–Peucker display subset, thinned to the overlay's 14-screen-pixel spacing; a drag with a falloff over the hidden vertices, insert, removal,
  at least three; no new self-crossing) → `ITimelineEditService.ReplaceHoldContour` (the same hold, its samples and the
  colour kept; `SetHoldMarkupCommand` with `HoldMarkupFields.Contour`, never merged) ← `HoldMarkupViewModel` (one step per
  gesture, the export lock) ← `HoldMarkupOverlay` (handles and edge hit-testing in view pixels, the drag; the handles are
  drawn only in the overlay, never in the composition or the export). No format change (v5).
- Outline animation (Phase 21, D036): `HoldMarkup.Animation` (`HoldAnimation`, null = off; the start a source time, the
  durations timeline time) → `Core/Playback/HoldAnimationRule` / `HoldSchedule` (timeline frames, the D025 ramps; built
  into `HoldOutline.Schedule` with the clip's timing) → `PlaybackSnapshot.LayersAt` sets `PictureLayer.OutlineOpacities`
  → `CompositionDrawPlan.Outline` (`OutlineDraw.PolygonOpacities`, hidden contours left out) → `CompositionPainter` (one
  opacity-mask layer per opacity group, the combined hold × layer opacity) — the same path for the Preview and the export.
  `ITimelineEditService.SetHoldAnimation` (`HoldMarkupFields.Animation*`, one setting merges); the Inspector's "Animation"
  block in `HoldMarkupViewModel`; the markup overlay outlines every contour dashed while the route is animated. Format v6.

## Follow and Occlusion — the people in the video (Phase 42, D061)

```
IVideoDecoder (1024 px, hardware decoding) ─► PeopleAnalyzer (Core/People)
   pass 1 every 0.1 s:  IPeopleVision.Detect (RF-DETR-M + RTMPose-m + appearance) ─► PersonTracker ─► PersonTracks
   pass 2 every 1/15 s: IPeopleVision.CreateSegmenter (SAM 2.1 tiny video, one memory per person) ─► PersonMaskTrack
        └─ PeopleAnalysisCoordinator (UI: one analysis at a time, progress, cancel / retry, IPeopleAnalysisCache)
              └─ PeopleAnalyses (by asset) ─► PlaybackSnapshotBuilder ─► PictureSpan.Follow (FollowResolution → FollowPath)
                                                                         PictureSpan.PeopleMasks (clips hiding their outlines)
                    └─ CompositionDrawPlan by the shown frame's PTS: GeometryAt (frame, outline, blurred background move together)
                                                                     OutlineDraw.Occlusion (the frame's union mask)
                          └─ CompositionPainter: OutlineOcclusion.Groups (pieces of a mask cell, visibility × D036 opacity)
                                └─ Preview (CompositionView) = export (AvaloniaCompositionRasterizer, D059's parallel rasterizers)
```

- **Space**: every analysis is in normalized coordinates of the display-oriented source frame and source time — the hold
  contours' space; crop, scale, canvas, Split, Trim, Slip and Speed never invalidate it. One analysis per video file over the
  whole file.
- **Core/People** (pure, no ML dependency): `PersonDetection` / `NormalizedBox`, `PersonAppearance` (colour histogram),
  `PersonTracker` (ByteTrack-like, appearance veto), `PersonTracks`, `FollowTarget` (the picked or only person, extended across
  losses, no silent switch), `FollowCamera` / `FollowPath` (losses filled, the anchor at the canvas centre, clamped to cover,
  non-causal Gaussian), `FollowResolution` (the one computation of the snapshot, the preflight and the Inspector),
  `PersonMaskTrack` / `MaskCodec` / `OcclusionMask` (separate per-person masks, deflated, blended between analysed frames),
  `OutlineOcclusion` (the visibility of the outline's pieces), `PeopleAnalyzer` (the two passes), `PeopleAnalyses`.
- **Interfaces**: `IPeopleVision` / `IPersonSegmenter` (Vision), `IPeopleAnalysisCache` (Media: `PeopleAnalysisCacheStore`,
  `%LOCALAPPDATA%\BoulderVideoEditor\cache\people`, the camera-motion cache's rules, LRU 2 GB).
- **Project** (v20; v23 — D061 amendment 1): `VideoClip.Follow` (`FollowSettings`: independent `FollowPart`s — `From` /
  `To` in source time, each its own picked person and its offset, the person's place in the frame — and the smoothness) and `VideoClip.HidesOutlinesBehindPeople`;
  `ITimelineEditService.SetClipFollow` (with Occlusion in the same undo step when Follow switches it on) /
  `SetClipHidesOutlinesBehindPeople`; `FollowResolution` part by part, `FollowCamera.Combine` (glides, hand-overs between
  touching parts); the parts' strips on the timeline (`TimelineViewModel.FollowStrip`).
- **Analysis in chunks** (D061 amendment 1): `PeopleAnalysisNeeds` (the followed parts' and the outlines' spans),
  `PeopleAnalyzer.DetectRangeAsync` / `SegmentRangeAsync` (from a source time, a callback per 2 s chunk),
  `PersonTracks.Merge` / `PersonMaskTrack.Merge`; `PeopleAnalysisCoordinator` caches and publishes chunk by chunk, the
  followed parts first; `IPersonSegmenter.Prepare` (the frame's preprocessing on another thread, ahead of the model).
- **Preview** (D061 amendment 1 §12): a click on a picture turns the Move tool on (`PreviewTransformViewModel.ActivateFor`),
  Ctrl + the wheel scales (`WheelScale`); on a followed part the frame is where Follow puts it (`FollowAt`) and a drag moves
  the part's offset (`TransformGestureKind.FollowOffset`, `SetClipFollow` with the gesture — one undo step).
- **Export**: `ExportPreflightEnvironment.People` (`ExportPeople`): the Preview's analyses; `PeopleAnalysisPending` blocks,
  `FollowUnavailable` / `OcclusionUnavailable` warn.
- **UI**: the Inspector's «Слежение и люди» (`InspectorViewModel.People`), the Preview's notice, pick and masks
  (`PreviewViewModel.People`, `Rendering/PeopleOverlay`), wired in `MainWindowViewModel.WirePeople`.

## The attempt's events from the video (Phase 59, D078)

```
FitAreaEventWindows (Core/People: per FIT route area, T − 35 s … its laid-out end + 20 s)
   └─ AttemptEventsService (UI) ─► PeopleAnalysisCoordinator.EventSpans: tracks chunks after Follow / Occlusion, GPU only
         └─ PersonTracks (PersonDetection.Keypoints: RTMPose's 17 COCO points, analysis v3)
               └─ AttemptEvents.Find (Core/People, pure): climbers → lift-off candidates, falls
                     └─ IFitMarkEditService.RefineFitAreasFromVideo: «Попытка» lilac ← the fall (±8 s of the watch end − 3 s),
                        T ← a lift-off (±3 s, no orange); untouched areas only; one Undo step per video; once per session
TimelineViewModel.Strip: the orange's end sticks to AttemptEventsService.LiftOffsOn(clip) (setting on)
```

- **Settings** (`UserSettings`): `RefineFallFromVideo` (on), `SnapRouteStartToLiftOff` (off) — the settings window's «FIT-тренировки».
- **GPU only**: `IPeopleVision.PrepareDetector` before an events' run; on the processor the coordinator sets `EventsNeedGpu` and
  never fails the video's own analysis; the service says so once.
- **The manual «Боулдер»** (`TimelineEditService.AddTemplateClip`): over a video clip a route area of that clip
  (`NewRouteTemplate`, `PlaceRouteTemplate`); over none a free template (D056 §5).
- The rules' accuracy and their origin: `docs/ATTEMPT_EVENTS_RESEARCH.md` (the lab `C:\BoulderHighlightLab`).

## The moments on the timeline (Phase 63, D082)

```
«Моменты ▾ → Найти моменты» (TimelineViewModel.Highlights: the selected video clips, else all)
   └─ HighlightsCoordinator (UI: one file at a time, the toolbar's badge, cancel on another project, IHighlightAnalysisCache)
         └─ HighlightAnalyzer (Core/Highlights): IVideoDecoder (KeyframesOnly, 1024 px, HDR rule) → IPeopleVision.Detect per key frame
                                                 IAudioDecoder (48 kHz) → SoundActivity (0.25 s: RMS dB, flux ≤ 8 kHz)
               └─ HighlightFeatures (per second: people, tallest height, loudness, flux) → HighlightScoring (the project's analysed
                  files together: ranks, σ 2 s, 13-s windows, 1 / 2 per file) → HighlightMoment (source time, score, reasons)
ClipMoments.Of(project, moments): its file's moments mapped into its source range at its speed — in a gym session (a FIT
   training, D082 amendment 1) HighlightScoring.Climbing (someone climbs in the centre of the frame), else the best pieces → TimelineClipViewModel.HighlightSegments (amber strips along the clip's top)
MomentEdits: «Оставить только моменты» (Split right to left at the moments' edges, DeleteClips of the pieces outside — one
   EditAsOneStep), «Удалить клипы без моментов» (only clips looked at)
```

- **Derived, never stored:** not in `project.json`, never an Undo step themselves; the features are cached in
  `%LOCALAPPDATA%\BoulderVideoEditor\cache\highlights` (`HighlightAnalysisCacheStore`: the file's content fingerprint, the model, the
  analysis version; checksummed, atomic, LRU 64 MB) and kept in memory by the file for the session.
- **Key frames only** (`VideoDecodeRequest.KeyframesOnly` → ffmpeg `-skip_frame nokey`): about one a second on a phone; the whole analysis
  ≈ 2–2.4 min per hour of 4K on the RTX 4070 SUPER (measured on the owner's trips); GPU or CPU (the people model's own device).
- The research behind the constants: `docs/HIGHLIGHTS_CONCEPT.md`, the lab `C:\BoulderHighlightLab\universal`.

## Telemetry — FIT trainings: COROS, Garmin and others (Phase 35, D050, D049; Phase 43, D062)

- **Core `Telemetry/`**: `FitFile` (FIT reader), `FitWorkoutParser` → `ClimbingWorkout` (any maker's activity by the FIT
  standard, the maker as `FitVendor`; UTC samples, pauses, splits with their `ClimbRoute` — grade, status, falls, send —
  warnings; refusals as `TrainingFileException` + `TrainingFileError`; D062), `WorkoutTimeline.HeartRateAt` (the latest
  sample at most the workout's `HeartRateHold` old — 2 s, 20 s for a smart recording — inside the recording, outside the
  timer's pauses); a split's interval is `[start, start + elapsed)`
  (`WorkoutSegment.Interval`, the one boundary rule; the file's whole-second end only a check). `TrainingAlignment` is the
  only implementation of the mapping (D049 §6) — forward, inverse `SourceTimeOf`, `ZeroForSplit` / `ZeroForClimb` (the
  match to a climb's end less `ClimbEndLag` = 4.6 s, or to its start; D050 amendment of 2026-11-02), `ClimbsInSource` (the
  climbs a source range shows); `RecordingTimeTag` the one tag parser (D049 §3); `RecordingZeroEstimator` the one
  estimator of a file's zero (override / automatic / unknown with its reason; the tag and file-name hypotheses only as
  research values until Step 35.3's rule is approved). Pure, no I/O.
- **Media**: `TrainingImportService` (`ITrainingImportService`, Core) — size limit, I/O refusals, parsing off the UI
  thread.
- **UI**: «Тренировка COROS…» → `TrainingImportWorkflow`; texts in `TrainingText`. Until Step 35.4 the training lives
  only in `TrainingSessionService` (session state); from Step 35.4 in `Project.Training` (D049), the parsed workout being
  a runtime cache of the referenced FIT.
- **Time bases** (D049 §1): **W** watch time and **C** camera time (both UTC, different clocks), **L** the phone's local
  wall time (file names; never stored), **S** source time (D009). The only conversions: S → C by the recording zero of
  the media file, C → W by the training's `ClockCorrection` (W − C), L → C only as a hypothesis in Step 35.3's check, W →
  watch local for display. The system time zone is never used (`TimeZoneInfo.Local`, `DateTime.Now`,
  `DateTimeOffset.Now`, `DateTime.Today`, `ToLocalTime`, `.LocalDateTime` are forbidden there; a guard test).
- **Mapping** (D049 §6): timeline frame → `s(n)` (the clip's exact source-time rule) → `c = Z(M) + s` → `w = c +
  ClockCorrection` → heart rate. Per media file, so move, ripple, trim, split, slip, speed and duplicate never change what
  a picture maps to. `Z(M)` is a manual override (C), an automatic zero once Step 35.3's rule is approved, or unknown (no
  heart rate, nothing guessed). Z is set in the clip's Inspector by matching the playhead's frame to the end of climb N —
  the default, `Z = W_end − ClimbEndLag − ClockCorrection − s(n)` with `ClimbEndLag` = 4.6 s — or to its start,
  `Z = W_start − ClockCorrection − s(n)` (D050 amendments of 2026-11-01 and 2026-11-02); the lag enters only there, never
  the clock correction, a climb's interval or the readout. The training's `ClockCorrection` is a setting of the COROS
  training drop-down; the Inspector shows the mapping at the playhead read-only.
- **Persistence** (D049 §7; `project.json` v11, in `main` since PR #33): a FIT reference
  (paths, size, SHA-256, activity identity) and its clock correction; a per-video zero override; in the metadata the raw
  `creation_time` tag with its origin and a probe marker. The telemetry itself is never stored. The background probe of
  the recording time follows the Phase 7 / 18 refresh contract: at most once per asset per session, never dirty, no save
  prompt, no Undo step.
- **Heart-rate overlay** (Step 35.5; format v13): the template kind `TemplateKind.HeartRate` (`TemplateClip.Look`,
  `Corner`, `AccentHex`). `PlaybackSnapshotBuilder` binds every video span to the usable training once per snapshot
  (`PictureSpan.HeartRate` → `HeartRateBinding`: the parsed workout, the zero, the clock correction — presentation only);
  `PlaybackSnapshot.LayersAt` sets `TemplateLayer.HeartRate` from the picture right below the overlay (`PictureBelow`)
  through `TrainingAlignment.HeartRateAtSource` (the readout's rule; null — nothing drawn); `TemplateDraw.HeartRate` →
  `TemplatePainter.HeartRate`, the one painter of the Preview and the export. `ExportPreflight` warns
  `HeartRateUnavailable` (D049 §10). The Preview rebuilds its snapshot on `TrainingSessionService.Changed`.
- **The heart rate by the file's time** (D055, Step 35.6a; format v16): the overlay, every green route area and the
  Inspector's readout (`TrainingAlignment.ReadoutAt`) read `w = T_file + s + CC` — `T_file` the file's tag as the end of the recording, else its name
  (`FitRouteBinding.FileTimeOf`; tag and name disagreeing by more than 5 s: none) — and never `Z`; `Z` refines the route
  bounds only (and the FIT binding and marks, D051 / D054). Where the Mapping item above maps the heart rate through
  `Z(M)`, D055 prevails.

## Route areas from the FIT (D053, D054, D056)

*Merged 2026-11-09 (PRs #47, #48, #51–#54); `project.json` v15, v17, v18; D056 accepted by the product owner 2026-11-09.*

- **Several routes on a clip** (D053, v15): `VideoClip.Routes` (each `HoldMarkup.Id`), a route's green and lilac the
  «Боулдер» anchored to it (`TemplateClip.AnchorClipId` / `AnchorRouteId`); `RouteOverlays` addresses them. A FIT import
  makes a green per climb (`TemplateClip.FitClimb`); a FIT mark names a route (`FitMark.LinkedRouteId`).
- **Binding** (D054): `FitRouteBinding` — the time a video is bound by (`Z`, else the file's tag, else its name;
  approximate times for the binding only, `Z` stays unknown); `TimelineEditService.CreateRoutesFromFit` on the import and
  by «Распознать прохождения из FIT».
- **Re-layout and `T`** (D056, v17 / v18): `TemplateClip.FitLayout` (the laid-out bounds as source ticks and the status
  moment) — a new `Z` lays out again, in its own Undo step, the areas still at those bounds (`RelayoutFitAreas`);
  `TemplateClip.RouteStart` — the route's start `T`, set by «Разложить вступление и финал» and by the FIT areas
  (`RouteOverlays.RouteStartOf`: the stored `T`, else the end of the route's Duration animation).
- **Timeline**: every route area shows `T` as a blue mark on its **video clip** (`TimelineViewModel.RefreshRouteStartMarks`
  → `TimelineClipViewModel.RouteStartMarks`), derived from the areas on every refresh — no state of its own, so it comes and
  goes with its area, Undo / Redo and a reopened project included; editor only. The free «Боулдер» is drawn in the route
  area's green (`RouteAreaHex`). The D051 marks are not drawn on the clips (below).

## Phase 38 — UX Improvements (D057)

*Approved 2026-11-09; in progress — this section is completed block by block.* Global settings and UI state are per-user
files under `%LOCALAPPDATA%\BoulderVideoEditor\config\`, never in `project.json`; the only format change is v19 (a video
clip's background). The playhead may lie between the project's frames (D057 §3.14); clip edges and grid-bound edits stay
on the project grid (D006).

- **Block A.** Core `IUserSettingsService` / `UserSettings` (the heart-rate display offset, the hold proposals' default, the
  language and the FFmpeg overrides) and `IUiStateService` / `UiState` (the window, the panels, the Inspector's sections and
  scroll); in-memory versions for tests. Project `UserJsonFile<T>` — one JSON document `{ format, formatVersion, value }`,
  written whole through a temporary file, a damaged file set aside as `*.damaged`, a newer or unreadable one never
  overwritten; `UserSettingsService` (`settings.json`) and `UiStateService` (`ui-state.json`, a burst of changes written once
  a second later and on `Flush`). `ProjectSerializer.PeekNewerVersion` reads a file's top-level version before the full
  parse (FU-PF.1). `TimelineWheel` maps the wheel over the tracks (horizontal; Ctrl zoom; Shift vertical); the content
  `ScrollViewer` never hides its bars. `HoldMarkupViewModel` takes the proposals' default from the settings and writes the
  user's choice back.
- **Block B.** `UI/Controls/InspectorSection` — an `Expander` with a stable `SectionId`, a title and a summary shown while
  collapsed; its state is the Inspector's (`InspectorSectionStates` over `IUiStateService`, set by the app at start), the
  FIT marks and link one service section `fit`, collapsed by default. `InspectorViewModel.Shown` / `ScrollKey` and
  `InspectorScrollMemory` keep the scroll position per kind of item. `MainWindow` restores and saves the window
  (`WindowLayout`: only where a screen shows its title bar) and the panels' sizes; the layout is flushed on close.
- **Block C.** `ITimelineEditService.AddClips` — several files at the end of their tracks in one plan (one Undo step; one
  failure refuses all; only the first video fixes the rate); Core `MediaRecordingOrder` orders them by the file's own time
  (D054 / D055), the untimed after; the Media Browser's `ListBox` is multi-select (`SelectedItems`, Ctrl+A in the list —
  not in the markup mode). `TimelineViewModel.SelectRangeTo` / `ClipsInRange` and `TimelineGestureModifiers.IsRange`:
  Shift on a body selects a range, on an edge it stays the ripple trim. `TimelineView.ClipMenu` builds the clip's menu from
  the existing commands; the shell lends it the markup's and the Inspector's.
- **Block D.** `insertOnDrop` on `AddClip` / `MoveClips` / `CanMoveClips` / `PreviewMove`: a drop from the Media Browser
  on a clip starts at its end (`DropOnClipEnd`); a drag whose leading clip would start inside a clip that stays gets the
  delta to that clip's start (`DropDelta`); then D037 §3 (`MakeRoom`) unchanged; the nudge and Paste keep Q11. The drag
  previews it and names a refusal in the status bar. Core `FrameNavigation`: the navigation grid (the highest of the
  project's and the video clips' nominal rates), the active clip (topmost visible), `Step` by the source frame playback
  shows (D009's sample point, `Shown`). `PlaybackService` counts a paused pipeline between the project's frames on that grid
  (`GridFor`, `VideoPipeline.Rate`, `PlaybackFrame.Rate`) and plays on the project's grid; the Preview reports the
  playhead as a time. `TimelineViewModel.EditPlayhead` is the playhead rounded for every grid-bound edit; the playhead is
  snapped only when the project's rate changes. «Совместить кадр…» and the markup frame use the exact source frame.
- **Block E.** `PlaybackService.SeekAsync`, paused, while the current pipeline has no picture yet: the clock moves to the
  newest position at once, that seek waits (`_pendingSeek`), an older waiting one completes false (dropped, never queued);
  it starts on the next `Update` once the picture is there (or on the caller's context when that comes first; a lock guards
  the restarts); meanwhile the picture is the waiting pipeline's own start frame and `IsBuffering` stays true; any other
  restart (a snapshot, Play) supersedes it. Playback, its sound and the synchronisation are unchanged.
- **Block F.** «Настройки…» (`AppSettingsViewModel` / `AppSettingsView`, opened by `FitSettingsWorkflow` — the COROS menu's
  «Настройки FIT…» at its section «COROS / FIT»): the language and the FFmpeg paths (applied at the next start —
  `Program` and a `PostConfigure<FfmpegOptions>`), the hold proposals, the heart rate's display offset and the D051
  calibration. `HeartRateBinding.DisplayOffset` (from `PlaybackSnapshotBuilder.Build(…, heartRateDisplayOffset)`, the
  Preview's and the export's `ExportPreflightEnvironment.HeartRateDisplayOffset`) reads the sample at `w − offset`; the
  readout, the binding and the areas never use it. `VideoClip.Background` (`project.json` v19, `"background": "blur"`) →
  `PictureSpan.Background` (presentation only) → `CompositionDrawPlan.BlurredBackground`: a `FrameDraw` (`IsBackground`) of
  `BackgroundBlur`'s copy — the visible picture (its crop) enlarged to fill the canvas, centred, reduced, blurred moderately
  and slightly darkened (D057 §7.12; cached per frame and crop) — over
  the whole canvas under the picture, the export's plan and `PreviewDrawPlan` alike; both painters keep the background's
  bitmap apart from the clip's. `YouTubeTimestamps` (Core) is shown by the export dialog (`ExportDialogViewModel`,
  `IExportDialog`, D057 §7.9), which `ExportWorkflow` opens for the output file.
- Phase 39 (D058): `TimelineViewModel.Follow` turns the page with the playhead while playing (`SetPlaying`, `SuspendFollowing` from the view's wheel / scroll bar and the zoom / gesture / marquee entries; the user setting `TimelineFollowsPlayhead`) and applies the initial zoom (ten minutes) to a sequence still at `Sequence.DefaultZoomPixelsPerSecond`; the Inspector's `ClipGroupViewModel` edits five groups of properties over the selection through `ITimelineEditService.EditAsOneStep` (the commands gathered by `ExecuteTracked`, recorded as one `GroupEditCommand` by `IUndoRedoService.Record`); marker labels by `SetMarkerLabel`; `ScrubLabel` (Controls) drags a numeric field by its label.
- Scrubbing (D057 §3.13, §7.4): `PlaybackService` returns a finished picture once (`PlaybackFrame.IsInterimPicture`) before a
  waiting seek starts, and reaches a paused seek up to `MaxContinueAhead` (0.5 s) ahead by reading on with the running
  pipeline (`VideoPipeline.LastFrame`). `Video.Tests/ScrubBenchmarkTests` measures it on a real file (`AIVE_SCRUB_BENCH_FILE`).

## FIT route starts and the global start calibration (Phase 37, D051)

*Approved 2026-11-03; implemented and merged with PR #33 (`1640996`); `project.json` v12. Record: `docs/PHASE37.md`.*

- **Core `Telemetry/Calibration/`**: `StartCalibration` and `CalibrationSync` — the K3 estimate of `StartCorrection` — pure integer functions in ticks
  (window `N` = 100 by `positionChangedAt`, `MIN_N` = 20, bounds [−30 s, +90 s], Huber target by the `L` / `U` bisection,
  floor division), the key `TrainingActivity` + `ClimbIdentity` (moved out of `Research`), the records and their statuses;
  `Telemetry/FitMarks` (`FitMark`, `FitMarkPosition`, `DeclinedClimb`) and `Telemetry/FitMarkRules` — the proposals and
  the choice of the video and position (D051 §5.5.1), `EffectiveStart` and its watch time (D051 §4.5), the observations,
  the marks following an edit (`Follow`). `ClimbEndLag` never enters this path; `TrainingAlignment` stays the only mapping.
- **Project**: `FitCalibrationStore` — the second per-user file `%LOCALAPPDATA%\BoulderVideoEditor\config\fit-calibration.json`,
  on the pattern of `RecentProjectsStore` (lock, re-read, atomic write, `*.damaged`, newer format untouched); Beta on by
  default. The project format v12 adds the active marks (video, kind `proposed` / `clamped` / `moved`,
  `positionChangedAt`, the link as `LinkedClipId`) and the declined climbs per training. The observations are synchronised
  after a successful Save / Save As, never on autosave or recovery (`FitCalibrationSaveSync`).
- **Timeline**: `IFitMarkEditService` on `TimelineEditService` (`TimelineEditService.FitMarks.cs`): `SetFitMarksCommand`
  (composites with `SetRecordingZeroOverrideCommand` and with `LayOutIntroAndFinal`); `FitMarksFollowingCommand` wraps
  every edit while marks exist, so the marks and the links follow it (Split, Insert / Overwrite, a removed video or clip)
  in the same Undo step; the paste refusal of a duplicate FIT markup in `PasteInto` (shared `Hold.Id`). The D048 markup value and its commands are unchanged.
- **UI**: *(since D056, 2026-11-09: the marks are no longer drawn on the clips — the route areas' `T` is; deleting a route
  area never changes a mark)* — before that an editor-only layer of marks on the clips (like the D048 strip; never in
  Preview or export; a click selected, Delete declined); the Inspector's FIT section (lay out from the mark, «Переместить метку к плейхеду» — no drag, accepted by the
  product owner — decline, link / unlink); «Отклонённые подъёмы» and «Настройки FIT…» in the COROS training drop-down.
- **Limitation**: videos whose source time is not real time (slow / fast motion, time-lapse) are not supported.

## Preview tools: Move, Scale, Crop (Phase 23, D038)

- Core: `Composition/PreviewTransformMath` — pure gesture math on `VisualProperties`: `TransformFrame` (a layer's local
  rectangle through its transform: a picture's crop rectangle or a text box; corners, edge midpoints, containment of a
  rotated frame), Move (the canvas delta rounded to whole pixels, Shift's axis), Scale from a corner (the projection on the
  start diagonal, 0.01 %, the limits; the position kept), the anchored crop (the dragged edges in whole source pixels; the
  compensating `Scale = k / fit′` and position so the visible picture keeps its place; the edge stops at the source, the
  minimum size and the scale limits). D018 is unchanged.
- Undo: `ClipPropertyChange.Gesture` (`ClipPropertyGesture`, compared by reference) → `SetClipPropertiesCommand.Gesture`;
  the changes of one gesture merge whatever fields they change, never across gestures or with an edit without one; a
  gesture back at its start removes its step (D017's rule). No format change (v6).
- UI: `PreviewTransformViewModel` (Move / Crop toggles, the target = the primary selection under the playhead with its frame
  from the model, gestures in canvas pixels written live through `SetClipProperties`, the cancellations — Esc, capture
  loss, playback, another selection, Source, `EditingLock`, `ProjectFileWorkflow.BeforeSave`) ← `PreviewTransformOverlay`
  over the `CompositionView` (reaches over the Preview's 16 px margin, `Inset`, and clips to its bounds; view ↔ canvas
  through the same viewport, frozen during a gesture; the topmost layer under the pointer selects it through
  `TimelineViewModel.SelectClipFromPreview`); `ShortcutRouter` gives a running gesture Esc and swallows every other key; the
  tools and the hold markup mode exclude each other (`MainWindowViewModel`). The frame and handles never reach the export.

## Audio editing, mixing and clean-up (Phase 45, D064)

- Model (Core): `Track.Volume` / `IsSolo` / `Ducking`, `Sequence.MasterVolume`, `VolumeEnvelope` (`Core.Audio`, source time,
  relative to the clip's volume) on `VideoClip` / `AudioClip`, `VideoClip.SoundFadeIn` / `SoundFadeOut`, `AudioCleanup`. Edits:
  `SetClipProperties` (the `Audio` group), `SetTrackSolo` / `SetTrackVolume` / `SetTrackDucking` / `SetMasterVolume` /
  `BakeDucking` (`SetTrackMixCommand`, `SetMasterVolumeCommand`; a gesture merges a drag). `project.json` v25.
- Mix (one rule, Core `AudioMix` + `AudioGainCurve`): per sample `volume × track × master × D025 fade × sound fade ×
  points(source time) × ducking`, summed, then the stateless `SoftClip` (−1 dBFS knee). The Preview's `AudioMixer` and the export's
  `ExportAudioSource` call it; a mix change is `DiffersOnlyInPresentation` (no decoder restarts).
- Ducking: `PlaybackSnapshotBuilder.DuckingCurveOf` maps the speech track's clips' `SpeechActivity` to timeline samples →
  `DuckingCurve` (closed form) on every span of the ducked track.
- Clean-up: `AudioCleanupProcessor` (Media, implements Core `IAudioCleanupService`) decodes a whole source with the D013 decoder
  (`AudioDecodeRequest.Filter` = `NoiseReductionFilter`, its 1 200-sample delay compensated), runs `IVoiceEnhancer`
  (Vision `DeepFilterNetEnhancer`) in parallel 30 s chunks and writes an aligned WAV; `ISpeechModel` (Vision `SileroSpeechModel`)
  gives `SpeechActivity`. `AudioAnalysisCacheStore` keeps both in `cache\audio`. `AudioProcessingCoordinator` (UI) schedules the
  jobs, publishes `AudioAnalyses` (cleaned files, speech, the «Исходный звук» comparison) to the Preview's snapshot and
  `ExportAudioAnalyses` to the preflight (pending = error, failed = warning, solo = warning). A span plays `AudioSpan.CleanedSource`
  when ready.
- Amendment 1: `KeyframeVolumeSync` (Timeline, in `SetClipProperties` and the bake) keeps a video clip's own transform keyframes and
  its volume points one set (ids and times); an audio clip's keyframes are its points (`TimelineViewModel.AudioKeyframes`); the
  Inspector's volume with points edits the segment at the playhead (`InspectorViewModel.Audio`).
- UI: `ClipVolumeShape` + `VolumeEnvelopeView` (the line, points, fade handles; hit test shared with the drawing),
  `TimelineViewModel.Volume` (drags as one gesture, double click, Delete), `MixerViewModel` / `TrackMixViewModel` (header S and 🔊
  flyout, the tool bar's «Микшер»), the Inspector's «Звук» (sound fades, points, clean-up, status, compare).
## Transform keyframes, canvas snapping, the corner plates (Phase 44, D063)

- Core model: `Composition/TransformKeyframes` — `TransformKeyframe` (id, **source time**, X, Y, Scale, the easing of its
  outgoing segment) and `TransformKeyframes` (immutable, sorted, equal by value; `At` is the one interpolation — held outside,
  `a + (b − a)·ease(f)` between). Two owners: `VideoClip.Keyframes` (the clip's Position X / Y and Scale) and
  `FollowPart.Keyframes` (the part's climber offset and scale, `FollowPart.FramingAt`). `VisualProperties.At(clip, source)` is
  a clip's values on a source frame. Edits: `ClipPropertyChange.Keyframes` / `KeyframeValues` (a property group of
  `ClipPropertyValues`, so Undo / Redo, gestures and the canvas rescale treat it as every property) and `SetClipFollow` for a
  part's. `project.json` v24 (`keyframes`, `plateCorner`).
- Composition (Preview = export): `PictureSpan.Keyframes` → `PlaybackSnapshot.LayersAt` evaluates them on each timeline frame
  (`PictureSpan.VisualAt`, the exact D009 / D022 source time) into `PictureLayer.Visual` and its `Geometry`; with Follow
  `PictureSpan.Follow` is a `People.FollowFraming` (the clip's own transform outside the parts, the camera clamped per frame at
  the part's scale inside, both blended by `FollowBlend`'s D061 weights at the edges) evaluated by
  `CompositionDrawPlan.GeometryAt` from the shown frame's timestamp. `FollowCamera.Solve(…, framingAt)` solves a part's path
  with the animated framing (`FollowExtent` keeps the coverage limits at any scale); without keyframes it is D061's path.
- Snapping: `Composition/CanvasSnap` (Move / Scale of a picture; threshold in canvas pixels; exact rational arithmetic for
  quarter turns, rounded to the covering side) ← `PreviewTransformViewModel.Snap` (the user's screen-pixel threshold
  `UserSettings.CanvasSnapPixels` ÷ `ScreenPixelsPerCanvasPixel`, set by `PreviewTransformOverlay` from its viewport;
  `SnappedEdges` drawn by the overlay).
- UI: `Services/TransformKeyframeEditor` — the owner at a frame, the values shown, add / remove / set / move / easing / delete
  as edit-service calls; used by `TimelineViewModel.Keyframes` (the tool-bar button, `KeyframeMarker` diamonds on
  `TimelineClipViewModel.KeyframeMarkers`, drag, Delete, the playhead snap, previous / next), `InspectorViewModel.Keyframes`
  (the section, the fields on the playhead's frame, the easing) and `PreviewTransformViewModel` (gestures write the frame's
  keyframe; `TransformTarget.TimelineFrame`, `Placed`).
- Corner plates: `Composition/CornerOverlayLayout` — the size factors by the canvas's shape, the route plate's row in its
  corner, the heart rate beside a plate in its corner; `TemplatePainter` draws through it; `TemplateLayer` / `TemplateDraw
  .PlateCorner` tell a heart-rate overlay about a «Боулдер» plate in its corner on the same frame.

## Vertical video and framing (Phase 26, D041)

- Core: `ProjectSettingsRules.SuggestedCanvas(displayWidth, displayHeight)` — the source's shape at the default canvas's
  class (short side 1080, the long side rounded to even, the 4096 limit, `CanvasError`); `CompositionMath.FillScale` /
  `FitScale(canvas, source, visual)` — the Scale at which the picture, centred, covers / is wholly inside the canvas (crop
  and rotation; quarter turns exact through the internal rational and rounded outward, other angles with `Covers`' margin).
- Timeline: `ITimelineEditService.FrameClip(clipId, ClipFraming)` — writes that Scale through `SetClipProperties` as a
  `ClipPropertyGesture` of its own (one undo step, never merged); refusals for text / audio, an unknown display size, a
  locked track, a scale outside the limits; the value already there → NoChange with a message.
- UI: `TimelineViewModel.Framing` — the canvas offer after an add to an empty timeline (`AddMediaAt`, Insert / Overwrite
  from the Source viewer): `IDialogService` → `SetCanvasSize` (its own undo step); a session flag reset on
  `ProjectChanged`, closed by any canvas change; `FillFrame` / `FitFrame` commands for the clip's context menu, which
  `TimelineView` builds on a right click (`ClipMenu`). The Inspector's two buttons (`InspectorViewModel.FillFrame` /
  `FitFrame`); the status from `ClipFramingStatus`. No format change (v6).

## Text animation and readability (Phase 27)

Decision: D043 (with "Refined in Step 27.1", variant B and its conditions 1–7).
- Model: `TextClip` / `TextProperties` gain `Bold`, `Outline` (`TextOutline`: on, colour, thickness × font size),
  `Background` (`TextBackground`: on, colour, opacity), `MotionIn` / `MotionOut` (`TextMotion`: None / Slide + side / Zoom)
  — init members defaulting to none, so a text of an older project (and `TextProperties.IsPlain`) is drawn as before. The
  durations are the clip's fades (D025). Limits in `ClipPropertyLimits`; `TextAnimationLimits` (0.1–3 s) bound the
  Inspector's input only.
- Core: `TextMotionRule` — on timeline frames over the effective fades (D025 ramps eased out `1 − (1 − p)³`), Slide by 8 % of
  the canvas's short side along the canvas axis, Zoom 70 → 100 % around the box centre — applied to the `TextLayer`'s
  transform in `PlaybackSnapshot.LayersAt` (a text without motion keeps exactly its transform); `TextPlacement` — the 3 × 3
  grid at 8 % of the short side, the box grown by the background's padding or the outline, scaled and rotated.
- Edits: through `SetClipProperties`; the Inspector's discrete choices carry a `ClipPropertyGesture` (one step, never
  merged); `AddTextClip(start, measureBox)` gives a new text the D043 §4 defaults and the bottom-centre position in one
  step; `CloneClip` copies the style and motions (split, duplicate, paste).
- Rendering: `CompositionPainter` draws a plain text by its unchanged `DrawText` path; a styled one: the background
  (rounded rectangle), the outline (a round-join pen of twice the visible width) and the fill from the same glyph
  geometry when the outline is on, else `DrawText`. The glyph geometry comes from a `TextGlyphCache` (key: text, family,
  size, bold, alignment; 64 entries, least recently used dropped; thread safe) — built and first drawn on the UI thread
  (Avalonia's `Geometry` is an `AvaloniaObject`); one cache per consumer (`CompositionView`, each
  `AvaloniaCompositionRasterizer`), so a geometry is never drawn by two threads at once. Off the UI thread the request
  waits with the export's token (`ICompositionRasterizer.Render(…, ct)`), ending on the dispatcher's shutdown or after
  60 s as `ExportFailure.RenderFailed`. Guard: `Rendering.Tests/TextOutlineFeasibilityTests`.
- UI: `InspectorViewModel.TextStyle` — the «Анимация» block (in place of the fades for a text), bold, the outline and the
  background rows, the swatches, the placement grid; `ITextBoxMeasurer` (`TextBoxMeasure`, the painter's layout) for the
  grid and "+ Text"; `TimelineClipSelection.Canvas`. Format v7.

## Thumbnails (Phase 9 Step 9.4)

Decision: D024 "Refined in Step 9.4". Media Browser only; playback and export never read the cache.

- Core: `IThumbnailService` — `TryGetCached(asset, cacheFolder)` (never decodes) and
  `GetOrCreateAsync(asset, cacheFolder, ct)`; `Thumbnail` = packed BGRA, straight alpha. `IThumbnailCacheLocation` —
  `CurrentFolder` of the current project, `Changed`, `CleanUpUnsavedAsync` (the members of `IMediaCacheLocation`,
  Step 9.5).
- Media: `ThumbnailService` — source time `T = min(⌊Duration / 10⌋, 5 s)` (ticks from the start time), decoded by the
  app's `IVideoDecoder` (software, fit into 160 × 90, upright) and selected by `SourceFrameSelector` (D009: last frame
  at or before T). Cache file `{assetId:N}-{size:x}-{lastWriteUtcTicks:x}-v{rule}[-r2hlg1000|-r2pq1500…].thumb` (`AIVT`
  header + BGRA; rule 2 since Phase 18, an HDR asset's colour rule version and conversion in the name — D033 T4, R1),
  written to a temporary name and moved; any other name, a damaged or unreadable file is a miss. Offline media
  (missing, or the file gone) is never decoded: the last cached file or none.
- Project: `ThumbnailCacheLocation` — saved `<project>/cache/thumbnails` (`AppPaths.ProjectCacheFolder`), unsaved
  `AppPaths.UnsavedCacheRoot/<projectId:N>/thumbnails`; on `ProjectSaved` the files are carried over (first
  Save moves, Save As copies; per asset its latest variant); at startup (`ProjectFileWorkflow.StartSessionAsync`)
  unsaved caches without a recovery file are removed. Nothing in `project.json` (`MediaAsset.ThumbnailPath` unused).
  The location logic is `MediaCacheLocation`'s, shared with the waveforms (Step 9.5).
- UI: `ThumbnailCoordinator` (UI/Services, singleton; the orchestration is `MediaCacheCoordinator<T>`'s, shared with the
  waveforms) — requests on `MediaAssetsChanged` for video / images with
  completed analysis and, cache only, offline media; one generation per project (`ProjectChanged` cancels the old
  one, its results are dropped); once per asset id and generation; cache reads without a slot, at most 2 makes at
  once; results and `ThumbnailReady` on the UI thread; `ShutdownAsync` from `MainWindowViewModel.PrepareToCloseAsync`.
  `MediaBrowserViewModel` sets `MediaBrowserItemViewModel.Thumbnail` from `Get(assetId)` when rows are built and on
  `ThumbnailReady`; the view draws it over the kind's colour tile through `ThumbnailBitmapConverter` (one
  `WriteableBitmap` per thumbnail instance, via `FrameBitmap`).

## Waveforms (Phase 9 Step 9.5)

Decision: D024 "Refined in Step 9.5". Timeline only, display only: playback and export never read the cache and the
waveform never changes the audio.

- Core: `IWaveformService` — `TryGetCached(asset, cacheFolder)` (never decodes), `GetOrCreateAsync(asset, cacheFolder,
  ct)`; `Waveform` — one byte peak (`⌈max(|L|, |R|) · 255⌉`, capped) per 256 source samples (48 kHz from the file's
  start time), `SampleCount` where the audio ends, `MaxPeak(from, to)`. `IWaveformCacheLocation` (an
  `IMediaCacheLocation`).
- Media: `WaveformService` — the file's audio decoded once by the app's `IAudioDecoder` (source position 0, 1×, strict
  end), samples placed by the stream's `FirstSampleIndex`; audio files and video with an `AudioCodec`, analysis
  completed; offline media never decoded (last cached file or none). Cache file
  `{assetId:N}-{size:x}-{lastWriteUtcTicks:x}-v{rule}.peaks` (`AIVW` header + peaks); key, atomic write and offline
  lookup shared with the thumbnails (`Media/Caching/SourceFileCache`).
- Project: `WaveformCacheLocation` — saved `<project>/cache/waveforms`, unsaved
  `AppPaths.UnsavedCacheRoot/<projectId:N>/waveforms`; carry-over on Save / Save As and the startup cleanup
  as the thumbnails' (`MediaCacheLocation`); each kind touches only its own folder and files.
- UI: `WaveformCoordinator` (UI/Services, singleton, a `MediaCacheCoordinator<Waveform>`) — candidates are the media of
  the timeline's clips (any track), requested on `TimelineChanged`, `MediaAssetsChanged` and at start; at most 2 makes
  at once with slots of its own; `WaveformReady` / `Get`; shut down with the window after the thumbnails.
  `TimelineViewModel` gives each `TimelineClipViewModel` a `ClipWaveform` (data, timeline start / end, source in,
  speed, volume, muted — clip or track —, lower half for video, zoom) on every refresh / relayout and on
  `WaveformReady`; `UI/Common/WaveformLayout` maps a pixel column to its source range by the clip's `AudioPlacement`
  (the playback / export rule, D013 / D022) and to a height `peak / 255 · volume / 2`; `UI/Rendering/WaveformView`
  draws, inside each clip under its label, only the columns in the timeline `ScrollViewer`'s viewport (dimmed when
  muted, the lower half for video).

## Project persistence (Phase 6)

Decisions: D014 (format, Open/Save, missing media), D015 (save point), D016 (autosave,
recovery, unsaved changes).

- On disk: a project folder with `project.json` (format v9 since Phase 29: template clips, `"type": "template"` with their
  kind, counter and fields, D045; v8 is read unchanged and saved as v9 differing only in `formatVersion`, a template in a
  v8 file refuses it; format v8 since Phase 28: the transition library, D044; format v7 since Phase 27: the optional `bold`, `outline`, `background`,
  `motionIn`, `motionOut` of a text clip, written only when set, D043; v6 is read without them and saved as v7 differing
  only in `formatVersion`; format v6 since Phase 21: the optional `holdMarkup.animation`, D036; v5
  is read without animation and saved as v6; format v5 since Phase 19: the optional `holdMarkup` of a video clip —
  style, route colour, keyline and the holds with their contours and colour samples, D034; v4 is read and saved as v5;
  format v4 since Phase 17: `linkId`, `isAudioDetached` — each written
  only when set —, audio clips of video files and crossfades on audio tracks, D032; v3 since Phase 10: clip fades and
  anchored transitions, D025; v2 since Phase 7: the clip speed as an exact fraction `speedRatio`, D022; v1 files are read
  when their speed is 1; v1 / v2 are read without fades and transitions, v1–v3 without links; all are saved as v4, a v3
  project differing only in `formatVersion`; files of a newer version are refused; Phase 13 adds the optional
  `settings.export`, written only when not the default, D028). `ProjectSerializer` maps entities
  ⇄ DTOs (`ProjectFileDto.cs`; ticks as `long`, exact frame rates, no runtime state) and
  validates on load (incl. clip property ranges, D017, and the speed timing invariant, D022);
  `ProjectFileStore` reads and writes atomically (temp + `File.Replace`).
- `ProjectService` (UI thread): Open reads + validates + marks missing media off the UI thread
  into a separate object, then replaces the project (history cleared, clean). Save / Save As
  snapshot text, history position and non-undoable change count together, write, and only
  then mark the save point. Events: `ProjectChanged`, `MediaAssetsChanged`, `TimelineChanged`,
  `SaveStateChanged` (dirty/name/folder), `ProjectSaved`.
- Dirty = undo history not at its save point (`IUndoRedoService.CurrentPosition` /
  `MarkSavePoint` / `IsAtSavePoint`) or a media import since the save.
- Autosave: `AutosaveService` (Project, implements Core `IAutosaveService`) every 2 min,
  snapshot on the UI thread, written by `RecoveryStore` to
  `%LOCALAPPDATA%\BoulderVideoEditor\recovery\<projectId>.json` (never `project.json`); per-project
  generation guards against an autosave resurrecting a file a Save made obsolete. The timer comes from a
  `TimeProvider` (`TimeProvider.System` in the app, a manual clock in the tests); each `Start` gets a run token, so a
  timer callback queued before `Stop` / `ShutdownAsync` starts no tick (Phase 14 Step 14.3, D029).
  `IProjectService.RestoreRecoveryAsync` opens a recovery file with the Open validation.
- UI: `ProjectFileWorkflow` — New / Open / Save / Save As / Close, folder picker
  (`IFilePickerService.PickFolderAsync`), Save / Don't Save / Cancel prompt (`IDialogService`,
  `AvaloniaDialogService`), startup recovery offer (`StartSessionAsync` on window Opened), autosave
  shutdown (`PrepareToCloseAsync` from `MainWindow.OnClosing`, which cancels the first close and
  closes again once approved). Toolbar commands and Ctrl+N / O / S / Shift+S call it; the window
  title comes from `MainWindowViewModel.Title`.
- Playhead, zoom and snapping are session state (D015): stored in `project.json`, never dirty,
  never undoable; `TimelineViewModel` reads zoom/snapping from the sequence on every `ProjectChanged`.
- Media paths and missing media (D014): each asset is saved with its absolute `FilePath` and a `RelativePath` to the
  project folder (none on another volume); `ProjectSerializer.ResolveMediaPath` takes the absolute path if the file
  exists, else the relative one, else keeps the absolute path. `ProjectService.MarkMissingMedia` sets the runtime flag
  `MediaAsset.IsMissing` on Open and Recover, before the project becomes current. Missing media is never probed, never
  decoded for thumbnails / waveforms (cached results only), shown as "Media offline" / the Preview's placeholder, blocks
  the export preflight and can't be added to the timeline.
- Media availability during the session (Phase 11 Step 11.3, D026 §2): `IProjectService.RecheckMediaAsync` — the files
  are checked in one `Task.Run` (never on the UI thread), the result applied on the UI thread to the same project and
  only to assets whose path is unchanged; checks never overlap (a request while one runs is folded into one more check
  after it); changes raise `MediaAvailabilityChanged` (`Returned`, `Gone`) and then `MediaAssetsChanged`; never dirty,
  never undoable. Triggers: `MediaAvailabilityMonitor` (UI) on `MainWindow.Activated` — at most one check per 3 s, an
  activation inside that interval answered by one trailing check, stopped at close, changes reported in the status bar —
  and `ExportWorkflow` before its preflight (unthrottled). Reactions: `MediaAnalysisCoordinator` analyses a returned
  `Pending` / `Failed` asset (and refreshes a missing display size); an analysis whose asset went missing or got another
  path meanwhile writes nothing (a missing one gets its earlier status back). `MediaCacheCoordinator.Restart` requests
  a returned asset's thumbnail / waveform again in the same generation (the old result shown until replaced; earlier
  work publishes nothing). The Preview rebuilds its snapshot through `PlaybackSnapshotBuilder.AssetState.IsMissing`.
- Relink of missing media (Phase 11 Step 11.4, D026 §3 — the core; its UI, Step 11.6, below): Core `IMediaRelinkService`
  (`CheckAsync` → `RelinkCheck`, `ApplyAsync` → `RelinkResult`, `RelinkedMediaFoundIncompatible`), `MediaFileTypes` (the
  extension → kind table of the import); Timeline `MediaRelinkService` + `Commands/RelinkMediaCommand` (absolute
  `MediaFileState` before / after per asset). Check: re-check (PO-5), offline only, extension and probed streams of the
  asset's kind, the probe (unavailable → allowed, `Pending`, no metadata; failed → rejected), length ≥ the largest
  `SourceOut` of the asset's video / audio clips, path not another asset's; warnings for differing characteristics and
  dissolve handles. Apply: re-check, validate again, one command through `IUndoRedoService` (dirty by the save point);
  `NotifyMediaRelinked` → `IProjectService.MediaRelinked` + `MediaAssetsChanged` on Execute / Undo: thumbnails and
  waveforms of the old file dropped and requested again (`MediaCacheCoordinator.Restart(dropResults)`), timeline
  waveforms refreshed, the Preview's snapshot rebuilt by the path. A later analysis whose metadata doesn't fit the clips
  raises `RelinkedMediaFoundIncompatible` (status bar through `MainWindowViewModel`). The asset id, clips and project frame
  rate never change.
- Batch relink (Step 11.5, D026 §4): `IMediaRelinkService.SearchFolderAsync(folder)` — one re-check, the folder's own
  files listed off the UI thread, exact names ignoring case, a name of several offline items given to none
  (`Ambiguous`), each match checked by the same `CheckCoreAsync` as `CheckAsync` → `RelinkSearch` (entries Found /
  Rejected / NotFound / Ambiguous, `Applicable`, `Summary()`); nothing changes until `ApplyAllAsync(checks)`, which
  re-checks once, validates every item again and within the batch (one file per item, one item once) and executes one
  `RelinkMediaCommand` for the items still valid (the others returned with their reason). `ApplyAsync(check)` is
  `ApplyAllAsync` with one item.
- Relink UI (Step 11.6): `UI/Services/MediaRelinkWorkflow` (singleton) — pickers, dialogs (`IDialogService`, long text
  scrolls) and status around `IMediaRelinkService`, no relink rule of its own; `EditingLock` checked before, after every
  await and right before applying; `IsRunning` (one at a time). `MediaBrowserViewModel`: `RelinkCommand` (selected
  offline item), `FindMissingCommand` (any offline), `HasOfflineMedia` (the "OFFLINE" header row), selection kept by asset
  id. `FilePickerRequest.StartFolder` (→ `SuggestedStartLocation`). After an applied relink with other media offline the
  workflow offers the search in the chosen file's folder. `MediaRelinked` carries `MediaFileReplacement`s (asset +
  previous path); `MediaCacheCoordinator` keeps what was shown per (asset, file) for the generation and shows it again when
  an Undo / Redo returns the asset to that file (not the cache's last file, which after a relink is the relinked one).
  The Inspector's media state line (`AnalysisStatusText`) uses the Media Browser's order: offline, Analyzing, Not
  analysed yet.
- Recent projects (D026 §6, Step 11.7): `IRecentProjectsStore` (Core) → `RecentProjectsStore` (Project / Persistence),
  the per-user list `%LOCALAPPDATA%\BoulderVideoEditor\config\recent-projects.json` (`AppPaths.RecentProjectsFile`, the folder
  created only when written; the only per-user data stored): at most 10 project folders, most recent first, one per
  full path (case and a trailing separator ignored). Every change re-reads the file and writes it atomically
  (`ProjectFileStore.WriteAtomicAsync`) under `recent-projects.lock` (`FileShare.None`, shared by running instances,
  about 2 s) plus an in-process semaphore; damaged → set aside as `*.damaged`, newer format or unreadable → never
  overwritten; errors are logged, never thrown. Availability (`IsAvailableAsync`: `project.json` present) is runtime
  only, off the calling thread, without the lock. `ProjectFileWorkflow` adds an entry after a successful Open
  (`OpenAsync(folder)`), Save As and Recover of a project with a folder — nothing else. UI (Step 11.8):
  `RecentProjectsViewModel` (`ToolbarViewModel.Recent`; the `DropDownButton` after Open, `ToolbarView` calls
  `OnOpenedAsync` / `OnClosed` from the flyout's events and hides it on `CloseRequested`): reads the list at every opening,
  one `RecentProjectItemViewModel` per entry per reading with `Availability` Checking / Available / Unavailable from
  `IsAvailableAsync` (one running check per folder shared by readings; results reach only their own item; readings
  overtaken or older than a removal are dropped); `OpenCommand` (Available only) → `ProjectFileWorkflow.OpenFolderAsync`
  (the confirmed open shared with Open), `RemoveCommand` → `RemoveAsync`; one action at a time; `EditingLock` disables
  the button and the commands. `project.json` stays v3.

## MVVM

CommunityToolkit.Mvvm is part of the existing stack.

Prefer the established project conventions for:
- ViewModels
- Observable properties
- Commands
- Binding
- Services

## Logging

Serilog is part of the existing stack.

Prefer the existing logging abstraction and configuration.

## Architecture change policy

Major architectural changes require explicit user approval.

Routine refactoring needed to implement a feature does not.

## Export (Phase 8, D023)

- Principle: the export is an offline rendering of the Preview. Video: `PlaybackSnapshot` → frame n at
  `MediaTime.FromFrame(n)` → `LayersAt` / composition plan / `SourceFrameSelector` → BGRA canvas → encoder.
  Audio: `AudioSpans` → `AudioTiming` placement + the playback audio decoder → 48 kHz stereo float → encoder.
  Reads are blocking: no late frames or underrun silence; a decode failure aborts the export — also a decoder
  that fails after delivering data (`StrictEnd` on the export's decode requests; playback keeps its old end handling).
- Source frames (Step 2): `ExportFrameSource` → per output frame `LayersAt` + one `ExportPictureReader` per
  visible picture layer (sequential decode at full resolution, software; the last frame at or before the
  D009/D022 sample point, hold-first/hold-last), readers opened/closed with the layer set like the Preview's
  `VideoPipeline`. The picture layers of one output frame are fetched at the same time (their decoders run in
  parallel, each reader's requests stay ascending, D024 Step 9.7); every fetch ends before a failure propagates.
  A still image is opened at the start of its file (`SourceFrameSelector.StillImage`), never at the timeline's sample
  point — in the export's reader and in the Preview's `SpanReader` alike (Phase 15 Step 15.9, D030), so a long image clip
  entered mid-span (a range export, a seek) is decoded like one entered at its start.
- Composition (Step 3): `ExportFrame.DrawPlan()` = Core `CompositionDrawPlan` at the canvas size (the Preview's plan
  through identity) → `ICompositionRasterizer` (Core) = `AvaloniaCompositionRasterizer` (UI/Rendering): Avalonia
  offscreen `RenderTargetBitmap` + `CompositionPainter`, the Preview's drawing routine; runs off the UI thread,
  one instance per export; BGRA canvas, opaque black background.
- Audio (Step 4): `ExportAudioSource` → per audible span an `ExportAudioReader` (blocking, placement by Core
  `AudioPlacement`) → Core `AudioMix` (Σ × gain, clamp) → exactly `AudioSampleCount` frames of 48 kHz stereo float;
  the same samples as the Preview's `AudioPipeline` + `AudioMixer`.
- Encoder (Step 5): Core `IExportEncoder` / `IExportEncoding` (audio first, then frames, then complete; temporary
  files moved into place on success) → Video `FfmpegExportEncoder`: pass 1 PCM → AAC-LC 192k in a temporary m4a,
  pass 2 BGRA → BT.709 limited 4:2:0 (the conversion on the CPU, `scale` + `setparams`) → the video encoder + the audio
  copied → MP4 `+faststart`. D059 §3: the video encoder is the job's `ExportVideoPlan` (Core, pure): libx264 (preset +
  CRF, or an average bitrate) or `h264_nvenc` (p1–p7, `-tune hq`, VBR towards a calibrated CQ, spatial AQ, look-ahead,
  3 B-frames, `-g 250`; NVENC receives yuv420p, never BGRA). `IExportEncoderCapabilities` (Core) → `FfmpegEncoderCapabilities`
  (Video): `ffmpeg -encoders` has `h264_nvenc` **and** a 10-frame trial encoding with the real options succeeds — checked
  once in the background at app start, cached; NVENC is never used unconfirmed, and never above 4096 px a side.
  `IExportEncoding.EncoderDescription` / `IsHardware` / `FallbackReason` say what was used.
- Orchestration (Step 6): `ExportService` (Export) = `IExportService`. Preparing: K rasterizers from the
  `Func<ICompositionRasterizer>` the app registers (`AvaloniaCompositionRasterizer`; Export has no rendering backend;
  K from `ExportPipelineSettings`, D059 §2) and `IExportEncoder.StartAsync`; Audio: `ExportAudioSource` →
  `WriteAudioAsync` in 0.5 s chunks until the source ends; Video (D059 E2, `ExportVideoPipeline`; replaces Step 9.7's
  one frame ahead): one producer task calls `ExportFrameSource.GetFrameAsync` in ascending order into a bounded queue
  (Q frames) → K rasterizer threads (`export-rasterizer-N`), each with its own rasterizer, take a canvas from a pool of
  K + 2 **before** a frame, render `ExportFrame.DrawPlan()` → an ordered hand-over → one writer `WriteFrameAsync` in frame
  order (the canvas back to the pool after the call). Bounded: ≤ Q + K + 1 decoded output frames and K + 2 canvases. The
  first failure of any stage stops all (a linked token), the producer is awaited and the threads joined before the frame
  source and the rasterizers are disposed; cancellation wins over a failure. A hardware encoder's `EncodeFailed` /
  `EncoderUnavailable` restarts the whole export once with `ExportEncoding.WithLibx264()` (D059 §3; never a partial
  file). Finalizing: `CompleteAsync`. Runs on the thread pool
  (`Task.Run`). Progress: `ExportProgress` Preparing 0/1, Audio samples/`AudioSampleCount`, Video frames/`FrameCount`,
  Finalizing 0/1 → 1/1 only after `CompleteAsync`. The job is taken as the preflight made it (no repeated checks; the
  encoder rejects outputs it can't encode). Failures and cancellation propagate unchanged; every part is disposed
  (`await using`), so an unfinished encoding ends ffmpeg and deletes its temporary files — the service never
  touches the destination. DI (App): `IExportEncoder` → `FfmpegExportEncoder`, `Func<ICompositionRasterizer>` →
  `new AvaloniaCompositionRasterizer()`, `IExportService` → `ExportService`.
- Frame transport (D059 E1): the export's decode requests ask for `DecodeTransport.HighThroughput` — `FfmpegVideoDecoder`
  creates a `FramePipe` (Windows named pipe `\\.\pipe\aive-frames-<guid>`, 64 MB input buffer, waiting for the connection
  before ffmpeg starts) and gives ffmpeg its path as the output (`-y`, everything else of the command line unchanged);
  the stream reads the frames from the pipe, pairs them with showinfo exactly as before and keeps every end / failure
  rule; a decoder that ends without opening the pipe is a `DecoderFailed` at once. The Preview keeps stdout
  (`DecodeTransport.Standard`). stdout carries ~410 MB/s of 4K BGRA, the pipe 3.4+ GB/s (the research §3.2).
- Layers: Core (composition model, geometry, draw plan, the contract below) → a backend-specific
  rasterizer (chosen in Step 3; Core never references Avalonia) → Export (orchestration) → Video (FFmpeg
  encoder: arguments, pipes, stderr).
- Contract (`Core/Export`): `ExportPreflight.Check(project, outputPath, environment)` on the UI thread builds
  the snapshot, collects every issue (errors block: empty timeline, odd canvas, output path/folder, output =
  project media, ffmpeg missing, media offline / not analysed / unsupported — only clips that reach the
  output; warning: missing font) and returns an `ExportJob` (snapshot + full output path + the project's
  `ExportEncoding` at that moment, Phase 13 Step 13.7) when nothing blocks. `ExportOutput` = canvas size, exact
  project frame rate, whole frames covering the duration, the matching 48 kHz sample count; `ExportFormat` = the fixed
  part: MP4 / H.264 / AAC 48 kHz stereo; the CRF, the libx264 preset and the AAC bitrate come from `job.Encoding`
  (`IExportEncoder.StartAsync(output, encoding, …)`; default CRF 18 medium 192 kbps, the Phase 12 command lines).
  `IExportService`: `IsAvailableAsync`, `ExportAsync(job, progress, ct)` → temp file moved into place on
  success, `ExportException` / cancellation leave nothing behind.
- UI (Step 7): Toolbar Export → `ExportWorkflow` (UI/Services): preflight (without the output file) → errors stop,
  warnings may be accepted → save-file picker → preflight with the file (the job) → replace confirmation → `EditingLock`
  + modal `AvaloniaExportProgressDialog` (both changed by D060, below) (`ExportProgressViewModel`, pulled by a timer; Cancel = the token) →
  `IExportService.ExportAsync` → outcome message per `ExportFailure` / cancelled / unexpected. D059 §4: the export dialog
  (and «Параметры проекта») holds `ExportEncodingEditorViewModel` / `ExportEncodingEditorView` — profile, encoder (NVENC
  only when confirmed), the «Пользовательский» fields, the expected size (`ExportSizeEstimate`, a range); a changed choice
  becomes the project's (`SetExportSettings`, one undo step) and the job's. The progress window adds the speed (fps over
  the last 5 s), the time elapsed / left and the encoder actually used (with a fallback's reason). `EditingLock` is shared
  by Toolbar, Timeline, Inspector and Media Browser (`CanExecute` / edit guards). `LastExportSettings` is session-only
  state (not dirty, not undoable, not serialized), updated after a successful export. Manual plan: `docs/EXPORT_MANUAL_TEST_PLAN.md`.
- Export UX (Phase 41, D060) — **amends the above**: no `EditingLock` during an export any more (it stays for the panels, but
  only an export ever held it); the job is the export's independent snapshot (immutable values only, guarded by
  `ExportSnapshotIsolationTests`) and `ExportService` holds the job's source files open (`ExportMediaLease`: read, sharing
  reads — no delete / move / overwrite while exporting). `ExportWorkflow` first asks «Сохранить и экспортировать» / «Отмена» for
  unsaved changes (`ProjectFileWorkflow.SaveAsync`); runs the export in the background (`IsExporting`, `Progress`,
  `ProgressChanged`, `ShowDetails`, `CancelAndWaitAsync`); `AvaloniaExportProgressDialog` is non-modal (close / «Свернуть»
  hide it, `IExportProgressDialog.Activate` shows it again); `MainWindowViewModel` exposes the status bar's compact indicator
  (`ExportProgress`, `IsExportActive`, `ShowExportCommand`, `CancelExportCommand`) and guards `PrepareToCloseAsync` (keep the
  export, or cancel it — after the unsaved question — and wait). Resolution: `ExportEncoding.Resolution`,
  `Core.Export.ExportResolutions` (sizes), `ExportOutput.Size` = the output's size; `ExportFrame.Target` →
  `CompositionDrawPlan.Stretch` + `TargetSize`, honoured by `AvaloniaCompositionRasterizer` (identity at the canvas's size).
  Video: `ChildProcessJob` puts every `FfmpegProcess` into a kill-on-close job object.
- Codec leg (Phase 13 Step 13.8, L1-c, tests only): `ExportCodecLegTests` / `CodecLegMetrics` measure the MP4 against
  the export canvases and against a lossless reference of them at every quality level and preset; per-level bounds on
  the codec's own error, the level order and flat colour (D028 "Refined in Step 13.8").
- Parity verification (Step 8, tests only): `tests/ExportEndToEnd.Tests` compares the export with the Preview's own
  pipeline and control — byte-equal at the canvas size for sources ≤ 1280 × 720, the D023 tolerances (`ParityMetrics`:
  geometry ±1 px on luma, flat colour R ≤ 4 / G ≤ 3 / B ≤ 4, same source frame) for larger sources and in a viewport,
  and MP4 → Preview through the codec (geometry, bar edges, same frame, sound timing ≤ 10 ms; colour not a criterion).
  The codec leg MP4 → export canvas has no tolerance (measured only, D023 Step 8). 4K scenes run only with
  `AIVE_HEAVY_TESTS=1`.

## CI (Phase 9 Step 9.9)

Decision: D024 "Refined in Step 9.9". `.github/workflows/ci.yml` (GitHub Actions) on pull requests to `main`, pushes to `main`
and by hand: one job on `windows-2025` (WASAPI, Avalonia Win32 / Skia), .NET SDK 8.0.424, Debug; FFmpeg 9.0.1 essentials
(gyan.dev) downloaded from its release, SHA256-checked, cached and put first on `PATH`, its version checked; restore, build with
`-warnaserror`, the full suite with `--blame-hang` and TRX results (uploaded as an artifact). `.github/scripts/Assert-TestResults.ps1`
gates the TRX: every test passed, 8 result files, and no skip except the two opt-in 4K scenes of `ExportParityScaledTests`
("Heavy scenario") — a skip for a missing ffmpeg fails the job. Not in CI: the 4K scenes, a real audio device (the device tests
pass without one), branch protection (a repository setting).

## Verification note

Verified against the source at the end of Phase 6 (branch `feat/phase-6-project-persistence`); the Phase 7
sections at the Phase 7 closeout, the Export section at the Phase 8 closeout (Step 8.7), the Thumbnails section at
the Step 9.4 closeout (9.4e), the Waveforms section (and the shared parts of the Thumbnails section) at the Step 9.5
closeout (9.5e); the Export section's source frames and orchestration at the Step 9.7 closeout; the module table, playback
and media sections at the Step 9.8 closeout; the CI section at the Step 9.10 closeout; the Phase 10 parts of the Core
domain section step by step in Steps 10.3–10.8 and with the module table at the Step 10.9 closeout; the media paths and
missing media paragraph of the Project persistence section at the Step 11.1 audit (`2e758f1`), the media availability
paragraph at the Step 11.3 closeout, the relink paragraph at the Step 11.4 closeout, the batch relink paragraph at the
Step 11.5 closeout, the relink UI paragraph at the Step 11.6 implementation, the recent projects paragraphs written at
Steps 11.7–11.8 (Phase 11 merged into `main` as `47ed2fa`); the Phase 12 editing-essentials and import paragraphs of the
Timeline section at the Phase 12 closeout (Step 12.9, `d467a84`; Phase 12 merged into `main` as `c0cb600`). Phase 13
(D028, project & export settings): the `ProjectSettings` / persistence lines at Step 13.3, the canvas-size and
composition lines at Step 13.4, the frame-rate line at Step 13.5, the project-settings line at Step 13.6, the export
contract (job settings, `ExportFormat`) at Step 13.7, the codec-leg line at Step 13.8, the export-settings UI line at
Step 13.9; the whole Phase 13 part re-checked at the closeout (Step 13.10, `5c01aed`; Phase 13 merged into `main` as
`ed40b74`). Phase 14 (D029, stabilization): the `Effects` row of the module table checked against the code at Step 14.2
(empty, referenced only by `App`; D029 §6) and removed with the project at Step 14.7; the autosave paragraph of the Project persistence section at Step 14.3; the locator lines of the media section at
Step 14.4. At the Phase 14 closeout (Step 14.8, `90caae9`) the Phase 14 parts above and the project counts were checked against the code.
Phase 15 (D030, editing tools): the track-state, trim-to-the-playhead, ripple-drag, slip and In / Out paragraphs of the
Timeline section written at Steps 15.3–15.7, the text-size sentence at Step 15.8 and the audio-status sentence of the
Preview section (Step 15.7), the still-image sentence of the Export section at Step 15.9; all re-checked against the
code at the Phase 15 closeout (Step 15.9); the project counts unchanged (18: 10 `src`, 8 `tests`).
Phase 16 (D031, source viewer & three-point editing): the Insert / Overwrite and Source viewer paragraphs of the Timeline
section and the Source-mode sentence of the Preview section, written and checked against the code at the Phase 16
closeout (Step 16.7); the project counts unchanged (18: 10 `src`, 8 `tests`).
Phase 17 (D032, audio editing): the links paragraph of the Timeline section, the Phase 17 sentence of the Audio section,
the format line of the persistence section and the Project row, written and checked against the code at the Phase 17
closeout (Step 17.9); the project counts unchanged (18: 10 `src`, 8 `tests`).
Re-check the code before relying on details that later phases may have changed.

## Subtitles (D087)

`SubtitlesViewModel` (UI) → `ISpeechTranscriber` (`Media/Audio/SpeechTranscriber`: decoding to 16 kHz, the speech detector, the cache) →
`ISpeechRecognizer` (`Vision/Speech/WhisperRecognizer`) → a child process of the same exe (`--speech-worker`, `WhisperWorker`, handled at
the start of `Program.Main` before anything else). Pure rules in `Core/Subtitles`: `SpeechRules` (pieces, filters), `SubtitleBuilder`
(clips → cues), `SubtitleLayout` (lines, place), `SubtitleFile` (`.srt`). The timeline changes only through
`ITimelineEditService.SetSubtitles`.
