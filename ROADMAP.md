# Roadmap

The canonical roadmap is `docs/DEVELOPMENT_PLAN.md`: the phase list with per-phase scope and steps, and the one table of
the phases' state and of what comes next ("Phase and step numbering" → "Official phases"). This file summarizes it with
the product concept and the release stopping points; where they differ, `docs/DEVELOPMENT_PLAN.md` prevails.

## Product concept (DECISIONS.md D042, 2026-10-20)

A specialised, simplified editor for finished bouldering videos — not a replacement of CapCut, Premiere or DaVinci
Resolve. Main path: import → trim / split / arrange → recognise holds and overlay their outlines (later: proposed
automatically and following the camera) → animated text → transitions → music, volume, a few ready-made effects → framing,
Preview, export. The AI hold markup and the outline tracking are the specialisation; basic editing is complete and reliable
but not overloaded; about five transitions and five effects, no unlimited library; no parity goal; no advanced multi-track
editing, audio studio, multicam or motion design without a separate justification; a new large function only through a new
decision. The width is reduced, not the quality: Undo / Redo, Preview = export, `MediaTime` precision. The remaining phases
and their order: "Remaining plan" below.

## Completed

### Phase 0 — Architecture
Commit `0ccc9be`.

### Phase 1 — Basic UI skeleton
Commit `88a608b`. Five panels (Toolbar, Media Browser, Preview, Timeline,
Inspector) laid out with mock data.

### Phase 2 — Project state and real media import
Commit `e7a8ef0`.

Known verified behavior:
- media import works
- multiple files can be added
- New clears the current project and the undo/redo stack
- unsupported files are blocked by file filters and by extension validation
- duplicates (same path) are skipped

### Phase 3 — Media analysis foundation
Commit `a8e5bac`.

Known verified behavior:
- ffprobe is located (configured `Ffmpeg:FfprobePath` or PATH)
- media metadata is obtained in the background after import
- the previous "FFprobe could not be found" blocker was resolved

Only ffprobe is integrated. ffmpeg itself (thumbnails, decode, export) is not
used yet.

### Phase 4 — Timeline
Commit `33c5c02`, merged into `main`. Tracks, clips, selection, move, trim, split, delete,
playhead, zoom, snapping — all as undoable commands. Decisions: DECISIONS.md D006–D008.

### Phase 5 — Preview
Branch `feat/phase-5-playback`: video checkpoint `85ca216`, audio in the Phase 5 closeout
commit. Timeline playback in the Preview with video (exact source-frame selection, ffmpeg
decoder) and audio (ffmpeg decode, mixer, WASAPI output as master clock), UI transport and
playhead ↔ seek. Manually validated by the product owner (video and audio). Decisions:
DECISIONS.md D009–D013. Details and verification: `progress.md`.

### Phase 6 — Project persistence
Branch `feat/phase-6-project-persistence` (from `acc1a49`), Phase 6 commit. Project folder
with `project.json` (format v1, DTOs separate from entities, `MediaTime` as long ticks);
Open with full validation before the current project is replaced; atomic Save / Save As;
undo save point for dirty tracking; missing media opens as offline (not dirty, not probed);
saved ffprobe metadata reused; autosave every 2 min into a separate recovery file, startup
recovery offer (Recover / Discard / Not now); Save / Don't Save / Cancel before New, Open and
Close; window title with `*`; Ctrl+N / O / S / Shift+S. UI manually validated by the product
owner. Decisions: DECISIONS.md D014–D016. Details and verification: `progress.md`.

The open question about playhead / zoom / snapping was decided at the start of Phase 7:
session state (D015).

### Phase 30 — Stabilisation of the current base (D042 Phase G; technical closeout)
Branch `feat/phase-30-stabilization` from `origin/main` `e28a9d3` (the merge of PR #30). DECISIONS.md D046 approved by the
product owner 2026-10-22. **Technically completed by the product owner's decision of 2026-10-24**: local technical
verification passed (Release/Debug builds 0/0, full suite 4536 passed/2 skipped, heavy suite 4538 passed/0 skipped, three
`--blame-hang` runs clean, `git diff --check` clean, v9 byte-for-byte round-trip covered by `Project.Tests`, portable folder
rebuilt to 119 MiB / 349 files, available Step 30.2 rows re-run). The main path was run in the portable build on
2026-10-23 and checked by the owner on 2026-10-24 (B1–B9 PASS); performance targets C1–C6 agreed on 2026-10-24. **The full
acceptance of S1 is not declared**: FFmpeg distribution, licence notices review, a clean-environment check without the
current machine's limitations, the C4 live-preview observation and the product owner's final sign-off remain open (CI,
listed here before, is green since Phase 30 reached `main` with PR #31, 2026-10-26) and are
deferred to a separate release-preparation task. Details: `progress.md`, `docs/PHASE30_MANUAL_TEST_PLAN.md`,
`docs/PHASE30_MANUAL_TEST_INVENTORY.md`, DECISIONS.md D046 §13.

## Current

**State on 2026-11-17:** Phases 33, 34 and 39–45 accepted by the product owner on 2026-11-17 (Phase 45's PR #72 merged by
the owner after CI); the R2 → E manual plan closed as not needed. Highest phase number 45; the table of every phase:
`docs/DEVELOPMENT_PLAN.md`, "Official phases". Next: the product owner's next task.

**D065 (2026-11-17) — the closure before the release and Phase 46.** The owner's review of the open items: Phase 32 closed as
deferred and folded with Phase 31 into a future research (the user points at a route's first hold, the editor proposes the
route by its colour); Phase 31's D3 closed without a check, C5 dropped; Phase 35 complete (35.4's C5 accepted by its automated
test, 35.3e and 35.3b2b cancelled); Phase 36's YouTube chapters done (D057 §3.9), 36.3 / 36.4 to the backlog. **Phase 46 —
smooth hold outlines** (DECISIONS.md D065; `docs/PHASE46_MANUAL_TEST_PLAN.md`): a new hold's contour smoothed (the slider
«Сглаживание», default 50), every contour drawn as a smooth curve in the Preview, the export and the markup mode; the holds
already marked kept as they are; no format change. **Next: S1 — the release preparation** (D065 §6), the last step of the MVP;
everything after it is development.

**Phase 46 merged** (PR #73, `f15b1cd`, 2026-11-17). **Phase 47 — S1, the release 1.0** (DECISIONS.md D066;
`docs/PHASE47_MANUAL_TEST_PLAN.md`) on `feat/s1-release-1.0`: the owner's minimal FFmpeg recipe merged and extended with NVENC
and the noise reduction filters; the AI models as a separate archive with an installer (the people detector re-exported from
Roboflow's checkpoint — `people-v2`); the portable 1.0.0 with FFmpeg; Phase 45's leftovers; the local test baseline green; a
Windows Sandbox configuration for the clean-machine check. Merged with PR #74 (`d287c16`); the clean-machine check passed on 2026-11-18 in a new Windows account of the owner's PC (Windows Sandbox could not start there: system PnP buses disabled) — A1–A5, A7–A10 and B1–B3 PASS, A6 not confirmed (a GPU present, Occlusion worked instead of its CPU message); the notices accepted as they are.
**Phases 46 and 47 accepted by the product owner on 2026-11-18 — the MVP (S1, release 1.0) is closed.** The GitHub Release
`v1.0.0` is drafted with its assets; the owner publishes it (after the fixes of a few behaviour defects, or as 1.0.1). Everything
after it is development: the UX phase first (1.1), then «Development after the release» below.

**Phase 45 — Audio editing, mixing and clean-up (DECISIONS.md D064, 2026-11-17) — accepted by the product owner on 2026-11-17; PR #72, the merge by the owner after CI.** The
volume line with points and fade handles inside audio clips and video clips with sound, track volume / mute / solo, a master and
a mixer, ducking under a speech track (Silero VAD) with «Закрепить в точки», non-destructive noise reduction (FFmpeg `afftdn`) and
voice enhancement (DeepFilterNet3, local, CPU) cached per file and setting, the comparison with the original sound; the Preview and
the export mix sample for sample alike with a soft clip at −1 dBFS; `project.json` v25. Docs: `docs/PHASE45_AUDIO.md`; manual plan:
`docs/PHASE45_MANUAL_TEST_PLAN.md`.
**Phase 44 — Transform keyframes & canvas snapping (DECISIONS.md D063, 2026-11-17) — accepted by the product owner on 2026-11-17 (PR #71).**
Keyframes of Position X / Y and Scale for a video clip and, independently, for each followed part (the climber's place and
the scale while following), Linear / Ease In / Ease Out / Ease In-Out, a button on the timeline's tool bar, diamonds that
select, drag and delete, Undo / Redo, kept through Trim / Split / moves / Speed and saved (`project.json` v24); Follow's start
and end glide without a jump. The Preview's Move and Scale snap a picture's edges exactly onto the canvas edges (no thin black
lines). «Боулдер»'s plate in any corner, sized by the canvas's shape, the heart rate beside it in the same corner. Manual
plan: `docs/PHASE44_MANUAL_TEST_PLAN.md`.

**Phase 43 — FIT import from any watch (DECISIONS.md D062, 2026-11-16) — accepted by the product owner on 2026-11-17 (PR #70).** One FIT reader
for COROS, Garmin and other watches («Импорт FIT-тренировки…»): what the file contains is used, nothing is refused for its
maker; Garmin's session end and sparse «smart recording» handled; the route's grade and status (Топ / Попытка) read from the
file onto the green areas made from the FIT. Manual plan: `docs/PHASE43_FIT_IMPORT.md` §5.

**Phase 42 — Follow and Occlusion (DECISIONS.md D061, 2026-11-16) — accepted by the product owner on 2026-11-17 (PRs #68, #69).** The frame
follows the chosen climber (no Auto Zoom, no editable camera path); every person in the frame is segmented separately and the
hold outlines are hidden where a person stands in front of them. One background analysis per video file, cached. Needs the
people models (docs/AI_MODEL.md); Occlusion needs a DirectML GPU. Manual plan: `docs/PHASE42_MANUAL_TEST_PLAN.md`.

**Phase 41 — Export UX, Resolution Presets & Project Snapshot Isolation (DECISIONS.md D060, 2026-11-16) — accepted by the product owner on 2026-11-17
(PR #67).** The export runs in the background: the editor stays usable (the job is its own independent snapshot of
the project; the source files are held so they can't be deleted or overwritten meanwhile), the progress window is not modal and
hides into a compact indicator in the status bar, closing the app asks and cancels cleanly, no ffmpeg ever outlives the app.
Unsaved changes are saved first («Сохранить и экспортировать» / «Отмена»). The export resolution: 4K UHD / Full HD / HD / SD at
the canvas's aspect ratio, without changing the canvas. Phase 40's speed unchanged. Manual plan:
`docs/PHASE41_MANUAL_TEST_PLAN.md`.

**Phase 40 — Export Performance (DECISIONS.md D059, 2026-11-10) — implemented; the owner's manual check passed (2026-11-16).** The export's frames
over a named pipe, a bounded pipeline of parallel rasterizers, NVIDIA NVENC H.264 with the libx264 fallback, the profiles
«Быстрый» / «Сбалансированный» / «Высокое качество» / «Пользовательский» with the expected file size. 4K60 ×2.55 (libx264, the
same bytes) / ×3.9 (NVENC); 1080p and vertical ×4.7–5.6. Results: `docs/EXPORT_PERFORMANCE.md`. HEVC / AV1 and NVENC in S1 not
in it.

**Phase 39 — Timeline UX & Multi-Clip Editing (DECISIONS.md D058, 2026-11-10) — accepted by the product owner on 2026-11-17 (PR #65).** The
timeline follows the playhead page by page; the initial zoom shows ten minutes; several clips edited together (background,
Fill / Fit, volume / mute, opacity, the hold outline) in one undo step; marker labels; draggable Position / Scale / Rotation
labels and 5 % percent sliders; «Готово» only on the Preview bar. Then the MVP, then S1. Deferred: D058 §7.

**Phase 38 — UX Improvements before the MVP (DECISIONS.md D057, approved 2026-11-09) — accepted by the product owner on
2026-11-10** (the builds 0.38.1 / 0.38.2 checked by hand; the fixes of D057 §7 in PRs #63 / #64). Next: the decisions on
D057 §4.1 / §4.2, then §4.3, then S1. The order: Phase 38
→ a target build → the owner's practical check and its fixes → a decision on the items checked on the build and on the UX
backlog → a decision on the large functions → **S1 / Phase 30** (the technical preparation of the distribution). The MVP
(the product's readiness for use) and S1 (the distribution's technical readiness) are different stages. The scope 2.1–2.15:
the Inspector in collapsible sections, several files from the Media Browser (Ctrl+A there, by recording time, one Undo), the
clip's context menu, the window layout kept, Shift+click ranges, FU-PF.1, a blurred background per clip (`project.json` v19),
a settings window with the heart-rate display offset (−60 s), YouTube timestamps, the timeline's scroll bar and wheel, a drop
on an occupied place, live Preview scrubbing, frame stepping by the source's frame rate, hold proposals off by default.
Record: D057; manual plan `docs/PHASE38_MANUAL_TEST_PLAN.md`. **Phase H:** its goal is covered by Phase 38; its former scope
is not restored. **Phase 32** leaves the active plan (a distant idea); **WASTED** is removed from the plan and the backlog.
Kept apart: Step 35.4's C5, Phase 31's D3 / C5, R10, the HDR visual check, the NOT RUN rows
of Phases 23 / 25, the remaining S1 checks.

**State on 2026-11-03** (`main` at `1640996`, the merge of PR #33; `project.json` v12; the table of every phase:
`docs/DEVELOPMENT_PLAN.md`, "Official phases"). The **complete phases** (merged and accepted) are **1–29, 31 and 37** (Phases 31
and 37 accepted on 2026-11-04, Phase 31 with D3 and C5 deferred); the **highest phase number in use is 37**.

- **Phase 37** — preliminary route starts from a COROS FIT and the global start calibration (D051, approved 2026-11-03):
  **implemented and merged** with PR #33 (`1640996`; CI green on the pull request and on `main`), `project.json` v12;
  D051 A1–A15 checked automatically on 2026-11-04 (`docs/PHASE37_MANUAL_TEST_PLAN.md`, «Automated acceptance»): all PASS, A10 measured; **accepted by the product owner on 2026-11-04** on that evidence. Record: `docs/PHASE37.md`.
- **Phase 35** — the import of COROS trainings and the heart rate in the video (D049 / D050): **in `main` in part, not
  complete.** Steps 35.0–35.2 done (35.2 accepted), 35.4 implemented (v11; C1–C14 automated 2026-11-04 — PASS, C5's real re-export manual); 35.3 in part — the formal
  evaluation 35.3d gave «B6 not met» (0 of 13 climbs within `τ`, drift −22.4 s), an experimental result, not a confirmation
  of the method; **35.3e awaits the product owner's decision** and is not in the near plan; **35.5 (the heart-rate overlay)
  implemented and accepted by the product owner on 2026-11-03** (О1–О15 PASS on `593b6a2`; v13; merged with PR #35 as `5c5cb7f`);
  **35.6 done and accepted** — 35.6a (D055, v16, PR #50) and **35.6b accepted by the product owner on 2026-11-09** together
  with D056 (PRs #51–#54, v17 / v18); **open: 35.4's acceptance** (C5's real re-export manual) and 35.3's sub-steps. Steps
  35.0–35.4 reached `main` with PR #33, together with Phase 37. Record: `docs/PHASE_COROS.md`.
- **Phases 32–34** — D048 (approved 2026-10-28, merged in PR #32): 32 (the route selection at `T`) paused / deferred; 33
  (the timing model, v10) and 34 (the overlay strip, variant B) implemented; accepted by the product owner on 2026-11-17.
- **Phases 30 and 31** — both merged through PR #31. Phase 30 technically complete, its full S1 acceptance open.
  **Phase 31 accepted by the product owner on 2026-11-04 with two deferred checks (D3 — 500 holds, impractical by hand; C5 — 1080p, the owner works on 4K)**; every other check PASS (automated, PR #38, and the owner by hand). **R2 → E** (the outlines following the camera) — its camera-motion part merged in PR #31; its completion (D052: K1 deferred,
  K2 WARN, K3 PERSIST, D4 cache, E-1…E-7) implemented 2026-11-08, the accuracy bound (3 px at 1920) approved 2026-11-08; merged into `main` on 2026-11-08 (PR #42, `2a8a2f9`) and **technically accepted by the product owner on 2026-11-08**; the manual plan `docs/R2E_MANUAL_TEST_PLAN.md` closed as not needed by the product owner on 2026-11-17 (its checks covered by the Phase 42 manual checks) —
  unnumbered.
- **Phase 36** — the session summary and the YouTube chapters: a specification draft outside `main`, no decision.

**Priorities (the product owner, 2026-11-08, on `docs/ROADMAP_AUDIT_2026-11-08.md`):** 1) Step 35.6 — *done and accepted
on 2026-11-09 (35.6b with D056)*; 2) Phase 30 / S1 — the next major milestone, incl. the clean-environment
validation and the remaining release requirements; 3) H after S1; 4) R4 (Motion Tracking Camera research) deferred until
then. Human occlusion stays deferred; Motion Tracking Camera stays Future / Backlog. *(Superseded on 2026-11-09 by D057 §1:
Phase 38 first, S1 after the MVP.)*
Open alongside: Step 35.4's acceptance (C5). *(Phases 33 / 34 accepted and the R2 → E manual plan closed by the product owner
on 2026-11-17.)*

**Next (the product owner's direction of 2026-11-03, DECISIONS.md D050): Step 35.5 — the heart-rate overlay** (implemented
and accepted on 2026-11-03, merged with PR #35), then 35.6, Phase 35's closeout. It is not combined with an export of time codes: the time-code export (Phase 36's YouTube chapters)
stays a separate item until its original intent and its relations to the other phases are clarified. Step 35.3e is not
taken up without a separate product decision, and it is not replaced by recognising attempts from the climber's movement
in the video.

## Previous

Phase 29 — ready-made visual templates and the music scenario (D042 Phase C, refined by the product owner on 2026-10-21;
DECISIONS.md D045 — **approved 2026-10-21**). The colour effects of the first draft are dropped: five
templates made for bouldering videos — REC / Camcorder, VHS / Analog tape, «Боулдер» (a compact route / grade plate with
a manual TOP / ПОПЫТКА status; the broadcast-style layout kept only as a future «Соревнование»), Highlight («Хайлайт») —
and an audit of the existing music path with no new audio functions. WASTED (a GTA V reconstruction) was prototyped and
**deferred on 2026-10-21** (its sound accent unsatisfactory, no suitable sound chosen): not in Phase 29, not blocking it;
its materials archived locally (D045 §15). Branch `feat/phase-29-templates` from `origin/main` `4f0e66a` (the merge
of PR #29). Step 29.0 (documentation) done; Step 29.1 — research and prototypes outside the product code — prototypes
rendered on the product owner's gym clips (horizontal and vertical, with animated hold outlines; local in
`VideosForTest/Phase29_Step29.1`); REC, VHS, «Боулдер» and Highlight accepted at the gate; the reduced scope approved by
the product owner on 2026-10-21 (D045 §16). Steps 29.2–29.6 done by Claude on 2026-10-21: the music audit (no defect), the
four templates (`project.json` v9, Preview = export, no change of the audio); gates Release / Debug `--no-incremental
-warnaserror` 0 / 0, the full suite 4499 / 3 / 0, heavy 4502 / 0 / 0, three `--blame-hang` runs clean. After the product
owner's manual check (2026-10-21) the text of «Боулдер» / «Хайлайт» centred by the glyph metrics, the route and the status
as two blocks, and the status moment `StatusAt` set from the playhead (D045 §17). **Accepted by the product owner on
2026-10-22; merged into `main` as `e28a9d3` (PR #30, 2026-10-22), CI green on the pull request.** Not part of Phase 29: hold tracking, camera motion compensation, contour smoothing and occlusion are not part of Phase 29 — to be researched and scoped separately after it. Steps:
`docs/DEVELOPMENT_PLAN.md`, "Phase 29 — Visual templates and the music scenario: steps"; manual plan
`docs/PHASE29_MANUAL_TEST_PLAN.md` (part B — the music audit).

Phase 27 — text animation and readability (D042 Phase A; **accepted by the product owner 2026-10-20; merged as `36a1a58`, PR #28, 2026-10-21**; DECISIONS.md D043, accepted 2026-10-20 with the
answers Q1–Q6; branch `feat/phase-27-text-animation` from `41dadf2`, the merge of PR #27). Appearance / disappearance of a
text clip (Нет, Проявление, Выезд with four directions, Увеличение 70–100 %, 0.1–3 s — the durations are the clip's fades),
an outline and a background (each on its own), colour swatches, a 3 × 3 placement grid (the free move in the Preview kept),
bold, defaults for a caption (white bold, bottom centre, a black 60 % background, Выезд снизу 0.4 s / Проявление 0.3 s);
v6 texts look exactly as before; `project.json` v7. Steps: `docs/DEVELOPMENT_PLAN.md`, "Phase 27 — Text animation and
readability: steps"; manual plan `docs/PHASE27_MANUAL_TEST_PLAN.md`. Steps 27.0–27.6 done (27.1: variant B chosen by the
product owner; verified by Claude 2026-10-20: Release / Debug `--no-incremental -warnaserror` 0 / 0, the full suite 4164 / 2
/ 0, heavy 4166 / 0 / 0, three blame-hang runs clean, a v6 project's texts byte-identical with the Phase 26 code, the
manual plan run in the real app with its NOT RUN parts named); **accepted by the product owner (2026-10-20)**; merged
into `main` as `36a1a58` (PR #28, 2026-10-21).

Phase 28 — the transition library (D042 Phase B; **accepted by the product owner 2026-10-21; merged as `4f0e66a`, PR #29, 2026-10-21**; DECISIONS.md D044, approved 2026-10-20 with the answers
of its §11): Наплыв, Затемнение, Вспышка, Наезд, Сдвиг (no Wipe; Push without motion blur); durations in seconds stored as
whole frames; a 1.0 s minimum between the peaks of Flash / Dip to black; `project.json` v8. Branch
`feat/phase-28-transitions` from Phase 27's accepted tip `3c45c9d` (variant B): Phase 28's pull request only after Phase 27
is merged; if Phase 27 changes before its merge, no rebase on Claude's own — the difference is reported with a safe
synchronisation plan first. Steps: `docs/DEVELOPMENT_PLAN.md`, "Phase 28 — Transition library: steps"; manual plan
`docs/PHASE28_MANUAL_TEST_PLAN.md`. Step 28.0 done (documentation only); Step 28.1 — the visual check of Zoom and Flash on
the product owner's gym clips, a gate — done and accepted (2026-10-20: Zoom `K = 1.25` 0.3 s and Flash 0.2 s as specified;
D044 "Refined in Step 28.1"). Step 28.2 — the model, `project.json` v8 and the Core rules — done (2026-10-20: Release /
Debug `--no-incremental -warnaserror` 0 / 0, the full suite 4264 / 2 / 0, heavy 4266 / 0 / 0, three blame-hang runs clean).
Steps 28.3 (rendering), 28.4 (the interface) and 28.5 (verification) done on 2026-10-20: Release / Debug `--no-incremental -warnaserror` 0 / 0; the full suite 4331 / 2 / 0 (Core 1277, Timeline 894, Project 524, UI 857, Export 108, Rendering 147, Video 354, ExportEndToEnd 146 + 2, Vision 24); `AIVE_HEAVY_TESTS=1` 4333 / 0 / 0; three `--blame-hang --blame-hang-timeout 5m` runs 4331 / 2 / 0 each, no hang, no dump; Preview = export
byte for byte for every type and direction (real ffmpeg); v7 dissolves byte-identical with the Phase 27 code and a v7 project
saved again differing only in `formatVersion`. After the product owner's real-app run (2026-10-20 / 21): D1–D8 fixed, and an
export whose Dissolve or Push lacks source frames is refused (D025 §4 changed by the product owner, D044); gates Release / Debug `--no-incremental -warnaserror` 0 / 0; the full suite 4417 / 2 / 0; `AIVE_HEAVY_TESTS=1` 4419 / 0 / 0; three `--blame-hang` runs 4417 / 2 / 0, no hang, no dump; the
real-app re-run in the manual plan (what remains NOT RUN is named there). Accepted by the product owner on 2026-10-21 at
`fd2e04b` (the NOT RUN rows and the known limits documented); merged into `main` as `4f0e66a` (PR #29, 2026-10-21).

Phase 26 — vertical video and framing (**merged**; PR #27 merged into `main` as `41dadf2` on 2026-10-20, CI green on the pull request; DECISIONS.md D041, 2026-10-20; branch
`feat/phase-26-vertical-video` from `58c48cb`, the merge of PR #26). The first video of an empty project with the default
canvas offers a canvas of its shape and orientation (a dialog; one Undo step; no offer when the orientation is unknown);
«Заполнить кадр» / «Вписать в кадр» write a computed Scale into a video or image clip (the Inspector and the clip's context
menu; one Undo step each; no persistent mode); `project.json` stays v6. Steps: `docs/DEVELOPMENT_PLAN.md`, "Phase 26 —
Vertical video and framing: steps"; manual plan `docs/PHASE26_MANUAL_TEST_PLAN.md`. Steps 26.0–26.4 done (verified by Claude
2026-10-20: Release / Debug `--no-incremental -warnaserror` 0 / 0, the full suite 4020 / 2 / 0, heavy 4022 / 0 / 0, three
blame-hang runs clean, `project.json` v6 byte for byte with `58c48cb` in `ru` and `en`, the manual plan run in the real app
with the product owner's Vivo / Huawei clips, its NOT RUN parts named); **accepted by the product owner on 2026-10-20**.

Phase 25 — technical backlog and small UX improvements (**merged**; PR #26 merged into `main` as `58c48cb` on 2026-10-19,
CI green on the pull request; DECISIONS.md D040, 2026-10-19; branch
`feat/phase-25-backlog-ux` from `d3df0ba`, the merge of PR #25). `appsettings.json` read from the application's folder
(FU-24.2), the marker navigation status (FU-21.1), the hold markup mode left on its own (FU-22.1), sliders for Fade In / Out
and the hold line width (FU-24.1 in part), icons on the timeline's tool bar, the Phase 24 manual gaps; `project.json` stays
v6. Steps: `docs/DEVELOPMENT_PLAN.md`, "Phase 25 — Technical backlog and small UX improvements: steps"; manual plan
`docs/PHASE25_MANUAL_TEST_PLAN.md`. Steps 25.0–25.6 done (verified by Claude 2026-10-19: Release / Debug `--no-incremental
-warnaserror` 0 / 0, the full suite 3910 / 2 / 0, heavy 3912 / 0 / 0, three blame-hang runs clean, `project.json` v6 byte for
byte with `d3df0ba` in `ru` and `en`, the manual plan run in the real app with its NOT RUN parts named); FU-21.1 fixed, FU-22.1
not reproduced, FU-24.2 fixed, FU-24.1 in part; **accepted by the product owner on 2026-10-19 — PASS WITH NOTES** (the NOT RUN
rows stay as they are); FU-25.1 and FU-25.2 fixed afterwards on the branch at their request and accepted.

Phase 24 — Russian localization and interface polish (**merged**; PR #25 merged into `main` as `d3df0ba` on 2026-10-19, CI
green on the pull request and on `main`; DECISIONS.md D039, 2026-10-19; branch `feat/phase-24-localization` from `c652667`).
The whole interface in Russian — English the neutral language of the resources, Russian chosen by `App:Language` in
`appsettings.json`, no switch in the interface — including the service layer's messages; guard tests against untranslated
text; the layout checked at 1024 × 640 and 1440 × 900; vector icons for the frequent commands; sliders for Opacity and
Volume; `project.json` stays v6. Steps 24.0–24.8 done (verified by Claude 2026-10-19: Release / Debug `--no-incremental
-warnaserror` 0 / 0, the full suite green, `project.json` v6 byte for byte with `c652667`, the manual plan run in the real
app at 1024 and 1440 px with the parts not reached marked "auto only"); **accepted by the product owner on 2026-10-19**.

Phase 23 — direct Move, Scale and Crop in the Preview (**merged**; PR #24 merged into `main` as `c652667` on 2026-10-19;
DECISIONS.md D038, 2026-10-16; branch `feat/phase-23-preview-transform` from `1aaedc8`, the merge of PR #23). Two tools in
the Preview's bar: Move (drag the selected clip; its frame's corner handles scale it proportionally around its centre) and
Crop (eight handles; anchored — the visible picture stays in place, the scale and position compensate); a click selects the
topmost layer; one undo step per gesture, Esc cancels it without a trace; only while paused, never during an export; the
Inspector's crop unchanged; `project.json` stays v6. Steps 23.0–23.7 done (verified by Claude 2026-10-19: gates green, the
manual plan run in the real app — 23 / 24 PASS, row 23 NOT RUN); **accepted by the product owner on 2026-10-19 with the
status PASS WITH NOTES**.

Phase 22 — timeline selection, snapping and making room (**merged**; PR #23 merged into `main` as `1aaedc8` on 2026-10-16; DECISIONS.md D037, 2026-10-15; branch
`feat/phase-22-timeline-ux` from `7318ba8`, the merge of PR #22). Ctrl+A, Esc, a marquee and "1 of N selected"; a magnet
that never makes an overlap, also for a drop from the Media Browser (a new clip on an empty track at 0); the placement
edits (move, nudge, drop, Paste, Duplicate, + Text) push the clips on the right by the overlap instead of being refused —
on one track, a partner follows or the whole edit is refused, a dissolve of untouched clips never opened, one undo step; a
collision on the left still refused; Alt+arrow nudges; auto-scroll while dragging; `project.json` stays v6. Steps
22.0–22.6 done (closeout by Claude 2026-10-16: gates green, the manual plan run in the real app, all rows PASS); **accepted
by the product owner on 2026-10-16**. Steps:
`docs/DEVELOPMENT_PLAN.md`, "Phase 22 — Timeline selection, snapping and making room: steps"; manual plan
`docs/PHASE22_MANUAL_TEST_PLAN.md`.

Phase 21 — animation of the hold outlines (**merged**; PR #22 merged into `main` as `7318ba8` on 2026-10-15; accepted 2026-10-15 — main functionality checked by the product owner in the
real app; DECISIONS.md D036, 2026-10-15; branch `feat/phase-21-hold-animation` from
`a657bff`). With "Animate" on, a clip's hold
contours are hidden before a start bound to the source time, appear one by one (Bottom to top by default, or the marking
order) every Interval with an appear fade, stay, and disappear together with a fade after a set time — or stay to the
clip's end; computed on timeline frames in `PlaybackSnapshot.LayersAt`, so the Preview and the export agree on every
frame; one undo step per change (one setting merges); `project.json` v6 (v5 read without animation); in the markup mode
every contour is outlined dashed so hidden holds stay editable (D035 unchanged). Steps: `docs/DEVELOPMENT_PLAN.md`,
"Phase 21 — Animation of the hold outlines: steps"; manual plan `docs/PHASE21_MANUAL_TEST_PLAN.md`.

Phase 20 — manual correction of hold contours (**merged**; PR #21 merged into `main` as `a657bff` on 2026-10-15; DECISIONS.md
D035): in the markup mode a selected hold shows handles — drag, Alt+click to add, Delete / double-click to remove (at least
three), no self-crossing; one undo step per gesture; `project.json` stayed v5.

Phase 19 — AI hold markup (**merged**; PR #20 merged into `main` as `2d0a10b` on 2026-10-15, CI green; DECISIONS.md D034,
specification revision 5). On a paused frame of a video clip the user clicks holds; SAM 2.1 Large (pinned model
`sam2.1-large-v1`, ONNX, local only, DirectML with a CPU fallback) returns their real contours; confirmed holds are drawn
over the clip for its whole duration as one route outline, identical in the Preview and the export; `project.json` v5.
Criterion 10 on the E1 set: 156/164. Steps: `docs/DEVELOPMENT_PLAN.md`, "Phase 19 — AI hold markup: steps"; manual plan
`docs/PHASE19_MANUAL_TEST_PLAN.md`.

Phase 18 — HDR → SDR of phone footage (**complete**; PR #19 merged into `main` as `c29a767` on 2026-10-14, CI green;
still open: the product owner's visual check of the S1 export and PQ on real PQ footage; DECISIONS.md D033 with Revision R1, product owner decisions of 2026-10-13 / 14). HDR video —
HLG and PQ, BT.2020, 10 bit; Dolby Vision 8.4 and HDR Vivid by their HLG base layer — converted to the editor's SDR
picture by one exact rule — S1 since Revision R1: scene light (PQ through the inverse BT.2100 OOTF), BT.2020 → BT.709,
gamut compression, exposure, mobius on max RGB, the BT.709 OETF — as an application-generated 65³ LUT, the same for the Preview, the thumbnails and the export; SDR media decoded
byte for byte as before; colour metadata read and kept as optional properties (`project.json` stays v4). Step 18.1
(pre-flight: the product owner's 13 HDR files measured, tone-mapping variants compared, the zimg OOTF finding) and Step
18.2 (sync after the merge, D033, the steps, the manual plan's skeleton) done on 2026-10-13; the implementation
(18.3–18.8) approved by the product owner on 2026-10-13 and done: closeout Step 18.8 on 2026-10-13 — the gates green
(at `ff57787`: passed 3150, skipped 2, failed 0; heavy 3152 / 0 / 0; three blame-hang runs clean; on the final
`9c8785e`: build -warnaserror Release / Debug 0 / 0, passed 3151, skipped 2, failed 0), the real-app run with the product
owner's footage, the regression against the Phase 17 build (an SDR project's default export byte for byte); the product
owner's visual check of the L2 export **failed** (too bright, washed out) → D033 Revision R1 (2026-10-13 / 14): the rule
S1 chosen on a phone-made SDR reference, Steps 18.9–18.12 done (S1 in Core, the HLG criteria refined after the LUT
accuracy study, thumbnails and LUTs keyed by the colour rule, the real footage, closeout: build -warnaserror Release / Debug 0 / 0; passed 3196, skipped 2, failed 0; three blame-hang runs the same; heavy 3198 / 0 / 0; git diff --check clean). HLG
measured on the product owner's 13 clips; PQ not verified on real PQ footage; the product owner's visual check of the S1
export open. Steps and acceptance criteria: `docs/DEVELOPMENT_PLAN.md`, "Phase 18 — HDR →
SDR of phone footage: steps"; manual plan `docs/PHASE18_MANUAL_TEST_PLAN.md`.

Phase 17 — Audio editing, branch `feat/phase-17-audio-editing` (from `79e4e78`, `main` after the merge of PR #17). Scope
(product owner, 2026-10-08, DECISIONS.md D032 — variant A of the Phase 17 pre-flight, the D side of D031 §3): Unlink Audio
(a video clip's sound becomes an independent `AudioClip` of the same asset), Link (an explicit link of a video clip and an
audio clip, edited as one where an edit touches both), J / L cuts, sound-only Insert / Overwrite from the Source viewer,
audio split / trim / fades, audio crossfades on audio tracks (1 s by default, linear, limited by the handles), the ripple of
linked clips; every edit one undo step, refused as a whole when a locked partner would change; Preview ↔ export parity;
`project.json` **v4** (v3 opens unchanged in meaning and is saved as v4; no v4 → v3). The base model stays D008's
`VideoClip` with its own sound. Out: ducking, keyframes, speed ramps, waveform work, a mixer, volume automation, a separate
stabilization phase. Step 17.1 (pre-flight) and Step 17.2 (sync after the merge, D032, the Phase 17 steps, the manual
plan's skeleton) done; AQ1–AQ13 answered as proposed; Steps 17.3 (model and `project.json` v4), 17.4 (Unlink Audio, Link,
Unlink), 17.5 (linked editing), 17.6 (audio crossfades), 17.7 (sound-only Insert / Overwrite) and 17.8 (UI) done. **Phase 17
complete** on its branch: Step 17.9 closeout on 2026-10-12 — the real-app run (one layout defect found and fixed: the
toolbar at 1024 px), the regression against the Phase 16 build (a Phase 16 save saved again differs only in
`formatVersion`, the default export byte for byte, a v4 file refused by Phase 16), the gates green (passed 3030, skipped
2, failed 0; heavy 3031 / 0 / 0; after the independent review's test fixes and the product owner's Ripple Delete change of
2026-10-12: a linked pair closes both tracks by its target clip's length). R10 (a real audio device): an open manual check,
not blocking the pull request. Accepted; PR #18 merged into `main` as `fa96468` (2026-10-13, its tree
identical to `1564c02`), CI green (checked by the product owner). Steps and
acceptance criteria: `docs/DEVELOPMENT_PLAN.md`, "Phase 17 — Audio editing: steps"; manual plan
`docs/PHASE17_MANUAL_TEST_PLAN.md`.

Phase 16 — Source viewer & three-point editing, branch `feat/phase-16-source-viewer` (from `1bdeb95`, `main` after the
merge of PR #16). Scope (product owner, 2026-10-08, DECISIONS.md D031): a Source mode of the Preview panel playing one
video or audio asset, a source In / Out as unsaved session state, Insert (`,`) and Overwrite (`.`) of the source range at
the timeline playhead on the target track (ripple of the target track only), one undo step each; picture and sound of a
video file stay one clip — unlinking, J / L cuts and audio crossfades stay out (the A ↔ D boundary). `project.json` stays
v3. **Phase 16 complete** on its branch: Steps 16.1–16.6 done (`392db82`, `cb50435`, `22d2ef4`), Step 16.7 closeout on
2026-10-08 — the real-app run (one focus defect found and fixed, `ac0e3ac`), the regression against the Phase 15 build
(a Phase 15 save opened and saved byte for byte, the default export byte for byte), an independent review and its
corrections (`2216865`), the gates green (passed 2894, skipped 2, failed 0 after the second review's test). Accepted; PR
#17 merged into `main` as `79e4e78` (2026-10-08), CI green on the pull request (run 37776542826) and on `main` (run
37778354822).
Steps and acceptance criteria: `docs/DEVELOPMENT_PLAN.md`, "Phase 16 — Source viewer & three-point editing: steps"; manual
plan `docs/PHASE16_MANUAL_TEST_PLAN.md`.

Phase 15 — Editing tools, branch `feat/phase-15-editing-tools` (from `7200976`, `main` after the merge of PR #14). Scope
(product owner decisions of 2026-10-07, DECISIONS.md D030): track controls — mute, hide, lock (15.3); trim to the
playhead, plain and ripple, `Q` / `W` (15.4); ripple trim by dragging an edge (15.5); slip (15.6); a timeline In / Out
range — `I` / `O`, loop over the range, range export — as **unsaved session state** (15.7); a new text clip's
`FontSize = 48 × canvasHeight / 1080` and the audio status reset after the sound returns (15.8); closeout (15.9).
`project.json` stays v3 with no new property. Steps 15.1 (pre-analysis) and 15.2 (sync after the merge, scope
formalization, `d1296be`) accepted (2026-10-07); Step 15.3 (track controls: mute / hide / lock in the track header, one
undo step each, mute / hide allowed on a locked track — Q13, `1d26165`) accepted; Step 15.4 (trim to the playhead: Q / W,
Shift+Q / Shift+W ripple; dissolves kept — Q1, Q2, Q4, Q5, Q6, `f122c9a`) accepted; Step 15.5 (ripple trim by Shift +
edge drag, the same planner as Shift+Q / Shift+W — Q3, `efecd24`) accepted; Step 15.6 (slip: Alt + body drag, only the
source mapping changes — Q12, `aa94da0`) accepted; Step 15.7 (In / Out range: I / O, the ✕, loop over the range, range
export with its own preflight — Q7–Q11, Q16 — and the stale audio status fix, Q15, `46eae30`) accepted; Step 15.8 (a new
text's font size `48 × canvasHeight / 1080`, no clamp — Q14, `f9a2253`, review corrections `9de14c6`) accepted.
**Phase 15 complete** — Step 15.9 (final verification & closeout) done on 2026-10-08: build `--no-incremental
-warnaserror` Release and Debug 0 / 0; the full suite, `AIVE_HEAVY_TESTS=1` and three `--blame-hang-timeout 5m` runs
green (counts in `progress.md`); `git diff --check` clean; R1–R9 of the manual plan run in the real app (R10's audio
device part not run: it needs a physical audio-output interruption); the R2 run found a still-image decode defect (a long
image clip entered far into it: range export failed, Preview placeholder) — fixed in the closeout (D030). Accepted; PR
#15 merged into `main` as `a3793a4` (2026-10-08), CI green on the first attempt on the pull request (run 37743022102) and
on `main` (run 37743623800). The follow-up Preview fix (a playhead parked past the end) merged as PR #16 (`1bdeb95`).
Scope and acceptance criteria: `docs/DEVELOPMENT_PLAN.md`, "Phase 15 — Editing tools: steps"; manual plan
`docs/PHASE15_MANUAL_TEST_PLAN.md`.

Phase 14 — Stabilization / technical debt, branch `feat/phase-14-stabilization` (from `ed40b74`, `main` after the merge
of PR #13). **Complete**: accepted by the product owner; PR #14 merged into `main` as `7200976` (2026-10-07), CI green on
the first attempt on the pull request (run 37590085671) and on `main` (run 37590661647) — the D029 §5 measure met, the
D028 §8 flaky-test policy closed. Steps 14.1–14.7 accepted by the product owner; Step 14.8 (final verification & closeout) done on
2026-10-07 — build `--no-incremental -warnaserror` Release and Debug 0 / 0; the full suite 2600 passed, 2 skipped (only
the two 4K scenes), 0 failed; three `--blame-hang` runs 2600 / 2 / 0 each, no hang, no dump; with `AIVE_HEAVY_TESTS=1`
2602 passed, 0 skipped, 0 failed; R1–R5 of `docs/PHASE14_MANUAL_TEST_PLAN.md` passed against the Phase 13 build (a Phase 13
project opens and saves byte for byte; the default export, the saved files and an every-property export identical to
Phase 13's; autosave / recovery; ffmpeg found / missing). Goal (product owner, D029): a more deterministic CI and less
technical debt **without any change of the user functionality**. Delivered: 14.2 sync & D029 (`0a50fe5`) · 14.3 the
autosave timer — a production fix of a tick that a callback queued before `Stop` could start, `TimeProvider`, deterministic
tests (`ed35f1f`) · 14.4 the ffprobe / PATH-probe tests independent of the app's limits, which stay 5 s / 20 s / 20 s
(`0a4e6fe`) · 14.5 on-grid test helpers with a guard, the NUL escape (`b8e6aac`) · 14.7 the empty `src/Effects` project
removed (`90caae9`) · 14.8 closeout. 14.6 (a canvas-relative font size of a new text clip, the status after an audio
device returns) **not taken — out of scope** (both taken into Phase 15, D030 §9).

Phase 13 — Project & export settings, branch `feat/phase-13-project-export-settings` (from `c0cb600`, `main` after the
merge of PR #12). **Complete**: accepted by the product owner on the Step 13.10 verification (closeout `7d4f6d8`); PR #13
merged into `main` as `ed40b74` (2026-10-06), CI green on the pull request. The first CI run on `main` after the merge
(run 37470605596) failed on one known flaky test —
`ExecutableLocatorTests.RealLocator_FirstCallCancelledMidProbe_SecondCallStillFindsFfmpeg` (`Assert.NotNull() Failure:
Value is null` after 7 s: the 5 s PATH probe, D028 §8); recorded in `progress.md`, its fix is Phase 14 Step 14.4. Steps 13.1–13.9 accepted by the product owner (`226c7f2` … `5c01aed`); Step 13.10
(final verification & closeout) done on 2026-10-06 — build `--no-incremental -warnaserror` 0 / 0; the full suite
2585 passed, 2 skipped (only the two 4K scenes), 0 failed; three `--blame-hang` runs 2585 / 0 / 2 each, no hang, no
dump; the full suite with `AIVE_HEAVY_TESTS=1` 2587 passed, 0 skipped, 0 failed; R1 (a Phase 12 project opens with the default export settings and saves byte for byte as Phase 12 wrote it),
R2 (export settings applied, undone, redone and used by a real export: `crf=28.0`, `subme=8`, `-b:a 320000`) and R3
(Phase 11–12 features at 1080 × 1080 / 30 fps) passed in the real app. What it delivers (DECISIONS.md D028): the canvas size
and the frame rate as project settings (undoable; positions and font sizes scale with the canvas; D007's re-grid on a
rate change, FR-1); export settings — quality (CRF 14 / 18 / 23 / 28), libx264 preset (fast / medium / slow), AAC 128–320
kbps — in the Project Settings dialog (a change from the Step 13.2 plan, which had them in the export flow), saved as the
optional `settings.export` of `project.json` v3 (a project without it: the default = the Phase 12 output); L1-c decided
(per-level bounds on the codec's own error, the level order, flat colour; the measurement kept in the suite); the
Phase 8–12 export / parity criteria unchanged. Steps 13.3 model & format · 13.4 canvas · 13.5 frame rate · 13.6 project
settings UI · 13.7 export settings core · 13.8 L1-c · 13.9 export settings UI · 13.10 closeout — details in
`docs/DEVELOPMENT_PLAN.md` and `progress.md`.

Phase 12 — Editing essentials, branch `feat/phase-12-editing-essentials` (from `47ed2fa`, `main` after the merge of
PR #11). **Complete**: accepted by the product owner on the Step 12.9 verification (closeout `6761c1d`); PR #12 merged
into `main` as `c0cb600` (2026-10-05), CI green (recorded at Step 13.2, 2026-10-06). Step 12.9 (final verification &
closeout) done on 2026-10-05 — build `-warnaserror` 0 / 0; the full suite 2324 passed, 2 skipped (only the two 4K scenes), 0 failed; three `--blame-hang` runs 2324 / 0 / 2, no
hang, no dump; the 4K scenes with `AIVE_HEAVY_TESTS=1`: ExportEndToEnd 90 / 90; the Phase 12
manual plan in the real app (30 scenarios passed, 2 partly, 2 not reproducible by hand and covered by automated tests),
R1 (a project saved by the Phase 11 build, opened and saved by Phase 12: v3, unchanged), R2 (the export manual plan's UI
and file scenarios) and R3 (relink, recent projects, fade, dissolve) passed; CI green on PR #12. Scope from the
product owner decisions of 2026-10-05, recorded in DECISIONS.md D027: track delete / reorder, removing media from the project, ripple delete and close gap (dissolves of removed clips removed, the others kept,
none created), copy / paste / duplicate of clips, markers on the timeline, and the fix of New during a running import;
`project.json` stays v3; L1-c stays open. Steps 12.3 tracks · 12.4 media removal · 12.5 ripple · 12.6 copy / paste /
duplicate · 12.7 markers · 12.8 import / New · 12.9 closeout — scope and acceptance criteria in
`docs/DEVELOPMENT_PLAN.md`. Step 12.1 (audit) accepted (2026-10-05); Step 12.2 (sync after the merge, scope
formalization, documentation only) accepted (2026-10-05); Step 12.3 (tracks: delete and reorder, undoable; the last
track and locked tracks kept) accepted (2026-10-05; build 0 / 0, 2237 passed, 2 skipped, three `--blame-hang` runs
clean, `5bcdcbb`); Step 12.4 (removing media from the project, undoable, with its clips after a confirmation)
accepted (2026-10-05; build 0 / 0, 2255 passed, 2 skipped, three `--blame-hang` runs clean, `097e555`); Step 12.5
(ripple delete of the selected clips and close gap, undoable) accepted (2026-10-05; build 0 / 0, 2279 passed, 2
skipped, three `--blame-hang` runs clean; a real export after a ripple matches its Preview; `a2f8c7c`); Step 12.6 (copy /
paste / duplicate of clips, undoable, Ctrl+C / Ctrl+V / Ctrl+D) accepted (2026-10-05; build 0 / 0, 2304 passed, 2
skipped, three `--blame-hang` runs clean; the header checked at 1024 and 1440 px, the Copy button removed for 1024 px;
`518730c`); Step 12.7 (markers: add / remove at the playhead, drawn on the ruler, previous / next, snapping) accepted
(2026-10-05; build 0 / 0, 2319 passed, 2 skipped, three `--blame-hang` runs clean; the marker buttons checked in the
real app at 1024 and 1440 px; `5a7edae`); Step 12.8 (an import belongs to the project it started in: New / Open /
Recover meanwhile adds nothing) accepted (2026-10-05; build 0 / 0, 2324 passed, 2 skipped, three `--blame-hang` runs
clean; the real race not reproducible by hand; `d467a84`). Step 12.9 closeout. Details: `progress.md`.

Phase 11 — Media relink & recent projects, branch `feat/phase-11-relink-recent-projects` (from `2e758f1`, `main` after
the merge of PR #10). **Complete**: accepted by the product owner on 2026-10-05 on the Step 11.9 local verification
(closeout `ca20352`); PR #11 merged into `main` as `47ed2fa` (2026-10-05), CI green. Not run: optional export scenario 9
and the "without ffmpeg" check; export scenario 14 checked by decoding the 8 outputs, not watched in a player; L1-c
stays open, outside Phase 11. Scope from the product owner decisions PO-1…PO-9 (2026-10-01), recorded in DECISIONS.md D026:
re-checking media availability during the session (window activation, throttled; before the export and the relink),
relink of missing media only (undoable; hard rejects and warnings; allowed without ffprobe), a batch relink of files with
the same name in the chosen folder, and `Recent ▾` (10 entries) next to Open. Steps 11.3 re-check · 11.4 relink core ·
11.5 batch search · 11.6 relink UI · 11.7 recent projects core · 11.8 recent projects UI · 11.9 closeout — scope and
acceptance criteria in `docs/DEVELOPMENT_PLAN.md`.

Step 11.1 (audit) and Step 11.2 (scope formalization, documentation only, `ba6762e`) accepted (2026-10-01); Step 11.3
(media availability re-check: on window activation, throttled to 3 s with a trailing check, and before the export; files
gone or back during the session become offline / online with their analysis, thumbnail and waveform restarted, `db0feba`)
accepted (2026-10-01; automated, and the manual scenarios 1–6 passed in the real app). Step 11.4 (relink core: check →
confirmation → apply as one undoable step, hard rejects and warnings, ffprobe unavailable allowed / probe failure
rejected, the old file's thumbnail and waveform dropped) accepted (2026-10-01, `0e002dc`); its UI follows in 11.6.
Step 11.5 (batch search: one folder, its own files, exact names ignoring case, a shared name given to none, every match
through the 11.4 check, a summary, the confirmed items applied as one undoable step, re-validated) accepted (2026-10-01,
`4180b4a`). Step 11.6 (relink UI: Relink… and Find Missing… in the Media Browser for offline media, the confirmations,
the offer to search after an applied relink, the `EditingLock`) accepted (2026-10-02, `145d484`; the manual run of
scenarios 7–21 found D1–D5 — Inspector state line, an undone relink's thumbnail / waveform, three texts — fixed in
`5c4d2d9` and re-checked in the real app). Step 11.7 (recent projects core: `IRecentProjectsStore`, the list in the
configuration folder, added after a successful Open, Save As and Recover) accepted (2026-10-02, `55606fd`). Step 11.8
(`Recent ▾` next to Open: the list read at every opening, Checking / Available / Unavailable, open through the workflow,
remove per entry, no "Clear list", disabled during an export) accepted (2026-10-04, `7bf4ed8`). Step 11.9 (final
verification & closeout): local verification done (2026-10-05) — build `-warnaserror` 0 / 0, the full suite once and
three times with `--blame-hang` (2213 passed, 2 skipped each), heavy scenes 88 / 88, the remaining manual scenarios
(23 through Open, 24, 27, 28), R1 (a Phase 10 project), R2 (the export manual plan) and a relink / recent projects
regression passed in the real app; accepted 2026-10-05. CI green on PR #11 (merged as `47ed2fa`).
Details: `progress.md`.

Phase 10 — Transitions & basic effects, branch `feat/phase-10-transitions-effects` (from `409240b`). **Complete**:
accepted by the product owner on 2026-10-01 (last verified commit `ddf45df`, closeout `ee0527d`; R7 export regression
13 / 13; build `-warnaserror` 0 / 0; 1988 passed, 2 skipped; 4K 88 / 88). PR #10 merged into `main` as `2e758f1`
(2026-10-01).

Step 10.1 (audit) accepted; Step 10.2 (scope formalization: D025, the Phase 10 steps, the manual plan skeleton) done;
Step 10.3 (model, `project.json` v3) done; Step 10.4 (fades: Core rule, edits, Preview / export composition and mix) done; Step 10.5 (fades: Inspector and
timeline UI, end-to-end parity) done; Steps 10.4–10.5 accepted by the product owner on 2026-09-29 (real-app fade
scenarios passed). Step 10.6 (dissolve: edits and validation, the coupling with every timeline edit) accepted on
2026-09-29 (automated). Step 10.7 (dissolve: composition in the Preview and the export) done — awaiting acceptance;
the real-app dissolve scenarios follow 10.8. Step 10.7 accepted (automated). Step 10.8 (dissolve UI) accepted by the
product owner on 2026-09-29 (real-app dissolve scenarios 13–20 passed). Step 10.9 (final verification & closeout)
accepted on 2026-10-01: its manual run found and fixed the timeline's reuse of clip views after the same project was
opened again, fades longer than a shortened clip (now cut, D025 §2 changed by the product owner) and numeric fields
applying each typed digit; the one-frame clip minimum (D008) confirmed.
MVP (PO-1…PO-7): fade in / fade out of a clip (picture and its own sound, linear ramp `(i+1)/(F+1)`) in 10.3–10.5,
then a cross dissolve centred on a cut of one video track with source handles (B over A, the sound a hard cut) in
10.6–10.8; `project.json` v3 (v1 / v2 read without fades and dissolves). Steps 10.3 model & format v3 · 10.4 fades core ·
10.5 fades UI & parity · 10.6 dissolve edits · 10.7 dissolve composition · 10.8 dissolve UI · 10.9 closeout — scope and
acceptance criteria in `docs/DEVELOPMENT_PLAN.md`, decision DECISIONS.md D025. Details: `progress.md`.

Phase 9 — Quality, branch `feat/phase-9-quality` (from `ab248e5`, `main` after PR #6). **Complete**: accepted by the
product owner on 2026-09-29 (closeout `dcb86cb`, last Step 9.10 commit `f27a4ab`; PRs #7 and #8, merged as `409240b`). Step 9.1
(audit) and Step 9.2 (scope formalization) done; Step 9.3 (stability & error handling: close hang, analysis
cancellation and concurrency, FFmpeg diagnostics, audio default device, damaged-project message) accepted
(`3006785`); Step 9.4 (thumbnails + cache: real Media Browser thumbnails, deterministic frame, project-scoped cache
with invalidation, unsaved-project cache, offline media from the cache only) accepted (`e666b48`); Step 9.5
(waveform: timeline waveforms of audio clips and video with sound, only for media on the timeline, volume / mute /
speed shown, a cache next to the thumbnails', offline media from the cache only) accepted (`568a47b`); Step 9.6
(hotkeys: routing tests, J / K / L, loop, Ctrl+I / Ctrl+E / \, the text-input guard checked in the running app)
accepted (`e8c3c93`); Step 9.7 (performance): baseline and C (Preview at 8 layers) accepted, A (export decodes ahead / in parallel) accepted (`4bdf738`), the step accepted (`1124138`); Step 9.8 (polish & cleanup: dead code removed incl.
`PlaybackFrame.Picture`, naming, documentation, shortcut tooltips, an empty-timeline hint, an importing status)
accepted (`da4838c`); Step 9.9 (CI: GitHub Actions on windows-2025, .NET SDK 8.0.424, FFmpeg 9.0.1 essentials pinned
by SHA256, build with `-warnaserror`, the full suite and a gate on skips) accepted (`e8f2410`); Step 9.10 (final
verification: the Phase 9 manual test plan run in the real app, 59 scenarios incl. real audio devices with the owner; the
export manual plan as a regression; quality gates) done. Steps 9.3 stability & error handling · 9.4 thumbnails + cache ·
9.5 waveform · 9.6 hotkeys · 9.7 performance baseline & optimization · 9.8 polish & cleanup · 9.9 CI / quality gates ·
9.10 closeout — scope and acceptance criteria in `docs/DEVELOPMENT_PLAN.md`, decision DECISIONS.md D024. L1-c stays
open. Details: `progress.md`.

Phase 8 — Export, branch `feat/phase-8-export` (from `2f0e26f`). **Complete**: accepted by the product owner on
2026-09-25 (commit `8786491`, PR #6). Decisions: DECISIONS.md D023 (export as an
offline rendering of the Preview: C# compositor + FFmpeg encoder, fixed MP4 H.264 CRF 18 / AAC 48 kHz,
canvas size and exact project rate, preflight that blocks on offline/unanalysed/unsupported media).
Step 1 (contract, preflight, `ExportSettings` cleanup, documentation), Step 2 (offline source-frame
selection), Step 3 (shared composition plan, Avalonia offscreen rasterizer), Step 4 (offline audio PCM with the
shared placement and mix), Step 5 (ffmpeg encoder), Step 6 (`ExportService` orchestration + end-to-end exports) and
Step 7 (export UI: command, preflight dialogs, progress window, cancel, editing lock; manual test 14/14 PASS) and
Step 8 (end-to-end Preview ↔ Export parity 8.1–8.5, codec-error measurement 8.6, closeout 8.7 — the planned Step 9)
done. Open: no numeric tolerance for the codec leg
MP4 → export canvas (D023 Step 8, decision L1-c). Details:
`progress.md`.

Phase 7 — Basic editing, branch `feat/phase-7-basic-editing`. **Complete**: Steps 1–9 (last
checkpoint `48a3f54`), Step 10 closeout (audit, full test runs, integration smoke in the running app);
manually accepted by the product owner on 2026-09-24. Speed, volume/
mute, opacity, transform, crop and text clips per clip (no keyframes), multi-layer Preview,
`project.json` v2 (reads v1). Decisions: DECISIONS.md D017–D022. Carried into Phase 8: the export
must reproduce D018 exactly; text fonts (D021) — resolved by D023. Known issue (pre-Phase 7, separate
task): closing the app after a project with media was open hangs the process — fixed in Phase 9 Step 9.3a. Details: `progress.md`.

## Remaining plan (D042, provisional; 2026-10-20)

Scopes, steps-to-be and dependencies: `docs/DEVELOPMENT_PLAN.md`, "Planned phases after Phase 26 (D042)". The letters are
working labels — a phase gets its number (27, 28, …) and its own decision when it is taken up. State
(numbering: `docs/DEVELOPMENT_PLAN.md`, "Phase and step numbering"): A, B and C are merged and accepted (Phases 27–29); G is
Phase 30 and D is Phase 31 — both merged through PR #31; Phase 30 technically complete, its full acceptance open; Phase 31
accepted on 2026-11-04 (D3, C5 deferred); E's
camera-motion part is merged in PR #31, unnumbered and not complete; D048's stages are Phases 32–34, merged in PR #32 (32
paused / deferred; 33 and 34 without a recorded formal acceptance); F is Phase 35 — in `main` in part since PR #33
(2026-11-03; 35.5 implemented and accepted, merged with PR #35; 35.6 not started; 35.3e awaiting a decision); Phase 37 merged with it, accepted 2026-11-04; H is not
started. *(The first sentence's date was 2026-10-28; this list is the state on 2026-11-03. Since 2026-11-09 Step 35.6 is
accepted — the current state is at the top of this file.)*

Status on 2026-10-24: Phases 0–29 complete and merged (Phase 27 = A as `36a1a58`, PR #28; Phase 28 = B as `4f0e66a`,
PR #29; Phase 29 = C — four visual templates and the music audit, D045, WASTED deferred — as `e28a9d3`, PR #30); Phase 30
(= G, D046) technically complete by the product owner's decision of 2026-10-24. The full S1 acceptance is deferred to a
separate release-preparation task. The order confirmed by the product owner (D042 "Refined after the merge of Phase 26"):
A → B → C → G; R1 and R2 in parallel with A–C without product code, D / E agreed separately after them; R3 a separate
research, F only after its feasibility is confirmed and a separate agreement; H last.

| Label | Phase | Kind | Rough size | Depends on |
|---|---|---|---|---|
| A | Phase 27 — text animation and readability (D043; merged, PR #28) | core | medium | — |
| B | Phase 28 — transition library: Наплыв, Затемнение, Вспышка, Наезд, Сдвиг (D044; merged, PR #29) | core | medium | A (branch from `3c45c9d`; its pull request after A's merge; v8 builds on v7) |
| C | Phase 29 — four visual templates (REC, VHS, «Боулдер», «Хайлайт»; WASTED deferred) and the music audit (D045; merged, PR #30) | core | medium | B |
| G | Phase 30 — stabilisation of the current base (technical closeout; D046, approved 2026-10-22, technically complete 2026-10-24; full S1 acceptance deferred) | core | medium | A–C |
| R1 | Automatic hold proposals — research | research | research | — (parallel with A–C) |
| D | Automatic hold proposals — implementation, on a go | AI | large | R1 |
| R2 | Outlines following the holds while the camera moves, with occlusion that hides only the covered segments of a contour — research (concept of 2026-10-22: `docs/DEVELOPMENT_PLAN.md`, "R2 → E") | research | research (highest uncertainty) | — (parallel) |
| E | Outline tracking — implementation, on a go (camera-motion part merged in PR #31 `024f3fb`; accepted by the owner for continued development, not marked complete; completion D052 implemented 2026-11-08 — accuracy bound 3 px approved, merged into `main` on 2026-11-08 (PR #42, `2a8a2f9`) and **technically accepted by the product owner on 2026-11-08**; the manual plan `docs/R2E_MANUAL_TEST_PLAN.md` closed as not needed by the product owner on 2026-11-17 (its checks covered by the Phase 42 manual checks); key frames deferred (K1), occlusion a separate stage — `docs/DEVELOPMENT_PLAN.md` "R2 → E" status) | AI | large | R2; after D if D is taken |
| D048-1 | Route selection at `T` and review — **Phase 32** (D048 **approved 2026-10-28**; implemented, then **paused / deferred**: «Авторазметка» hidden, code and research kept — `docs/HOLD_AUTO_DETECTION_RESEARCH.md`) | AI | medium | D (Phase 31), E's tracking |
| D048-2 | Timing model (animation duration, orders, standard / short-intro layout), template ↔ clip anchor, speed / trim / copy rules, `project.json` v10 (v9 converted on save, no backward compatibility) — **Phase 33** (implemented and merged, PR #32; D048 approved as implemented 2026-10-28; separate formal acceptance not recorded) | core | medium–large | D048 approval; schema check with F done (COROS takes the next version) |
| D048-3 | The overlay strip — **Phase 34** (implemented and merged, PR #32; separate formal acceptance not recorded; variant B: the segments inside the «Боулдер»; the lane above the clip Debug-only) | UX | medium | D048-2 |
| R3 | COROS exports and video timestamps — research, carried out on the owner's real APEX 4 FIT export (done; `docs/PHASE_COROS.md` §1) | research | research (needs real files) | — (parallel) |
| F | **Phase 35** — import of COROS trainings and the heart rate in the video (formerly "Phase Coros", «COROS Pace 4: пульс и телеметрия в видео»; any COROS model; D049 / D050 approved 2026-10-29; in `main` in part since PR #33 — 35.0–35.2 done, 35.3 in part (35.3d: B6 not met; 35.3e awaiting a decision), 35.4 implemented, not accepted (C5); **35.5 the heart-rate overlay implemented and accepted 2026-11-03, merged with PR #35 (`5c5cb7f`); 35.6 accepted 2026-11-09** (D055, D056; PRs #50–#54)) | telemetry | large | R3, A |
| — | **Phase 36** — session summary and YouTube chapters (specification draft outside `main`, not approved; its time-code export a separate item until clarified, not combined with 35.5) | core | medium–large | Phases 32–34; Phase 36's own format decision for `PassId` / «Итоги»; Phase 35 for the heart rate |
| — | **D049** — the training in the project, the time model and Phase 35's format change (v11, implemented in Step 35.4, in `main` since PR #33; the automatic zero not implemented); approved 2026-10-29; not a phase | format | small | — |
| H | «Final UX Pass: аудит и упрощение интерфейса» (research, then implementation) | UX | research + medium–large | the core incl. F, G, a regression run |
| — | **Phase 37** — preliminary route starts from a COROS FIT and the global start calibration (D051, approved 2026-11-03; implemented and merged with PR #33, v12; D051 A1–A15 automated 2026-11-04, accepted by the product owner 2026-11-04 — `docs/PHASE37.md`) | telemetry | medium–large | Phase 35 (Steps 35.2–35.4), D048; not Phase 36 |

Stopping points — the product is usable after each:
- **S0 — at the merge of Phase 26**: a vertical bouldering video with manually chosen AI holds, their animation, static text with
  fades, dissolves, music and export.
- **S1 — the minimum useful release**: + A, B, C, G — the whole main path of D042 §1 except its step 4, as a portable
  Windows build (no installer) that starts outside the development environment and completes the path import → export.
- **S2**: + D and / or E, as far as their research allows.
- **S3**: + F (Phase 35, COROS).
- **S4 — the full plan**: + H.

Deferred, not blocking a release: see "Follow-ups and backlog" and the open checks of Phases 17, 18, 23 and 25 (the R10
audio device, the product owner's visual check of the S1 HDR export and PQ on real PQ footage, the NOT RUN manual rows),
FU-21.2, the magnetic main track (D037 §5), a blurred background for vertical video (D041 §4), the technical-debt split of
`TimelineEditService` / `TimelineViewModel`. (An installer, left out at first, is Phase 51 / D070.)

### Long-term direction: the automatic rough cut (D042 "Recorded later", 2026-10-20; not a phase)

Recorded so it is not lost; no specification, no step, the order above unchanged. From the training video and, later, the
COROS Pace 4 export: the watch's events (a route's start / end, grade, result, flash — only where the data really exist)
structure the training; the video is synchronised with it, and a route missing from the video gives no empty clip and no
heart-rate-only stretch; per available route about 5 s of the chosen holds (outlined, doubtful results left for the user to
confirm), then the attempt / the send, then a cut to the next fragment; the heart rate as an animated heart icon with the
BPM, not a graph; grade, result and flash from the user's reliable data, never guessed from the picture; the result an
editable project to polish by hand, not an autonomous artistic edit; local AI. Needs R3 → F, D and the hold markup first,
and its own decision. The COROS research does not start now (the product owner provides real files when it is taken up).
R1, R2 and R3 do not by themselves authorise D, E or F — each needs its own agreement.

## Future phases

The candidates in this section are subordinate to D042 §3–§4 (2026-10-20): keyframes, speed ramps, freeze frame / reverse
and ducking are not planned; the magnetic main track, text styling and timeline polish stay backlog candidates; dragging
objects in the Preview is done (Phase 23). The planned phases are in "Remaining plan" above. History:

Phase 19 (AI hold markup, D034) and Phase 20 (contour correction, D035) are merged; Phase 21 (the outline animation, D036) is merged (PR #22, `7318ba8`); Phase 22 (timeline selection, snapping and making room, D037) is merged (PR #23, `1aaedc8`); Phase 23 (direct Move, Scale and Crop in the Preview, D038) is merged (PR #24, `c652667`); Phase 24 (Russian localization and interface polish, D039) is merged (PR #25, `d3df0ba`); Phase 25 (technical backlog and small UX improvements, D040) is merged (PR #26, `58c48cb`); Phase 26 (vertical video and framing, D041) is merged (PR #27, `41dadf2`); Phase 27 (text animation and readability, D043) is merged (PR #28, `36a1a58`); Phase 28 (the transition library, D044) is merged (PR #29, `4f0e66a`); Phase 29 (visual templates and the music audit, D045) is merged (PR #30, `e28a9d3`); Phase 30 (stabilisation and the portable build S1, D046) is technically complete by the product owner's decision of 2026-10-24 (full S1 acceptance deferred); Phase 31 (automatic hold proposals, D047) is accepted (2026-11-04, D3 and C5 deferred); both reached `main` through PR #31 (`024f3fb`) together with the hold tracking (R2 → E, unnumbered); Phases 32–34 (D048's stages; 32 paused / deferred, 33 and 34 without a recorded formal acceptance) are merged in PR #32 (`1e58885`). A magnetic main track that closes gaps automatically (CapCut-like) is a candidate, not decided (D037 §5). Candidates named in the
Phase 16–18 pre-flights, not decided: ducking (after keyframes); a
stabilization pass (splitting `TimelineEditService` / `TimelineViewModel`); text styling and dragging objects in the
Preview; keyframes; timeline polish (marker labels, marquee, filmstrips); freeze frame / reverse / speed ramps. ("The
In / Out update order" and "deep-seek decode coverage", listed here before, were defined nowhere and are not tasks —
D032 "Context"; removed at Step 18.2.) Left out by the product owner: colour management beyond the HDR → SDR
conversion of D033 (HDR output, grading, ICC), an installer, timeline virtualization, an undoable import. AI features,
listed here before as left out, are the product's main direction since 2026-10-14: the AI hold markup MVP is decided —
DECISIONS.md D034 (accepted 2026-10-14, after experiments outside the repository); implemented in Phase 19, merged 2026-10-15.

Correction of a hold's contour by editing its vertices (proposed 2026-10-15) is Phase 20 — DECISIONS.md D035.

Taken up as Phase 21 (DECISIONS.md D036, 2026-10-15) — recorded 2026-10-14 as a future idea: a route animation after the AI hold markup — the marked holds appear
over the video one by one at a configurable interval, stay visible, and disappear together after a set time. Not part
of the AI hold markup MVP; keeping the contours on the holds while the camera moves is a separate motion compensation /
tracking task. Sketch: `docs/DEVELOPMENT_PLAN.md`, "Future ideas (not phases)".

## Follow-ups and backlog

- **FU-HL.1 — the moments' development (the product owner, 2026-11-30; D082 §6–§7)** — *Backlog.* The gym: a better rule than «someone
  in the centre» (the climber's own track and the lift-off / fall of D078, other people's climbs apart), the gym mode detected without a
  FIT; the trips: more finished trips to learn the owner's taste (2 are too few), the moments' list with previews (Q1 В);
  360° footage. *(Reading the marks an Insta360 file carries: dropped by the owner on 2026-12-08, not to be re-proposed.)*
- **FU-MU.1 — music suggestions for the timeline's footage (the product owner, 2026-11-30)** — *Taken by Phase 66 (D086, 2026-12-01; research `docs/MUSIC_SUGGESTIONS.md`).* A «Хайлайты ▾»
  item, independent of the moments: the selected clips (or the whole timeline) analysed by segments — mainly non-bouldering
  videos — a free track suggested for each by its character (calm / intense), a top-5 of
  alternatives per segment streamed online for listening, any segment's track replaceable; popularity of the free catalogues may
  weight the order. Needs research first (sources with an API, licences and attribution, offline export). Sketch:
  `docs/DEVELOPMENT_PLAN.md`, "Future ideas (not phases)".
- **FU-MU.2 — the music's pieces edited by hand (D086 Q5 А)** — *Backlog.* Moving, joining and splitting the pieces in the window.
- **FU-MU.3 — the models' offer for an older set (the review of Phase 66)** — *Done in Phase 68 (D088 §1).* A Portable update says «ИИ-модели не установлены» with the full size though only `scene-v1` is missing.
- **FU-TL.1 — the owner's remarks on v1.15.x, after Phase 63 (the product owner, 2026-11-30)** — *Done in Phase 64 (D084 §1, 2026-11-30; accepted 2026-11-30, PR #96 merged `dccbcea`).* (a) A clip's speed changed on the magnetic main track does not close the gap: the clips to the right stay where they were. (b) After «Обрезать слева» (Q) the playhead stays where it was — it should move to the cut; the same after deleting a piece or a clip. (c) The Media Browser's scroll bar cannot be dragged up: a press on it starts the rubber-band selection of the clips instead (the owner, 2026-11-30). (d) «Моменты ▾»: instead of the «Скалодром» check item plus «Найти моменты» (two clicks and a look at the mark), two items that act at once — «Найти моменты (обычное видео)» and «Найти моменты на скалодроме (лазание в центре кадра)» (the owner, 2026-11-30, after D082 amendment 2).
- **FU-PV.1 — the Preview's frame assembled on the graphics card (the product owner, 2026-11-29; D081 §1 (c), §5)** — *Future /
  Backlog.* Decoded frames kept as Direct3D 11 textures (FFmpeg's libraries in the app), the HDR LUT, the colour and the crop in
  shaders: sharp and smooth with Follow's zoom while playing. 15–25 days; the Preview drawn by other code than the CPU export (parity
  measured, not by construction); the portable build ≈ +30–35 MB. Taken up only if Phase 62's «sharp on pause» does not satisfy the owner.

**Phase 48 (D067, 2026-11-18) — the owner's fixes before publishing 1.0** on `feat/phase-48-release-fixes`: rubber-band
selection in the Media Browser, the export named `yyyyMMdd_HHmm.mp4`, Space always Play / Pause, Save As with a name (a folder
of that name), the application's icon. **Accepted by the product owner on 2026-11-18** (§2 not seen again). Next: `v1.0.0` published with assets rebuilt from `main`;
the UX phase (1.1) in a session of its own.
Backlog: noise reduction / voice enhancement by keyframes (D067 §3).

**Phase 49 (D068, 2026-11-18) — UX 1.1** on `feat/phase-49-ux` (worktree `C:\BoulderVideoEditor`): the name Boulder Video Editor
(the exe, the per-user folder moved at startup), icon C, the in-app help (F1), the research of CapCut / DaVinci Resolve / Shotcut
/ GoPro Quik / Insta360 Studio and the audit (`docs/UX_CAPCUT_RESEARCH.md`, `docs/UX_AUDIT_1.1.md`), the theme and items 1–18
and Р1, the owner's check (amendment 1). **Accepted by the product owner on 2026-11-18** (merged, PR #77); its remarks → Phase 50.

**Phase 50 (D069, 2026-11-18)** on `feat/phase-50-capcut-features`: the remarks of the Phase 49 check (media removal of a
selection and Delete in the Media Browser, the empty timeline's hints, our own Save As window, the fields' arrows, «Пульс» without
heart rate), **the magnetic main track**, **colour correction** with «Автоулучшение», **eight more transitions** (`project.json`
v26). The export's cover frame → backlog. **Accepted by the product owner on 2026-11-19** (merged, PR #78).

**Phase 51 (D070, 2026-11-19) — the installer and the distribution, the final phase** on `feat/phase-51-installer`: release
1.3.0 as **Setup** (`BoulderVideoEditor-1.3.0-setup.exe`, Inno Setup 6, per user: the program, .NET, FFmpeg and the AI
models; update over the installed version, uninstall keeping the user's data and — unless ticked — the models) and **one
Portable archive** (the program with the models in `ai-models\`, installed by the application in the background on the
user's consent). `tools/distribution/New-Release.ps1` builds both; `tools/installer/Test-Installer.ps1` checks the
installer; `docs/DISTRIBUTION.md`. Also: the start screen's recent projects no longer all look selected while one opens. Plus the light
**web Setup** (D070 §7: the models from the GitHub release `models-1.0`). **Released as `v1.3.0` and accepted by the product owner
on 2026-11-19 (PR #79) — the final phase: the project's planned development is closed.**

**Development after the release (D065 §5, 2026-11-17):** the route from its first hold (a research folding Phases 31 / 32:
the user marks one hold, the editor proposes the holds of its colour); Phase 36's Steps 36.3 (`PassId`, the «Итоги» template)
and 36.4 (the heart rate in the summary); FU-EX.1; Motion Tracking Camera (R4); the plate's X / Y offsets (Phase 68, D088 §3). (The installer:
Phase 51, D070; the clips' thumbnails — Phase 49, D068 item 10; more transitions — Phase 50, D069.)

**The owner's queue after 1.3.0 (2026-11-19), each a phase of its own in this order:** 1) proxies for 4K / HEVC and the
Preview's quality — **Phase 52, D071**; 2) the route from its first hold («Разметить зацепки» → a click on one hold → «подождите,
анализ» → every proposed hold of the route marked, the user confirms, adds or removes) — **Phase 53, D072**; 3) the «Итоги» template — **Phase 54, D073** (36.3 / 36.4; the owner's concept of 2026-11-19 — an animated header, rows per route, the route's time from
the orange area's end to the purple area's start, scrolling past ~10 rows — in `docs/SUMMARY_TEMPLATE_CONCEPT.md`);
4) codecs and presets (FU-EX.1, HEVC / AV1); 5) text styles (D058 §7: italic, shadow, line spacing, wrapping, saved styles);
6) technical debt (the split of `TimelineEditService` / `TimelineViewModel`); 7) the repository's page (its «Status» rewritten,
the page restructured). Other ideas (Shorts per route, comparing attempts, beta notes …) wait until then.

**Phase 60 (D079, 2026-11-23) — the plates above YouTube's description, softer fields and buttons — accepted by the owner 2026-11-24 (check of 1.13.1, PR #90 merged `48bf90a`, release v1.13.1)** on `feat/phase-60-plates-ui` (from `main` `a59d41f`; `project.json` v29 unchanged): in a bottom corner «Боулдер»'s route plate and the heart rate stand one plate higher (YouTube's description covered them; top corners unchanged; Preview = export); the owner's style «C» in the theme (`BoulderTheme.axaml`): soft corners 8, filled fields, the focus ring round the whole field, small stacked arrows shown on hover / focus, numeric fields 60 / 80 px. Manual plan: `docs/PHASE60_MANUAL_TEST_PLAN.md`.

**The owner's priorities after v1.15.0 (2026-11-29):** 1) universal highlight detection — **Phase 63**; 2) the Preview's frame on the graphics card (FU-PV.1); 3) Shorts per route — a concept first, then the owner's decision; 4) comparing the attempts of one route. **The WASTED template is dropped for good** (not in the plan, not in the backlog, not to be re-proposed). Everything else stays in the backlog.

**Phase 69 / D089 (2026-12-08) — a clip's speed up to ×32** on `feat/phase-69-speed-x32` (from `main` `fde83ef`; `project.json` **v33**): steps and presets, the sound off above ×4 unless asked for, the Preview by key frames when it is late, the export without the frames between; the owner's check open.

**Phase 68 / D088 (2026-12-08) — the postponed small features** on `feat/phase-68-small-features` (from `main` `53e4d8e`; `project.json` **v32**): the models' offer names what is missing (FU-MU.3), the text background's rounding and «По строкам», the plates' X / Y shift with «Положение — всем», the export's cover; **accepted by the owner on 2026-12-08**, PR #101 merged (`fde83ef`), not released; the separate steps of its manual plan were not reported. **Next, in the owner's order:** 69 — the clip's speed up to ×32 (D089); 70 — FU-MU.2; 71 — FU-HL.1 (the list of moments with previews, then a better gym rule). Dropped for good: the Insta360 marks, the clip-bound markers.

**Phase 67 / D087 (2026-12-08) — subtitles from the speech** on `feat/phase-67-subtitles` (from `main` `2d78f4a`; `project.json` **v31**): Step 0 — Phase 66 accepted, release v1.19.7; whisper.cpp with `large-v3-turbo`, the «Субтитры» window, the `.srt`; **accepted by the owner on 2026-12-08** (1.20.5).

**Phase 66 / D086 (2026-12-01) — music suggestions for the timeline's footage (FU-MU.1)** on `feat/phase-66-music` (from `main` `cd57037`): Step 0 — Phase 65 accepted, release v1.18.3, the backlog reviewed; «Хайлайты ▾ → Подобрать музыку…» («Моменты» renamed) — the selected clips or the whole timeline cut by what the picture shows (the scene model SigLIP 2, `scene-v1`, 186 MB), per piece a top 5 of free Jamendo tracks (Openverse as the fallback) to listen to and pick, «Похожие», a search by name, licence buttons, «Фильтры» (genre, mood, instruments, tempo, singing, sound, country), «Применить» onto the nearest free audio track; emptied audio tracks removed; the authors at the end of «Таймкоды для YouTube»; settings «Музыка». **Accepted by the owner on 2026-12-08** (check of 1.19.6). Before a release: the GitHub release `models-1.1` for the web Setup.

**Phase 65 / D085 (2026-11-30) — variant B, a decoder inside the app; the timeline panned by the middle button** on `feat/phase-65-inproc-decoder` (from `main` `dccbcea`): Step 0 — Phase 64 accepted (the owner on 1.17.0: a click to another place 0.5–1 s, scrubbing does not keep up); §1 — the research (`docs/PREVIEW_SPEED.md` §6); the owner chose Б-full (exact frames, a 1 GB frame cache, the GPU by default for the Preview and the export) — implemented: `aivedecode` and an LGPL decode-only FFmpeg build beside `ffmpeg.exe`, the Preview's and the export's pictures decoded inside the app, byte for byte `ffmpeg.exe`'s (§7); §2 — the middle button held drags the timeline like a canvas. FU-PV.1's GPU frame (C) stays in the backlog. **Accepted by the owner on 2026-12-01** (check of 1.18.3, amendments 1–3; PR #97 merged `cd57037`; release **v1.18.3** published).

**Phase 64 / D084 (2026-11-30) — the backlog fixes FU-TL.1, then the Preview's speed (FU-PV.1)** on `feat/phase-64-preview-speed` (from `main` `ae37cb1`): Step 0 — Phase 63 accepted; §1 — a clip's speed on the magnetic main track moves the clips after it, the playhead goes to the cut after Q / Delete, the Media Browser's scroll bar can be dragged, «Моменты ▾» has two items that act at once (`project.json` v30 unchanged; manual plan `docs/PHASE64_MANUAL_TEST_PLAN.md`); §2 — the Preview's waits measured (`docs/PREVIEW_SPEED.md`); the owner chose A + A′: the Preview keeps its decoders (Play, Pause and edits without a restart, paused seeks in software) and the analyses wait while it plays or seeks; B (a decoder inside the app) decided after trying it, C (the GPU frame) stays FU-PV.1. **Accepted by the owner 2026-11-30** (check of the portable 1.17.0; PR #96 merged, `dccbcea`).

**Phase 63 / D082 (2026-11-30) — the moments on the timeline — implemented with amendments 1–2 (the gym: the climbing in the centre of the frame, a switch without a FIT); closed for now by the owner (development → FU-HL.1); accepted 2026-11-30 (PR #95 merged, `ae37cb1`):** in a gym session (a FIT attached) the moments are every stretch where someone climbs in the centre of the frame; «Моменты ▾ → Найти моменты» finds one or two best pieces of every other clip in the background (key frames, the people model, the sound; ≈ 2 min per hour of 4K); amber strips on the clips; «Оставить только моменты» / «Удалить клипы без моментов» in one Undo step. No new model, `project.json` v30 unchanged. Manual plan: `docs/PHASE63_MANUAL_TEST_PLAN.md`.

**Phase 63 (2026-11-29) — universal highlight detection: concept and research** on `feat/phase-63-highlights` (from `main` `a660e98`): the editor finds the bright, interesting moments of a long video (a training, a trip, a walk, ordinary phone / action-camera footage) and proposes them, locally, in the gym and outside it. Step 0: Phase 62 accepted, v1.15.0, the priorities above. No product code until the owner's decision (D082); prototypes only in `C:\BoulderHighlightLab`. Concept and research plan: `docs/HIGHLIGHTS_CONCEPT.md`.

**v1.15.1 (D083, 2026-11-29) — the owner's remarks on v1.15.0 — accepted by the owner 2026-11-29 (check of 1.15.3, PR #94 merged, `834526e`)** on `fix/v1.15-owner-remarks` (from `main` `a660e98`; `project.json` v30 unchanged): the markers' corner no longer drawn over a track's buttons (the headers scroll as far as the tracks); the sound badge lists only the jobs still needed (no stale «в очереди»); the blue mark of the route's start `T` drags (only `T` moves; it sticks to the lift-offs and the playhead). Manual plan: `docs/V1151_MANUAL_TEST_PLAN.md`.

**Phase 62 (D081, 2026-11-29) — the Preview decodes at the size it is shown; sharp on pause; a faster colour correction — implemented, accepted by the owner 2026-11-29 (no remarks; PR #93 merged, `a660e98`; release v1.15.0)** on `feat/phase-62-preview-size` (from `main` `54ca45f`; `project.json` v30 unchanged): the research of a GPU-assembled Preview (the stutter = the HDR graph and the colour correction on the CPU, not the composition; other editors lower the preview's resolution too); every video decoded no larger than shown in the Preview's area; while playing a Follow camera's zoom not counted, sharp on pause (the owner's split screen: the system 14.3 → 7.9 of 16 cores); the colour correction ×1.7 with the same bytes. The frame on the GPU → FU-PV.1. Manual plan: `docs/PHASE62_MANUAL_TEST_PLAN.md`.

**Phase 61 (D080, 2026-11-24) — Follow keeps the climber at a scale; the Inspector's sections in the owner's order — accepted by the owner 2026-11-29 (check of 1.14.3, PR #92 merged, `54ca45f`)** on `feat/phase-61-follow-zoom` (from `main` `79bf086`; `project.json` v30): «Динамический масштаб» and «Масштаб, %» (amendment 1: the zoom over the starting frame, 120 % by default, gentle; on a cropped clip the crop follows the climber) per followed part, never below «Заполнить», smoothed like Follow; a clip scaled by hand starts Follow without it; Preview = export; the Inspector: Трансформация, Слежение и люди, Зацепки, FIT, Цвет, Появление, Звук, Клип. Manual plan: `docs/PHASE61_MANUAL_TEST_PLAN.md`.

**Phase 59 (D078, 2026-11-23) — the attempt's events from the video — accepted by the owner 2026-11-23 (check of 1.12.5, PR #89 merged, `a59d41f`)** on `feat/phase-59-attempt-events` (from `main` `e9ccdf1`; `project.json` v29 unchanged): the first slice of the deferred «Universal AI Highlight Detection» (research stages 0–2, `docs/ATTEMPT_EVENTS_RESEARCH.md`): the climber's fall found by the skeleton moves the lilac of the FIT's «Попытка» areas (setting, on); the lift-off snaps `T` within 3 s and is a magnet for the orange's end (setting, off); background, GPU only; a manual «Боулдер» over a video clip anchored to it. The top, the outcome from the video, an automatic `Z`, the universal highlighter and 360° — deferred.

**Phase 58 (D077, 2026-11-23) — a faster export without the graphics card (FU-EX.2) — accepted by the owner 2026-11-23 (PR #88 merged, `e9ccdf1`)** on `feat/phase-58-export-speed` (from `main` `274b529`; `project.json` v29 unchanged): the research of the export on the graphics card (`docs/EXPORT_PERFORMANCE.md` §9 — at most ×1.7 at 4K, NVENC itself the limit; not made); a clip drawn smaller than its source is decoded at its drawn size («Быстрый» ×2.2, «Средний» ×1.6, vertical ×2.5–2.9, the picture closer to a high-quality downscale); the decoded frame copied into its bitmap as one block (4K +7 %, the same bytes). Manual plan: `docs/PHASE58_MANUAL_TEST_PLAN.md`.

**Phase 57 (D076, 2026-11-22/23) — codecs and export presets (FU-EX.1) — accepted by the owner 2026-11-23 (PR #87 merged, `274b529`)** on `feat/phase-57-codecs-presets` (from `main` `b739142`; `project.json` v29): H.264 / HEVC / AV1 — NVENC per codec where the card has it, the processor (libx264 / libx265 / SVT-AV1) as the fallback, the minimal FFmpeg rebuilt for it; MP4 / MOV / MKV; four built-in presets «Быстрый» (Full HD H.264), «Средний» (2K AV1), «Высокий» (4K H.264), «Максимальный» (the project's size, H.264 — a new project's default; HEVC / AV1 make no smaller file at the highest quality, measured) with every field in «Подробные настройки» and the user's own saved presets; the new encoders calibrated by VMAF against libx264. Manual plan: `docs/PHASE57_MANUAL_TEST_PLAN.md`. The owner's queue after 1.3.0 is done with it.

**Phase 56 (D075, 2026-11-22) — the holds' contour, text styles, technical debt, the README — accepted by the owner 2026-11-22 (PR #86 merged, `b739142`)** on `feat/phase-56-holds-contour` (from `main` `13500cf`; amendment 1 — text styles with `project.json` v28, `TimelineEditService` / `TimelineViewModel` split by section, the README EN + RU with screenshots; **Phase 57 next — codecs and presets, FU-EX.1**): the smoothing that removes the teeth but
keeps a corner standing alone (a triangle keeps its tips); a refinement of the mask on a close-up was measured on the owner's
project and withdrawn by him (not worth a second model pass); saved holds untouched.

**Phase 55 (D074, 2026-11-22) — editing comfort — accepted by the owner 2026-11-22 (PR #85 merged, `13500cf`)** on
`feat/phase-55-editing-comfort` (from `main` `fc765fe`): «Обрезать слева /
справа» on the timeline's bar (Q / W without a selection — the video under the playhead); «Предлагать трассу» off with every new /
opened project (the magnet stays the project's own); the export window scrolls; a route's first holds switch «Скрывать за людьми»
on; «Люди» / «Зацепки» for an anchored plate; «Высокое качество» the highest level (NVENC CQ 19 / libx264 CRF 14) and new
projects at it with NVENC. Manual plan: `docs/PHASE55_MANUAL_TEST_PLAN.md`. **Next — Phase 56:** the holds' contour (jagged
edges, the triangles' corners, notches; D073 amendment 2).

**Phase 54 (D073, 2026-11-22) — the «Итоги» template — accepted by the owner 2026-11-22 (PR #84 merged, `fc765fe`, amendments
1–4: the YouTube timestamp, FLASH as his B1 «Flash», the 5 + 5 s pace, the lilac's status on the timeline, the sweeps)** on `feat/phase-54-summary-template` (`project.json` v27): «Шаблон ▾ →
Итоги» — an animated board of the routes before it (after the previous «Итоги»): the header «Итоги дня» with the date, a table
(number, result, attempts, the climb time from the orange's end to the lilac's start, grade, average / maximum heart rate of the
climb), the totals as cards; attempts of one boulder (number + grade) one row; 10 rows visible, then scrolling; over the dimmed
video or as a full-frame card («Свой фон»); the drawn words Russian / English per template («Боулдер» too); a new status FLASH
with its own white block and bolt; «Боулдер»'s «Попыток». Closes the backlog's 36.3 (`PassId` as the number + grade key) and
36.4. Manual plan: `docs/PHASE54_MANUAL_TEST_PLAN.md`.

**Phase 53 (D072, 2026-11-19) — the route from its first hold — accepted by the owner 2026-11-19 (PR #83)** on `feat/phase-53-route-from-hold`: «Предлагать трассу» (on by
default) — the markup's first click on a route without holds → «Подождите, идёт анализ» → the route's holds of that colour proposed
on the markup frame → remove / add / tolerance → «Принять» in one Undo step; the D048 research variant (split colour map, chroma
and hue gates, no grid) in production; D047's proposals of every hold and the hidden «Авторазметка» removed; Step 0: the Preview's
quality «Оригинал» by default. Amendment 1 (the owner's check of 1.5.0): the route is the group around the clicked hold (the same
colour far away is another route), at most 15, stricter colour (hue 20°, no white / grey / black on a coloured route), the
proposals drawn in the route's colour, no list. Amendment 2 (1.5.1): no «Допуск цвета», the orange starts on the markup's frame,
the group no longer stops at a touching pair, «Предлагать трассу» off by default. Amendment 3 (1.5.2): the group's link one fixed
20 % of the long side. Manual plan: `docs/PHASE53_MANUAL_TEST_PLAN.md`.

**Phase 52 (D071, 2026-11-19) — the Preview's quality — accepted by the owner 2026-11-19 (PR #82)** on `feat/phase-52-proxy`: the quality on the Preview's bar (Оригинал /
Высокое 1440p / Среднее 1080p by default / Минимум 720p) applied on the fly; proxies for 4K / HEVC were made and withdrawn by the
owner (amendment 3: making them took about as long as the clips); amendments 2–3: transitions 1 s with edge snap, plates never
pushed and kept compact, a new track by dragging above the top track; amendment 1 — a sound dropped onto an empty track lands where
it is dropped (D037 Q8 replaced). Manual plan: `docs/PHASE52_MANUAL_TEST_PLAN.md`.

**After D057 (2026-11-09).** Checked on Phase 38's target build, decided separately (D057 §4.1): the duplicated «Импорт» /
«Готово» (2026-11-10: the tool bar's «Импорт медиа» removed, D057 §7.13; «Готово» once — D058 §6), the timeline following the playhead (D058 §1), thumbnails on the clips (deferred, D058 §7), editing several clips (D058 §3), further text improvements (deferred, D058 §7).
*(Decided 2026-11-10 by D058: marker labels and dragging Scale / Rotation / Position by their labels and the slider steps
taken by Phase 39; custom shortcuts, clip-bound markers, reverse / fast playback / shuttle, moving a selection between
tracks, the magnetic main track and every §4.3 function deferred; the transitions (about five, Preview = export) a task of
their own.)*
The UX backlog, not in Phase 38 without a decision (§4.2): custom shortcuts, clip-bound markers (FU-21.2 — dropped 2026-12-08), marker labels,
reverse / fast playback / shuttle, dragging Scale / Rotation / Position by their labels, moving a selection between tracks,
the magnetic main track, slider steps. After the MVP (§4.3): Motion Tracking Camera, occlusion, advanced object tracking,
K1 key frames, advanced tracking correction. Removed: WASTED. Phase 32: a distant idea only.

Separate tasks recorded at the Phase 21 acceptance (2026-10-15) and later; none is part of Phase 21 or 22 (D037 §5). Phase 25
(D040) takes FU-21.1, FU-22.1, FU-24.2 and FU-24.1 in part; FU-21.2 and the vertical-video export stay out. Phase 26 (D041)
takes the vertical-video export.

- **Motion Tracking Camera — an automatic virtual camera following a chosen object (the product owner's concept,
  2026-11-08)** — *Future / Backlog: not a phase, not planned, no algorithm chosen.* The user picks an object in the
  Preview; the editor tracks it and animates the picture's visible area (Follow / Fixed Zoom / Dynamic Zoom, start / end
  transitions, never outside the source). Two components: Object Tracking and Virtual Camera. Concept, fit with the current
  architecture and open questions: `docs/MOTION_TRACKING_CAMERA.md`. Next, when taken up: a technical research → a
  specification → a decision (D042 §3: a motion path, a large function). The roadmap audit of 2026-11-08
  (`docs/ROADMAP_AUDIT_2026-11-08.md`, not a decision) keeps it in the backlog and proposes a research R4 as its first step.
- **D053 (2026-11-09, approved)** — several independent routes on one clip, the orange always inside its green, a 35 s
  default green without a FIT and a green per climb from a FIT import; `project.json` v15. Merged with PR #47;
  record DECISIONS.md D053. Not a phase: the fixes of the manual check of Phases 33 / 34.
- **D054 (2026-11-09, approved)** — the FIT's climbs bound to the video clips automatically: on the FIT import for every
  clip, by «Распознать прохождения из FIT» for one clip added later; by the video's `Z`, else its file's time (approximate,
  the binding only — no automatic `Z`, D050 B1 kept). Merged with PR #48; record DECISIONS.md D054.
- *(Taken by Phase 38, D057 §3.6.)* **FU-PF.1 — A newer project file with an unknown value is reported as «damaged», not «newer» (found 2026-11-08,
  `docs/PHASE33_34_ACCEPTANCE_EVIDENCE.md` §3)** — *backlog, not planned; the product owner, 2026-11-08: recorded
  separately, the serializer not changed in the Phase 33 / 34 evidence task.* `ProjectSerializer.Deserialize` parses the
  whole file before it checks `formatVersion`, so a file of a later version that contains an enum value this build does
  not know is refused with «The project file is damaged…» instead of «saved by a newer version…» (seen with a v9 build
  on a v10 file with the order `LeftToRight`; the current build would do the same with a future version). The file is
  still refused and never changed — only the message is wrong. A possible fix: read the header first. Old builds cannot
  be fixed.
- **D055 (2026-11-09, approved)** — the heart rate synchronised with the video by its file's time, never by `Z`; `Z`
  refines the route bounds only; every green route area (by hand or from the FIT) shows its clip's heart rate with its own
  settings; `CC` stays the watch − camera clock difference (0 by default). `project.json` v16. Step 35.6a; merged with
  PR #50; Step 35.6b accepted 2026-11-09; record DECISIONS.md D055. Closes FU-35.5.1.
- **FU-35.5.1 — The heart rate of one climb only (the product owner at the acceptance of Step 35.5, 2026-11-03)** — *closed
  by D055 §4 (2026-11-09): the heart rate in each green route area;* *originally not
  decided, not planned.* Show the heart-rate overlay only within one climb — the time of its route overlay, from the start
  to the top or the end of the attempt — instead of over the whole active training (the current behaviour, kept). Needs a
  decision of its own. The difference between a climb's actual end and the COROS timer's pause is not a defect: the visual
  bounds of the route overlays are corrected separately (`docs/PHASE_COROS.md` §13).
- **D056 (2026-11-09, approved)** — after the manual check of D055: the Inspector chooses the climb at the playhead and
  asks before a frame is matched to another (PR 1); a new `Z` lays out again the FIT's area its user has not changed, and
  marking holds offers the nearby FIT route (PR 2); the start mark `T` on every route area and the free «Боулдер» drawn
  green (PR 3); after the manual check (PR #54) `T` is the blue mark on the video clip, the D051 marks stay in the Inspector
  only, the free «Боулдер» has the route area's green. Merged with PRs #51–#54 (v17 / v18); **implemented in full and
  accepted by the product owner on 2026-11-09** (R1–R9 and the checks after PR #54). Record: DECISIONS.md D056.
- **FU-HR.1 — An experimental display shift of the heart rate (the product owner, 2026-11-09)** — *decided by D057 §3.8:
  the heart-rate display offset in the settings (default −60 s, adjustable), Phase 38.* *Future / Backlog: a
  deferred research experiment, not decided, not implemented; not a task of Phase 35 or of the next phase.* On 2026-09-27 the heart rate falls during most climbs and peaks 45–75 s after
  their end (climb 2 +75 s, 3 +60 s, 4 +47 s, 6 +49 s) — the FIT's own content, the synchronisation confirmed (D055, D056
  §6). Hypothesis: the heart rate shown about 60 s earlier puts the peak near the end of the climb and suits the video
  better. Never a change of the FIT's samples, `T_file`, `CC` or `Z`, never a correction of D055's formula. Plan: on the
  trainings of 2026-08-08 and 2026-09-27 pick several typical climbs of each; render their clips with the current heart
  rate and with the heart rate shifted by about −60 s; compare them; judge how close the peak comes to the end of the climb
  and whether the dynamics elsewhere and between climbs look wrong. If it works, decide separately: a fixed or adjustable
  shift, where it applies, Preview and export, and how it is marked as a display correction, not the FIT's time.
- **FU-EX.2 — a faster 4K export (the product owner, 2026-11-23; after Phase 57)** — *taken by Phase 58 (D077): (c) and the block copy of (a); (b) not made.* Originally *Future / Backlog: a phase of its own,
  not planned.* The 4K export stops at ~45 fps with every NVENC codec: the frames pass the processor and the memory about ten
  times each (decode to BGRA, the pipe, the bitmap, the drawing, the read-back, the YUV conversion; `docs/EXPORT_PERFORMANCE.md`
  §3, §8). Two ways, each measured on the owner's machine: (a) fewer copies in the present pipeline — D059's E6 items (a
  decoded-frame buffer pool, fewer passes, the YUV conversion off the CPU), expected +10–25 %; (b) **the whole frame on the
  graphics card** (NVDEC, the composition on the GPU, NVENC without a read-back) — up to 2–3×, but a second renderer that
  must keep Preview = export byte for byte; the owner deferred (b) to a separate research phase.
  **Researched 2026-11-23 (`docs/EXPORT_PERFORMANCE.md` §9):** (b) gives ×1.7 at most at the 4K quality presets — NVENC itself
  encodes 4K at p7 / p5 at 65–78 fps even with the frames already on the card, two or three sessions no faster — and needs the
  second renderer; a hybrid (hardware decoding, the colour conversion on the card) 0–4 %. The 4K limit is the memory traffic of
  the BGRA frames, not the cores. Found instead, no GPU: (c) decoding the sources at the size they are drawn at — «Быстрый» ×2.2,
  «Средний» ×1.6, the picture VMAF 99.5 against today's (the files of those presets change). The owner (2026-11-23): (c) and the cheap part of (a) — Phase 58.
- **FU-EX.1 — «Кодек и пресет» instead of «Скорость кодирования» (the product owner, 2026-11-16; D060 §4)** — *taken by
  Phase 57 (D076): codecs, file types and presets.* The original note: «Скорость кодирования» is the H.264 preset (libx264 fast / medium / slow, NVENC p3 /
  p5 / p7 — faster, a larger file), which users read as unclear. Proposed: a «Кодек» chooser in the style of CapCut — each
  choice with a two-line description — that folds the preset in (H.264, later HEVC / AV1 of D059 E5 with their calibration and
  compatibility notes), together with a rework of the export dialog's preview of the output. Needs a product decision on the
  codecs offered first.
- **FU-UI.1 — The Inspector in collapsible sections, their state kept across clips (the product owner, 2026-11-09)** — *taken
  by Phase 38 (D057 §3.1).*
  *Future / Backlog: a UX optimisation, not planned, not implemented.* Today the Inspector is one long list and its scroll
  position resets with every newly selected video clip, so the user scrolls to the same section again each time. Target:
  the settings in logical collapsible sections (accordions) the user opens as needed; the open / closed state kept when
  switching between clips — one state for the Inspector, never per clip and never reset by a selection; collapsed, the
  list takes minimal room; a new section added without reworking the panel (a reusable section element, the state keyed
  by the section's id). Needs a short specification of the sections and whether the state survives a restart.
- **FU-21.1 — "Previous marker" status message (marker issue)** — *Phase 25 (D040 §2).* Going to a marker outside the clip sometimes first shows
  "There is no marker before the playhead", although a second press moves the playhead; after returning, the warning
  stays in the status bar. Cause to be found (Previous / Next compare with the playhead's nearest frame; a successful jump
  reports nothing, so an earlier message is not replaced). Details: `docs/PHASE21_MANUAL_TEST_PLAN.md`, "Follow-ups".
- **FU-21.2 — Markers stay in place when a clip is moved (marker semantics)** — *Dropped by the owner for good (2026-12-08, D088); the timeline's markers stay as they are.* Markers are sequence (timeline) markers and
  D027 says no edit moves them, so this is the current decided behaviour. Open product question: whether markers bound
  to a clip (moving with it) are wanted. Not to be treated as a bug before that is decided.
- **FU-22.1 — The hold markup mode left on its own after entering it (observed at Step 22.6)** — *Phase 25 (D040 §3).* With the
  playhead put on 00:00:10:00 by a click on the ruler and a video clip selected, "Mark holds" entered the mode ("Preparing
  the frame…"); a few seconds later the playhead stood on 00:00:09:23 and the mode was off (a seek leaves it, D034). Entering
  again at 00:00:09:23 kept it. Phase 19 code (D034), untouched by Phase 22; to be reproduced and analysed separately.
- **Export of vertical video without unwanted black bars** — *Phase 26 (D041): the canvas offered by the first video,
  one-off Fill / Fit commands; a blurred background and a persistent mode left out.* A vertical (portrait) clip exported on
  a landscape canvas comes out with black bars at the sides (the D018 fit of a picture to the canvas).
- **FU-24.1 — Sliders for other numeric fields (recorded at Phase 24, D039 §8)** — *Fade In / Out and the hold line width in
  Phase 25 (D040 §4); a Speed slider not wanted; dragging on labels stays backlog.* Phase 24 adds sliders only to Opacity
  and Volume. Candidates: Fade In / Out (a slider up to the clip's length), Speed (detents at 0.5 / 1 / 2 ×), dragging on
  the label of Scale / Rotation / Position, the hold line width. Not decided; the exact numeric fields stay in every case.
- **FU-24.2 — `appsettings.json` read from the current directory (observed at Phase 24, D039 implementation notes)** —
  *Phase 25 (D040 §1).* The host's content root was the process's current directory: started from another folder the app
  ran with the defaults and without the `Ffmpeg:*` paths.
- **FU-25.1 — The Inspector's numeric fields cut a three-digit value (found at Step 25.6)** — *fixed in Phase 25 (FU-25.1
  commit, the product owner's request of 2026-10-19).* «100» showed as «10(» (Громкость, Масштаб, Непрозрачность and every
  other Inspector field with a long value): Fluent's two spinner buttons (≈ 35 px each) left the 104 px field ≈ 19 px of
  text. The Inspector's numeric-field style narrows the buttons to 22 px and the text padding (the text ≈ 49 px; width,
  height and behaviour unchanged). Checked in the real app at 1024 × 640 and 1440 × 900: 0, 1, 10, 99, 100, 999,5, 1000 /
  0, 10, 99, 100 / 0, 10, 99, 100, 200 whole, the spinner buttons, Undo / Redo, a save and reopen
  (`docs/PHASE25_MANUAL_TEST_PLAN.md`, FU-25.1 rows).
- **FU-25.2 — A field with a slider lost a typed fraction (found at the FU-25.1 check)** — *fixed on the branch; the product
  owner's decision of 2026-10-19: Opacity, Volume and the hold line width take whole values, a fraction saved before is shown
  as it is until it is changed.* Cause: `DecimalDouble.ConvertBack` rounded every value the slider wrote back — and the binding
  writes back also after the field moved the slider — so a typed «50,5» became 50 as a side effect, and a clip with a saved
  0,505 opacity showed 50 while the model kept 50,5 (the field hid the model's value). Removing the slider's snapping alone did
  not help (checked). Fix: the converter passes the value through unchanged; the view models round a typed value to a whole
  one, a half up (Opacity / Volume in `InspectorViewModel`, the line width in `HoldMarkupViewModel`); the three fields step by
  1 and show «0.####» (a whole value whole, a saved fraction as it is); the sliders' whole-step snapping of a drag unchanged.
  The other numeric fields keep their fractions (Скорость, Поворот, Масштаб, Кадрирование). Checked in the real app
  (`docs/PHASE25_MANUAL_TEST_PLAN.md`, FU-25.2 rows).

## Rule

Do not silently mark a phase complete.

A phase is complete only after its acceptance criteria are implemented and verified.

A new large function enters the plan only through its own justification and decision (D042 §3); the plan is not a list of
features to reach parity with other editors.
