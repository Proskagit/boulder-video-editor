# Project Progress

## Current phase

**Phase 69 / D089 — a clip's speed up to ×32 (2026-12-08) — implemented, the owner's manual check open** on `feat/phase-69-speed-x32` (from `main` `fde83ef`; `project.json` **v33**; not committed). Step 0: Phase 68 accepted, PR #101 merged, not released. Steps and presets up to ×32, the sound off above ×4 unless asked for, the Preview by key frames when it is late, the export without the frames between (D089: the measured tables). `phase-reviewer`: FAIL on evidence only (the gates not recorded yet, the sound rules untested) → tests added; also fixed: a race between a pause and a late reader, the log and the way on after the card fails in an export, fragmented MP4s; left: the key frames are cached by path for the session; no second review. Gates after the fixes: Debug / Release `--no-incremental -warnaserror` 0 / 0, `git diff --check` clean; Debug and Release + `AIVE_HEAVY_TESTS=1` with the in-app decoder: Vision 46, Project 798, Core 2 179, Export 160, Rendering 296, UI 1 505, Timeline 1 327, Video 613 (+3 skips), ExportEndToEnd 191 = 7 115, all green; two earlier Debug runs each had one rasterizer-failure test of `ExportServiceTests` fail under load (the known timing tests). The Inspector's section looked at and a preset's command run in a real window (a scratch program); not played in the real app. Portable 1.22.0 (`docs/PHASE69_MANUAL_TEST_PLAN.md`). Next: 70 — FU-MU.2.

**Phase 68 / D088 ACCEPTED by the owner (2026-12-08)**, PR #101 merged (`fde83ef`), not released. The separate steps of the manual plan were not reported. The entry below is as written before the acceptance.

**Phase 68 / D088 — the postponed small features (2026-12-08) — implemented, the owner's manual check open** on `feat/phase-68-small-features` (from `main` `53e4d8e`; `project.json` **v32**). Step 0: Phase 67 accepted, PR #100 merged, not released. The models' offer by what is missing, the text background's rounding and lines, the plates' shift, the export's cover. `phase-reviewer`: FAIL (a corrupt test string; the wait for an unfinished cover invisible and not cancellable) → fixed with tests, also: the cover never replaces a project file; no second review. Gates after the fixes: Debug / Release `--no-incremental -warnaserror` 0 / 0, `git diff --check` clean; Debug and Release + `AIVE_HEAVY_TESTS=1` with the in-app decoder: Vision 46, Project 797, Core 2 166, Export 153, Rendering 296, UI 1 503, Timeline 1 322, Video 602 (+3 skips: AV1 on the processor twice, the scrub benchmark), ExportEndToEnd 191 = 7 076, all green. The inspector and the export window looked at with a scratch program; the bundled ffmpeg run by hand with a cover (H.264, HEVC, AV1). Portable 1.21.0 (`docs/PHASE68_MANUAL_TEST_PLAN.md`). Next: 69 — the clip's speed up to ×32.

**Phase 67 / D087 ACCEPTED by the owner (2026-12-08, the check of 1.20.5: «теперь все норм работает»)**, with D085 §8–§9: a PR into `main`, the owner merges; not released. The separate steps of the manual plan were not reported. `phase-reviewer` looked at the first version only, not at the amendments. The entries below are as written before the acceptance.

**D085 §9, D087 §10 (2026-12-08, the owner's check of 1.20.4):** a sped-up clip prepares only the frames it shows and catches up when late; the language vote by length, no word over 2 s, no lone «Спасибо.». Gates: Debug / Release `--no-incremental -warnaserror` 0 / 0; `AIVE_HEAVY_TESTS=1`, the in-app decoder: 7 039 (+2 skips) but the known load-dependent `A_rasterizer_failure_while_the_writer_waits_never_deadlocks` in both full runs (10 reruns green; the export is unchanged). Portable 1.20.5. Not committed; the owner's check open.

**D085 §8 — the frozen picture and the stutter in «Карелия» (2026-12-08, the owner's check of 1.20.3):** a paused click waited for ever for a clip the playhead had left before its first picture; HEVC in tiles (phone videos) is played on the graphics card (the processor gives 50–70 fps). Gates: Debug / Release `--no-incremental -warnaserror` 0 / 0; `AIVE_HEAVY_TESTS=1` with the in-app decoder: Release all green (7 033, +2 skips), Debug one failure, `InspectorAudioTests.Volume_and_mute_while_playing_reopen_no_decoder_and_never_buffer` (its message not captured; 16 reruns green). Portable 1.20.4. Not committed; the owner's check open.

**Phase 67 / D087 §9 — amendment 3 (2026-12-08, the owner: «Да, исправь»):** the ducking's speech analysis with the same fresh detectors, its own cache version. Gates: Debug / Release `--no-incremental -warnaserror` 0 / 0; Debug and Release + `AIVE_HEAVY_TESTS=1`: 6 932 (+12 skips) but one failure in each full run — Release `WasapiAudioOutputDeviceTests.Clock_CountsPlayedFrames_FreezesOnStop_AndIsCumulativeAcrossSessions` (the real sound card), Debug the known rasterizer-failure flake; five reruns of each green. Portable 1.20.3. Not committed; the owner's check open.

**Phase 67 / D087 §8 — amendment 2 (2026-12-08, the owner: one phrase of three recognised in a clip by a river):** the speech detector's memory fades in a long noise; two detectors begun anew every 10 s, stricter on a lone «Спасибо.», a first phrase no longer stretched over an earlier noise. Compared on 23 of the owner's videos (lab `C:\BoulderSubtitlesLab\miss`). Gates: Debug / Release `--no-incremental -warnaserror` 0 / 0; Debug and Release + `AIVE_HEAVY_TESTS=1`: 6 931 (+12 skips), but `ExportServiceTests.A_failure_in_one_of_several_rasterizers_propagates_and_abandons_everything` failed once in Release (the export is untouched; six reruns of the suite green). Portable 1.20.2. Not committed; the owner's check open.

**Phase 67 / D087 §7 — amendment 1 (2026-12-08, the owner's check of 1.20.0: the editor froze at the end of the recognition):** the subtitle row's binding threw when the first rows were built; a failure of the interface then hung in the host's disposal without a log line — both fixed; «Хайлайты ▾» → «Распознавание ▾». Checked in the real app (Debug, a copy of the owner's project, UI Automation): 249 subtitles, go to, delete, close; with the old binding put back the app logs the failure and exits. Gates: Debug / Release `--no-incremental -warnaserror` 0 / 0; Debug and Release + `AIVE_HEAVY_TESTS=1`: 6 928 (+12 skips). No test for the exit after a failure (checked by hand only). Portable 1.20.1. Not committed; the owner's check open.

**Phase 67 / D087 — subtitles from the speech (2026-12-08) — implemented, the owner's manual check open** on `feat/phase-67-subtitles` (from `main` `2d78f4a`; `project.json` **v31**; not committed). Step 0: Phase 66 accepted, PR #98 merged, v1.19.7 + models-1.1 released; PR #99 merged, not released (G10 not reported). whisper.cpp (Whisper.net 1.9.1) in a process of its own, `large-v3-turbo` q5 downloaded on consent, the «Субтитры» window, the `.srt`. `phase-reviewer`: FAIL (6 blocking) → fixed with tests (D087 §6); no second review. Gates after the fixes: Debug / Release `--no-incremental -warnaserror` 0 / 0, `git diff --check` clean; Debug and Release + `AIVE_HEAVY_TESTS=1`: Vision 45, Project 793, Core 2 151, Export 153 (the known rasterizer-failure flake in Debug, green on its own rerun), Rendering 290, UI 1 495, Timeline 1 316, Video 494 (+12 skips; the in-app decoder's run separately with `AIVE_DECODER_DIR`, green), ExportEndToEnd 191 = 6 928. No automated test: the worker's change from the graphics card to the processor midway. Portable 1.20.0 (`docs/PHASE67_MANUAL_TEST_PLAN.md`).

**D062 amendment 2 — COROS's first climb at its real time (2026-12-08)** on `fix/coros-first-climb` (from `main` after PR #98, `a96be4a`): the import moves the first climb of a COROS file to end where the next split begins when the gap and the altitude agree (08.08: 83 s, 27.09: 123 s, 25.11: 504 s); saved projects keep their climb. Research: `docs/COROS_FIT_ROUTE_METADATA_RESEARCH.md` (grade and result are in the file, the ascent style is not). `phase-reviewer`: FAIL (an old untouched mark set the new area's start) -> fixed with tests -> PASS WITH NOTES. Release `--no-incremental -warnaserror` 0 / 0, `AIVE_HEAVY_TESTS=1`: Core 2 131, Project 793, Timeline 1 311, UI 1 485, Export 153, Rendering 290, Vision 41, Video 491 (+12 skips), ExportEndToEnd 191. Flaky: UI `InspectorAudioTests.Volume_and_mute_while_playing_reopen_no_decoder_and_never_buffer` (an extra opened decoder; on `main` 2 of 12 runs too). `Telemetry.LocalTests`: 36 passed, 3 skipped, 1 failed - `Phase354RealProjectTests` C8, outdated since D078 amendment 4 (fails without the move too). The owner's manual check (`PHASE43_FIT_IMPORT.md` G10) open.

**Phase 66 / D086 §12 — accepted by the owner (2026-12-08, 1.19.6); the closing review.** Release on `82662b5` (`--no-incremental -warnaserror` 0 / 0, `AIVE_HEAVY_TESTS=1`, the in-app decoder): all suites green. `phase-reviewer`: FAIL (music applied during an export; the highlights never cached without the scene model) → amendment 7 with tests. Re-review: the seven findings closed; a stray file taken out of the unpushed commit, a pasted sound's new track fixed with a test. Gates on `b3364e7`, Debug and Release (`--no-incremental -warnaserror` 0 / 0, `AIVE_HEAVY_TESTS=1`, the in-app decoder): Core 2 116, Project 792, Timeline 1 308, Export 153, Rendering 290, Vision 41, UI 1 485, Video 582 (+2 skips), ExportEndToEnd 191 — green but the known NavigationGrid timing flake once in each Timeline run (then 10 of 10 green; the playback code is untouched).

**Phase 66 / D086 §11 — amendment 6 (2026-12-08, the owner's check of 1.19.5):** the filter panel's button searches (it closed the panel before its command ran) and is «Применить фильтры»; the artist's country (23). Checked live by pressing the real button. Portable 1.19.6. Gates (Debug `--no-incremental -warnaserror` 0 / 0): UI 1 477, Core 2 116, Project 792, Timeline 1 306, Export 153, Rendering 290, Vision 41, Video 487 (+12 skips), ExportEndToEnd 188 (+3) — all green. Not pushed; the Release gates and the `phase-reviewer` review not run yet.

**Phase 66 / D086 §9–§10 — amendments 4–5 (2026-12-08, the owner's check of 1.19.4: «всё ок»; wishes for the window):** the window as tall as its list, licence buttons and «Подобрать заново», «Моменты» → «Хайлайты», Jamendo filters the licences itself (about 90 % of its answers were ND); «Фильтры» — genre, mood, instruments, tempo, singing, sound. The real window looked at with live tracks (a scratch program). Gates (Debug, `--no-incremental -warnaserror` 0 / 0) all green: UI 1 477, Core 2 116, Project 792, Timeline 1 306, Export 153, Rendering 290, Vision 41, Video 486 (+12 skips), ExportEndToEnd 188 (+3). Portable 1.19.5. Not pushed; the Release gates and the `phase-reviewer` review not run yet.

**Phase 66 / D086 §8 — amendment 3 (2026-12-07, the owner's check of 1.19.2: «намного лучше» with the scene model):** «Применить» takes the nearest free audio track (a new one only when none is free; nothing cut); an audio track emptied by a move to another track or by a deletion (the owner, the same day) is removed with it. Tests +9. Gates: Debug `-warnaserror` 0 / 0; Core 2 116, Project 792, Timeline 1 306 (the known NavigationGrid timing flake once in 4 runs), Export 153, Rendering 290, Vision 41, UI 1 471, Video 477 (+12 skips), ExportEndToEnd 188 (+3) — all green. Portable 1.19.4. Not pushed; the owner's check open; the Release gates and the `phase-reviewer` review of the phase not run yet.

**Phase 66 / D086 — music suggestions (FU-MU.1), 2026-12-01** on `feat/phase-66-music` (from `main` `cd57037`): Step 0 — Phase 65 accepted (check of 1.18.3, PR #97 merged `cd57037`, release v1.18.3); the backlog reviewed (D086 §4). §1 researched (`docs/MUSIC_SUGGESTIONS.md`): Jamendo is the only music catalogue with an API (directly with our `client_id`, or anonymously through Openverse — checked live: tags with `speed_*`, licences, related tracks; 100 / min, 1 000 / day); Jamendo's public test `client_id` is suspended. The owner answered Q1–Q9 the same day (D086 §3a: Jamendo with Openverse as the fallback, one application key, licences without ND as a multiple choice in the settings, credits at the end of the YouTube timestamps, automatic segments, a new audio track, motion + sound + people now and a scene model later, the month's popularity with a setting). **Step 1 (2026-12-01):** `Core/Music` (`MusicLicences`, `MusicLicence`, `MusicTrack`, `MusicQuery`, `IMusicCatalog`, `MusicCredits`), `UserSettings.MusicLicences` / `MusicPopularity`, `Infrastructure/Music` (`JamendoMusicCatalog`, `OpenverseMusicCatalog`, `FallbackMusicCatalog`); tests `MusicLicenceTests` 16, `MusicCatalogTests` 9 — green; Infrastructure `-warnaserror` 0 / 0. Not wired into the app yet. **The Jamendo key** (registered by the owner 2026-12-01) is kept in `src/App/appsettings.Local.json` (git-ignored; read after `appsettings.json`, before the environment and the command line; `AppConfigurationTests` +1); the release build will get it from a CI secret. Checked live: the key works for a plain list (`/tracks/?limit=2`, with `license_ccurl`, `musicinfo`, `audiodownload_allowed`), but **every filtered search — tags, fuzzytags, namesearch, even `id=` — answers «success» with 0 results** Narrowed down (17 + 17 probes): plain database filters work (`speed`, `vocalinstrumental`, `gender`, `acousticelectric`, `durationbetween`, `type`, `order=id_desc`; `albums` / `artists` by id and name), everything served by Jamendo's search engine answers empty without `results_fullcount` (tags, fuzzytags, `search`, `id`, `album_id`, popularity / relevance / date orders, `boost`, `ccnd`, `tracks/similar`, `autocomplete`; `lang` an internal error), 6 repeats each — Jamendo's search engine, not our key; other clients report the same as intermittent (2026). So `FallbackMusicCatalog` falls back on an empty answer, and `JamendoMusicCatalog` asks `fullcount=true` and repeats an empty answer without the count up to 2 times (tests +2, `MusicCatalogTests` 11 green). **Step 2 (2026-12-01): the footage's energy and the segments.** `HighlightFeatures.Motion` (D086: per second the mean luma difference of consecutive key frames on a 64-px thumbnail per second between them, `FrameActivity`; computed in the moments' pass, no extra decoding) — `AnalysisVersion` 3, the cache stores it: **files analysed for the moments before are analysed once more** (the moments themselves unchanged). `Core/Music/FootageSegments`: the selected clips or the whole timeline (never the moments), per timeline second an energy 0…1 (motion 0.6 on a log scale 0.005–0.15, loudness 0.3 on −45…−15 dB, people 0.1; an unanalysed file 0.5; overlapping tracks the livelier), a 9-s running median, cuts at the clips' starts / ends, a long clip split where a level holds ≥ 25 s, neighbours of one level joined, pieces < 25 s into the nearer neighbour; level → Jamendo speed and mood words; `MusicSegment.Query` (a track as long as the segment, ≤ 5 min). The scales are guesses — **to be calibrated on the owner's footage**. Tests: `FootageSegmentsTests` 14, the analyser and the cache with the motion; solution Debug `--no-incremental -warnaserror` 0 / 0; Core 2 107, Video (highlights, music) 14, UI (highlights, settings) 29 — green. **Step 3 (2026-12-01): the window.** «Моменты ▾ → Подобрать музыку…» (`SuggestMusicCommand`; the selected video clips, else the whole timeline) → `MusicSuggestionsWorkflow`: the clips' files analysed by `HighlightsCoordinator` (the moments' pass and cache; `FeaturesOf`), `FootageSegments`, then `MusicSuggestionsViewModel` / `MusicSuggestionsView` in a modal window: the status and the analysis's progress, per segment «N. m:ss–m:ss · спокойно…», its top 5 (title, artist, length, licence, NC / SA notes), the first picked, a click picks another, ▶ / ■ listens (one at a time), «Похожие» (the picked one first, the rest replaced), «Применить» hands the picked tracks over (step 4), «Закрыть» stops everything. Listening: `MediaFoundationMusicPreviewPlayer` (NAudio.Wasapi's Media Foundation reader on the stream link, WASAPI shared; nothing on disk; no new package) — checked live: a Jamendo stream opens in 0.4 s. Composition: `HttpClient`, the catalogue (Jamendo with `Music:JamendoClientId`, else Openverse alone), the player, the dialog, the workflow. Tests: `MusicSuggestionsViewModelTests` 8 (incl. the real view), `MusicCompositionTests` 2; the localization allow-list +9 technical texts; 30 strings ru / en. Solution Debug `-warnaserror` 0 / 0; the Debug app starts (log clean). **Not checked by hand yet** (no test project with video driven here). **Step 4 (2026-12-01): «Применить», the credits, the settings.** `IMusicLibrary` / `MusicLibrary` (downloads into the project's «Музыка», a `.part` moved when complete, `<file>.credits.json`; unsaved project: `%LOCALAPPDATA%\BoulderVideoEditor\music`), `MusicPlacement` (a new audio track, each track under its segment, fades 1 / 1.5 / 3 s, one Undo), the workflow's apply (download → import → place; a track not downloaded named), `ExportWorkflow.MusicCredits` → the end of «Таймкоды для YouTube», settings «Музыка» (five licences, popularity). The key: `appsettings.Local.json` published with the build (`Publish-Portable.ps1` warns without it) — no CI secret needed, releases are built here. Checked live (scratch program): Openverse search per level, similar, a 9.7 MB download, its credits line. Tests: `MusicApplyTests` 6, `MusicLibraryTests` 4; gates Debug `--no-incremental -warnaserror` 0 / 0; Core 2 107, Project 792, Timeline 1 300, Export 153, Rendering 290, Vision 38, UI 1 461, Video 472 (+12 skips: in-process without `AIVE_DECODER_DIR`), ExportEndToEnd 188 (+3 skips) — all green. Manual plan `docs/PHASE66_MANUAL_TEST_PLAN.md`. **The owner's manual check open.** **2026-12-06:** Jamendo's search answers again (tags, speed, popularity, `search`, `id`; `tracks/similar` still empty for every track) → «Похожие» through Jamendo search by the seed's tags and speed (`JamendoMusicCatalog.LikeQuery`), `FallbackMusicCatalog` tops up fewer than five from Openverse, non-downloadable tracks not offered, HTML entities decoded (`MusicHttp.Text`). Live: 5 per level from Jamendo (+ Openverse top-up), 5 similar. Tests: `MusicCatalogTests` 14 (+3), Video music 18, UI music + localization 53 — green; Debug `-warnaserror` 0 / 0. **Portable `artifacts/portable/BoulderVideoEditor-1.19.0-win-x64`** (196 MiB, from `d9b3ac0`, the minimal FFmpeg 9.0.2 of `ffmpeg-minimal-main-cd57037` with `ffmpeg\decoder\`, the Jamendo key in `appsettings.Local.json`); started: the log clean. Waiting for the owner's check. **Amendment 1 (2026-12-06, the owner's check of 1.19.0: «технически работает, но целевое не достигнуто»):** the listening's volume slider; the lab (`C:\BoulderMusicLab`, «Сочи» via a copy of project.json) — the hand-held motion measures the shake (even de-shaken), SigLIP 2 zero-shot names the scenes right; the owner chose all together and fp16 186 MB: `scene-v1` (DirectML ≈ 30 ms a frame), the scene table, scenes in the analysis (v4), energy / tags / segments by the scenes, no track twice in the window (D086 §6). Tests +18 (SceneTests 9, analyser, cache, Vision 3, window variety, volume). Gates (Debug `--no-incremental -warnaserror` 0 / 0): Core 2 116, Project 792, Timeline 1 300, Export 153, Rendering 290, Vision 41, UI 1 463, Video 475 (+12 skips), ExportEndToEnd 188 (+3) — all green. The model installed into this PC's `%LOCALAPPDATA%\BoulderVideoEditor\models\scene-v1` for the owner's check; a release needs `models-1.1`. **Portable `artifacts/portable/BoulderVideoEditor-1.19.1-win-x64`** (from `b607238`, the Jamendo key included; started, the log clean). Waiting for the owner's check of 1.19.1. **Amendment 2 (2026-12-06, the owner's check of 1.19.1):** his run analysed every file without the scenes (`noscene` in the cache keys; not reproducible here; his instances wrote no log) → the scene failure logged and shown in the window, such files never cached and analysed again; no track of the project's earlier windows offered again; a search field per piece; the playing track's outline with scrubbing (D086 §7). Tests: UI 1 468, Video 477 (+12 skips), Core 2 116 etc. — all green; Debug `--no-incremental -warnaserror` 0 / 0. Portable **1.19.2** (`artifacts/portable/BoulderVideoEditor-1.19.2-win-x64`, from `8d9f2a2`, the key included; started, the log clean). Waiting for the owner's check of 1.19.2. Next: the footage's energy and the segments, then the window.

**Phase 65 / D085 — ready for acceptance (2026-12-01):** the owner is ready to accept; CI at `6dfca2c` was red on two timing tests that a slow runner overran (the paused-audio test's 200 ms delay between ten seeks; a background decoding's single 500 ms Preview touch). Fixed in the tests only (`57c9a09`): a 1.5 s delay; the Preview kept busy by a timer for the whole check. CI run `46606047347` green. PR #97 waits for the owner's merge.

**Phase 65 / D085 §7 — amendment 3 (2026-12-01):** clip 161120's still frame while playing: zoomed ×2.24 → played at 3360 × 1890, its HDR graph 56 fps < 60. While playing HDR videos decode no larger than 1920 × 1080 (`PlayingHdrBox`; review PASS WITH NOTES → a box, not a share): playing 0 % stale, a jump 0.5–0.95 s; sharp on pause. Log files `shared: true` (a second instance silenced the owner's log). Paused-drag stall not reproduced on the bench. Gates (2026-12-01): Debug / Release `-warnaserror` 0 / 0; all green but the known ExportService rasterizer flake once in Debug (Core 2 076, UI 1 445, Timeline 1 300, Video 548). Portable 1.18.3.

**Phase 65 / D085 — open (2026-12-01, paused on the owner's word):** the owner chose the processor where it wins (Q5 amended, D085 §6). His check of 1.18.2: «twice better», the split screen much nicer; open — clip `video_20261125_161120` (V1 at 114.0–161.5 s, source 235.1–282.6 s, ×2.24 crop, a Follow part 239.95–252.97 s, holds with `hidesOutlinesBehindPeople`): paused scrubbing stalls ≈ 6 s at some places, repeatedly; Follow's real-time play shows a still frame. The bench (copy `C:\BoulderPreviewLab\project-25.11.26-copy2`, `--range 114.5-160`): paused seeks fine (median 120 ms), but **`playseek` inside the clip never settles within 5 s (NaN)** — the lead to follow; suspect also the people / occlusion analysis waiting for the Preview (A′) while the Preview waits for its masks. His session wrote no log after 00:59 (to check).

**Phase 65 / D085 §6 — amendment 2, the owner's check of 1.18.1 (2026-12-01):** «much better», memory 2.2–2.5 GB, closing works; left: a jump while playing on the split screen ≈ 1.5 s, the first Play ≈ 4 s, «Буферизация» up to 4 s. Found: playing on the card inside the app is the slowest path (75–130 fps vs 200–350 on the processor); the sound rebuilt at every paused seek (up to 290 ffmpeg.exe processes a minute); rotated videos went to ffmpeg.exe (the release DLLs lacked transpose / hflip / vflip). Changed: the processor while playing, the card for pauses / clicks / drags, Play keeps the paused decoders (`KeepDecodersOnPlay`); the export decodes on the processor; the paused sound waits 0.3 s of rest; rotated videos inside the app on the processor (+ the card's chroma siting). Measured: a jump while playing on the split screen 2.9–3.8 → 0.8–1.0 s, Play start 0; parity on the release DLLs (run 46516932029): 12 / 12 cases 39 / 39, three rotated files 17 / 17 in 12 cases. Review: BLOCKED — the processor while playing / for the export reverses the owner's Q5 (the card by default): **the owner's decision needed**; the review's notes fixed (the rotation test, the audio release under the lock, the export comment). Gates (c0e8b75, then the allow-list): Debug / Release `-warnaserror` 0 / 0; green but the known timing flakes (NavigationGrid once in Debug, ExportService rasterizer once in Release; ci.yml's PreviewLayers scrub flake once). Portable 1.18.2.

**Phase 65 / D085 §5 — amendment 1, the owner's check of 1.18.0 (2026-11-30):** the playhead ran on while dragged during playing; ≈ 2 s before the Preview moved after Play; micro-stutters on a two-crop split screen; 10 GB; the window would not close. Cause: the card's **video memory** ran out (≈ 0.46 GB per open 4K HEVC decoder) and files fell back to in-app software decoding; the GC kept ≈ 5 GB committed. Fixed: idle decoders sleep after 3 s (`aived_sleep`, API 3; pool 12), a card failure retried after 60 s, the cache keeps a stream's first 120 pictures, `System.GC.ConserveMemory` 7 (5.7 → 2.2 GB, export unchanged), `HandoverLead` 0.4 s (the worst start 1.55 s stopped → 0.4 s), the drag holds playing (Space = pause, the end stays paused), closing waits ≤ 5 s. Review: PASS WITH NOTES (Space and the end drop → fixed). Gates on 67b38b9 (+ the scrub fix): Debug / Release `-warnaserror` 0 / 0; all suites green (UI 1 445, Video 540 +2 skips) but the old `ExportServiceTests` rasterizer flake once in Debug. Portable 1.18.1.

**Phase 65 / D085 §3–§4 — the decoder inside the app (variant B, the owner's choice, 2026-11-30)** on `feat/phase-65-inproc-decoder` (PR #97). The owner's answers: Q1 Б-full, Q2 always the exact frames, Q3 the frame cache (≈ 1 GB), Q4 + ≈ 20 MB, Q5 the graphics card by default for the Preview and the export. Found first: D3D11VA frames repacked into the software decoder's format are **byte-identical to software decoding** (without the repack the Sony 4K frames differ). Implemented: `tools/ffmpeg-minimal/aivedecode` (C shim, API 2: a seek within the GOP decodes on), `build.sh` a second LGPL decode-only shared build of FFmpeg 9.0.2 + `aivedecode.dll` (checks, notices `make-decoder-notices.py`, `decoder\` in the package; the workflow compares the DLLs and runs the in-process tests on Windows), `src/Video/InProcess` (`InProcessVideoDecoder` behind `IVideoDecoder`: pool of 6 idle decoders, one D3D11 device, the frame cache, preroll seeks, GPU→software and →ffmpeg.exe fallbacks; paused pictures and the export on the GPU). Measured on the app's path (copy of «25.11.26», FFmpeg 9.1 DLLs locally): a paused click 566 → 173–231 ms (35 ms into an open file), at window bounds 478 → 107–122 ms; scrubbing at 4 s/s 1.7–3.3 → 4–9 pictures/s; memory 0.7 → ≈ 3.9 GB (1 GB cache). Gates (2026-11-30, with `AIVE_DECODER_DIR`): Debug / Release `--no-incremental -warnaserror` 0 / 0; Debug and Release + `AIVE_HEAVY_TESTS=1`: Vision 38, Project 792, Core 2 075, Export 153, Rendering 290, UI 1 442, Timeline 1 298, Video 538 (+2 skips; +95 in-process), ExportEndToEnd 191 = 6 817 — all green but the old `ExportServiceTests` rasterizer timing flake (also on clean `main`). Commits f534870, 632aa24 (buffer / buffersink are libavfilter's own), 673b31c (API 2, the CI skips, the busy test); the release DLLs (FFmpeg 9.0.2, 13.4 MB) from «Minimal FFmpeg»: Preview = export byte for byte (`parity-app`, 39 / 39 every case). Review `phase-reviewer`: FAIL (the waiting frame returned out of turn on a forward continuation — a skipped frame and a false cache link; software decoding single-threaded where the card did not take a file; docs) → fixed with a regression test. Memory ≈ 4.9–5.6 GB (6 idle decoders + 1 GB cache; up to ≈ 7.8 GB with 4K / export-size graphs idle) — a question to the owner. Re-review: PASS WITH NOTES. Gates on d9040f4 (2026-11-30, `AIVE_DECODER_DIR` set): Debug / Release `--no-incremental -warnaserror` 0 / 0, `git diff --check` clean; Debug and Release + `AIVE_HEAVY_TESTS=1`: Vision 38, Project 792, Core 2 075, Export 153, Rendering 290, UI 1 442, Timeline 1 298, Video 539 (+2 skips; 96 in-process), ExportEndToEnd 191 = 6 823 — all green. «Minimal FFmpeg» on d9040f4 (run 46465530255): both builds identical, the Windows check and the in-process tests green; its package: Preview = export 39 / 39 in all 12 cases. ci.yml: two Phase 64 timing tests made independent of the runner's speed (`KeptDecodersPlaybackTests`, `YieldingDecoderTests`). Portable `artifacts/portable/BoulderVideoEditor-1.18.0-win-x64` (195 MiB, + 13.5 MiB; the decoder loads from `ffmpeg\decoder\` at start).
**Phase 65 / D085 — variant B researched (a decoder inside the app); the timeline panned by the middle button (2026-11-30)** on `feat/phase-65-inproc-decoder` (from `origin/main` `dccbcea`; `project.json` v30 unchanged). **Step 0:** Phase 64 (D084) accepted by the owner on 1.17.0, PR #96 merged (`dccbcea`). **§1 (research, no product code):** a prototype of variant B — `tools/preview-bench/native/aivedec.c` (a C shim over an LGPL FFmpeg 9.1 shared build, downloaded on the owner's word into `C:\BoulderPreviewLab`; built with MSVC) and the bench's `inproc-*` / `scrub-app` sections — measured on a copy of «25.11.26» (`C:\BoulderPreviewLab\project-25.11.26-copy`): with D3D11VA a paused click 0.62 s → ≈ 0.07–0.16 s, a click while playing ≈ 0.06–0.13 s, scrubbing 2–3 → 8–20 exact pictures/s (the exact frame 30–250 ms after the stop), a step back ≈ 50 ms; ≈ 100 MB per GPU decoder (software frame threads 0.4–0.8 GB); byte-identical to `ffmpeg.exe` of the same libraries (the portable's 9.0.2 differs when scaling — the DLLs must come from the same build); key frames / a small picture while dragging gain little; options and licences in `docs/PREVIEW_SPEED.md` §6 — **waiting for the owner's decision on B**. **§2 implemented:** the middle button held on the timeline's ruler / tracks drags it like a canvas (the owner's choice), along the time and across the tracks, the four-way cursor (`TimelinePan`, `TimelineView`; applied move by move, ends when the button is found up); +6 UI tests. Review `phase-reviewer`: PASS WITH NOTES (a lost release, an offset changed during the drag, §6's wording of the scrub sampling / memory / cache, the manual plan's item 8) → fixed. Gates (2026-11-30): Debug / Release `--no-incremental -warnaserror` 0 / 0, `git diff --check` clean; Debug and Release + `AIVE_HEAVY_TESTS=1`: Vision 38, Project 792, Core 2 075, Export 153, Rendering 290, UI 1 442, Timeline 1 298, Video 443 (+2 skips), ExportEndToEnd 191 = 6 722 — Release all green; in the full-solution runs the old timing tests flake under the parallel load (`ExportServiceTests.A_rasterizer_failure_while_the_writer_waits_never_deadlocks` in 4 of 6 branch runs, once a `PreviewLayersTests` scrub test), green alone in both configurations; on a clean `main` `dccbcea` the same Export test and two others (Timeline, Rendering) flake in 3 of 5 runs — not this phase's. Manual plan `docs/PHASE65_MANUAL_TEST_PLAN.md`; portable 1.17.1.


**Phase 64 / D084 — the backlog fixes FU-TL.1, then the Preview's speed (2026-11-30)** on `feat/phase-64-preview-speed` (from `origin/main` `ae37cb1`; `project.json` v30 unchanged). **Step 0:** Phase 63 (D082, amendments 1–2) accepted by the owner, PR #95 merged (`ae37cb1`). **§1 implemented:** (a) a clip's speed on the magnetic main track moves the clips after it (faster: closer; slower: further), all in one Undo step with the magnet's moves; (b) the playhead goes to the cut after Q on the magnetic main track and after Delete / Ripple Delete; (c) the Media Browser's scroll bar is never a blank place for the rubber band; (d) «Моменты ▾»: two items that act at once instead of the gym check item (default unchanged: FIT → the gym's moments). Review `phase-reviewer`: FAIL (a gap the magnet closed before the clip left the speed step with the clip's old place — an overlap; a plain Q stopped by a dissolve moved the playhead) → fixed with regression tests → PASS WITH NOTES (D084's text made precise: on the magnet a stopped Q still takes the playhead to the new cut; a speed set on the linked sound keeps D022's rule). Gates (2026-11-30): Debug / Release `--no-incremental -warnaserror` 0 / 0, `git diff --check` clean; Debug and Release + `AIVE_HEAVY_TESTS=1`: Vision 38, Project 792, Core 2 072, Export 153, Rendering 290, UI 1 436, Timeline 1 289 (Release: the old `PlaybackReleaseTests.Release_runs_once…` timing flake once, green on three reruns and the suite's rerun), Video 442 (+2 skips), ExportEndToEnd 191 = 6 705. Manual plan `docs/PHASE64_MANUAL_TEST_PLAN.md`. **§2 (FU-PV.1):** the Preview's waits measured on a copy of «25.11.26» (`tools/preview-bench`, `docs/PREVIEW_SPEED.md`); the owner chose **A + A′** (Q2–Q4 yes, the version stays 1.17). **A** — the Preview keeps its decoders: a rebuild at the same position takes over the readers that decode the same frames; a changed size / decoding gets a new reader (opened 1.5 s ahead while playing) with the old one standing in; a rebuild keeps the project grid (a pause between frames switched to the 60.005-fps navigation grid and restarted everything); paused readers decode in software and Play hands them to hardware ones. **A′** — the background jobs (moments, people, camera motion, thumbnails, waveforms, clean-up) run their ffmpeg below normal priority and wait while the Preview plays or seeks (`PreviewActivity`, `YieldingVideoDecoder` / `YieldingAudioDecoder`). Measured: Play 1.0 s → 0, Pause 0.64 s → 0, an edit elsewhere 0.66 → 0.01 s, a paused seek 0.68 → 0.60 s, a seek during an analysis 1.24 → 0.63 s. Review `phase-reviewer`: FAIL (a still image's reader reopened on Play) → fixed with a test (+ a frame before a reader's start never shown, CheckReady's race, a test race) → PASS WITH NOTES. Gates (2026-11-30): Debug / Release `--no-incremental -warnaserror` 0 / 0, `git diff --check` clean; Debug and Release + `AIVE_HEAVY_TESTS=1`: Vision 38, Project 792, Core 2 075, Export 153, Rendering 290, UI 1 436, Timeline 1 298, Video 443 (+2 skips), ExportEndToEnd 191 = 6 716. Open question to the owner: the thumbnails and waveforms wait too while the Preview is busy.

**D082 amendment 2 and the phase's close (2026-11-30):** the owner's test project «Тест хайлайтов» (25.11, no FIT) — his 7 «VHS» marks all sat on the best pieces: without a FIT the climbing rule never ran (by it: 40 stretches, 24 % lit, no mark touched). «Моменты ▾ → Скалодром: лазание в центре кадра» — a check item, on by itself with a FIT, the session's choice. The X5's highlight detection is on-camera and closed (not portable). The owner closed the phase for now; its development → backlog FU-HL.1. Review PASS WITH NOTES (the check mark refreshed with the timeline too). Gates (2026-11-30): Debug / Release `--no-incremental -warnaserror` 0 / 0; Debug and Release + `AIVE_HEAVY_TESTS=1`: Vision 38, Project 792, Core 2 072, Export 153, Rendering 290, UI 1 429, Timeline 1 282, Video 442 (+2 skips), ExportEndToEnd 191 = 6 689 (UI rerun after the check mark's fix: 1 429 in both). Portable 1.16.2. Waiting for the owner's merge of PR #95.

**D082 amendment 1 (the owner's check of 1.16.0, 2026-11-30):** in the gym a moment is every stretch where someone climbs in the centre of the frame (the FIT areas repeated the FIT): a person in the frame's middle half, not at its bottom edge, pauses ≤ 6 s joined (`HighlightScoring.Climbing`, `HighlightFeatures.Climbing`, analysis v2); a gym session = a project with a FIT training attached. Measured on the product's own path: 27.09 — 99 % of the owner's climbing (11 / 11), 42 % lit; 08.08 — 83 % (12 / 17), 19 % lit. Trips unchanged (the owner: «30 % on the mark»). Insta360: Studio shows the camera's marks, kept in the file's trailer record «Anchors» (id 10, public in telemetry-parser, Apache-2.0); the owner's X5 files of 25.04 have it empty — a sample with marks needed. Backlog FU-TL.1 (c): the Media Browser's scroll bar. Review FAIL (the strips did not follow the training's usability) → `IsGym` = a training attached → PASS WITH NOTES. Gates (2026-11-30): Debug / Release `--no-incremental -warnaserror` 0 / 0, `git diff --check` clean; Debug and Release + `AIVE_HEAVY_TESTS=1`: Vision 38, Project 792, Core 2 072, Export 153, Rendering 290, UI 1 428, Timeline 1 282, Video 442 (+2 skips), ExportEndToEnd 191 = 6 688. Portable 1.16.1.

**Phase 63 / D082 — the moments on the timeline (2026-11-30) — implemented, the owner's manual check open** on `feat/phase-63-highlights` (`project.json` v30 unchanged). The owner chose variant Б after the research: **the gym** — a video clip with the FIT's route areas has them as its moments (no analysis); **every other clip** — «Моменты ▾ → Найти моменты» analyses its file in the background (`HighlightsCoordinator`: key frames only — `VideoDecodeRequest.KeyframesOnly` → ffmpeg `-skip_frame nokey` — with the people model of D061, the sound's loudness and flux; `HighlightScoring`: the project's analysed files ranked together, 13-s windows, 1 per file ≤ 60 s, 2 beyond, none < 5 s; cached in `cache\highlights`); amber strips along the clips' top; «Оставить только моменты» and «Удалить клипы без моментов» (`MomentEdits`: cuts on the frame grid, one Undo step, locked tracks left out, a clip not analysed never deleted). No new model. Measured on the product's own path (the owner's Sochi / Karelia): ≈ 2.0–2.4 min per hour of 4K on the RTX 4070 SUPER; the moments cover 18–20 % of the footage, P@3 min 0.58–0.66. Review `phase-reviewer`: FAIL (a failed analysis ended as «found», off-grid cuts, missing coordinator and edit-rule tests, docs) → fixed → PASS WITH NOTES (+ the worker's start race fixed). Gates (2026-11-30): Debug / Release `--no-incremental -warnaserror` 0 / 0, `git diff --check` clean; Debug and Release + `AIVE_HEAVY_TESTS=1`: Vision 38, Project 792, Core 2 070, Export 153, Rendering 290, UI 1 426, Timeline 1 282, Video 442 (+2 skips), ExportEndToEnd 191 = 6 684. Manual plan `docs/PHASE63_MANUAL_TEST_PLAN.md`; portable 1.16.0.

**Phase 63 — universal highlight detection: concept and research (2026-11-29)** on `feat/phase-63-highlights` (from `origin/main` `a660e98`). **Step 0:** Phase 62 (D081) accepted by the owner without remarks, PR #93 merged (`a660e98`), released as **v1.15.0**; the owner's priorities after v1.15.0 recorded in ROADMAP (1 universal highlights, 2 FU-PV.1, 3 Shorts concept, 4 attempt comparison; WASTED dropped for good). **Research** (no product code): what exists (D042 rough cut, D061, D078, D080, the lab's stages 0–2, the analyses' caches and queues), other products and open models with licences, the concept, the staged research plan and the owner's product questions — `docs/HIGHLIGHTS_CONCEPT.md`. **The owner's answers (2026-11-29):** Q1 В; Q2 — no automatic assembly: moments found on the videos already on the timeline, shown as a strip over the clip, the user trims / extends / deletes (actions «trim to the moment», «keep only the moments», «delete the clip»); Q3 Shorts → backlog; Q4 by a button for the whole timeline or the selected clips; Q5 А (Б if heavy); Q6 rather Б (5–20 s); Q7 А; Q8 А; Q9 360° → backlog, flat frame only. Recorded in `docs/HIGHLIGHTS_CONCEPT.md` §7–§8. **Stage 0 done (2026-11-29)** in `C:\BoulderHighlightLab\universal` (`STAGE0.md`): the gym truth from project copies (27.09 21 % kept, 25.11 15 %, 08.08 draft 24 %), the inventory of the raw sets (short clips, median 0.5–1.2 min), the metric (P@1/3/5 min, recall, file-discard AUC; random ≈ 0.16–0.23), decoding cost (full 11–16 min per hour of 4K; keyframes only ≈ 6 min on one core). 2026-11-30: the owner gave finished projects for 08.08, Sochi 16.05 and Karelia (no marking needed) — truth of 5 projects; trips keep a third, pieces 9–24 s (median 13–14 s). Backlog FU-TL.1 (the owner's remarks after Phase 63: speed on the magnetic track; the playhead after Q / delete). **Stage 1 done (2026-11-30)** (`C:\BoulderHighlightLab\universal\STAGE1.md`): gym — FIT climbs (start − 12 s, end + 2 s) give P@3m 0.73–0.83 on all three days, video-only brightness ≈ random; trips — people + sound 0.58–0.59 / Hit 0.62–0.65 vs middle-of-clip 0.41–0.49 / 0.43–0.54, threshold 0.65 / 0.75 not met; people on keyframes ≈ 1.1 min per hour of video. **Stage 2 done (2026-11-30)** (`C:\BoulderHighlightLab\universal\STAGE2.md`; on the owner's word downloaded to the lab: YAMNet weights (Google, Apache-2.0; AudioSet labels CC BY-SA 4.0) ported to torch, SigLIP 2 base (Apache-2.0), `h5py`, `transformers`): neither gives a robust gain on the two trips (speech helps Sochi 0.71, hurts Karelia 0.30; frame meaning 0.29–0.47); trips stay at people + loudness 0.58–0.59 / Hit 0.65 — a hint, not a cut; gym solved by FIT. No new model needed in the product. Also examined (2026-11-30): VideoHighlighter (AGPLv3, same kind of signals, 0.43 vs ours 0.40 on 3 Sochi clips) and Whisper large-v3-turbo keywords (no gain); coverage — gym: 20 % highlighted (FIT climbs) catches 48–81 % of what the owner kept; trips: only the top ≈ 10 % beats random (56–57 % vs 36–37 %). Waiting for the owner's decision on D082. No build or test run (documentation only).

**Phase 62 accepted (2026-11-29):** the owner's check of 1.15.0 without remarks, PR #93 merged.

**v1.15.1 (D083) accepted (2026-11-29):** the owner's check of portable 1.15.3, CI green, PR #94 merged (`834526e`); `origin/main` merged into `feat/phase-63-highlights` to record it.

**v1.15.1 — the owner's three remarks on v1.15.0 (D083, 2026-11-29)** on `fix/v1.15-owner-remarks` (from `main` `a660e98`;
`project.json` v30 unchanged; D082 reserved for Phase 63). §1 the markers' corner drawn over a track's buttons: the headers scrolled
less than the tracks by the tracks' horizontal bar → a pad under the headers, the corner pinned by the headers' own offset, full
width. §2 sound jobs «в очереди» for ever: the badge listed every setting a slider passed through → only the jobs the project
needs, each once; regression test (17 lines on the old code, as on the owner's screenshot). §3 dragging `T` without holds: the owner's answers Q1 A
(only `T` moves), Q2 A (sticks to the lift-offs and the playhead) → `MoveRouteStart` + the blue mark's drag (with an orange — its end). Amendment 1 (the owner's check of 1.15.2): the clips' «Очистка»
badge follows the job (gone when stopped, «Очистка 45 %» / «…» / «✕»). Amendment 2: a dragged `T` is a change by hand — kept by a new
`Z` and by D078's refinement (`FitAreaLayout.RouteStart`, optional `routeStartTicks`, no version change) and moves the climb's FIT mark
(the calibration learns it; amends D051 §4.3). Review of the amendments: PASS WITH NOTES (a refinement test and a sentence added).
Gates of amendments 1–2 (2026-11-29): Debug / Release `--no-incremental -warnaserror` 0 / 0, `git diff --check` clean; Debug and Release
+ `AIVE_HEAVY_TESTS=1`: Vision 38, Project 792, Core 2 059, Export 153 (the rasterizer-failure flake under the full load in both, green
on its own rerun in both), Rendering 290, UI 1 408, Timeline 1 282 (with the refinement test, rerun in both), Video 439 (+2 skips),
ExportEndToEnd 191 = 6 652. Portable 1.15.3. Review `phase-reviewer`: PASS WITH
NOTES (the wheel over the headers now inert — documented; status docs — updated). Gates: (2026-11-29) Debug / Release `--no-incremental -warnaserror` 0 / 0, `git diff --check` clean; Debug and Release +
`AIVE_HEAVY_TESTS=1`: Vision 38, Project 791, Core 2 059, Export 153 (the known rasterizer-failure flake under the full load in Debug,
green on its own rerun), Rendering 290, UI 1 407, Timeline 1 280, Video 439 (+2 skips), ExportEndToEnd 191 = 6 648 (with §3; the
re-review of §3: FAIL — a stray CR in a file → fixed, the drag clamped like the edit → PASS WITH NOTES). Manual plan
`docs/V1151_MANUAL_TEST_PLAN.md`.

**Phase 62 — the Preview at the size it is shown; sharp on pause; a faster colour correction (D081, 2026-11-29) — implemented,
the owner's manual check open** on `feat/phase-62-preview-size` (from `origin/main` `54ca45f`; `project.json` v30 unchanged).
**Step 0:** Phase 61 accepted (PR #92 merged). **Research** (no code): the owner's stutter at «Оригинал» is the HDR graph of D033
(≈ 200 ms CPU per 4K frame) and the colour correction on the CPU, not the composition (Avalonia already draws on the GPU); other
editors (Resolve, Premiere, CapCut, Shotcut) also lower the preview's resolution; owner's answers 1A–4A, the GPU frame → FU-PV.1.
**Step 1:** `PreviewDecodeSizes` (Core) — every video decoded no larger than it is shown in the Preview's area (the view's scale ×
the clip's largest drawn scale, eighths); `PreviewViewModel.SetViewArea` (the view reports its area, debounced 300 ms, and a scaling
change). Found on the copy of «25.11.26»: the followed clips' crop camera zooms ×2.8 / ×4.7 → no gain there; the owner chose
**while playing without Follow's zoom, sharp on pause** (D081 §5): the system 14.3 → 7.9 of 16 cores, the HDR ffmpeg 8.0 → 3.9.
`ColorAdjust` ×1.7 (38.7 → 22.2 ms per real 4K frame, one thread), the same bytes. Review: PASS WITH NOTES (a pause + rebuild
built for playing, the monitor's scaling, a refused layout's scale, Spin's ×1.8, the sampling text) → all fixed / documented.
Gates (2026-11-29): Debug / Release `--no-incremental -warnaserror` 0 / 0, `git diff --check` clean; Debug and Release +
`AIVE_HEAVY_TESTS=1`: Vision 38, Project 791, Core 2 059, Export 153, Rendering 290, UI 1 404, Timeline 1 277, Video 439 (+2 skips),
ExportEndToEnd 191 = 6 642. Manual plan `docs/PHASE62_MANUAL_TEST_PLAN.md`; portable 1.15.0.

**D080 amendments 3–4 (the owner's remarks on 1.14.2, 2026-11-29)** on PR #92: the climber chosen automatically on every clip; the
crop handles on a followed part (the clip's own frame); the dynamic scale kept in the part's keyframes (`TransformKeyframe.Zoom`, a
dynamic keyframe passes smoothly into a static one; a keyframe added between them keeps the drawn scale); ONNX Runtime loaded at start
and a plain «restart» message when it cannot be (the owner's 0x8007045A, not reproducible); the crop edge snaps to the canvas edges /
centre and other pictures; a ↺ beside each colour slider (to the «Автоулучшение» value, else 0; `VideoClip.ColorAuto`). Playback
stutter analysed (CPU composition at «Оригинал»), a separate GPU-renderer research phase proposed (prompt given to the owner).
Reviews: amendment 3 FAIL (a keyframe split between dynamic and static changed the picture) → fixed → PASS WITH NOTES (with
amendment 4). Gates (2026-11-29): Debug / Release `--no-incremental -warnaserror` 0 / 0, `git diff --check` clean; Debug and Release +
`AIVE_HEAVY_TESTS=1`: Vision 38, Project 791, Core 2 045, Export 153 (Release: the known rasterizer-failure flake once under the full
load, green on its own rerun), Rendering 290, UI 1 401, Timeline 1 277, Video 439 (+2 skips), ExportEndToEnd 191 = 6 625. Portable
`artifacts/portable/BoulderVideoEditor-1.14.3-win-x64`.

**D080 amendment 2 (the owner's check of 1.14.1, 2026-11-29)** on PR #92: Follow on the owner's two cropped clips was «pick a
climber» (people outside the window counted) — on a cropped clip only the people inside its window count and the most prominent
(where somebody is first seen) is chosen automatically (verified read-only on a copy of «25.11.26» with the cached analyses: both
follow); the main track = the project's V1 (`Sequence.MainVideoTrack`), not the lowest by ▲▼ (V3 had been moved under V1 — the magnet
pulled it and the texts); Move snaps to the canvas centre and to the other pictures' edges / centres (guide lines); the time ruler
pinned while the tracks scroll. Review PASS WITH NOTES. Gates (2026-11-29): Debug / Release `--no-incremental -warnaserror` 0 / 0,
`git diff --check` clean; Debug and Release + `AIVE_HEAVY_TESTS=1`: Vision 38, Project 789, Core 2 044, Export 153, Rendering 290,
UI 1 395, Timeline 1 277, Video 439 (+2 skips), ExportEndToEnd 191 = 6 616. Portable `artifacts/portable/BoulderVideoEditor-1.14.2-win-x64`.

**D080 amendment 1 (the owner's check of 1.14.0, 2026-11-29)** on the same branch / PR #92: «Масштаб, %» = the zoom over the
starting frame (whole percent, sliders, 120 % by default, gentler: compensation 0.6, σ × 4, a 3 s median), the scale only on the blue
part, a whole-clip Follow binds its climber anew, a 1.5 s entry glide, the rail in the sections' order (Клип last), Follow on a cropped
clip moves the crop (`FollowCropCamera`; drag — the window, Alt + drag — the climber), files / folders from Explorer onto the Media
Browser and onto a track, the magnet on other tracks not reproduced (steps asked). Review FAIL (the slider's many undo steps; gates
not recorded) → fixed. Gates (2026-11-29): Debug / Release `--no-incremental -warnaserror` 0 / 0, `git diff --check` clean; Debug and Release + `AIVE_HEAVY_TESTS=1`: Vision 38, Project 789, Core 2 035, Export 153, Rendering 290, UI 1 393, Timeline 1 277, Video 439 (+2 skips), ExportEndToEnd 191 = 6 605; then + 3 crop-camera tests (a quarter turn, a part's glide) after the re-review PASS WITH NOTES: Core 2 038 (Debug and Release) = 6 608. Portable `artifacts/portable/BoulderVideoEditor-1.14.1-win-x64`.

**Phase 61 — Follow keeps the climber at a scale; the Inspector's order (D080, 2026-11-24) — implemented, the owner's manual
check open** on `feat/phase-61-follow-zoom` (from `origin/main` `79bf086`; `project.json` **v30**). **Step 0:** PR #91 merged.
**Step 1:** the Inspector's sections in the owner's order (a clip: Трансформация, the text sections, Слежение и люди, Зацепки, FIT,
Цвет, Появление, Звук, Клип last; a group: Кадр, Зацепки, Цвет, Звук), the rail lit by the nearest section above the top.
**Step 2:** «Динамический масштаб» / «Масштаб, %» per followed part (`FollowPart.DynamicScale` / `ScaleShare`, `FollowZoom`, the
curve in `FollowFramingPart.Zoom` read by `FollowFraming` — Preview = export); the automatic share ≤ 1.2 × the starting frame within
the source's reserve; a clip scaled by hand starts Follow with it off (the owner's Q3); Q4 — the Preview's corner scale / Ctrl + wheel
change the share. Owner's answers: Q1 A, Q2 A (+ the ~20 % default, to calibrate), Q3 two independent scales, Q4 A, Q5 the check
box «Динамический масштаб». Manual plan `docs/PHASE61_MANUAL_TEST_PLAN.md`. **Gates (2026-11-24):** Debug / Release
`--no-incremental -warnaserror` 0 / 0, `git diff --check` clean; Debug and Release + `AIVE_HEAVY_TESTS=1`: Vision 38, Project 789,
Core 2 033, Export 153, Rendering 290, UI 1 382, Timeline 1 277, Video 439 (+2 skips), ExportEndToEnd 191 = 6 592. Review
`phase-reviewer`: FAIL (the gates not recorded; the height filled linearly through a long loss) → fixed (the anchor's glide / hold
+ ease rule, the share kept while off, the Inspector's resolution cached, more tests) → **PASS WITH NOTES** (notes: the corner drag
tested only through the wheel's shared path, the automatic percentage in the Inspector only in the manual plan, the wheel below
«Заполнить» shows no change). Portable `artifacts/portable/BoulderVideoEditor-1.14.0-win-x64` (from `5d9dc67`).

**Before (2026-11-24):** Phase 60 accepted by the owner (check of 1.13.1, PR #90 merged `48bf90a`); the release
**v1.13.1** built from `48bf90a` by `New-Release.ps1` (setup, web setup, portable zip, the FFmpeg sources tar, `SHA256SUMS`),
`Test-Installer.ps1` 49 / 49 PASS, a GitHub draft release with its assets and Russian notes, published by the owner (Phases 59 and 60 since v1.11.0; 1.12.x were portable builds only). README
gained Phase 59's falls / lift-off and the background badge. Next: Phase 61 (Follow keeps the climber at a scale) — not started.

**Phase 60 — the plates above YouTube's description, softer fields and buttons (D079, 2026-11-23) — accepted 2026-11-24 — on
`feat/phase-60-plates-ui`** (from `origin/main` `a59d41f`; `project.json` v29 unchanged). **Step 0:** Phase 59 accepted (check of
1.12.5, PR #89 merged). **Plates:** in a bottom corner «Боулдер»'s route plate one plate height higher
(`CornerOverlayLayout.BottomLiftPlates`), the heart rate with it (beside the plate or on its line); top corners unchanged; one
computation for the Preview and the export. Tests: `A_bottom_plate_stands_one_plate_height_above_its_margin_and_a_top_one_where_it_was`,
`The_heart_rate_beside_a_bottom_plate_goes_up_with_it_and_stays_side_by_side` (Core), `A_bottom_plate_is_drawn_one_plate_height_above_its_margin_with_the_heart_rate_above_it`
(Rendering, landscape and portrait). **Style:** three variants drawn with the app's own controls
(`docs/images/phase60-style-variants.png`); **the owner chose «C»** + numeric fields as wide as their numbers. Applied in
`BoulderTheme.axaml`: radius 8, filled fields, the focus ring round the whole numeric field, stacked small arrows on hover / focus,
widths 60 / `.wide` 80 / `.fill`; no view sets a numeric width; the Inspector's FU-25.1 spinner styles moved to the theme
(`InspectorFieldStyleTests` rewritten for the theme). Checked in the running Debug app at 1024 and 1440 px
(`docs/images/phase60-inspector-holds-1440.jpg`). Manual plan `docs/PHASE60_MANUAL_TEST_PLAN.md`.
**Gates (2026-11-24):** Debug / Release `--no-incremental -warnaserror` 0 / 0, `git diff --check` clean; Release +
`AIVE_HEAVY_TESTS=1`: Vision 38, Project 783, Core 2 017, Export 153, Rendering 290, UI 1 374, Timeline 1 277, Video 439 (+2 skips),
ExportEndToEnd 191 = 6 562. Flaky while the graphics card was at 99 % with a game (not this phase's code): `ExportServiceTests.A_rasterizer_failure_while_the_writer_waits_never_deadlocks`
(10 s timeout in the whole-solution run; 153 / 153 alone), `NvencExportEncoderTests.Nvenc_encodes_…` and
`PlaybackServiceIntegrationTests.TwoClipsAndAGap_…(Auto)` (frame 0 not ready in 20 s; passes on this branch and on `main` in a temporary
worktree run alone) — Video 439 / 439 in a clean rerun. The first gate run found a real one: the raised portrait plate's bottom at
a fraction of a pixel moved its measured text centre 1.5 px (`TemplateTextAlignmentTests`) → `PlateRow` keeps the row's outer edge on a whole
pixel (as the margins alone did).
**Amendment 1 (the owner's check of 1.13.0, 2026-11-24):** blank gaps between the Inspector's sections — an empty
`Panel.category` around a hidden section kept the list's 16 px spacing → shown only while its section is
(`InspectorView.HideEmptyCategoryPanels`), tests `InspectorCategoryGapTests` (2); checked in the running app (video clip: «Клип» →
«Слежение и люди» evenly spaced). Nothing else found by the owner. **Gates:** builds 0 / 0; Vision 38, Project 783, Core 2 017,
Export 153, Rendering 290, UI 1 376, Timeline 1 277, Video 439 (+2 skips), ExportEndToEnd 191 = 6 564 (UI and Export each had one timing
test time out in the whole-solution run — `PreviewLayersTests.While_scrubbing_…`, `ExportServiceTests.A_rasterizer_failure_…` — and
pass whole alone). CI of `ca542eb` and `aa34909`: every suite that ran green, both runs aborted by «failed to connect to datacollector process
after 90 seconds» (Video.Tests never started; the blame collector on a busy `windows-2025` runner) → the CI's test step sets
`VSTEST_CONNECTION_TIMEOUT=300` (the connection only, no test timeout changed). Portable `artifacts/portable/BoulderVideoEditor-1.13.1-win-x64`.
**Review (phase-reviewer): PASS WITH NOTES** — taken: the training clock's correction (frames, unbounded) `.wide`; the
16–20 px buttons (track M / S / lock, ▲▼✕, markers, mixer states, swatches, placement grid) keep a small radius
(`SmallControlCornerRadius` 3); the wider button padding withdrawn (it wrapped the toolbar more); the manual plan's ComboBox focus
corrected; a test of the settings' and the canvas size's widths. Window checked again at 1024 px (`docs/images/phase60-window-1024.jpg`;
the 1440 px picture was taken before the padding was withdrawn).

**Phase 59 — the attempt's events from the video (D078, 2026-11-23) — accepted by the owner 2026-11-23 (check of 1.12.5, PR #89
merged `a59d41f`)** — on `feat/phase-59-attempt-events` (from `origin/main`
`e9ccdf1`). **Step 0:** Phase 58 accepted (PR #88 merged, check of 1.11.0 without remarks). **Research** (lab `C:\BoulderHighlightLab`,
stages 0–2, `docs/ATTEMPT_EVENTS_RESEARCH.md`): fall within 1 s on 6 / 7 routes of the independent day; lift-off exact only when the
right candidate is chosen (~half); top not detectable (often out of frame). **The owner's answers:** background, GPU only, lift-off
3 s + magnet, manual «Боулдер» anchored; settings — fall on, lift-off off by default. **Done:** `PersonDetection.Keypoints`
(17 COCO points, cache `tracks-v3` / `AIVEPPT2`), `IPeopleVision.PrepareDetector`; `Core/People/AttemptEvents` (the research's rules v3,
ported and checked on the lab's 28 routes with the product's tracker) and `FitAreaEventWindows`; `PeopleAnalysisCoordinator.EventSpans`
(the events' windows after the clips' needs, GPU only, `EventsNeedGpu` / `EventsStopped`, never the export's wait, `HasTracks`);
`TimelineEditService.RefineFitAreasFromVideo` (lilac of «Попытка» ← fall ±8 s of the watch end − 3 s, after `T`; `T` ← lift-off ±3 s
without an orange; untouched areas only; one step per video); `AttemptEventsService` (once per session, on analysis / timeline /
project / settings changes, waits for the export lock); settings `refineFallFromVideo` (on) / `snapRouteStartToLiftOff` (off) in
«FIT-тренировки»; the orange end's magnet (±30 s, with the timeline's snapping); a manual «Боулдер» over a video clip anchored to it.
**Product path on real footage** (lab `tools/ProductPath`, 1024 px, ≈ 3× real time): fall ≤ 2 s on 6 / 6 and 7 / 8 routes, none > 3 s.
**Tests:** `AttemptEventsTests` (5), `PersonKeypointsTests` (1), the cache round trip with keypoints, `AttemptEventsEditTests` (10),
`AttemptEventsServiceTests` (5), two coordinator tests, `UserSettingsStoreTests` (old file → defaults); two `RouteTimingEditTests`
unanchor their «Боулдер» (D078 Q4). Manual plan `docs/PHASE59_MANUAL_TEST_PLAN.md`.
**Review (phase-reviewer): FAIL** — (1) refinement never ran when the windows were analysed already (reopened project, areas made
again) → applied on timeline / project changes too, tested; (2) it could edit during an export → waits for the editing lock, tested;
(3) gates / D078 refinements not recorded → recorded. Notes taken: events' failures never fail the video's analysis, the magnet's
window, the magnet honours snapping, no lilac before `T`, guard tests (locked track, orange, moved lilac, Undo of `T`, settings file).
**Re-review: FAIL** — the refinement ran synchronously inside the command whose Execute / Undo notified the timeline's change (its step
recorded before the creation's) → posted to the UI context, its own step after the notifying command; test on the real edit service
and undo stack (`Areas_made_again_over_analysed_windows_…`, fails without the fix); an unrequested cancellation of an events' run
never marks the video failed.
**CI (PR #89) red:** `PeopleAnalysisCacheStoreTests.The_folder_stays_under_its_limit` — the cache pruned by write time alone,
and files written within the clock's resolution tie: the file just saved could be the one removed (surfaced by the larger files
with keypoints) → the file just saved is never pruned; test `The_file_just_saved_is_kept_even_when_every_write_time_is_the_same`
(fails on the old order). Video 439 (+2 skips), builds 0 / 0.
**Amendment 1 (the owner, during the phase):** the toolbar shows the computer's load always («ЦП · ГП», `WindowsSystemLoadMonitor`:
GetSystemTimes + the «GPU Engine» counters, checked here: GPU 51–59 % against nvidia-smi 63 %) and a badge with the running background
analysis and its share (`BackgroundActivityViewModel` over the people, hold-tracking and sound coordinators' `Activity`); tests
`BackgroundActivityViewModelTests` (2), the coordinator's activity test.
**Gates with amendment 1 (2026-11-23):** Debug / Release `--no-incremental -warnaserror` 0 / 0, `git diff --check` clean; Release +
`AIVE_HEAVY_TESTS=1`: Vision 38, Project 783, Core 2 016, Export 153, Rendering 288, UI 1 364, Timeline 1 272, Video 439 (+2 skips),
ExportEndToEnd 191 = 6 544. Portable `artifacts/portable/BoulderVideoEditor-1.12.1-win-x64`.
**Amendments 2–3 (the owner's checks of 1.12.1):** every route area analysed (the FIT's and a manual anchored «Боулдер», whose
`FitLayout` is now kept and saved), an area without a status gets its lilac from the fall as «Попытка»; tops / flashes skipped while the
lift-off is off; the badge shows each run's own share; clear names («Поиск срывов и отрывов»); the load text keeps its width; the first
4K video of the canvas's shape gives an empty project its frame size (D041's offer never shrinks it back). Tests: Timeline 3 new,
UI (4K canvas + its Undo, the lift-off filter), the settings file, the manual layout saved. **Gates:** builds 0 / 0, Vision 38,
Project 783, Core 2 016, Export 153, Rendering 288, UI 1 367, Timeline 1 275, Video 439 (+2 skips), ExportEndToEnd 191 = 6 550.
Portable `artifacts/portable/BoulderVideoEditor-1.12.2-win-x64`.
**Amendment 4 (the owner's check of 1.12.2):** the Media Browser keeps a group (the list's `SelectedItem` reset it; checked on the
real `ListBox`), Delete after a rubber band; removing files takes their anchored templates and the emptied video tracks; distinct new
track names; FIT areas of close climbs end where the next begins (one track); a video whose tag and name disagree bound by the
FIT's climbs (27.09's 103026); no fall search for a manual «Боулдер»; the badge's smooth share and the whole queue in its tooltip;
the version in the window's title. **Gates:** builds 0 / 0, Vision 38, Project 783, Core 2 016, Export 153, Rendering 288, UI 1 370,
Timeline 1 277, Video 439 (+2 skips), ExportEndToEnd 191 = 6 555. Portable `artifacts/portable/BoulderVideoEditor-1.12.3-win-x64`.
**Amendment 5 (the owner):** an opened project's FIT areas are never refined — only areas made in the session (test
`An_area_already_in_the_project_is_never_refined`). UI 1 371. Portable `artifacts/portable/BoulderVideoEditor-1.12.4-win-x64`.
**Amendment 6 (the owner):** «Следить отсюда» inside a followed part continues it (same climber, new end at «Остановить»);
the part's strip 8 px, the resize cursor along it, a press anywhere drags the nearer edge, the edge snaps (playhead, cuts, markers);
the help updated. Tests `Follow_from_here_inside_a_part_continues_that_part_to_a_new_end`, `A_dragged_edge_snaps_to_the_playhead`.
UI 1 373. Portable `artifacts/portable/BoulderVideoEditor-1.12.5-win-x64`.
**Third review: PASS WITH NOTES** — notes kept as is (documented): a refinement landing between two merged steps of a slider or under
an unfinished strip drag (rare: a window must finish exactly then), the service assumes the UI context (comment added), and the
known items of D078 «Refined».
**Gates (2026-11-23, after the fixes):** Debug / Release `--no-incremental -warnaserror` 0 / 0, ModelTests build 0, `git diff --check`
clean; Release + `AIVE_HEAVY_TESTS=1`: Vision 38, Project 783, Core 2 016, Export 153, Rendering 288, UI 1 361 (after the re-review fix;
the builds again 0 / 0), Timeline 1 272, Video 438 (+2 skips as before), ExportEndToEnd 191 = 6 540.
**Not done:** the re-review, commit / PR, the portable build, the owner's manual check.

**Phase 58 — a faster export without the graphics card (D077, FU-EX.2, 2026-11-23) — on `feat/phase-58-export-speed`** (from
`origin/main` `274b529`). **Step 0:** Phase 57 accepted (PR #87 merged). **Research** (`docs/EXPORT_PERFORMANCE.md` §9): the export on
the GPU — at most ×1.7 at 4K (NVENC itself 65–78 fps at p7 / p5), a second renderer; a hybrid 0–4 % → not made (the owner). **Done:**
`ExportDecodeSizes` (the largest drawn scale of each video clip over the export's frames → its decode bound; full size for stills,
Follow, unknown sizes), `ExportDecodeSettings.DecodeAtDrawnSize`, `ExportService(…, decode)`; `FrameBitmap.Copy` one block.
Measured: «Быстрый» ×2.2, «Средний» ×1.6, vertical ×2.5–2.9, HDR vertical ×2.2, 4K +7 % (same bytes); the picture closer to a Lanczos
downscale (vertical 41.0 against 37.1 dB). Bench switches `AIVE_BENCH_HWDEC` / `AIVE_BENCH_DECODE_MAX` (research only). **Tests:**
`ExportDecodeSizesTests` (8), `ExportDrawnSizeEndToEndTests` (2); the Preview-parity E2E tests export with `EndToEnd.PainterParity`
(full-size decode, as their ≤ 720p media were). Manual plan `docs/PHASE58_MANUAL_TEST_PLAN.md`.
**Review (phase-reviewer): PASS WITH NOTES** — notes taken: the D023 A1 / D059 parity rule named as refined in D077 §2, tests for the Follow exclusion, the 0.95 threshold and the cancellation (`ExportDecodeSizesTests` 11), the pre-pass cancelled with the export (at the first frame's request), the plan's table cell; kept as is: whole parity files on `PainterParity` (their claim is the painter's; the default path has its own E2E tests). **Gates (2026-11-23):** Debug / Release `--no-incremental -warnaserror` 0 / 0, ModelTests build 0, `git diff --check` clean; Release + `AIVE_HEAVY_TESTS=1`: Vision 37, Project 782, Core 2 011, Export 153, Rendering 288, UI 1 353, Timeline 1 262, Video 438 (+2 skips as before), ExportEndToEnd 191 (the 4K heavy scenes on the drawn-size path included) = 6 515.
**Not done:** the owner's manual check, the merge.

**Phase 57 — codecs and export presets (D076, 2026-11-22/23) — on `feat/phase-57-codecs-presets`** (from `origin/main` `b739142`).
**Step 0:** Phase 56 accepted (PR #86 merged) — D075 «Acceptance», DEVELOPMENT_PLAN, ROADMAP. **The owner's answers:** Q1–Q7 all A,
plus the file types MP4 / MOV / MKV; after the calibration Q3 amended (B): «Максимальный» / «Высокий» / «Быстрый» H.264,
«Средний» AV1 (HEVC / AV1 make no smaller file at the highest quality and no faster export — measured); plus a «?» guide.
**Done:** the minimal FFmpeg rebuilt (x265 4.1, SVT-AV1 4.0.1, hevc / av1_nvenc, mov / matroska muxers; CI run 45066996109, both
builds identical, the Windows check green; 31.1 MB per binary, was 17.6); `ExportEncoding` with every field explicit (codec,
container, encoder Software / Nvenc, «Очень высокое», «Очень быстро»; `ExportProfile` removed), `ExportPresets` (four, the
resolution a ceiling, 2K added), `SavedExportPreset` in `UserSettings.ExportPresets` (a bad one dropped alone), `ExportVideoPlan`
per codec and encoder, NVENC per codec in `FfmpegEncoderCapabilities`, the fallback keeps the codec, `ExportFailure.CodecUnavailable`,
HEVC hvc1 + NVENC High tier (the automatic 5.1 Main tier capped 4K60 at ~31 Mbit/s), MKV with its cues first; the editor (preset on
top, every field in «Подробные настройки», «＋ Сохранить пресет…» / ✕, the «?»), the extension following the file type;
`project.json` **v29** (v28 profiles read as their exact old output). Calibration: `docs/EXPORT_PERFORMANCE.md` §8 (5 references,
the rule of D059 §5, every value checked on all five). **Tests:** `CodecExportEncoderTests` (every codec × encoder × container
encodes every frame in order, the audio sample-exact, the tags; a real skip where the encoder is missing — on the new minimal
build 20 / 20 ran), `ExportVideoPlanTests` (rewritten), `ExportEncodingPersistenceTests` (v29, the old profiles), the editor /
dialog / workflow tests, `UserSettingsStoreTests` (+2), the pinned format versions 28 → 29.
**Review (phase-reviewer): FAIL** — (1) matching applied the ceiling to the user's own size, (2) a codec that can't be encoded
could still start and was reported as «ffmpeg not found», (3) no detach when the window's ✕ closed it, (4) a test that silently
returned, (5) a bad saved preset set the whole settings file aside, (6) gates / progress not recorded. All fixed with tests; notes
taken (CQ ignores the bitrate field in matching, a replaced saved preset is seen, saved presets come first so they can be deleted).
**Gates (2026-11-23):** Debug / Release `--no-incremental -warnaserror` 0 / 0, ModelTests build 0, `git diff --check` clean;
Release + `AIVE_HEAVY_TESTS=1`: Vision 37, Project 782, Core 2 005, Export 142, Rendering 288, UI 1 353, Timeline 1 262, Video
438 (+2 skips: ScrubBenchmark as before, software AV1 — no SVT-AV1 in the dev FFmpeg), ExportEndToEnd 189 = 6 496.
**Re-review: FAIL** — a line added for HEVC's peak took the `else` of the CQ branch: H.264 / AV1 NVENC at constant quality got
`-b:v 0k -maxrate 0k -bufsize 0k` (measured bit-identical streams with and without them, so the calibration stands) — fixed, the
exact D059 encoder part pinned by tests; notes taken (the «Очень быстро» offsets x265 +3 / SVT-AV1 +10 from the lowered values, the
English guide's level names). Gates after the fix: the same — 0 / 0, 6 496 passed, 2 skips.
**Final re-review: PASS WITH NOTES** (its note taken: a test of the «Очень быстро» values per encoder — Core 2 011, so 6 502 in all). Portable
`artifacts/portable/BoulderVideoEditor-1.10.0-win-x64` (the new minimal FFmpeg in `ffmpegin` with its notices).
**The owner's manual check of 1.10.0 (2026-11-23): passed** — the export window and the defaults «всё окей», no remarks.
**Not done:** the merge (the owner's).

**Phase 56 amendment 1 (D075, 2026-11-22) — text styles, technical debt, the repository's page** (the owner added them to the
phase; codecs → Phase 57). **Done:** italic, `TextShadow`, line spacing, block width (Preview side handles —
`TransformGestureKind.TextWidth` — and the Inspector), saved styles (`SavedTextStyle`, `UserSettings.TextStyles`; `Normalized`
keeps the same list when nothing is dropped so unchanged settings stay equal), format **v28**; `TimelineEditService` /
`TimelineViewModel` split into partial files by section (no change); `README.md` English + Russian with a title screenshot and four more of a
copy of the owner's project (`docs/images`; the copy and its recent-list entry removed after). **Tests:**
`TextStyle2PersistenceTests` (3), `TextStyle2RenderTests` (7: Preview = export for each, wrap, spacing, shadow colour),
`TextStyle2InspectorTests` (2), `PreviewTransformUiTests` (+1 the side handle); the pinned format versions 27 → 28; the
Inspector's numeric field count 57 → 62; the localization allowlist.
**Review (phase-reviewer): FAIL** — a canvas change scaled the font but not «Ширина» (D028 CS-1 B). Fixed: `PlanCanvas` scales
`BoxWidth` (+ test); notes taken (the shadow's copies now make exactly its opacity, «Непрозрачность» in Russian, a default style
name never replaces a style, the undo names of the new fields, the split files' summaries, the allowlist moved with the split).
**Re-review: PASS WITH NOTES.** Gates: Debug / Release `-warnaserror` 0 / 0, ModelTests build, `git diff --check` clean; Release +
`AIVE_HEAVY_TESTS=1`: Vision 37, Project 768, Core 2 001, Export 142, Rendering 288, UI 1 341 (after the four new undo names
were listed), Timeline 1 261, Video 418 (+1 skip), ExportEndToEnd 189 = 6 445. Portable `BoulderVideoEditor-1.9.0-win-x64`.
**Not done:** the owner's manual check (rows 1–13), the merge.
**Amendment 2 (2026-11-22, the owner on 1.9.0):** a text / template over a busy top track goes on a new track
(`TrackForNewOverlay`, nothing pushed); Delete / Ripple delete remove the video tracks they empty (`RemoveEmptiedVideoTracks`);
the styles as one list (`StyleChoices`: «По умолчанию», saved, «＋ Сохранить новый стиль…» with a descriptive unique name; ✕ for
the chosen). Tests: 4 rewritten to the new track rule, +1 deletion removes the track, +1 the styles list. Gates: 0 / 0; 6 447 green
(Video 1 skip). Checked on a copy of the owner's project: «+ Текст» over a plate on V2 adds V3 with the text. Portable 1.9.1.

**Phase 56 — the holds' contour (D075, 2026-11-22) — on `feat/phase-56-holds-contour`** (from `origin/main` `13500cf`).
**Step 0:** Phase 55 accepted (PR #85 merged) — D074 «Acceptance», DEVELOPMENT_PLAN, ROADMAP. **Measured and withdrawn:** the
mask refined on a close-up (79 holds of a copy of the owner's project, ≈ 290 ms a hold, sheets sent) — the owner: sometimes extra
areas, sometimes better detail, not worth the second pass → only the smoothing (D075 §2); its code removed. **Done:** the
owner's rule in `ContourSmoothing` — teeth smoothed, a corner standing alone kept (`Corners`: 4 % / 15 % / 60°, the turn measured a
side's length along the contour; the Gaussian never averages across a corner); the slider stays. **Tests:** `ContourSmoothingTests`
(+6: a jagged triangle keeps its tips — 8.7 px cut without the rule —, a round hold has no corners, small discs r 5–18 px no
corners and smoothed), `HoldMarkupUiTests` (a 40 × 40 square keeps its corners at every strength; the slider reshapes a round
candidate and a confirmed hold keeps its shape). Small holds: a side ≥ 6 px, no corners under 30 px across. **Review
(phase-reviewer): FAIL** — the rewritten UI test no longer covered the slider → the round-candidate test added; notes taken (small
holds, the doc comment on the rescale, the help in «Разметка зацепок», the notch written out of scope, ROADMAP's base). Manual plan
`docs/PHASE56_MANUAL_TEST_PLAN.md`. **Re-review: PASS WITH NOTES.** Gates: Debug / Release `-warnaserror` 0 / 0, ModelTests build,
`git diff --check` clean; Release + `AIVE_HEAVY_TESTS=1`: Vision 37, Project 765, Core 2 001, Export 142, Rendering 281, UI 1 338,
Timeline 1 260, Video 418 (+1 skip), ExportEndToEnd 189 = 6 431. Portable `BoulderVideoEditor-1.8.0-win-x64`. **Not done:** the
owner's manual check, the merge.

**Phase 55 — editing comfort (D074, 2026-11-22) — on `feat/phase-55-editing-comfort`** (from `origin/main` `fc765fe` — Phase 54
accepted, PR #84 merged). The owner's notes on 1.6.x (D073 amendment 2, Q15–Q19). **Done:** §1 «Обрезать слева / справа» buttons
(`TimelineView` bar, `Icons.TrimStart` / `TrimEnd`), Q / W without a selection take the video under the playhead with its linked
sound (`TimelineViewModel.VideoClipsUnderPlayhead`); §2 «Предлагать трассу» off on every `ProjectChanged` (`HoldMarkupViewModel`),
the magnet kept per project; §3 the export window's `ScrollViewer` (buttons outside, timestamps ≤ 260 px, 600 px high); §4 a
route's first holds switch the clip's Occlusion on in the same step (`TimelineEditService.HoldMarkup.Apply`, a `CompositeCommand`);
§5 `TimelineClipSelection.Anchor` / `AnchorRouteId` → the Inspector's `PeopleClip`, the holds category, the markup panel on the
anchor; §6 «Высокое качество» = NVENC CQ 19 / libx264 CRF 14, `ExportEncoding.NewProject` (NVENC «Высокое качество») for the
application's new projects (`ProjectService` flag renamed `applicationDefaultsInNewProjects`). **Tests:** trim without a selection,
route proposals after New / Open, first hold → occlusion (one step), anchored plate → people / holds (×2), export dialog scroll,
NVENC CQ 19 / new project export (×2); the libx264 profile 16 → 14, the bar's icon count 9 → 11. Manual plan
`docs/PHASE55_MANUAL_TEST_PLAN.md`.
**Review (phase-reviewer): FAIL** — (1) an anchored plate's «Удалить часть» lost after a playhead move (`OnPlayheadMoved` read
`_clip`), (2) the no-selection trim rule in the view model. Fixed: `PeopleClip` there; the rule in `TimelineEditService.TrimToPlayhead`
(empty list → the video under the playhead on unlocked tracks, its own message `Edit_NoVideoToTrim`); +3 tests (the plate's follow
part, the locked track / text, `AddHolds` + a style edit); the Balanced detail reworded; §2's startup rule and §4's several routes
written into D074; manual rows 14–16.
**Re-review: PASS WITH NOTES** (notes taken: a stale test comment, the unused `Edit_SelectClipToTrim` removed). Gates: Debug /
Release `-warnaserror` 0 / 0, ModelTests build, `git diff --check` clean; Release + `AIVE_HEAVY_TESTS=1` with `--blame-hang`: Vision 37,
Project 765, Core 1 994, Export 142, Rendering 281, UI 1 335, Timeline 1 258, Video 418 (+1 skip), ExportEndToEnd 189 = 6 419.
Portable `BoulderVideoEditor-1.7.0-win-x64`. **Not done:** the owner's manual check, the merge.
**Amendment 1 (2026-11-22, the owner on 1.7.0):** a tail trim keeps the lilac's start (`PlanBoundsOverlays`, D048 §3.8's
shift replaced); a stored `T` follows the orange's end dragged on the strip (`EditOverlayStrip` + `SetRouteStartsCommand`);
«Итоги» edits each route's attempts (`SummaryBoard.AttemptRows`, `SetRouteAttempts`, the Inspector's «Попытки по трассам»);
«Итоги» outside the main clips follows the magnet (`CarryOtherVideoTracks`); «Пользовательский» after a profile starts from it
(`ExportEncoding.CustomOf`, `NewProject` Maximum / Slow). Tests: the lilac cut (2 rewritten), `T` with the orange's end, the
attempt rows, the Inspector's attempts, the magnet's «Итоги», the custom seed. Gates: 0 / 0; Vision 37, Project 765, Core 1 995,
Export 142, Rendering 281, UI 1 337, Timeline 1 260, Video 418 (+1 skip), ExportEndToEnd 189 = 6 424. Portable 1.7.1.

**Phase 54 — the «Итоги» template (D073, 2026-11-20 … 22) — on `feat/phase-54-summary-template`** (from `origin/main` `4c1314e`).
The third of the owner's queue after 1.3.0 (backlog 36.3 `PassId`, 36.4 the heart rate in the summary). **Step 0:** Phase 53
accepted by the owner (PR #83 merged, `4c1314e`) — D072 «Acceptance», DEVELOPMENT_PLAN, ROADMAP. **The owner's answers:** Q1–Q8
(2026-11-20: one header «Итоги дня», routes before the template after the previous «Итоги», attempts grouped by number + grade,
«—» without a number, the user's length with an adaptive pace, added by hand, no FIT → no heart-rate column, the totals as a
fixed bottom row) and, after his reference screenshots (2026-11-22), Q9–Q12 all A (one board with «Свой фон», the language per
template, «Попыток» on «Боулдер», FLASH by hand) and Q13 (FLASH clearly unlike TOP, always English).
**Done:** `TemplateKind.Summary`, `BoulderStatus.Flash`, `TemplateClip.Language` / `Attempts` / `OwnBackground` (+ `TemplateProperties`,
`ClipPropertyValues` flags and apply, the clone of split / duplicate / paste), `TemplateWords` (RU / EN, «FLASH» English);
`SummaryBoard.Of` (Core: the routes, the parts of a split — of the area or its clip — joined by the continuing clock, copies
apart, attempts by number + grade, `S − Ae` in source time via `RouteOverlays.OrangeEndOf`, the heart rate of the FIT samples in
the window with the display offset, the totals) computed into `TemplateSpan.Summary` by `PlaybackSnapshotBuilder`;
`SummaryPainter` (the header, the table with captions, 10 rows then scrolling, the totals as cards, over the dimmed video or a
full-frame card, figures shrunk to fit, a narrower board on portrait); `TemplatePainter.FlashBlock` / `Bolt` (white block, yellow
bolt, outline, breathing glow, one sweep) and «Боулдер»'s words by language; format **v27** (v26 refuses Summary / Flash, reads
Russian words); the Inspector («Заголовок», «Дата», «Свой фон», «Надписи на кадре», «Попыток», «Флеш»), «Шаблон ▾ → Итоги» (the
training's local date), the timeline label, YouTube « ⚡», help ru / en; manual plan `docs/PHASE54_MANUAL_TEST_PLAN.md`.
**Tests:** `SummaryBoardTests` (13), `SummaryPersistenceTests` (5), `SummaryRenderingTests` (12: Preview = export ×5, own
background, scroll, FLASH ≠ TOP, the time format), `SummaryTemplateUiTests` (6), `TemplateCompositionTests` (+1, validation),
`YouTubeTimestampsTests` (+1); the pinned format versions 26 → 27; «Flash» no longer the unknown status of
`TemplatePersistenceTests` («Zone»), the status count 3 → 4; the localization allowlist (undo names, damaged-file reasons, the
English drawn words).
**Review (phase-reviewer): FAIL** — a route whose video clip was split after its orange became two attempts (the time lost, the
attempts doubled; the grouping keyed by clip + route), and progress.md was stale. Fixed: the parts of a split joined by the
continuing template clock (copies — clock 0 — stay apart), `S` by its part's clip, `Ae` from the clip with the orange (+3 tests:
split with / without a number, a copy, a status beyond the area with a free area); notes taken (its own message for an unknown
language, the time rounded on ticks, an undo-step test, manual rows B11–B12).
**Amendment 1 (2026-11-22, the owner):** «Итоги» is a YouTube timestamp of its own (its header; the parts of a split one line;
`YouTubeTimestampsTests` +1); no «Итоги» on vertical videos — the portrait layout kept, manual B10 dropped.
**Amendment 2 (2026-11-22, the owner on 1.6.1):** FLASH redrawn as his pick B1 in lower case (a yellow slash, a slanted orange
block, navy italic «Flash»; `TemplatePainter.FlashBlock` / `FlashMark`, no bolt, no glow); «Итоги»' rows all in by half the
length, the totals held the second half (`SummaryPainter.LastRowShare` 0.5, fastest pace 0.15 s); the lilac strip on the timeline
writes its status in the plate's words (`StripSegment.Label`); tests: the FLASH block orange (not TOP's yellow), the pace, the
lilac's label (×4). Phases 55 (editing comfort, the export window's scroll and its default quality) and 56 (the holds' contour)
recorded in D073 amendment 2.
**Amendment 3 (2026-11-22, the owner on 1.6.2):** the pace and FLASH accepted; the lilac's label like the green's clip name
(centred, dark backing); the FLASH sweep repeats (0.6 s + 0.3 s pause; +1 rendering test). Gates: Debug / Release 0 / 0; Vision 37,
Project 764, Core 1 993, Export 142, Rendering 281, UI 1 329, Timeline 1 255, Video 418 (+1 skip), ExportEndToEnd 189. **Known
flake:** one UI.Tests run hung in `ProjectSettingsUiTests.A_refusal_by_the_service_is_shown_in_the_open_dialog_and_changes_nothing`
(untouched by this change; `--blame-hang` dump at 10 min); three reruns green (1 329).
**Amendment 4 (2026-11-22, the owner on 1.6.3):** everything accepted; «Итоги»' FLASH chips sweep together (the board's clock);
Release build + Rendering.Tests only, at the owner's word (no full gates).
**Re-review: PASS WITH NOTES** (taken: the YouTube timestamps' grouping of copies recorded in D073; noted: the split test builds
the state by hand, pre-D053 areas without a route id).
**Gates (2026-11-22, the final code):** Debug and Release `--no-incremental -warnaserror` 0 / 0; `Vision.ModelTests` builds;
`git diff --check` clean; Release + `AIVE_HEAVY_TESTS=1` with `--blame-hang`: Vision 37, Project 764, Core 1 992, Export 142,
Rendering 280, UI 1 325, Timeline 1 255, Video 418 (+1 environment-gated skip), ExportEndToEnd 189 — all green (6 402). The first
run failed on pinned format versions 26 in UI / Timeline tests, the localization guard (the new undo names, damaged-file reasons,
English drawn words, «English») and the status buttons' count — fixed.
**Not done:** the owner's manual check (`docs/PHASE54_MANUAL_TEST_PLAN.md`), the merge. Portable `BoulderVideoEditor-1.6.3-win-x64` (amendment 3).

**Phase 53 amendment 3 (D072, the owner's check of 1.5.2, 2026-11-19):** the group's link raised to 20 % of the long side
(was 7 … 12 %), then simplified to one constant `RouteHoldGrouping.Link` (the spacing-based link removed — the owner: one threshold
is enough). Release `-warnaserror` 0 / 0, the route's tests green (Core 21, UI 16); the full suites by the PR's CI. PR #83;
portable 1.5.3. The phase closes on the owner's merge.

**Phase 53 amendment 2 (D072, the owner's check of 1.5.1, 2026-11-19):** the strict colour works; «Допуск цвета» removed (it only
re-selected among the found holds); «Готово» lays out from the markup's frame — `LayOutIntroAndFinalFrom`: the orange
`[As, As + 5 s)`, `T` its end, the «Боулдер» from `As − 2 s`; the group's median ignores touching pairs (gap < 0.005), the link
0.07 … 0.12; «Предлагать трассу» off by default, saved as `suggestRoute` (1.5.x's `routeProposalsEnabled` not read). Tests:
`RouteTimingEditTests` +2 (the layout from the markup's frame, at the clip's ends), `RouteHoldV1Tests` +1 (a touching pair),
the UI «Готово» test checks the orange's start, settings tests for off by default and the old keys. After it the owner closes
the phase.
**Review: PASS WITH NOTES** (taken: the plate always 2 s before the orange, also when the animation is shortened at the clip's
end (+ a check); the manual plan's tolerance lines; DEVELOPMENT_PLAN's row 53 — `suggestRoute`, off by default). The first gate
run caught an xUnit2000 analyzer error in the new test and the Inspector's field count (57 now); both fixed.
**Gates (2026-11-19, amendment 2, the final code):** Debug and Release `--no-incremental -warnaserror` 0 / 0; `Vision.ModelTests`
builds; `git diff --check` clean; Release + `AIVE_HEAVY_TESTS=1` with `--blame-hang`: Vision 37, Project 759, Core 1 977, Export
142, Rendering 264, UI 1 319, Timeline 1 255, Video 418 (+1 environment-gated skip), ExportEndToEnd 189 — all green (6 360).

**Phase 53, amendment 1 (1.5.1):**

**Phase 53 amendment 1 (D072, the owner's check of 1.5.0, 2026-11-19):** too many / too far proposals (a green route got
turquoise, a turquoise click blue / white / black, 21 for a route of 10, two at the frame's far edge), dashed proposals invisible,
the list useless. Done: `RouteHoldGrouping` (the route's group grown from the control hold, link 2.5 × the median nearest gap in
0.04 … 0.10 of the long side; rejections kept as links), at most 15, `RouteHoldGates.Strict` (chroma 0.5, no white / grey / black
on a coloured route, hue 20°) in `RouteHoldSearchOptions.Production`; the proposals drawn solid in the colour the route will get
(`ProposalColorHex` / `ProposalKeyline`); the Inspector's list replaced by «Предложено: N». Tests: `RouteHoldV1Tests` (10: strict
gates, the group and the far hold, 15 at most, a removed middle hold), `RouteFromFirstHoldUiTests` on a clustered route with a far
red hold (the far one never proposed, the proposals' colour = the route's after «Принять»).
**Review: PASS WITH NOTES** (taken: the 15 − k rule and the colour worked out once recorded in D072, `V1`'s comment, the manual
plan's A3 / A4, ROADMAP / DEVELOPMENT_PLAN, the leftover `ProposalItem.Label` / `Holds_ProposalRank` removed).
**Gates (2026-11-19, amendment 1):** Debug and Release `--no-incremental -warnaserror` 0 / 0; `Vision.ModelTests` builds;
`git diff --check` clean; Release + `AIVE_HEAVY_TESTS=1` with `--blame-hang`: Vision 37, Project 759, Core 1 976, Export 142,
Rendering 264, UI 1 319, Timeline 1 253, Video 418 (+1 environment-gated skip), ExportEndToEnd 189 — all green (6 357); after the
leftover's removal UI 1 319 and Core 1 976 again, both builds 0 / 0.

**Phase 53 (D072), the first build 1.5.0:**

**Phase 53 — the route from its first hold (D072, 2026-11-19) — on `feat/phase-53-route-from-hold`** (cut from
`feat/phase-52-proxy` at `4b7daf4`; PR #82 not merged yet). The second of the owner's queue after 1.3.0. **Step 0:** Phase 52
accepted by the owner (D071 «Acceptance»); the Preview's quality «Оригинал» by default (the owner's word). The owner's answers
(D072 §2): the check box becomes «Предлагать трассу» and the first click on a hold starts the analysis (D047's proposals removed),
the clicked frame, proposals + «Принять», the research variant V1 in production. The owner's concept of the «Итоги» template
recorded for its phase: `docs/SUMMARY_TEMPLATE_CONCEPT.md`.
**Done:** `ColorPromptPlanner` splits a region larger than 4× the control at 0.06; `RouteHoldGates` (chroma ≥ 0.3 × the control's,
hue ≤ 30° above chroma 0.025) in `RouteHoldSelector`; `RouteHoldSearchOptions.Production` (split + gates, no grid; the record's
defaults stay D048's for the research suite); `HoldMarkupViewModel.Route.cs` rewritten: the first plain click of a session on a
route without holds → `IsRouteAnalyzing` (the window «Подождите, идёт анализ» over the main window, «Отмена»; `ShortcutRouter`
lets only Esc through) → the review on the markup frame → «Принять» (one `AddHolds`, the markup goes on) / «Отменить» / «Готово»
accepts first; once per session; a failure → an ordinary candidate; leaving the mode meanwhile throws nothing.
`UserSettings.RouteProposalsEnabled` (on) replaces `HoldProposalsEnabled`. Removed: D047's generation / refinement in the markup,
«Показать N», per-proposal «Принять», «Принять все», the hidden «Авторазметка» with its clean frame (Core classes kept for the
research suite; its six harnesses of the removed flows excluded from `Vision.ModelTests`' compile), unused strings. Help (ru /
en), the manual plan `docs/PHASE53_MANUAL_TEST_PLAN.md`.
**Tests:** `RouteFromFirstHoldUiTests` (11, replacing `RouteSelectionUiTests`), `RouteProposalDefaultTests`, `RouteHoldV1Tests`
(6), the settings file of 1.3 with the old key; `HoldMarkupProposalUiTests` (D047) removed with the feature; the manual markup
tests run with the check box off.
**Review (phase-reviewer): FAIL** — `MarkupScenarioTests` (Vision.ModelTests) would run into the route with the check box on by
default, and the review's rules lacked tests (keys, a click on a proposal, the manual fallback, a seek). Fixed (the scenario with
the box off; +5 tests, the fallback mutation-checked); notes taken (D072 §3 / §4 wording, dead `DrawFrame`, a test name, no status
on `NoChange`). **Re-review: PASS WITH NOTES.**
**Gates (2026-11-19, the final code):** Debug and Release `--no-incremental -warnaserror` 0 / 0; `Vision.ModelTests` builds;
`git diff --check` clean; Release + `AIVE_HEAVY_TESTS=1` with `--blame-hang`: Vision 37, Project 759, Core 1 973, Export 142,
Rendering 264, UI 1 319, Timeline 1 253, Video 418 (+1 environment-gated skip), ExportEndToEnd 189 — all green (6 354).
**Not done:** push / PR (awaiting the owner's word; PR #82 not merged yet), the owner's manual check.

**Phase 52 — proxies for 4K / HEVC and the Preview's quality (D071, 2026-11-19) — on `feat/phase-52-proxy`.** The first of the
owner's queue after 1.3.0 (ROADMAP «The owner's queue after 1.3.0»). The owner's answers (D071 §1): proxies made automatically
(a switch in the settings), the Preview's quality on its bar instead of a «Прокси / Оригинал» toggle — «Оригинал», «Высокое»
1440p, «Среднее» 1080p (default), «Минимум» 720p —, the proxy's frame on pause, one cache for every project.
**Done:** `PreviewQuality` / `PreviewDecoding` (Core: the boxes turned like the picture, which videos get a proxy, its size);
`PlaybackAsset.DecodePath` / `DecodeBound`, set only by the Preview's snapshot (`PreviewViewModel.WithPreviewDecoding`),
`SpanReader` decodes the proxy by the SDR path (a proxy that can't be opened → the source; a bound above 1080p over the
high-throughput transport); `FfmpegProxyBuilder` (H.264 veryfast CRF 21, no B-frames, a key frame every 0.5 s, `-copyts` +
passthrough + `-enc_time_base demux`, every frame's timestamp compared exactly with the proxy decoded again, HDR through D033 to an
SDR BT.709 proxy, below normal priority, software retry); `ProxyStore` (`cache\proxies`, key = content fingerprint + quality +
colour + rules' version, temporary file then move, one making per key, LRU above 50 GB, stale temporary files removed);
`ProxyCoordinator` (the media caches' rules, one at a time, a quality change drops and asks again, a colour change asks again,
immediate cancel, the status bar's «Прокси: файл — N %» with ✕, shutdown); the Preview's quality list (not focusable); the
settings' «Создавать прокси…» and «Удалить прокси (N ГБ)»; the help (ru / en). **Amendment 1 (the owner's remarks during the
phase):** a file dropped onto an empty track lands under the pointer (D037 Q8 replaced; the magnet holds only V1); the Inspector's
gaps investigated — not reproduced in the real layout (`InspectorLayoutTests`), the owner asked for the steps.
**Review (phase-reviewer): FAIL** — an HDR file whose colour was not probed yet could get an SDR proxy kept by the cache, and
progress.md not updated. Fixed: no proxy while the colour is unknown, the colour in the key, a colour change asks again (+3 tests).
**Re-review: FAIL** — the transient refresh flag in the rule left a refreshed video without a proxy for the session; fixed (the
rule uses only the persistent «colour unknown»; +1 test in the real order: flag set → metadata → event → flag cleared); the notes taken (immediate cancel, stale temporary files, a rotated source test, the list not focusable, the
docs). **Second re-review: PASS WITH NOTES** (taken: the proxy's size in the cache key; a failed colour probe leaves no proxy —
D071 §5). **Gates (2026-11-19, the final code):** Debug and Release `--no-incremental -warnaserror` 0 / 0; `git diff --check` clean;
Release + `AIVE_HEAVY_TESTS=1` with `--blame-hang`: Vision 37, Project 757, Core 1 974, Rendering 264, Export 142, Timeline 1 246,
Video 444 (+1 skipped — the environment-gated test as since Phase 49), ExportEndToEnd 189 — green; UI 1 341 / 1 342 under the full
load (`PreviewLayersTests.While_scrubbing_the_previous_seeks_finished_picture_is_shown`, the known scrubbing timing flake), 7 / 7
alone five times and 1 342 / 1 342 alone twice; Export 142 / 142 three times alone (in the run before, its known rasterizer flake
once under load). Not done: the owner's manual check (`docs/PHASE52_MANUAL_TEST_PLAN.md`),
commit / push / PR.

**Phase 52 amendment 2 (D071, the owner's check of 1.4.0):** the quality on the fly with one 1080p proxy per file (used at
«Среднее» / «Минимум»), decoded in software (measured: the hardware decoder's start cost ~180 ms per seek and ate the proxies'
gain); a compact quality button; transitions 1 s by default, a dragged edge snaps and never turns the zone inside out; another
clip's plate is never pushed (refused); a clip moved to another track takes its plates to the lowest free track above it and the
video tracks the move empties are removed; the ghost on the target track. Tests updated where they pinned the old defaults or the
inside-out drag (rule tests keep their former lengths explicitly) + new tests (plates ×3, ghost, edge ×2, quality on the fly).
**Review of amendment 2: FAIL** — an emptied track a ducking listened to could be removed (a saved project would not reopen) and
a plate could leave a locked track; fixed (such tracks kept, locked plates stay; a proxy failing mid-stream falls back to the
source) with tests that fail without the guards (checked by removing them); + tests of the main / the user's empty track kept and
of a Media Browser drop onto a plate refused. **Re-review: PASS WITH NOTES.** **Gates (2026-11-19, the final code of amendment 2):**
Debug and Release `--no-incremental -warnaserror` 0 / 0; `git diff --check` clean; Release + `AIVE_HEAVY_TESTS=1` with
`--blame-hang`: Vision 37, Project 757, Core 1 975, Rendering 264, UI 1 345, Timeline 1 252, Video 444 (+1 environment-gated
skip), ExportEndToEnd 189 — green; Export 141 / 142 under the full load (the known rasterizer flake, `ExportServiceTests`, Export
untouched), 142 / 142 three times alone.

**Phase 52 amendment 3 (D071, the owner's check of 1.4.1):** proxies removed (too slow to make — about the project's own length;
the quality on the fly stays; the old proxy cache removed at startup); a clip dragged into the free part of its plates' track no
longer refused (its plate gets a new track on top when none is free); a clip dragged above the top track goes onto a new track
(«+ Новая дорожка»). Tests: the proxy tests removed with the code, the quality / bound tests kept; +3 (free part of the plates'
track ×2, new track by dragging in the service and in the timeline) + an old settings.json with «makeProxies» still loads.
**Review: PASS WITH NOTES** (taken: a unique name for a second new track, a linked partner follows AQ7 on a new-track move, the
settings test, the docs). **Gates (2026-11-19, the final code of amendment 3):** Debug and Release `--no-incremental -warnaserror`
0 / 0; `git diff --check` clean; Release + `AIVE_HEAVY_TESTS=1` with `--blame-hang`: Vision 37, Project 758, Core 1 967, Export 142,
Rendering 264, UI 1 342, Timeline 1 253, Video 418 (+1 environment-gated skip), ExportEndToEnd 189 — all green (6 370).

**Before Phase 52 — the project was complete (2026-11-19).** Phase 51 (D070) accepted by the product owner: PR #79 merged (`097ec18`, CI green), the
releases `v1.3.0` (Latest) and `models-1.0` published, the full Setup and the web Setup re-checked by the owner (D070 §8). Fifty-one
phases since 2026-09-06. No phase is open; new work starts as a new phase on the owner's request. Left to the owner: the unpublished
draft `v1.0.0` (no tag; superseded by 1.3.0) may be deleted; `models-1.0` must stay (web setups download from it).

**Phase 51 — the installer and the distribution, the final phase (D070, 2026-11-19) — on `feat/phase-51-installer`.** Step 0:
Phase 50's acceptance recorded (D069 §12, DEVELOPMENT_PLAN, ROADMAP; PR #78 merged by the owner). The owner's answers (D070 §1):
Inno Setup 6 (installed by winget, 6.7.3), per user, version 1.3.0, no signing. **Done:** the start screen's recent rows keep their
background while one opens (`Button.recentRow:disabled`, D070 §5); **Setup** `tools/installer/BoulderVideoEditor.iss` (per user into
`%LOCALAPPDATA%\Programs\Boulder Video Editor`, the models into `%LOCALAPPDATA%\BoulderVideoEditor\models` only when the file in place
lacks its SHA-256, Start menu + desktop task, launch at the end, HKCU entry by a fixed AppId, update in place, the downgrade question,
AppMutex with `CloseApplications=no`, the uninstall window with «Также удалить ИИ-модели» unticked, `/DELETEMODELS=1` silently);
**Portable** one archive with `ai-models\`, installed by the application on consent in the background (`ModelPackageInstaller` in
Vision, `IModelInstaller` in Core, `ModelSetupService` in UI: the start's offer after recovery, the status bar's bar and ✕, the close
question, «Настройки…» → «ИИ-модели»); the models' messages name that section; `tools/distribution/New-Release.ps1` (both
distributions + SHA256SUMS), `tools/installer/New-ModelsInclude.ps1`, `tools/installer/Test-Installer.ps1` (a test identity),
`Pack-Models.ps1 -NoZip`; docs `docs/DISTRIBUTION.md`, `docs/PHASE51_MANUAL_TEST_PLAN.md`, AI_MODEL, help, README. **Review
(phase-reviewer): FAIL** — only the gates and progress.md were not recorded; no code or data-loss defect. Its notes taken: the models
installation is cancelled only after every close question (as the export, D060 §5), `CloseApplications=no`, the read / write error
mapping (+2 tests), a running copy's fresh temporary file kept (stale ones only removed), `-OutputRoot` guarded, the downgrade wording
(`/SUPPRESSMSGBOXES`). **Re-review: PASS WITH NOTES** (notes: no MainWindowViewModel-level test of the close order; a locked package file is reported as damaged). **Gates (2026-11-19, `9e16f98`):** Debug and Release `--no-incremental -warnaserror` 0 / 0; `git diff --check`
clean; Release + `AIVE_HEAVY_TESTS=1` with `--blame-hang`: Vision 37, Project 757, Core 1 959, Rendering 264, UI 1 334, Timeline 1 241,
Video 418 (+1 skipped — the same environment-gated test as in every phase since 49), ExportEndToEnd 189 — green; Export 141 / 142 under the full load (the known rasterizer flake of
`ExportServiceTests`, this time `A_rasterizer_failure_propagates_and_abandons_the_encoding`; Export untouched by the phase), 142 / 142
three times alone. **The web Setup (D070 §7, the owner's request after the review):** the same `.iss` with `/DWebModels=1`; every missing model is
downloaded into Setup's temporary folder with its pinned SHA-256 **before anything is installed** («Готово к установке» with the
download page; `PrepareToInstall` for a silent run), then copied; from the GitHub release `models-1.0` (flat assets with the
models' notices and licences). Review of it: PASS WITH NOTES — its main note (Inno's in-line download ran after the program's files
were copied, so an offline update could leave a half-updated program) fixed as above with scenario W4; the assets' licences added.
**Release 1.3.0** built from `a88b958` (`artifacts/release/1.3.0`; only the bench script and docs changed after it):
`BoulderVideoEditor-1.3.0-setup.exe` 1 234 MiB (SHA-256 7dc7360e…), `BoulderVideoEditor-1.3.0-web-setup.exe` 50 MiB (6dee0a58…),
`BoulderVideoEditor-1.3.0-win-x64-portable.zip` 1 250 MiB (a43f1723…), `aive-ffmpeg-minimal-9.0.2-sources.tar` (downloaded from
the v1.0.0 draft with the owner's yes; SHA-256 4ee27892… = the 1.0 release's), the models release's assets in
`models-1.0-assets\`. No C# changed after `9e16f98` (the gates above stand). **`Test-Installer.ps1`: 49 / 49 PASS** (T1–T6; W0 the
web Setup 50 MiB; W1 a tampered asset on a local 127.0.0.1 server refused, no file without its SHA-256 in place; W2 the right
files downloaded; W3 run again — no request; W4 an update 1.3.1 → 1.3.2 with the server down refused before any file entry, the
version kept); before the web Setup **36 / 36 PASS**
(install, the installed app starts, update 1.3.0 → 1.3.1 repairing one damaged model and keeping 12, downgrade refused, refused while
the app runs, uninstall keeping the models, uninstall with them; settings, recovery, cache, projects and other files kept every time).
The real models package installed by the application's installer into a temporary folder (`Vision.ModelTests`,
`AIVE_MODELS_PACKAGE`): 13 copied, then 13 kept. **Not done:** a clean Windows (no .NET / FFmpeg / models) — not available here
(Windows Sandbox broken, D066 §7) → the owner's plan `docs/PHASE51_MANUAL_TEST_PLAN.md`; the new windows not seen on screen by me (the
computer-use tool reaches only Start-menu apps); the FFmpeg sources tar is not on this PC — attach the v1.0.0 release's
`aive-ffmpeg-minimal-9.0.2-sources.tar` (FFmpeg unchanged). **Published (2026-11-19, the owner's request):** the GitHub release `models-1.0` (21 assets: 13 models, SHA256SUMS, notices, licences; an anonymous download's SHA-256 checked) and **`v1.3.0`, Latest** (the setup, the web setup, the portable zip, the FFmpeg sources tar, SHA256SUMS; notes `docs/RELEASE_NOTES_1.3.md`), both tagged at `a88b958` (this PR's branch, not yet merged). The web Setup against the real GitHub release (test identity): installed in 72 s, 13 / 13 models with their SHA-256, removed afterwards. The old draft `v1.0.0` left as it is.

**Phase 50 — the 1.1 remarks, the magnetic main track, colour correction, more transitions (D069, 2026-11-18) — on
`feat/phase-50-capcut-features`.** Step 0: Phase 49's acceptance recorded (D068 §8, DEVELOPMENT_PLAN, ROADMAP). The owner's answers
(D069 §0): our own Save As window; «Пульс» without heart rate not created + a message; snapping always on, «Привязка» becomes the
main track's magnet (on in new projects), other tracks' clips move with their V1 clip; eight colour sliders + «Автоулучшение» by the
clip's frames; eight new transitions. **Implemented (2026-11-18):** part A (`ce6b204`: the Media Browser selection removed by
✕ / menu / Delete, the empty timeline's hints, our own Save As window, the arrows 1.5× smaller, «Пульс» not created + an «ОК»
window); §6 the magnetic main track (`4880d8c`, v26 `magneticMainTrack`); §7 colour correction with «Автоулучшение» (`f8f09e4`, v26
`color`); §8 eight transitions (`3729352`); the help (`f2458d1`). **Review (phase-reviewer): FAIL** — an edit the magnet takes back
left an empty Undo step and a dirty project; a paste inside a V1 clip was refused; the rate-fixing first video skipped the magnet;
tests and records missing. **Fixed** (`35eea61` + a partner test): no-op updates dropped, an empty plan is no edit; paste to the
nearest cut; the rate-fixing plan closed up; 9 more magnet tests; D069 §9 «Refined»; blur in parallel. **Re-review: PASS WITH
NOTES.** **Gates (2026-11-18, after the fixes):** Debug and Release `--no-incremental -warnaserror` 0 / 0; `git diff --check`
clean; Release + `AIVE_HEAVY_TESTS=1` with `--blame-hang`: Core 1 959, Timeline 1 227 (1 228 with the last test), Project 757,
UI 1 312, Rendering 263, Export 142, Video 418 (+1 skipped), ExportEndToEnd 189, Vision 25 — all green. Not done: the owner's
manual check (`docs/PHASE50_MANUAL_TEST_PLAN.md`; the app was not checked on screen by me — the computer-use tool could not reach
the build's window); ExportEndToEnd scenes with colour and the new transitions through FFmpeg and a 4K blur timing.
**Amendment 1 (D069 §10, the owner's check of 2026-11-18, commits `5a849bc`, `8e6dff9`):** Save As over a project picked by its
folder, the arrows (Fluent's PathIcon), the magnet drag by the pointer, plates left moved by a taken-back move (the follow-carried
templates planned again), «ЦВЕТ», the labelled Transition button (one clip / the playhead's cut), the playhead on cuts, fields
60 / 72 and labels 120, the group's clean-up / fades / colour with «Автоулучшение». Review: FAIL (the reset dropped templates an
edit lays out itself) → fixed (FollowCarried, magnet-on equality tests) → PASS WITH NOTES. **Gates (2026-11-19, `8e6dff9`):**
Debug and Release `--no-incremental -warnaserror` 0 / 0; `git diff --check` clean; Release + `AIVE_HEAVY_TESTS=1` with
`--blame-hang`: Core 1 959, Timeline 1 231, Project 757, UI 1 319, Rendering 264, Export 142, Video 418 (+1 skipped),
ExportEndToEnd 189, Vision 25 — all green. Portable `artifacts/portable/BoulderVideoEditor-1.2.1-win-x64`. Not done: the owner's
re-check (plan rows R1–R10).
**Amendment 2 (D069 §11, the owner's check of 2026-11-19, commits `f9b8b96`, `9b97791`, `1f4d6ea` + the Esc follow-up):** Save As
always asks over a project (its own folder too); plates of different clips never push each other (relocated to a free track above
or a new one, one Undo step); video transitions need no source handles — the edge frame is held, all-or-nothing per edge, with a
frame of margin (Preview and export alike); every video type up to 5 s; a zone's edge dragged on the timeline; one clip — the
cut nearest the playhead; several clips — the rail and collapsible sections. Review: FAIL (the zone drag not cancelled by Esc /
a lost capture) → fixed → PASS WITH NOTES (notes taken: the window's Esc path, plan row S4a, S4's wording). **Gates (2026-11-19,
`1f4d6ea`):** Debug and Release `--no-incremental -warnaserror` 0 / 0; `git diff --check` clean; Debug + `AIVE_HEAVY_TESTS=1`:
Core 1 959, Timeline 1 241, Project 757, UI 1 324, Rendering 264, Export 142, Video 418 (+1 skipped), ExportEndToEnd 189,
Vision 25 — all green. Known: the resource `Transition_NotEnoughMediaType` is no longer used (kept). Not done: the owner's
re-check (plan rows S1–S7, S4a); not checked on screen by me.

**Phase 49 — UX 1.1 (D068, 2026-11-18) — on `feat/phase-49-ux`.** The owner's answers: icon variant C, the name everywhere
including the per-user folder, CapCut re-reviewed in full, the help inside the application, the rebranding in 1.1. **Step 1 (name
and icon):** «Boulder Video Editor» in the title, `App:Name`, messages, docs; `BoulderVideoEditor.exe`, portable / models archive
names, `Install-Models` target; `%LOCALAPPDATA%\BoulderVideoEditor` with `AppDataMigration` at startup (rename whole, or merge
entry by entry — the new file wins, nothing overwritten or deleted, a held file left for the next start); namespaces, format ids,
`AiVideoEditor.sln`, `AIVE_*` kept. Icon C by `tools/icon/make_icon.py` (Pillow from the E1 reference venv — the system Python has
none). **Step 2 (help):** `HelpDocument` (a small Markdown subset, `Help/help.ru.md` / `help.en.md` embedded with
`WithCulture=false`), `HelpViewModel` (search), `HelpView`, `AvaloniaHelpWindow` (one non-modal window, Esc closes), «?» on the
toolbar, F1 everywhere (also in a text box). Tests: AppDataMigration 4, Help 3, F1 1. Gates (2026-11-18): Debug and Release
`--no-incremental -warnaserror` 0 / 0; `git diff --check` clean; Release: Core 1 923, Project 749, Timeline 1 194, UI 1 281,
Rendering 257, Export 142, Video 411 (+1 skipped), ExportEndToEnd 186 (+3 skipped), Vision 25 — all green. **Run (2026-11-18, the owner's yes; config and recovery copied first):** the owner's real folder moved whole ("moved 1, removed true", models intact); the title, the icon, «?», F1, the search, the topics, Esc checked on screen; the subheadings were not bold — fixed (`15f56c2`). 1.0 on this PC now has no models / settings (its folder is gone). **Research and audit (2026-11-18):** `docs/UX_CAPCUT_RESEARCH.md` part 2 (CapCut in full, Resolve Cut, Shotcut, GoPro Quik,
Insta360 Studio — the latter seen live; CapCut and Resolve not opened live) and `docs/UX_AUDIT_1.1.md` (the workflow walked on copies of
two 12x10 clips, the audit by screenshots in `docs/ux-1.1/before`, a design-system proposal, 15 prioritised changes + 3 owner
decisions). Waiting for the owner's choice of the list before implementation (D068 §5). **Implementation (2026-11-18, the owner chose items 1–18 and R1; R2–R4 rejected, D068 §6):** done and committed —
items 1–4 (theme, accent, icons, message kinds), 5 (start screen), 6, 7, 8 (Inspector rail), 9, 10 (filmstrips), 11, 12, 13 + R1, 14.
Then P3 (15–18) and the owner's check of 2026-11-18 (D068 §7, amendment 1: media removal, the canvas offer, Save As over a
project, the Inspector as one list with the rail on the left, sliders and compact fields as CapCut, polish); the help updated.
Separate phases listed in D068 §7: the magnetic main track, colour correction, more transitions, the export's cover frame. **Review (phase-reviewer, 2026-11-18): FAIL** — the crash-recovery question still named «AI Video Editor»; under R1 the export's
snapshot line said «сохранён» for a never-saved project. **Fixed:** the name (+ a guard test: no resource names the old product),
«не сохранён — экспортируется как есть» (+ test); also «a Boulder…», the filmstrip reader's overflow, Save As keeping a real
nested project, the field's spinner waiting for being shown, the phase-41 script's exe, «1 clips», DEVELOPMENT_PLAN row 49.
**Gates (2026-11-18, after the fixes):** Debug and Release `--no-incremental -warnaserror` 0 / 0; `git diff --check` clean; Release
+ `AIVE_HEAVY_TESTS=1` with `--blame-hang`: Vision 25, Project 749, Core 1 923, Rendering 257, UI 1 299, Timeline 1 194, Video 418
(+1 skipped), ExportEndToEnd 189 — green; Export 141 / 142 under the full load (the known flake
`A_rasterizer_failure_while_the_writer_waits_never_deadlocks`), 142 / 142 three times alone. The first full run before the fixes:
Project.Tests hung under the full load (749 / 749 four times alone and in the second full run), the WASAPI device test failed
once (passes alone; real audio device). **Re-review: PASS WITH NOTES** (no blocking issue; its two small notes fixed). PR #77. **The owner's manual check passed — accepted by the product owner on 2026-11-18** (merged, PR #77); its remarks → Phase 50 (D069 §1–§5).

**Phase 48 — the owner's fixes before publishing 1.0 (D067, 2026-11-18) — on `feat/phase-48-release-fixes`.** Rubber-band
selection in the Media Browser (from a blank place; Ctrl adds), the export's suggested name `yyyyMMdd_HHmm.mp4` (the last export's
folder), Space = Play / Pause on the window's tunnel (only text inputs type it), Save As through the save dialog — a place and a
name, the project saved into a folder of that name (versions side by side), the application's icon (`tools/icon/make_icon.py`,
the exe and the main window). §2 (a pushed clip staying shifted) not reproduced — the timeline's preview returns it with
snapping on / off and with own / linked sound; the owner's steps asked. §3 (clean-up by keyframes) → backlog. Tests: the band
(VM), Save As versions, the export name; ScriptedPicker answers Save As from its folders. Three timing flakes under a loaded
full run fixed: the decode-failure frame count (0..10, in order), A10's progress (waited for — `Progress<T>` is asynchronous),
the background-close export fake (a release racing a requested cancellation is a cancellation). Still flaky under a loaded full
run: `ExportServiceTests` rasterizer-failure tests (A_failure_in_one_of_several_rasterizers…, A_rasterizer_failure_while_the_writer_waits…)
— pass alone; a task of their own. Gates (2026-11-18): Debug and Release `--no-incremental -warnaserror` 0 / 0; `git diff --check`
clean; Release suites green except the decode-failure flake fixed since; alone: Export 142, UI 1 273. Not done: the owner's manual
check (`docs/PHASE48_MANUAL_TEST_PLAN.md`), the phase review.

**MVP closed (2026-11-18).** The product owner accepted Phases 46 and 47 (S1, the release 1.0): the clean-machine check in a
new Windows account (Windows Sandbox would not start on this PC) — A1–A5, A7–A10, B1–B3 PASS, A6 not confirmed (GPU present);
the notices accepted as they are. The GitHub Release `v1.0.0` drafted with its four assets (built from `d287c16`); the owner
publishes it after fixing a few behaviour defects (or as 1.0.1). Next: development — the UX phase (1.1).

**Phase 47 — S1, the release 1.0 (D066, 2026-11-17 / 18) — on `feat/s1-release-1.0`.** The owner's minimal FFmpeg recipe
(`build/ffmpeg-minimal`, `c31a816`) merged and extended: `h264_nvenc` (nv-codec-headers 12.2.72.0, MIT per header; driver 551.76+),
`highpass` / `afftdn` (Phase 45), `testsrc2`, `lavfi`, `null` and `wrapped_avframe` (the application's NVENC trial — the last one
found only on the owner's GPU: the CI runner without a GPU had shown it as a SKIP). CI run `44177756256` (at `64ec6d8`, the `wrapped_avframe` commit): built twice identically,
Windows check passed; locally (RTX) `Test-MinimalFfmpeg` 50 PASS, 0 FAIL, 2 DIFF (AAC bytes 9.0.2 vs 9.0.1), NVENC and AV1 d3d11va
PASS. The test suites cannot run on the minimal build itself (their fixtures need `sine`, `aevalsrc`, `color`, `geq`, PNG — left
out by design); the application's command lines are what `Test-MinimalFfmpeg` checks. The models archive (`tools/models`: manifest
checked by Vision.Tests, packing, installer for Windows PowerShell 5.1, notices and licence texts) — 1 185 MB, installed into a
temporary folder with every file checked. The people detector re-exported from Roboflow's official checkpoint (`rfdetr` 1.12.1):
on 180 real frames the same 291 people, IoU 1.000 → `people-v2`; people-bench on the Phase 42 reference part: 156 frames, one
track, GPU. Phase 45 leftovers: «дБ» localized, the clean-up badge on timeline clips (UI test). `Telemetry.LocalTests` brought to
D054 / D055: 34 passed, 3 skipped (were 3 failing). The rare `ExportServiceTests` failure not reproduced in 54 runs. The portable
`AiVideoEditor-1.0.0-win-x64` (155 MiB, zip 65 MiB) with `-FfmpegPackage`: started from its folder, used its `ffmpeg\bin`, NVENC
detected. Release assets in `artifacts/release` with `SHA256SUMS`; notes draft `docs/RELEASE_NOTES_1.0.md`; Windows Sandbox
configuration `tools/portable/New-SandboxCheck.ps1` (Windows Sandbox is not enabled on this machine — the owner enables it).
Not done: the owner's clean-machine check (`docs/PHASE47_MANUAL_TEST_PLAN.md`), the legal review of the notices and the source
offer, the GitHub Release (the owner), the phase review.

**Phase 46 — Smooth hold outlines; the closure before the release (D065, 2026-11-17) — on `feat/phase-46-contour-smoothing`,
not committed.** The owner's review of the open items (D065 §5): Phase 32 closed as deferred and folded with Phase 31 into a
future research (the route from its first hold's colour); Phase 31's D3 closed without a check, C5 dropped; Phase 35 complete
(35.4's C5 accepted by its automated test, 35.3e and 35.3b2b cancelled); Phase 36's chapters done (D057 §3.9), 36.3 / 36.4 to
the backlog; DEVELOPMENT_PLAN "Official phases" and ROADMAP synced. The phase: a new hold's contour smoothed when it is created
(`ContourSmoothing`: per-pixel resampling, a circular Gaussian with σ by the strength and the hold's size, the area restored,
Douglas–Peucker 0.25 px) — a click's candidate (re-smoothed live by the slider), accepted proposals and a route's holds; the
slider «Сглаживание» 0…100 (default 50) in the Inspector's hold markup section, a global user setting
(`UserSettings.HoldContourSmoothing`); every contour drawn as a smooth curve (`ContourCurve`: Hermite with Catmull–Rom
tangents, corners over 30° kept, a straight side between corners straight, sides under 3 target px unchanged) in the draw plan
(Preview = export, after the tracking, before the occlusion) and the markup overlay. Holds already marked never change (the
owner); no format change (v25). A plain Catmull–Rom curve was tried first and rejected: it bulged a rectangle's sides (16
Rendering and 8 ExportEndToEnd tests caught it). Tests: `ContourSmoothingTests` (10), a UI test of the slider; the D035 vertex
tests run with smoothing 0; the Inspector's field count 38. Gates (2026-11-17): Debug and Release `--no-incremental
-warnaserror` 0 / 0; `git diff --check` clean; Debug and Release every suite green — Core 1 923, Timeline 1 194, Project 749,
Rendering 257, UI 1 270, Export 142, Vision 24, Video 411 + 1 skipped, ExportEndToEnd 186 + 3 skipped (heavy 4K,
`AIVE_HEAVY_TESTS` not set). Not done: the phase review, the owner's manual check (`docs/PHASE46_MANUAL_TEST_PLAN.md`) on real
footage, a portable build, commit / PR. Next after it: S1 (D065 §6).

**Acceptance and docs sync (2026-11-17, docs only).** The product owner accepted Phases 39, 40, 41, 42, 43, 44 and 45, and
Phases 33 / 34; the R2 → E manual plan `docs/R2E_MANUAL_TEST_PLAN.md` closed as not needed (covered by the Phase 42 checks).
`docs/DEVELOPMENT_PLAN.md` "Official phases" brought up to Phase 45 (the highest phase number 45; complete: 1–29, 31, 33, 34,
37–45), `ROADMAP.md` statuses synced; `CLAUDE.md` §10: commit / push / PR as the task allows, the merge only by the product
owner. Phase 45's PR #72 is merged by the owner after CI.

**Phase 45 — amendment 1, second round (2026-11-17).** The keyframes of a followed part (the cyan diamonds) are tied to the volume
points too: a part's keyframe brings, moves and removes its point; a point added inside a part becomes the part's keyframe; Follow
off keeps the points; a change of the sound and a part is one undo step (`SetSoundAndFollowCommand`, a drag merges). Manual row G9.
Gates: Debug and Release `-warnaserror` 0 / 0; every suite green (Timeline 1 194, UI 1 269, others as above). Portable build 0.45.2.
**Phase 45 — amendment 1 after the owner's first check (D064 am. 1, 2026-11-17).** A video clip's own transform keyframes and its
volume points are one set (added, moved, removed together; `KeyframeVolumeSync` in the edit service); an audio clip's keyframes are
its volume points (the tool bar's «Ключ. кадр», diamonds, drag, Delete); points on frames; «Сбросить точки»; the Inspector's
«Громкость» with points shows the playhead's value and raises the whole segment around it; the Inspector 360 px by default (at least
340 px), labels 136 px. Manual rows G1–G8. Gates (2026-11-17): Debug and Release `--no-incremental -warnaserror` 0 / 0; `git diff
--check` clean; Debug and Release every suite green — Core 1 913, Timeline 1 191, Project 749, Rendering 257, UI 1 269, Export 142,
Vision 24, Video 411 + 1 skipped, ExportEndToEnd 186 + 3 skipped (heavy 4K). Portable build 0.45.1 for the owner's check.
**Phase 45 — Audio editing, mixing and clean-up (D064, 2026-11-17) — on `feat/phase-45-audio-mixing`.** Track volume / solo /
ducking and a master volume; volume points (source time, relative to the clip's volume) with the line, points and fade handles on
the timeline; a video clip's sound-only fades; noise reduction (FFmpeg `afftdn`, its 1 200-sample delay compensated) and voice
enhancement (DeepFilterNet3, CPU, 30 s chunks in parallel) computed once per file and setting into the application's cache;
ducking under the speech of another track (Silero VAD) with «Закрепить в точки»; the «Исходный звук» comparison; one per-sample
gain curve and a stateless soft clip at −1 dBFS for the Preview and the export; the export waits for a running clean-up / speech
analysis and warns for a failed one and for solo; `project.json` v25. The models (owner's permission, 2026-11-17) are in
`%LOCALAPPDATA%\AiVideoEditor\models\audio-v1` (hashes in `docs/AI_MODEL.md`). Docs and benchmark: `docs/PHASE45_AUDIO.md`
(30 min: NR ×298, voice ×29, speech ×204 real time on the 5800X); manual plan: `docs/PHASE45_MANUAL_TEST_PLAN.md`. Phase review:
FAIL (a cleaned sound becoming ready kept the old reader; the mixer ignored the export's lock; a project change during a job left
the new project's jobs waiting; FFmpeg tests with an early return; a blank line at a file's end) — fixed with tests (the coordinator
test fails without its fix); re-review: PASS WITH NOTES. Gates (2026-11-17, after the fixes): Debug and Release `--no-incremental
-warnaserror` 0 / 0; `git diff --check` clean; Debug and Release every suite green — Core 1 913, Timeline 1 186, Project 749,
Rendering 257, UI 1 264, Export 142, Vision 24, Video 411 + 1 skipped (as before), ExportEndToEnd 186 + 3 skipped (the heavy 4K
ones, `AIVE_HEAVY_TESTS` not set). Local real-model suite: `AudioModelBenchmarkTests` 2 / 2. Not done: the owner's manual run
(listening, the real app); a run of the app was only a start-up smoke (the check project opened, no errors in the log).
**Phase 44 — amendment 1 after the owner's first check (D063 §10, 2026-11-17) — on `feat/phase-44-transform-keyframes`,
PR #71.** The Preview's corner scale holds the opposite corner (the picture grows towards the dragged corner; snapping keeps
a held canvas edge exact, so corner → opposite corner fills the canvas); the heart rate on a landscape canvas 1.5 times
smaller; the heart rate in another corner on the plate's line; the portrait plate one plate's height lower (176 units). Manual
rows D4a, D4b, E1, E4, E5 revised. Gates (2026-11-17): Debug and Release `--no-incremental -warnaserror` 0 / 0; `git diff --check` clean; Debug and Release (+ `AIVE_HEAVY_TESTS=1`) every suite green — Core 1 899, Timeline 1 172, Project 735, Rendering 251, UI 1 258, Export 141, Vision 24, Video 405 + 1 skipped, ExportEndToEnd 189 / 0 / 0 (Release).

**Phase 44 — Transform keyframes & canvas snapping (D063, 2026-11-17) — on `feat/phase-44-transform-keyframes`.** Keyframes
of Position X / Y and Scale (source time; Linear / Ease In / Ease Out / Ease In-Out) for a video clip and, independently, for
each followed part (the climber's place and the scale while following); the tool-bar button «Ключ. кадр» (add / remove at the
playhead for the owner placing the picture there), amber / cyan diamonds (select = playhead on it, drag along the frames,
Delete), the playhead snapped to a diamond, the Inspector's «Ключевые кадры» (◀ ▶, the easing) and its fields showing / editing
the frame's keyframe, the Preview's gestures writing it; `FollowFraming` blends the clip's transform and a part's framing
(position and scale) at the part's edges — no jump; Trim / Split / moves / Speed / Duplicate / the canvas size / Fill keep
them; `project.json` v24. Canvas snapping in the Preview's Move and corner Scale — exact (rational, the covering side), stable,
a screen-pixel threshold in the settings, the snapped edge drawn. «Боулдер»'s plate in any corner («Угол плашки»), the plate
1.35× / the heart rate 0.85× on a portrait canvas (by the aspect ratio), the heart rate beside the plate nearer the centre when
in its corner. Branched from `origin/feat/fit-import-garmin` (PR #70, not yet merged). Manual plan:
`docs/PHASE44_MANUAL_TEST_PLAN.md`. Phase review: FAIL (the climber's drag on a part with keyframes added the drag up
on every move; a followed picture with a part's own scale could hide the track below; Fill / Fit from the timeline's menu
and a group wrote the first keyframe) — fixed with tests; also one undo step per keyframe for the Inspector's edits, a part
as `[From, To)`, the heart rate moved only by a plate that draws something. Re-review: PASS WITH NOTES. Gates (2026-11-17):
Debug and Release `--no-incremental -warnaserror` 0 / 0; `git diff --check` clean; Debug and Release (+ `AIVE_HEAVY_TESTS=1`)
every suite green — Core 1 897, Timeline 1 172, Project 735, Rendering 251, UI 1 258, Export 141, Vision 24, Video 405 + 1
skipped, ExportEndToEnd 189 / 0 / 0 in Release (186 + 3 heavy skipped in Debug), the new `ExportKeyframeEndToEndTests`
included (a keyframed clip byte-equal to the Preview; a snapped picture with no black edge in the MP4). The owner's manual
check (Preview and Export on real projects) is open.

**Phase 43 — amendment 1, second round (2026-11-17).** The settings window gets its left column of sections (the FIT section
was unreachable once «Настройки FIT…» left the training menu); a selected orange shows the «Зацепки» section alone, opened.
Rows G14 (revised), G16.

**Phase 43 — amendment 1 after the owner's check (D062 amendment 1, 2026-11-17) — on `feat/fit-import-garmin`.** The heart
rate's offset per maker (COROS −70 s, Garmin −20 s, others −20 s); the clock correction and the FIT settings only in
«Настройки» → «FIT-тренировки» (gone from the training drop-down); a selected orange keeps the Inspector on its video and
route's «Зацепки»; the holds' «Цвет» list «Авто» + the palette. Manual rows G10–G15 in `docs/PHASE43_FIT_IMPORT.md`. Phase
review: FAIL (an orange kept after another panel took the Inspector came back on the next timeline refresh) — fixed with tests
(the orange ends on a clip, a dissolve or another panel's selection; a lane click on the orange clears the clips' selection;
the settings window stops following the toolbar on close; an old settings file keeps its COROS value). Gates (2026-11-17):
Debug and Release `--no-incremental -warnaserror` 0 / 0; `git diff --check` clean; Debug every suite green; Release +
`AIVE_HEAVY_TESTS=1` green (ExportEndToEnd 187 / 0 / 0) apart from the known timing tests `ExportServiceTests` (`src/Export`
untouched; the suite alone 141 / 141 in Release); UI 1 239 / 1 239 after the last fix (the localization guard).

**Phase 43 — FIT import from any watch (D062, 2026-11-16) — on `feat/fit-import-garmin`.** `CorosWorkoutParser` →
`FitWorkoutParser`: any maker's activity by the FIT standard (COROS, Garmin recognised; «не часами COROS» refusal removed,
`NoHeartRate` → `NoTrainingData`); Garmin's session stamped with its start → the end is start + elapsed; a recording without
a session read from its records; split fields 69–73 (grade, status, falls, send) per the Garmin FIT SDK profile 21.221 —
verified on the friend's Garmin export against Garmin Connect (16 / 2 / 14 / 9 / 12 / 6b ×14 / 6c ×2, all equal); new FIT
areas get the grade and Топ / Попытка (owner's answers); the heart rate held 20 s for a smart recording; «Импорт
FIT-тренировки…». No `project.json` change. Known, not from this phase: three `Telemetry.LocalTests.Phase354RealProjectTests`
(C1, C8, C12) fail on `origin/main` `343420b` the same way (the owner's real D053 project on disk). Gates (2026-11-17):
Debug and Release `--no-incremental -warnaserror` 0 / 0; `git diff --check` clean; Release + `AIVE_HEAVY_TESTS=1` every suite
green (Core 1 870, Timeline 1 164, UI 1 233, Project 727, Export 141, Rendering 245, Vision 24, Video 405 + 1 skipped,
ExportEndToEnd 187 / 0 / 0); Debug every suite green (ExportEndToEnd 184 + 3 heavy skipped); `Telemetry.LocalTests` on the
real Garmin and both COROS files green apart from the three known ones. Phase review: PASS WITH NOTES — the notes fixed
(a doubled summary, the time from splits without a session, tests for a run after hand edits and for split-only times).
Manual plan: `docs/PHASE43_FIT_IMPORT.md` §5.

**Phase 42 — third round (D061 amendment 1 §10–§12, 2026-11-16) — on `fix/phase-42-manual-feedback`, PR #69.** The masks
analysis 14 % faster with byte-for-byte the same masks (preprocessing ahead on another thread, memories rearranged once;
the rest is the GPU's own work — 10 fps masks or a float16 encoder left to the owner). Each followed part has the climber's
place in the frame (offset X / Y, `project.json` v23, Inspector fields). The Preview: a click on a picture turns Move on and
drags it, Ctrl + the wheel scales (one undo step per turn), on a followed part the drag moves the climber in the frame,
elsewhere the clip's Position. Phase review: FAIL (Move took the climber's pick clicks) — fixed with a test (the pick turns
Move off, the overlay yields to other modes); Crop is not offered on a frame Follow places. Gates (2026-11-16): Debug and
Release `--no-incremental -warnaserror` 0 / 0; Release + `AIVE_HEAVY_TESTS=1` all green (ExportEndToEnd 187 / 0 / 0); Debug
green apart from the known parallel-load `ExportServiceTests` timing tests (`src/Export` untouched).

**Phase 42 — second round of the owner's check (D061 amendment 1 §7–§9, 2026-11-16) — on `fix/phase-42-manual-feedback`,
PR #69.** The «second long analysis» was the masks pass over the whole file for a short part: now only what the clips need
is analysed, in 2 s chunks (the followed parts' tracks first, the masks only where outlines are shown), cached and
published chunk by chunk — on 101034 about 33 s instead of about 196 s. Follow «на лету»: the camera follows within
about 1.5 s of «Следить отсюда», ahead of the playback; nobody picked — the person nearest the camera. Several independent
followed parts per clip (each its own climber, strips, hand-over between touching parts), `project.json` v22. Phase
review: FAIL (parts that could overlap after a Split and refuse the file, a part's problem hidden by another that follows,
the tracks analysed past a stopped part) — fixed with tests; masks and tracks also reach past the cut as far as a
Dissolve / Push shows the clip. Gates (2026-11-16): Debug and Release `-warnaserror` 0 / 0; every Debug suite green apart
from the known parallel-load flake `ExportServiceTests` (`src/Export` untouched; the suite alone green); Release +
`AIVE_HEAVY_TESTS=1` — see the PR.

**Phase 42 — fixes after the owner's manual check (D061 amendment 1, 2026-11-16) — on `fix/phase-42-manual-feedback`.**
The incomplete mask on the D053 wide clip found and fixed (the object prompted once with a T-shirt-only box when the climber
walked in close; now anchored again on the person's box when the mask is partial or has lost the torso, orphan objects stopped;
masks v3): partial masks 88.7 % → 1.1 % on `video_20260927_101034`, `video_20260927_112606` unchanged (0 %). One analysis for
Follow and Occlusion proven by tests (A/B/C). Follow switches Occlusion on (one undo step). The followed part of a clip
(Insta360-like «Следить отсюда» / «Остановить слежение здесь», a draggable strip on the timeline, glided edges, source time,
`project.json` v21). The people's masks moved to the settings; the heading in capitals. Details: DECISIONS.md D061 amendment 1,
`docs/PHASE42_MANUAL_TEST_PLAN.md` §F.
Gates (2026-11-16): Debug and Release `--no-incremental -warnaserror` 0 / 0; Debug every suite green apart from the known
parallel-load flake `ExportServiceTests.A_rasterizer_failure_while_the_writer_waits_never_deadlocks`; Release +
`AIVE_HEAVY_TESTS=1` green apart from it and `ExportServiceTests.A_video_decode_failure_stops_the_export_at_that_frame` (both
timing tests; `src/Export` untouched; the Export suite alone 6 / 6 green, Debug and Release); ExportEndToEnd heavy 187 / 0 / 0.
Phase review: FAIL (Esc, the export lock and a lost pointer did not cancel the strip drag; a jump in a Dissolve past an open
side of the part) — all fixed with tests. Masks v3 measured on six videos (`docs/PHASE42_FOLLOW_OCCLUSION.md` §8).

**Phase 42 — Follow and Occlusion (D061, 2026-11-16) — implemented on `feat/phase-42-follow-occlusion`, PR #68; the owner's
check open.** Follow: the frame follows the chosen (or the only) climber at the clip's own scale — RF-DETR-M + RTMPose-m every
0.1 s, `PersonTracker` with an appearance veto, `FollowTarget` (re-identification across losses, never a silent switch),
`FollowCamera` (losses glided / held and eased, the torso at the canvas centre, clamped to cover, non-causal Gaussian), applied by
the shown frame's PTS. Occlusion: every person ≥ 12 % of the frame segmented separately by SAM 2.1 tiny in its video mode (six
ONNX graphs exported from the official checkpoint, the memory loop in C#; one object per person — the tracks Follow joins share
it, fragments and duplicates are suppressed), the hold outlines hidden where a person is in front (per-cell pieces, the same
painter for the Preview and the export). Background analysis with progress / cancel / retry, a content-keyed cache, hardware
decoding; `project.json` v20; the Inspector's «Слежение и люди», the Preview's pick, notices and masks; preflight (a running
analysis blocks, a failing Follow / Occlusion warns). Spike T-8 closed: SAM 2.1 video ONNX vs PyTorch mean IoU 0.995, the C#
port end to end 0.989. Benchmark on the four vertical videos (`docs/PHASE42_FOLLOW_OCCLUSION.md`): detection 2.0–2.9× real
time, masks 0.47–0.56×; Follow 100 % / 100 % / 100 % / 93.5 % seen, 0 switches to another person; the climber one mask id over each video. Gates (2026-11-16, the final tree): Debug and Release `--no-incremental -warnaserror` 0 / 0; Debug every suite 5 906 passed, 4
skipped, 0 failed; Release + `AIVE_HEAVY_TESTS=1` green apart from the known parallel-load flake
`ExportServiceTests.A_rasterizer_failure…deadlocks` (alone 5 / 5; `src/Export` untouched); ExportEndToEnd heavy 187 / 0 / 0;
`git diff --check` clean (`docs/PHASE42_FOLLOW_OCCLUSION.md` §7). Phase review: FAIL fixed (the hold markup on a Follow clip).
Follow also checked on the D053 project's wide clip (`video_20260927_101034`, its own settings): one track over the whole climb,
the climber within 1 % of the centre horizontally (median), no switch. Manual plan: `docs/PHASE42_MANUAL_TEST_PLAN.md`.

**Phase 41 — Export UX, Resolution Presets & Project Snapshot Isolation (D060, 2026-11-16) — implemented on
`feat/phase-41-export-ux`, the owner's check open.** Pre-flight: the job's snapshot was already an immutable, independent copy
(records, immutable collections, no reference to the live project); what blocked the user was D023's editing lock, now removed.
Added: `ExportMediaLease` (the source files held open read-only, sharing reads: no delete / move / overwrite while exporting, no
copies); «Сохранить и экспортировать» / «Отмена» for unsaved changes; the exported version («в состоянии на ЧЧ:ММ:СС
(сохранён)») in the progress window; `ExportResolution` / `ExportResolutions` — 4K UHD / Full HD / HD / SD by the short side at
the canvas's aspect ratio, even sides, H.264 limits, default the canvas's own preset or «Как в проекте», drawn directly at the
output size through `CompositionDrawPlan.Stretch` / `TargetSize` (the canvas's size byte for byte as before), saved as the
optional `settings.export.resolution`; the progress window non-modal (close / «Свернуть» hide it), the status bar's compact
indicator (bar, «Экспорт NN %», ✕ with a question), «Экспорт» during an export opens its window, the close guard («Продолжить
экспорт» / «Отменить экспорт и закрыть», then the unsaved question, then cancel-and-wait), every ffmpeg in a kill-on-close job
object (`ChildProcessJob`). Deferred by the owner: «Кодек и пресет» (D060 §4, ROADMAP FU-EX.1). Manual plan:
`docs/PHASE41_MANUAL_TEST_PLAN.md`.
Gates (2026-11-16): Debug and Release `--no-incremental -warnaserror` 0 errors / 0 warnings; Release: every suite green —
5 822 passed, 4 skipped (the allowed ones), 0 failed; `AIVE_HEAVY_TESTS=1` ExportEndToEnd 187 / 0 / 0; `git diff --check` clean.
Debug full runs: green apart from timing-sensitive tests that failed once each under the parallel load of the whole suite and
pass alone 5 / 5 (Phase 40's `ExportServiceTests` deadlock / decode-failure tests with fakes, `TrainingLifecycleTests`,
`WasapiAudioOutputDeviceTests`; a different one each run, none touched by Phase 41). Benchmark (`tools/export-bench`, 3 × 600
frames): 4K libx264 30.9 fps (Phase 40: 30.7), MP4 SHA-256 5F56C445F6AE… identical to the pre-D059 baseline and Phase 40;
NVENC «Быстрый» 47.3 fps (46.6); the 4K project exported at Full HD 63.3 fps. Phase review (phase-reviewer): FAIL on a race of
the indicator's cancel after the export's end and on missing gate evidence — both fixed (the cancel is harmless after the end and
re-checked, tests added; this record); its notes taken too (the failure message's names from the start, no result dialog while
closing, a weak test removed, a manual row for outlined text + Save As).

**Phase 40 — Export Performance (D059, 2026-11-10/11) — merged (PR #66); the owner's manual check passed 2026-11-16.**
E0 `tools/export-bench` (the baseline of `07252bf` built with `-p:DefineConstants=BASELINE`); E1 the export's frames over a
named pipe (64 MB); E2 the bounded pipeline with K rasterizers (5 with libx264, 8 with NVENC here); E3 `ExportVideoPlan`,
NVENC H.264 confirmed by a trial encoding, the libx264 fallback (before the start, and a failed NVENC export restarted with
libx264); E4 the four profiles, the encoder chooser, the size estimate, speed / time left / encoder in the progress window.
Measured (medians of 3 × 600 frames; `docs/EXPORT_PERFORMANCE.md`): 4K60 12.1 → 30.7 fps with libx264 (×2.55, the MP4
**byte-identical** in all 13 scenarios) and → 46.6 fps with NVENC «Быстрый» (×3.9); 4K → 1080p ×4.8 / ×5.4; vertical ×4.7–5.6;
4K120 → 60 ×4.1 / ×5.5. **Not met:** 4K ≥ 3× with libx264 (libx264 medium itself is the limit — 15 of 16 threads busy) and 4K ≥ 5×
with NVENC (the CPU side caps at ~45–47 fps; the decoder waits under load although it decodes at 174 fps alone). NVENC
calibrated by VMAF on five references: Fast p2 CQ 25, Balanced p5 CQ 22, High quality p7 multipass CQ 20, Custom CQ 19 / 22 /
27 / 32; NVENC needs ~1.5× libx264 medium's bitrate at the same VMAF. Found and fixed by the benchmark: a self-join hang when a
rasterizer failed, and the race behind it — Avalonia's `GlyphRun` type initializer when two threads draw their first text
(warmed up once now). Operator note: the baseline's `real` / `long` single runs partly overlapped a second baseline run
(both transport-bound, values kept as indicative). Gates: Debug and Release builds 0 / 0; every test suite green (numbers in
the PR). Not done: HEVC / AV1 (E5), NVENC in the minimal FFmpeg build S1 (D059 §3, left to S1), the owner's visual check of
NVENC (manual plan C2). Manual plan: `docs/PHASE40_MANUAL_TEST_PLAN.md`.

**Phase 39 — Timeline UX & Multi-Clip Editing (D058, 2026-11-10) — implemented on `feat/phase-39`, the owner's check open.**
P1: the timeline follows the playhead page by page (on by default, a user setting); the initial zoom of ten minutes for a
project never zoomed (the minimum zoom 1 px/s); the Inspector of several clips — background, Fill / Fit, volume / mute,
opacity, the hold outline — one undo step each (`EditAsOneStep`, `GroupEditCommand`), «—» for differing values, a linked
pair one item. P2: marker labels on the ruler (double click to edit); draggable Position / Scale / Rotation labels; the
percent sliders by 5 %; «Готово» only on the Preview bar. `project.json` v19 unchanged. Deferred: D058 §7 (and the
transitions, a task of their own). Manual plan: `docs/PHASE39_MANUAL_TEST_PLAN.md`.

**Phase 38 — UX Improvements before the MVP (D057, approved 2026-11-09) — accepted by the product owner on 2026-11-10.**
Next (D057 §1): the decisions on D057 §4.1 / §4.2, then §4.3, then S1 / Phase 30 — each set by the owner separately.
Documentation first (D057, the
amendments of D006, D037, D041, D042, D045, D047, D048, D051, D055, D056; `docs/PHASE38_MANUAL_TEST_PLAN.md`), then blocks
A–F (`docs/DEVELOPMENT_PLAN.md`, "Phase 38"). Then a target build for the owner's practical check; S1 / Phase 30 only after
the MVP. Phase H's goal is covered by Phase 38; Phase 32 a distant idea; WASTED removed.
- **Implemented 2026-11-10 (blocks A–F, stacked PRs #56–#62):** A — per-user `settings.json` / `ui-state.json`, FU-PF.1,
  the timeline's scroll bar and wheel, hold proposals off by default (#57); B — the Inspector's collapsible sections and
  scroll per kind, the window layout (#58); C — the Media Browser's multiple selection and Ctrl+A, «Добавить на таймлайн»
  in the order of recording (one Undo), Shift+click ranges, the clip's context menu (#59); D — a drop on an occupied place
  with its preview, frame stepping by the active clip's source frames with the navigation grid in the Preview (#60);
  E — live scrubbing, the newest seek only (#61); F — «Настройки…» with the heart rate's display offset (−60 s), the
  blurred background per clip (`project.json` v19), «Таймкоды YouTube…» (#62). Gates: Release and Debug
  `--no-incremental -warnaserror` 0 / 0; the heavy suite (`AIVE_HEAVY_TESTS=1`) 5641 / 0 / 0; CI green per PR. A target
  build for the owner's practical check: `tools/portable/Publish-Portable.ps1 -Version 0.38.0`. **Not accepted** — the
  owner's practical check (`docs/PHASE38_MANUAL_TEST_PLAN.md`) follows.
- **Fixes after the owner's practical check (2026-11-10, D057 §7, branch `fix/phase-38-acceptance`):** the Media Browser's
  group drag (the order of recording, one Undo) and the drop ghost (information only); the Inspector compact (all sections
  collapsed at first, two pairs merged); the settings window's section list; the heart-rate offset's default −70 s (saved
  values kept); «Готово» lays out the intro and final once; the export dialog with the YouTube timestamps (the tool bar's
  button and window removed); the blurred background as the picture's edges extended (and its own bitmap in both painters —
  it had been drawn from the clip's frame); scrubbing — every finished picture shown, short steps forward read on (measured
  on 4K HEVC 60 / 240 fps: a drag forward 0 → 15–34 pictures / s, back 0 → 2.3 / s, a step → 341 → 13 ms; a step ← and a
  single seek ~0.35 s unchanged). The clip `112606`: no defect (D057 §7.10). Manual rows: `docs/PHASE38_MANUAL_TEST_PLAN.md`
  H1–H7 and the amended B1, E1, F2, F6, F10. **Not accepted** — the owner's check of the new build follows.
- **The owner's check of 0.38.1 (2026-11-10, PR #63 merged):** H1–H7 and the regression rows passed; three remarks fixed
  (D057 §7.11, branch `fix/phase-38-acceptance-2`): the template and the media file's technical data open by default, the
  blurred background by the owner's reference (the scene enlarged and softly blurred, D057 §7.12), the Media Browser's
  context menu. Manual rows H8–H10.
- **Phase 38 accepted (2026-11-10).** The owner checked 0.38.2 (H8–H10, the blurred background by the owner's reference)
  and accepted the phase; the last correction — the tool bar's duplicated «Импорт медиа» removed (D057 §7.13; «+ Импорт»,
  Ctrl+I, «На таймлайн» and the file menu unchanged) — in PR #64 with the fixes of D057 §7.11–§7.12. Docs synchronised
  (D057, `docs/DEVELOPMENT_PLAN.md`, `ROADMAP.md`, `docs/PHASE38_MANUAL_TEST_PLAN.md`).

**State on 2026-11-09** — `main` at `1a087ae` (the merge of PR #54), `project.json` v18. The phases' state and what comes
next have one source: `docs/DEVELOPMENT_PLAN.md`, "Phase and step numbering" → "Official phases"; this file is the dated
working log.

- **Accepted on 2026-11-09 (the product owner, manual checks in the application, all positive):** **D056** in full — R1–R9
  and the checks after PR #54 (the blue `T` mark on the video clip for every route area, gone with its area and back with
  Undo; the D051 FIT marks are the calibration's service marks in the Inspector, untouched by deleting a route area; the
  free «Боулдер» in the route area's green) — and **Step 35.6b** (H1–H11 with the checks of D055 / D056). Step 35.6 is
  done. Merged: D053 PR #47, D054 PR #48, 35.6a / D055 PR #50, D056 PRs #51–#54. Record: `docs/PHASE_COROS.md` §16.
- **Phase 35 is not complete:** Step 35.4 — C1–C14 automated (PASS but C5's real COROS re-export, manual), **not accepted
  yet**; Step 35.3 — 35.3b2b deferred, 35.3e awaiting the owner's decision (B6 not met). Deferred research: FU-HR.1.
- **Next (the owner's priorities of 2026-11-08):** Phase 30 / S1 — the release preparation; then H; R4 deferred.

- **Merged with PR #33 (2026-11-03):** Phase 35's Steps 35.0–35.4 with the 35.3 research (`docs/PHASE_COROS.md`) and
  Phase 37 (D051, `docs/PHASE37.md`) — together, by the product owner's decision of 2026-11-03, not through Phase 35's two
  planned pull requests. Formats: v11 Phase 35, v12 Phase 37.
- **D056 — the FIT's route areas after the manual check of D055 (approved 2026-11-09):** the research of the check
  (`101034`: a `Z` by the wrong climb added a second area; the free «Боулдер» purple and without heart rate as decided;
  the heart rate's fall on a climb is the FIT's — `docs/PHASE_COROS.md` §15) and three pull requests. **PR 1** (branch
  `feat/d056-inspector-climb`): the Inspector's «Подъём» follows the climb at the playhead (the FIT area's, else the
  video's time's), matching another climb asks first. **PR 2** (branch `feat/d056-fit-relayout`, stacked on PR 1,
  `project.json` v17): a new or cleared `Z` lays out again, in its own Undo step, the FIT areas of that video whose bounds
  are still the laid-out ones (`fitLayout`; a v16 area when at the rule's bounds); the «Зацепки» section offers «Трасса»
  near the FIT's routes (the nearest within 30 s by default, another or «Новая трасса»). **PR 3** (branch
  `feat/d056-timeline-t-mark`, stacked on PR 2, `project.json` v18): the route's start `T` stored on its green and drawn as
  a thin dashed mark on the timeline (FIT areas without holds too); the free «Боулдер» drawn green. **After the manual
  check (branch `fix/d056-t-mark-on-clip`):** `T` is a blue mark on the video clip that comes and goes with its area; the
  D051 FIT marks are no longer drawn on the clips (the owner's choice); the free «Боулдер» has the area's actual green
  `#53814D`. Merged with PRs #51–#54; **accepted by the product owner on 2026-11-09**. FU-HR.1 (a display shift of the
  heart rate) is a future experiment.
- **Step 35.6a / D055 — the heart rate by the video file's time, independent of `Z` (2026-11-09, branch
  `feat/phase-35-6a-heart-rate-sync`; approved by the owner 2026-11-09):** the heart-rate overlay and every green route area
  read `w = T_file + s + CC` — the file's tag as the end, else its name (D054's rule; disagreeing by > 5 s: none); `Z` is
  never read and now refines the route bounds only. `CC` researched: the watch − camera clock difference (D049 §1), not a
  zone, not the lag; on 2026-09-27 the files and the FIT agree within a few seconds (end offsets median 4.0 s ≈ the end
  lag; `K̂` 12 s is the watch's late start), so 0 is right. A «Боулдер» anchored to a clip shows that clip's heart rate on
  its span with its own settings (shown by default, look, corner, heart colour — the overlay's controls); the Inspector
  names why an area shows none; the export warning names files without a reliable time. `project.json` v16. Checked on the
  real files of 2026-09-27 (a scratch project, the originals read only): four areas with the heart rate after the import
  and no `Z`, 12 of 12 frames equal to the FIT's own samples, unchanged by a `Z` and its Undo, `103026` none with its
  warning. Record: DECISIONS.md D055; plan of 35.6b: `docs/PHASE35_MANUAL_TEST_PLAN.md` part E.
- **D054 — the FIT's climbs bound to the video clips automatically (2026-11-09, branch `feat/fit-auto-binding`; approved
  by the owner 2026-11-09):** after D053 an area needed a FIT mark, a mark the video's `Z`, and `Z` only the manual
  «Подъём N» match. Now the FIT import binds every clip by its video's time — its `Z`, else the file's tag as the end, else
  the file name (approximate, used by the binding only; `Z` stays unknown, D050 B1 unchanged) — and «Распознать
  прохождения из FIT» binds one clip added later. A clip shows a climb when half of the estimated climb is in it; never
  twice per video, never over a green made by hand, never moving an area; a file whose tag and name disagree (> 5 s) is
  skipped and said. Checked on the real files of 2026-09-27 (a fresh project in the scratchpad, the originals untouched):
  8 videos + the FIT → climbs 2, 3, 4, 6 on their videos, the edited `103026` skipped, `101712` added later bound by the
  command, nothing doubled, saved and reopened; on a copy of `D:\Времянка для монтажа — проверка D053` nothing new (its
  climbs marked by hand). Record: DECISIONS.md D054.
- **D053 — several routes on one clip, the orange inside its green, route areas from a FIT (2026-11-09, branch
  `feat/route-overlays-fit`; approved by the owner 2026-11-09):** the defects of the owner's manual check on
  `D:\Времянка для монтажа` reproduced on a copy and fixed — a second route went into the first (one markup per clip in the
  model), no lilac on clip 1 (a split left the status moment far past the plate), the orange outside the green on clip 2
  (D048 §4.2 bounded it by the clip), the green's edge covered by the orange. `project.json` v15 (`routes`,
  `anchorRouteId`, `fitClimb`, `linkedRouteId`); a no-FIT green of 35 s; a FIT import makes a green per climb
  (`T − 7 s` … end + 5 s). Re-run on a copy of the project: a second route on clip 1 independent, Top on clip 1 gives a
  lilac, clip 2's orange kept inside its green, the green's edge pressed and dragged back, saved v15 and reopened with both
  routes. The preview drew only the first route — found by the new end-to-end test, fixed. Record: DECISIONS.md D053.
- **Phases 33 / 34 — acceptance evidence (2026-11-08, tests and docs only, branch `test/phase-33-34-acceptance-evidence`):**
  every D048 §5 criterion mapped to its evidence in `docs/PHASE33_34_ACCEPTANCE_EVIDENCE.md`; new tests —
  `ExportRouteTimingEndToEndTests` (4: Duration mode Preview = export, three orders, after layout + 0.5× + head trim +
  strip edit), `OverlayStripSpeedRateTests` (21: strip limits at 0.5× / 1× / 2×, 25 / 29.97 / 23.976 fps),
  `RouteTimingAcceptanceTests` (15: §3.4 for every listed `A`; §3.5 make room, extension, slip, copy + paste, split at `S`,
  several templates, a slower speed refused, «Анимировать» off vs Delete). No defect found. Older build vs v10 checked
  once (v9 build refuses; with a new enum value it says «damaged», not «newer» — a note, not changed). Variant B (the owner's
  decisions of 2026-11-08): a cursor per handle and the segment tooltips of §4.1 added (`TemplateHoverAt`, chosen by the
  press's own `TemplatePressAt`; +3 UI tests; tooltips checked in the running Debug app); a press on the green body kept
  as is; the v10 message recorded as FU-PF.1; gates after it: Release `-warnaserror` 0 / 0, full
  heavy suite 5452 / 0 / 0. **Not accepted**: the owner's check on real
  footage and decision remain. Gates: Release `--no-incremental -warnaserror` 0 / 0; full suite with
  `AIVE_HEAVY_TESTS=1` 5449 / 0 / 0.
- **Roadmap audit after R2 → E (2026-11-08, docs only, branch `docs/roadmap-audit-2026-11-08`):**
  `docs/ROADMAP_AUDIT_2026-11-08.md` — the remaining work, human occlusion (stays deferred), Motion Tracking Camera (stays
  Future / Backlog; a research R4 proposed), the recommended order. Stale PR #42 / PR #35 state lines corrected.
- **The product owner's priorities (2026-11-08, on that audit):** 1) Step 35.6 — the next implementation priority
  (*done and accepted 2026-11-09*; then not started; its scope and acceptance criteria come in a separate task); 2) Phase 30 / S1 — the next major milestone,
  incl. the clean-environment validation and the remaining release requirements; 3) H — after S1; 4) R4 (Motion
  Tracking Camera research) — deferred until 1–3 are done. Human occlusion stays deferred (no phase, no implementation).
  Motion Tracking Camera stays Future / Backlog, Object Tracking and Virtual Camera kept apart. R2 → E technically
  accepted; its manual plan outstanding, not blocking. Phases 33 / 34: not accepted — what remains:
  `docs/ROADMAP_AUDIT_2026-11-08.md` §8.
- **Motion Tracking Camera recorded (2026-11-08, docs only, branch `docs/motion-tracking-camera-concept` from `main`
  `2a8a2f9`):** the product owner's concept of an automatic virtual camera following a chosen object registered as
  Future / Backlog — `docs/MOTION_TRACKING_CAMERA.md` (concept, the fit with transform / crop / `PlaybackSnapshot` /
  `CompositionDrawPlan` / export pipe / R2 → E camera motion, open research questions), pointers in `ROADMAP.md`
  ("Follow-ups and backlog") and `docs/DEVELOPMENT_PLAN.md` ("Future ideas"). No phase, no code, no algorithm chosen.
- **R2 → E completion (2026-11-08, branch `feat/r2e-tracking-completion` from `main` `fb5b8de`; DECISIONS.md D052):**
  the owner's decisions K1 DEFERRED, K2 WARN, K3 PERSIST, D4 INCLUDE; E-1…E-7 implemented (adaptive density, reliability
  by coverage and speed, the states / Preview notice / export warnings, pixel parity end to end, the track cache,
  `project.json` v14 "Follow the camera"); a defect fixed (a window starting before the marking frame failed the analysis);
  a performance defect of the first E-1 fixed (a long lost stretch analysed frame by frame: 969 s → 169 s on the hand-held
  clip). Real data (17 clips, 34 windows every frame + whole clips, independent SIFT check): no shown frame > 3 px
  (max 3.00; before 1813 px, 67 frames > 3 px). Gates: Release / Debug `--no-incremental -warnaserror` 0 / 0; full suite
  with `AIVE_HEAVY_TESTS=1` 5409 / 0 / 0. **The accuracy bound (E-4) approved by the owner on 2026-11-08: 3 px at 1920** — made final in code
  (`CameraMotionReliability.ErrorBound1920`, `AnalysisVersion` 4); merged into `main` on 2026-11-08 (PR #42, `2a8a2f9`) and **technically accepted by the product owner on 2026-11-08**; the manual plan `docs/R2E_MANUAL_TEST_PLAN.md` stays outstanding — to be run during practical application testing, not blocking the next phase.
- **Phase 37:** Steps 37.1–37.6 implemented (`90950cc`); Step 37.7 in part — Release / Debug 0 / 0, heavy 5229 / 0 / 0,
  three `--blame-hang` runs (one non-recurring UI.Tests hang outside Phase 37's code, the known flaky tests), CI green;
  D051 A1–A15 checked automatically on 2026-11-04 (`docs/PHASE37_MANUAL_TEST_PLAN.md`, «Automated acceptance»): all PASS, A10 measured (A1 / A13 on the real 27.09 session); merged with PR #38 (`4717fca`); **accepted by the product
  owner on 2026-11-04** on that evidence (no manual scenario remained; the plan rows A1–G7 not run by hand).
- **Phase 31:** A / B / E automated on 2026-11-04 (`docs/PHASE31_MANUAL_TEST_PLAN.md`, «Automated acceptance of A, B and E»): three D047 §2 defects (B1–B3) fixed (real SAM 2.1 model on the E1 4K clip, local); merged with PR #38 (`4717fca`).
  **The product owner by hand on 2026-11-04** (`docs/PHASE31_REMAINING_CHECKS.md`): the look of A2, C4, D1a, D4, D5 PASS.
  D3 and C5 **DEFERRED** by the owner's decision of 2026-11-04 (not PASS, not blockers) — **Phase 31 accepted by the product owner on 2026-11-04 with two deferred checks (D3 — 500 holds, impractical by hand; C5 — 1080p, the owner works on 4K)**.
- **Phase 35:** 35.0–35.2 done (35.2 accepted); 35.3 in part; **35.3d run 2026-11-02 — B6 not met** (0 of 13 climbs
  within `τ`, drift −22.4 s; an experimental result, not a confirmation of the method — `docs/PHASE_COROS.md` §12);
  **35.3e not implemented, awaiting the product owner's decision**, not in the near plan; 35.4 implemented, its rows
  C1–C14 automated on 2026-11-04 — all PASS, C5's real COROS re-export left to the owner (`docs/PHASE_COROS.md` §14);
  **35.5 implemented and accepted** (below); 35.6 *(2026-11-09: done and accepted — the state at the top)*.
- **Step 35.5 — the heart-rate overlay (2026-11-03, branch `feat/phase-35-5-heart-rate` from `e2a1617`):** the template
  kind «Пульс» (look, corner, heart's colour), the BPM of the picture right below it through the one mapping and the
  readout's rule, nothing drawn without a value, Preview = export, the export warning `HeartRateUnavailable`,
  `project.json` v13 — `docs/PHASE_COROS.md` §13. Gates (2026-11-03): Release / Debug `--no-incremental -warnaserror`
  0 / 0; the full suite with `AIVE_HEAVY_TESTS=1` 5 333 passed, 0 failed, 0 skipped; CI green on PR #35. **Manual
  acceptance by the product owner, 2026-11-03, on `593b6a2`: PASS** — О1–О15 of `docs/PHASE35_5_MANUAL_ACCEPTANCE.md`, no
  blocking defect (Д1–Д7 not run). The owner's note for the future: FU-35.5.1 (`ROADMAP.md`). Merged with PR #35 as `5c5cb7f`.
- **Next (product owner, 2026-11-03; DECISIONS.md D050): Step 35.5 — the heart-rate overlay** (done and accepted above,
  merged with PR #35), then 35.6; not combined with an export of time codes; the time-code export (Phase 36's YouTube chapters) stays a separate item until its original intent and
  relations are clarified; 35.3e is not replaced by recognising attempts from the climber's movement in the video.
- **Documentation synchronised after PR #33** (branch `docs/sync-after-phase-37`): D051, `docs/PHASE37.md` and
  `docs/PHASE37_MANUAL_TEST_PLAN.md` brought into `main` from `docs/phase-37` (`20326dc`), the numbering of
  `docs/phase-numbering` integrated, the state lines of `ROADMAP.md`, `docs/DEVELOPMENT_PLAN.md`, `docs/README.md`,
  `ARCHITECTURE.md`, `DECISIONS.md` (D049–D051) and `docs/PHASE_COROS.md` brought to the merged code.
- **Open, not phases:** the S1 release preparation (Phase 30: FFmpeg distribution — branch `build/ffmpeg-minimal`, not
  merged —, the licence notices, a clean environment, C4, the owner's sign-off); the manual checks of Phases 31 and 37 and
  of Step 35.4; the known flaky tests `WasapiAudioOutputDeviceTests` and `TrainingLifecycleTests.Other_bytes…` under the
  full parallel run.

**The dated paragraphs below are history.** Where they call D048 proposed, the hold tracking in progress, or Phase 35 not
merged, the state above prevails.

**Phase 30 — Stabilisation of the current base (D042 Phase G; technical closeout).** Branch
`feat/phase-30-stabilization` from `origin/main` `e28a9d3` (the merge of PR #30), local tip `ad5a514`; DECISIONS.md D046
— **approved by the product owner on 2026-10-22**. **Technically completed by the product owner's decision of 2026-10-24**:
local verification passed — Release/Debug builds 0/0, full suite 4536 passed / 2 skipped, heavy suite 4538 passed / 0
skipped, three `--blame-hang` runs clean, `git diff --check` clean, v9 byte-for-byte round-trip covered by `Project.Tests`,
portable folder rebuilt to 119 MiB / 349 files, available Step 30.2 rows re-run. The main path (B1–B9) was run on 2026-10-23 and checked by
the owner on 2026-10-24; performance targets C1–C6 were agreed on 2026-10-24. **The full acceptance of S1 is not declared**:
FFmpeg distribution, licence notices review, a clean-environment check without the current machine's limitations, the C4
live-preview observation and the product owner's final sign-off remain open (CI, listed here before, is green since Phase 30 reached `main` with PR #31, 2026-10-26) and are deferred to a separate
release-preparation task. Historical details: `docs/DEVELOPMENT_PLAN.md` "Phase 30 — Stabilisation and the portable build
S1: steps"; `docs/PHASE30_MANUAL_TEST_PLAN.md`; `docs/PHASE30_MANUAL_TEST_INVENTORY.md`; DECISIONS.md D046 §13.

**Phase 31 — Automatic hold proposals (D047 approved 2026-10-25; technically complete 2026-10-26).** D047 approved by
the product owner on 2026-10-25 with three clarifications: ≤8 s on a 4K frame is the acceptance performance criterion,
≤5 s is desired but not a blocker; refinement runs automatically after Accept and reports failure instead of creating an
incorrect Hold; proposal pass resolution is the internal default 1920×1080 with no 720p/1080p user setting. Steps 31.1–31.7
are complete: Core proposal types and pipeline, decoder integration, full-resolution refinement, proposal review UI,
integration with the manual D034 flow, manual test plan / performance optimization, and final verification / closeout.
The default grid is 15×15 (faster and higher recall than 16×16 on the E1 set); the ≤8 s criterion is met for both 4K and
1080p on the development machine. Full user acceptance is pending the interactive A/B/E checks that require the product
owner's own footage and manual UI actions. See the `### Phase 31` section below.

**(History, 2026-10-27; D048 approved 2026-10-28 and merged in PR #32.) Next — proposed, not approved (2026-10-27): DECISIONS.md D048** — route selection at `T`, the intro / final timing, the
overlay strip and `project.json` v10, in three stages (proposed Phases 32–34). The target scenario moved into the
repository: `docs/TARGET_WORKFLOW.md`. Branch `docs/d048-route-timing` from `main` `024f3fb`, not committed. Implemented on the
owner's instructions while still Proposed: stage 2 (timing, anchors, v10), stage 1 (route selection at `T`; real-clip
acceptance pending the owner), stage 3 implemented (the strip's edits, dragging, §3.9 Delete, the thin lane, snap). See the
`### D048` sections below.

**Hold tracking — camera motion compensation (R2 → E; no phase number assigned; history — merged in PR #31, accepted for continued development, not complete).** Branch
`feat/hold-tracking` from `8e2ebc6` (Phase 31 closeout), worktree `C:\AiVideoEditor-tracking`. Scope by the product
owner's decisions after the R2 research (`docs/PHASE_HOLD_TRACKING.md`, R-6 / R-7): the contours stay on the wall while
the camera moves, over the whole window they are shown in; similarity first, the homography only where the similarity is
not accurate enough; an unreliable frame never shows a contour off its hold; occlusion, route-colour detection and the
format change are out. See the `### Hold tracking` section below.

No commit, push, pull request or merge without the product owner's command.

Phases 27 (D043), 28 (D044) and 29 (D045) are merged: PR #28 as `36a1a58`, PR #29 as `4f0e66a` (2026-10-21), PR #30 as
`e28a9d3` (2026-10-22; parents `4f0e66a` and `8e518a3`, the tree equal to `8e518a3`'s — checked 2026-10-22; CI green on
the pull request).

### Phase 30 — Stabilisation and the portable build S1 (technical closeout complete; full S1 acceptance not declared)

- 2026-10-22 — after the merge of PR #30: `origin/main` verified (`e28a9d3`; its tree equal to the branch tip `8e518a3`;
  the check «Build and test (Windows)» green); the documents and the code studied for Phase G (the portable build does not
  exist: no publish profile or script, the app framework-dependent; FFmpeg found through `appsettings.json` or `PATH`, a
  relative configured path checked against the current directory; `onnxruntime.dll` shipped, `DirectML.dll` from Windows;
  user data in `%LOCALAPPDATA%\AiVideoEditor`; the system fonts of the templates; two known flakes; .NET 8 support ends
  2026-11-10); a plan proposed. **The product owner approved it** as Phase 30 / D046 with refinements: FFmpeg in the
  delivery only after a check of the chosen distribution's licence, composition and obligations (not integrated before);
  the licence notices mandatory (S1 for personal use on other machines and possibly for other users); performance measured
  first, targets agreed afterwards; HDR / PQ and R10 not blocking S1; Windows Sandbox or a clean VM if available, a
  partial check documented with its limits; .NET 8 kept; blocker / major defects of the main path fixed, minor / UX ones
  brought to the product owner; tracking, contour smoothing, camera motion compensation, occlusion, COROS / FIT, the
  automatic rough cut, WASTED and the other deferred functions out.
- 2026-10-22 — Step 30.0 (documentation only): the branch `feat/phase-30-stabilization` from `e28a9d3` (no upstream set);
  D046; the Phase 30 steps and the G section in DEVELOPMENT_PLAN; the manual plan's skeleton
  `docs/PHASE30_MANUAL_TEST_PLAN.md` (A — the portable build in a clean environment, B — the main path, C — performance,
  D — the open manual checks, E — defects); `docs/README.md`; the outdated statuses aligned with the merges — Phases 27–29
  in DEVELOPMENT_PLAN, ROADMAP, this file, README and D045; this file's "Last known state" and "Completed". No code,
  tests or build scripts changed; no commit. Local `main`, the worktrees and `.claude/` untouched. **Accepted by the
  product owner on 2026-10-22.**
- 2026-10-22 — Step 30.1 (the portable build; FFmpeg not integrated):
  - The tools' paths: `ExecutableLocator.ResolveConfiguredPath` — a relative `Ffmpeg:FfmpegPath` / `FfprobePath`
    against `AppContext.BaseDirectory` instead of the current directory; the order (configured file, then `PATH`) and
    the caching unchanged; `FfmpegOptions` docs. Tests: `ExecutableLocatorTests` +9 (relative under an app folder with
    spaces and Cyrillic; a file present only under the current directory not used; absolute kept; missing → `PATH`;
    `ResolveConfiguredPath` ×4; the production constructor uses the application folder).
  - `global.json` (SDK 8.0.424, latest patch); `tools/portable/Publish-Portable.ps1` (self-contained `win-x64` folder, no
    single-file / trimming / ReadyToRun, no PDBs, version `0.30.0+<commit>`, the notices generated from the deps file and
    the restored packages, `README.txt`, `docs\AI_MODEL.md`, `BUILD-INFO.txt`, `-Zip`); `tools/portable/files/` (the
    Russian user instruction, the notices' header — "not reviewed"); `artifacts/` in `.gitignore` (the first location,
    `tools/publish/`, is ignored by the `publish/` rule). README and ARCHITECTURE updated.
  - The build from a fresh clone of `e28a9d3` with the step's changes copied in: 349 files, 124 818 036 bytes (119.0 MiB),
    zip 51.1 MiB, .NET 8.0.30; 57 components in the notices (18 without a licence file in their package). With gyan.dev
    9.0.1 essentials' `ffmpeg.exe` + `ffprobe.exe`: +205 508 608 bytes (≈ 315 MiB in all). Smoke start only (not the
    clean-environment check of 30.2): started from `C:\Windows` as the current directory, the window «Новый проект — AI
    Video Editor» after 12 s, closed with exit code 0.
  - The FFmpeg audit (D046 §13): gyan.dev 9.0.1 essentials — static GPLv3, about 40 external libraries incl. `libx264`;
    gyan.dev publishes FFmpeg's commit only, no library sources or build scripts. Recommendation and questions in the
    step's report; nothing downloaded or integrated.
  - Gates: Release and Debug `dotnet build AiVideoEditor.sln --no-incremental -warnaserror` 0 / 0 (20 projects); the full
    suite with `--blame-hang --blame-hang-timeout 10m` 4536 / 2 / 0 (Core 1289, Timeline 973, UI 884, Project 538,
    Video 363, Rendering 178, ExportEndToEnd 165 + 2, Export 122, Vision 24), no hang; `git diff --check` clean, the new
    files without trailing whitespace. Not run: the heavy scenes, three `--blame-hang` repeats (the closeout's gates). No
    commit.
- 2026-10-22 — Step 30.1, the audit continued (the product owner's request; documentation only, no code, tests or CI
  changed, nothing downloaded into the build): BtbN FFmpeg-Builds identified — the month-end release
  `autobuild-2026-09-30-13-08`, scripts commit `6c9aec5`, `ffmpeg-n9.0.2-17-g2a571b6068-win64-gpl-9.0.zip` (194 034 585
  bytes, SHA-256 `a0e45723…d278`); its 107 applicable build stages read as text (≈ 95 pinned source repositories,
  `libx264`, zimg, GPLv3); the corresponding-source gaps (expiring source caches, unpinned images / Rust) and the legal
  points (libdvdcss, openh264, LCEVCdec) recorded in D046 §13. The 57 notices' components inventoried from the packages:
  18 without licence files, their authoritative copies located; Inter is SIL OFL 1.1 (its name table), not MIT. The
  binary not downloaded (185 MiB, awaiting the product owner); the review not complete. Scratch work (scripts, the
  parsed stage list, the inventory JSON) in the session's scratchpad, not in the repository.
- 2026-10-22 — Step 30.1, the BtbN binary checked (the product owner's command; nothing integrated, no code, tests or CI
  changed): the archive downloaded into the scratchpad, SHA-256 `a0e45723…d278` matching; version, configuration,
  `libx264` (the same commit `0480cb0` as gyan.dev 9.0.1 — the same H.264 stream without the SEI on a test clip), `zscale`,
  `lut3d` and the decoders / muxers the app uses present; libdvdcss, openh264 and LCEVCdec linked in; rustc `48a229ceae`.
  With it first on `PATH` for the test process only: Video.Tests 363 / 0 / 0, ExportEndToEnd.Tests 165 / 2 / 0 (the
  opt-in 4K scenes), no hang. `ffmpeg.exe` + `ffprobe.exe` 314.8 MiB (gyan.dev 196.0). Details: D046 §13.
- 2026-10-22 — Step 30.1, a minimal own FFmpeg build studied (the product owner's direction; nothing built,
  downloaded or integrated, no code, tests or CI changed): the application's real use read from `src/Video` (`libx264`,
  `aac`, `zscale`, `lut3d`, the audio / video filter chains, `-autorotate`, `-hwaccel auto`, ffprobe JSON; not `fps`,
  `setpts`, `rubberband`, `s16le`); the tests need more for their fixtures (`libx265`, `libmp3lame`, `lavfi`, …); a
  configuration proposed — FFmpeg `n9.0.2` (`946fcce07b`), `libx264` `0480cb05fa` (as gyan.dev / BtbN), zimg `67e0603271`,
  zlib `v1.3.2`, `--disable-everything` with a whitelist, GPLv2+; a reproducible build on a GitHub Linux runner with a
  digest-pinned Debian image and snapshot packages; the source bundle checked by an offline rebuild; the verification plan.
  Open: the codecs of WebM / MKV / AVI beyond the phone footage (a product decision), patents, the editor's licence.
  Estimate 3–5 days. Details: D046 §13.
- 2026-10-22 — Step 30.1, the minimal build's formats (the product owner's target set; study only): every target
  decoder / demuxer is internal to FFmpeg `n9.0.2` (from `allcodecs.c` / `allformats.c`) except software AV1 — the native
  `av1` decoder is hardware-only (`ENOSYS` without a hwaccel; tried with gyan.dev 9.0.1: software fails, `d3d11va` works);
  HEVC needs no `libx265` (an encoder); external libraries: `libx264`, zimg, zlib and, proposed, `libdav1d` 1.5.4
  (BSD-2-Clause, ≈ 1.8 MB per executable). ALAC and DivX 3 left to the product owner. Estimated size ≈ 30–45 MiB for
  `ffmpeg.exe` + `ffprobe.exe`. The table and the patent points: D046 §13. Nothing built or integrated; no code, tests or
  CI changed.
- 2026-10-22 — the product owner's decisions for the minimal build recorded in D046 §13 (documentation only): `libdav1d`
  1.5.4 (`54706fc6bc`, BSD-2-Clause, its `COPYING` in the notices, Meson / Ninja pinned in the build image) for software
  AV1; the native `av1` decoder and `d3d11va` / `dxva2` kept; ALAC in; DivX 3 / `msmpeg4*` out. Found: dav1d is registered
  before the native decoder, so the application's current command lines always decode AV1 in software (the hardware AV1
  decoder only by name — a code change, not decided). The AV1 checks for the build listed in D046 §13. Nothing built or
  integrated; no code, tests, CI or the pinned gyan.dev build changed; no commit.
- 2026-10-22 — the minimal FFmpeg's build recipe and CI job prepared (the product owner's permission; **not run** —
  CI needs a push, which this stage doesn't allow; no Docker / WSL here): `tools/ffmpeg-minimal/` (`sources.lock`,
  `components.txt`, `Dockerfile` with the digest-pinned Debian image and snapshot packages, `fetch-sources.sh`,
  `build.sh`, `make-manifest.py`, `Test-MinimalFfmpeg.ps1`, README, `.gitattributes`) and
  `.github/workflows/ffmpeg-minimal.yml` (separate from `ci.yml`). Pinned and checked: the FFmpeg tarball's SHA-256 and
  GPG signature, dav1d's and zlib's SHA-256, the commits, the image digest, the Debian package versions (from the
  snapshot's index), every component name and configure option against FFmpeg 9.0.2's own sources. Checked here:
  `bash -n`, the PowerShell parser, YAML, the manifest generator on sample inputs, the check script against gyan.dev 9.0.1
  and BtbN 9.0.2 (its bugs fixed: the LUT path's escaping, the hwaccel names, the lists' legends). Found: 9.0.2 decodes
  every fixture, the HDR graph and the export's H.264 identically to 9.0.1, but its AAC encoder's output differs. Details:
  D046 §13. No code, tests, `ci.yml` or the pinned gyan.dev build changed; nothing integrated; no commit.
- 2026-10-22 — the minimal FFmpeg built in CI (the product owner's permission): the branch `build/ffmpeg-minimal` from
  `origin/main` `e28a9d3` with only the recipe and its workflow, pushed (no PR, no merge); three recipe fixes in those
  files (`89094c2` snapshot over HTTP, `b9f6b4b` bundle verification, `9a3afd6` `config_components.h`), mirrored in this
  working tree. Run `39738528058` green: two offline builds byte-identical; `ffmpeg.exe` 16.6 MiB (`9f51787f…3610`),
  `ffprobe.exe` 16.4 MiB (`2a1bf15f…5ab3`); the Windows check passes — decodes, HDR and the export's H.264 identical to
  9.0.1, AV1 through libdav1d; DIFFs: the export's AAC stream (9.0.2's encoder) and the raw ADTS decode (≤ 5.8e-11 on 6
  samples); native AV1 SKIP (no GPU). Sources tar 126 MiB. Details: D046 §13. The temporary worktree removed; the
  Phase 30 changes still uncommitted.
- 2026-10-22 — the CI result accepted by the product owner as the recipe's confirmation (integration not started):
  `build/ffmpeg-minimal` at `9a3afd6ef681309045ff9928dbbba39088871d10`, run `39738528058`; recorded in D046 §13 with the
  limits (hardware AV1 not checked on CI; no independent rebuild of the sources tar on another machine; the suites not
  run on the minimal binary), the AAC / ADTS differences from 9.0.1, the artifacts' expiry (2026-11-21 07:19 UTC) and the
  open licence items. Durable storage options and the licence / notices checklist prepared for the product owner's
  decision; nothing published. Nothing from `build/ffmpeg-minimal` merged into this branch (its recipe files exist here
  as uncommitted copies, identical to the branch's).
- 2026-10-22 — the product owner chose a GitHub Release in this repository (option A) for the minimal FFmpeg; drafts
  prepared for review, nothing tagged, released or uploaded: `docs/drafts/ffmpeg-minimal-9.0.2-1/` — `RELEASE-PLAN.md`
  (tag `ffmpeg-minimal-9.0.2-1` on `9a3afd6`, not "Latest", eight assets with sizes and SHA-256, the release notes, the
  independent rebuild plan, the open points), `THIRD-PARTY-NOTICES.txt` (assembled verbatim from the build's licence
  files: GPLv2, LGPLv2.1, x264, WTFPL, zlib, dav1d, plus the mingw-w64 runtime notices and the GCC runtime exception),
  `SOURCE-OFFER.txt` (marked as a draft before legal review). Found: the mingw-w64 runtime's licence asks for its notices
  with binary distributions and the CI zip lacks them; the binaries import only Windows system libraries, link
  libstdc++ statically, no winpthreads.
- 2026-10-22 — the product owner's decision: the mingw-w64 notices go into the zip. Recipe changed in this working
  copy only (not on `build/ffmpeg-minimal`, not run in CI): `build.sh` reads
  `COPYING.MinGW-w64-runtime.txt` from the pinned `mingw-w64_12.0.0.orig.tar.bz2` and GCC's `COPYING.RUNTIME` +
  `COPYING3` from `gcc-14_14.2.0.orig.tar.gz` into `licenses/`, then the new `make-notices.py` writes
  `THIRD-PARTY-NOTICES.txt` from the zip's real content; the workflow packs it, uploads it and checks on Windows that
  every licence file is present and reproduced and that the notices name both binaries' SHA-256. Checked locally on run
  `39738528058`'s output: the repack gives 18 files, the binaries' SHA-256 unchanged, the package check passes and fails
  on a removed or altered licence text. The build inputs don't change, so a CI run must reproduce the same binaries;
  the release's zip and its hashes come from that run (needs a push). `RELEASE-PLAN.md` and the draft notices updated.
- 2026-10-22 — minimal FFmpeg, state at the end of the day: `build/ffmpeg-minimal` at `fb3a252` (the AOMedia patent
  licence, the IJG statement and the programs' copyright lines in the notices), CI run `39770305364` green, the binaries
  unchanged. The drafts in `docs/drafts/ffmpeg-minimal-9.0.2-1/` reconciled with that run (the draft notices are now
  its file, `bbc60d29…`); `SOURCE-OFFER.txt` stays a draft with the legal fields, delivery, charge and start of the
  obligation as placeholders. Prepared in a separate worktree of `build/ffmpeg-minimal`, not committed: the
  OS-independent order of the notices' lists (`make-notices.py`) with a check of the list in `Test-PackageNotices.ps1`,
  and the workflow of the independent rebuild from the sources tar (not run). The recipe files in this working copy are
  an older uncommitted state, not the branch's; nothing of the branch is merged here.
- 2026-10-22 — documentation only: the product owner's concept of hold tracking and occlusion (only the covered segments
  of a contour hidden; internal masks never shown or exported; the Preview and the export alike) recorded under R2 → E
  in `docs/DEVELOPMENT_PLAN.md`, with pointers in `ROADMAP.md` and `ARCHITECTURE.md`. Not part of Phase 30 (D046 §9); no
  decision, code, dependency or format change; the approach is chosen at the R2 research after the stabilisation. A
  user-set processing interval of "about 5 s" was not found in the code or the decisions — to be clarified.
- 2026-10-22 — minimal FFmpeg, with the product owner's permission: pushed to `build/ffmpeg-minimal` `c31a816` (the
  OS-independent order of the notices' lists, its check, the independent rebuild workflow) and `0976bb4` (the workflow
  had used `runner.temp` in a job's `env`, which GitHub rejects). Run `39784008934` (`c31a816`) green: the same binaries
  and notices (`bbc60d29…`). **Independent rebuild done** — run `39784758393`: from the sources tar of run
  `39770305364` (no other artifact of that run), on a clean `ubuntu-22.04` runner, the image rebuilt with
  `--no-cache --pull` from the pinned base image and snapshot (the same 215 toolchain packages), `build.sh` without
  network — both binaries bit for bit equal to the published SHA-256. Found: the sources tar is not byte-reproducible
  (the zimg git bundle differs between runs for the same commit), so the release keeps run `39770305364`'s tar.
  Checked locally: the two zimg bundles hold the same objects and the same sources; only the pack's deltas differ
  (most likely reused from the server's clone pack); a re-bundle with `git repack -a -d -F` makes them identical — a
  possible `fetch-sources.sh` change, not applied. Drafts updated; nothing tagged, released or merged; Phase 30 not
  committed.
- 2026-10-22 — minimal FFmpeg: the product owner keeps `fetch-sources.sh` as it is (the zimg bundles differ only in Git
  packing; the upstream server as the cause not confirmed). Step 7 of the release plan's §3 done locally with a stand-in
  for `dpkg-source -x` (dpkg is not available on this machine; nothing installed): the three Debian source packages of
  the rebuilt tar match their `.dsc` checksums and unpack completely (mingw-w64: the 7 quilt patches apply; gcc-14:
  no quilt series, its inner upstream tarballs read to the end); no unsafe path, link or case collision. Not checked:
  the `.dsc` and upstream signatures (no Debian keyring here). Recipe and binaries unchanged; nothing committed.
- 2026-10-23 — Step 30.3 (the main path in the portable build; documentation only, no product code):
  - **The run of part B** (local, Claude) in the portable build `0.30.0+cf718bc7dd.dirty` (built 2026-10-22 from `cf718bc`
    with the then uncommitted changes; `artifacts/portable/AiVideoEditor-0.30.0-win-x64`) with gyan.dev FFmpeg 9.0.1 from
    its `ffmpeg\` folder (not on `PATH`), the product owner's clips of 2026-09-27 and an MP3 of the same folder, at 1440 × 900
    and 1024 × 640 (two projects). Driven through UI Automation and messages posted to the window (no real cursor or
    keyboard); checked on window captures and on the exported files. **B1–B5, B7 and B8 PASS at both sizes**; **B6
    BLOCKED** for «the mix by ear» and **B9 BLOCKED** for «watch it in an external player» (both need a person); the frames
    at the checkpoints equal to the Preview; no blocker and no major defect. What was checked in each row:
    `docs/PHASE30_MANUAL_TEST_PLAN.md` part B.
  - **The defects (D046 §5):** one minor / UX defect **U1** — «+ Текст» on a project with one video track refuses without
    saying to add a track (by design: titles go on the topmost video track) — **open, the product owner's decision**; none
    is fixed without it (D046 §5). The former D1 (the window seemingly kept the 125 % layout on a 100 % monitor, the input
    1.25 × off) is **withdrawn** — an artefact of the test driver (`pwsh.exe` is system aware, its switch to PerMonitorV2
    returned `False`, so Windows scaled what it saw), not a defect of the application; rechecked with a per-monitor-aware
    driver (a bare Avalonia window and the portable build): moves 125 % ↔ 100 %, resizing and clicks correct. **NOT RUN**
    (a person's check): dragging the window between the monitors with the real mouse.
  - **The documentation synchronised with the run:** `docs/DEVELOPMENT_PLAN.md` (the phase list, the "Planned phases" note,
    the dependencies as they happened, and the steps 30.2–30.7 — 30.3 run partly, 30.2 / 30.5 / 30.7 not started, the open
    questions named), this file, `DECISIONS.md` (D046 §13's note and its status), `ROADMAP.md`,
    `docs/PHASE30_MANUAL_TEST_PLAN.md` (part D filled with the inventory's rows) and
    `docs/PHASE30_MANUAL_TEST_INVENTORY.md` (§1's own-rows line, §3 and §4 — the rows B1–B9 are no longer "not run"). No
    code, tests, configuration or `project.json` changed; no commit, push, pull request or merge.
  - **Open for the product owner** (not decided here): U1 (fix or keep as a documented minor / UX defect); the FFmpeg
    distribution and its inclusion in the delivery (D046 §2, §13); the agreement on a partial clean-environment check of
    30.2 (D046 §4); the performance targets of 30.5 (D046 §6 — the measurement comes first).
- 2026-10-24 — Step 30.3, the owner's manual checks (documentation only, no product code):
  - **The owner ran the three checks that needed a person**, on the artefacts of the run of 2026-10-23 — the same portable
    build and the same two exported files, no new export: **B6 PASS** (the mix by ear — both exports listened to: the music
    and the gym's own sound are correct, the fade-out is normal, no critical clicks, level jumps or desynchronisation
    noticed); **B9 PASS** (both exports in an external player — the captions, the hold outlines, the transitions, the
    templates and the framing look correct, no critical playback problems noticed); the dragging of the window between the
    monitors with the real mouse at 125 % ↔ 100 %, the interface's interaction and the clicks: **PASS** (no problems found,
    the interface's elements work correctly). The observations are the owner's, by ear and by eye; no new measurements were
    made and no file was produced.
  - **B1–B9 PASS** — the main path of Step 30.3 is checked completely. The local run of 2026-10-23 and the owner's checks of
    2026-10-24 are kept apart in the manual plan (parts B and E) and in the inventory (§3).
  - **Two questions left open (neither blocks the main path):** **M1** — the music of the projects is the owner's MP3
    `SawanoHiroyukinZkRei_-_TO_BE_HERO_X_-_Opening_FULL_INERTIA_79350751.mp3`, transferred on Claude's request; measured as
    MP3, 44 100 Hz, stereo, 199.6 s — the parameters M1 requires of `docs/PHASE29_MANUAL_TEST_PLAN.md` part B; the optional
    M4A / AAC counterpart is not provided, and Phase 29's rows that waited for M1 keep their recorded results (that plan is
    not rewritten here). **B1's «3 / 4 files imported and analysed»** — the final project holds all four assets (confirmed by
    the owner and by `project.json`), but which file was not imported at that step is not established by the existing
    evidence (the driver's log holds only timestamps); the ambiguity stays open, and it is not a defect.
  - **The documentation synchronised:** `docs/PHASE30_MANUAL_TEST_PLAN.md` (part B's rows B6 and B9, the note of the owner's
    run, part D's rows O2, O10, O15, O17 and O19, part E's NOT RUN check), `docs/PHASE30_MANUAL_TEST_INVENTORY.md` (§1's
    own-rows line, §2's O2, O10, O15 and O17, §3 and §4), `docs/DEVELOPMENT_PLAN.md` (the phase list, the "Planned phases"
    note, the steps 30.2, 30.3 and 30.6), this file, `DECISIONS.md` (D046 §13 and its status) and `ROADMAP.md`. No code,
    tests, configuration or `project.json` changed; no commit, push, pull request or merge.
  - **Open for the product owner** (not decided here): U1 (fix or keep as a documented minor / UX defect); the FFmpeg
    distribution and its inclusion in the delivery (D046 §2, §13); the agreement on a partial clean-environment check of
    30.2 (D046 §4); the performance targets of 30.5 (D046 §6 — the measurement comes first).
- 2026-10-24 — Step 30.4, the defect part (the product owner's decision; documentation only, no product code):
  - **The product owner's decision on U1: not fixed.** U1 — «+ Текст» on a project with one video track refuses without
    saying to add a track (a minor / UX defect) — is **not fixed in Step 30.4** and stays documented as it is. The reason is
    **the product owner's decision**, **not** a confirmation that the defect is absent (D046 §5: a minor / UX defect is
    fixed only if the product owner approves it). No code, test, configuration or `project.json` change.
  - **No other defect of Step 30.4 waits for a decision:** the defect list of Step 30.3 holds exactly one entry (U1) — no
    blocker and no major defect; the withdrawn observation D1 is not a defect of the application. The flakes half of 30.4
    was done on 2026-10-22 (`b4edb87`, in the tests only); the gates not yet run after that fix (`AIVE_HEAVY_TESTS=1`, the
    three `--blame-hang` runs, CI) belong to Step 30.7 and do not hold Step 30.4.
  - **The documentation synchronised:** `docs/PHASE30_MANUAL_TEST_PLAN.md` (part E's U1 row, part D's row O9),
    `docs/PHASE30_MANUAL_TEST_INVENTORY.md` (§1's own-rows line, §3, §4's item 2), `docs/DEVELOPMENT_PLAN.md` (the phase
    list, the steps 30.3 and 30.4), this file, `DECISIONS.md` (D046 §13 and its status) and `ROADMAP.md`. No code, tests,
    configuration or `project.json` changed; no commit, push, pull request or merge.
  - **Open for the product owner** (not decided here): the **FFmpeg distribution** and its inclusion in the delivery
    (D046 §2, §13); the agreement on a partial clean-environment check of 30.2 (D046 §4).
- 2026-10-24 — Step 30.2, the clean-environment check (a **partial** check on the development machine; documentation only,
  no product code):
  - **The product owner's decisions** (2026-10-24): a full clean environment is not required now — the available scenarios
    are checked on this machine and the absence of a VM / Windows Sandbox is recorded as a **limit** of the check, not a
    blocker; the question of the FFmpeg distribution and its inclusion in the delivery is **deferred** to the preparation of
    the release and to be considered again before the publication — it is **not** settled, no work on it is started and no
    licence requirement or S1 criterion is treated as met.
  - **The check** (local, Claude) in the portable build `0.30.0+cf718bc7dd.dirty`; the evidence in each row:
    `docs/PHASE30_MANUAL_TEST_PLAN.md` part A. **PASS:** A3 (the start by a double click — the main window «Новый проект — AI
    Video Editor», the Russian interface, one top-level window and no error dialog, the log in
    `%LOCALAPPDATA%\AiVideoEditor\logs`); A4 (the start from another current directory, `C:\Windows` — the Russian interface
    and the frame rate from `appsettings.json`, and the log «Using configured ffprobe path: …\AiVideoEditor-0.30.0-win-x64\
    ffmpeg\ffprobe.exe»: the relative paths resolved against the application folder, not the current directory); A5 (a copy in
    `…\Мои программы\Boulder Editor\…` — the start, the import, the project saved to `…\Проект S1` and the export written
    there: a valid 9 s 1920 × 1080 60 fps H.264 + AAC file); A6 (a separate copy **without** the `ffmpeg\` folder and a `PATH`
    without ffmpeg — the app starts, the log «Configured ffprobe path … does not exist; falling back to PATH lookup» and
    «ffprobe could not be located», the existing messages «Не найден FFprobe. Установите FFmpeg (ffprobe должен быть в
    PATH)…» at the import and «Не найден ffmpeg, поэтому видео нельзя закодировать.» at the export, no crash); A8 (the model
    as `docs/AI_MODEL.md` describes it — «Проверка модели зацепок…» → «Загрузка модели зацепок…», no CPU-fallback message,
    the markup mode and a candidate contour «Контур 1 из 2» confirmed with Enter → «Отмечено: 1»); A10 (Bahnschrift, Consolas
    and Segoe UI are installed; the templates were drawn in the portable build on this machine at 30.3 and that run's log has
    no warning and no error, so the export preflight named no missing font).
  - **BLOCKED by the environment:** A7 (the model is installed here and the state cannot be produced without changing the
    machine: the app's data root is `%LOCALAPPDATA%\AiVideoEditor` and `Environment.GetFolderPath(LocalApplicationData)`
    ignores the process's `LOCALAPPDATA` / `USERPROFILE` overrides — checked; the user's model files are not touched) and A9
    (the Visual C++ runtime cannot be removed here; the PE import tables of the shipped binaries were read instead:
    `onnxruntime.dll` imports MSVCP140 / MSVCP140_1 / VCRUNTIME140 / VCRUNTIME140_1 → the runtime **is** required on a
    machine without it — D046 §12's risk; the other native libraries import only the Windows system DLLs).
  - **No defect was found.** The application's own messages appeared in every case; nothing crashed.
  - **The documentation synchronised:** `docs/PHASE30_MANUAL_TEST_PLAN.md` (part A: the environment, its limits and the rows
    A3–A10), `docs/PHASE30_MANUAL_TEST_INVENTORY.md` (§1's own-rows line, §3 and §4), `docs/DEVELOPMENT_PLAN.md` (the phase
    list, the "Planned phases" note, the step 30.2), this file, `DECISIONS.md` (D046 §13 and its status) and `ROADMAP.md`.
    No code, tests, configuration or `project.json` changed; no commit, push, pull request or merge.
  - **Open for the product owner** (not decided here): a full clean environment stays open and is not blocking.
- 2026-10-24 — Step 30.5, the performance measurement (documentation only, no product code; nothing optimised, no behaviour
  changed):
  - **The environment** (local, Claude): the development machine — Windows 11 IoT Enterprise LTSC 26100, AMD Ryzen 7 7800X3D
    (8 cores / 16 threads), 31.2 GiB RAM, GeForce RTX 4070 SUPER; the load during the measurements 0.7 % of the cores (the
    machine was otherwise idle). The portable build `0.30.0+cf718bc7dd.dirty` (`artifacts/portable`, FFmpeg 9.0.1 gyan.dev
    in `ffmpeg\`), the window 1440 × 900 logical on the 100 % monitor (DPI 96), the driver thread per-monitor aware v2.
  - **The profile**: `perf-1440` — the project of Step 30.3 (`project-1440`): 4:31 (271.47 s), 1920 × 1080 @ 60 fps, 4 media
    (three 4K HEVC clips of the session of 2026-09-27 and the MP3), 6 clips on 3 tracks (V1: three video clips with the hold
    markup, V2: a text clip with an appearance and a template clip, A1: the music at 50 %) and the transitions of D044.
  - **The method**: the app is driven by UI Automation and posted mouse / key messages (no real cursor or keyboard); a
    background sampler hashes the picture of a region of the window (PrintWindow) about every **13 ms**, so the moments of
    the redraws are known; the app's own log gives the times of the operations it records. The resolution of the latency
    measurements is therefore ≈ 13 ms.
  - **The results** (the evidence and the full table: `docs/PHASE30_MANUAL_TEST_PLAN.md` part C): **C1** the project opens
    in 0.21 s (the app's log 165–168 ms, the picture settles in 523–534 ms); the first open without the project's cache
    1.44 s (the cache is regenerated in the background ~0.6 s after the open). **C2** the move (a 700 ms drag) is drawn
    live — 14–18 redraws /s, the final position within ≤ 13 ms of the mouse-up; the trim answers in 14–22 ms; the split
    (the key S) is drawn 288–295 ms after the key-up, the undo 245–257 ms. **C3** the whole project plays in 275.2 s of wall
    clock = **98.6 % of the real time**, the Preview draws **58.7 redraws /s** (the project is 60 fps), the first frame
    1.7 s after the start; the app's log has no warning and no error. (The application has **no dropped-frame counter** —
    the known issue «late frames are flagged but not counted» — so the effective playback rate and the redraw rate stand in
    for it.) **C4** a jump by clicking the ruler shows the new frame in 109–121 ms; a continuous scrub by dragging does
    **not** follow live (1 redraw during the ~860 ms gesture) and shows the new frame 309–499 ms after the mouse-up.
    **C5** the export takes **21:21.52** for the 4:31 project = **4.72 × the real time** (quality High CRF 18, preset
    medium, AAC 192 kbps); the file is 232 929 229 bytes — the same size as the export of Step 30.3 (21:00.76 then).
    **C6** during the playback the app's working set is 282–466.5 MiB (mean 299.9) and the ffmpeg processes it starts take
    up to 1313.5 MiB more; during the export the app reaches 1077 MiB and the ffmpeg processes 2705 MiB — **≈ 3.7 GiB**
    together at the peak.
  - **The targets were agreed by the product owner on 2026-10-24** (D046 §6): C1 ≤ 1 s / first open without cache ≤ 2 s;
    C2 move and trim ≤ 50 ms, split ≤ 400 ms; C3 ≥ 95 % of real time and Preview ≥ 55 redraws /s; C4 jump ≤ 200 ms, scrub
    new frame after release ≤ 600 ms; C5 export ≤ 5 × the project length; C6 app ≤ 1.2 GiB, app + ffmpeg ≤ 4.5 GiB. The
    measured values meet all agreed targets. A performance problem becomes a defect of §5 only by this agreement.
  - **Open observation from C4** (not a defect, no fix authorised): during a continuous scrub by dragging the ruler the
    Preview does **not** update live; the new frame appears only after the mouse-up. The owner has not decided whether to
    treat this as a defect or to start optimisation of Preview/Export.
  - **The documentation synchronised:** `docs/PHASE30_MANUAL_TEST_PLAN.md` (part C), `docs/DEVELOPMENT_PLAN.md` (the
    phase list, the "Planned phases" note, the step 30.5), this file, `DECISIONS.md` (D046 §13 and its status),
    `ROADMAP.md` and `docs/PHASE30_MANUAL_TEST_INVENTORY.md`. No code, tests, configuration or `project.json` changed; no
    commit, push, pull request or merge; nothing was optimised.
  - **Open for the product owner** (not decided here): the **C4 live-preview observation**; a full clean environment stays
    open and is not blocking.
- 2026-10-24 — Step 30.7, **technical verification complete** (no code, tests or configuration changed; formal S1
  acceptance **not declared**):
  - **Release build:** `dotnet build AiVideoEditor.sln -c Release --no-incremental -warnaserror` — 0 warnings, 0 errors.
  - **Debug build:** `dotnet build AiVideoEditor.sln -c Debug --no-incremental -warnaserror` — 0 warnings, 0 errors.
  - **Full test suite:** `dotnet test AiVideoEditor.sln -c Release --no-build --blame-hang --blame-hang-timeout 10m` —
    0 failed, 0 hung, 4536 passed, 2 skipped (the opt-in 4K scenes without `AIVE_HEAVY_TESTS=1`).
  - **Heavy tests:** `AIVE_HEAVY_TESTS=1` with the same command — 0 failed, 0 hung, 4538 passed, 0 skipped
    (the 4K scenes ran).
  - **Three `--blame-hang` runs:** the full suite, the heavy suite and one more full suite — all 0 failed/hung.
  - **`git diff --check`:** clean (no whitespace errors).
  - **v9 project byte-for-byte:** covered by the automated `Project.Tests` suite —
    `TemplatePersistenceTests.Every_kind_and_field_survives_a_save_open_save_exactly` and
    `ProjectServiceTests.Open_then_save_round_trips` both PASS.
  - **Portable folder rebuilt:** `tools/portable/Publish-Portable.ps1 -Version 0.30.0 -OutputRoot artifacts/portable` —
    `artifacts/portable/AiVideoEditor-0.30.0-win-x64`, 349 files, 124 817 899 bytes (119 MiB), FFmpeg **not** included,
    AI model **not** included, `appsettings.json` leaves both paths `null`.
  - **Available Step 30.2 rows re-run on the current machine** (the rebuilt portable folder): **A3** PASS (start from the
    folder), **A4** PASS (start from `C:\Windows`), **A5** PASS (folder with spaces and Cyrillic), **A6** PASS (start with
    PATH excluding the winget FFmpeg links — no crash; the existing `ProbeToolUnavailable` message was confirmed in the
    Step 30.2 run and the same code path is unchanged), **A10** PASS (Bahnschrift, Consolas, Segoe UI installed). **A7 and
    A9 remain BLOCKED** by the environment (the model cannot be uninstalled here; the VC++ runtime cannot be removed) — not
    declared PASS. **A8** relies on the still-installed model
    (`%LOCALAPPDATA%\AiVideoEditor\models\sam2.1-large\`) and the previous PASS of 2026-10-24; it was not re-run
    interactively in this verification.
  - **Preview ↔ export parity and D039 localization:** covered by the full suite; Phase 30 changed no rendering or
    localization code.
  - **The documentation synchronised:** `docs/DEVELOPMENT_PLAN.md` (Step 30.7), `ROADMAP.md`, `DECISIONS.md` (D046 §13
    status), `progress.md` and `docs/PHASE30_MANUAL_TEST_INVENTORY.md`. No code, tests, configuration or `project.json`
    changed; no commit, push, pull request or merge.
  - **Open for the product owner** (not decided here): formal acceptance of S1; the **FFmpeg distribution** (deferred to
    release preparation); **notices review (A2)**; **A7/A9** environment; **C4 live-preview observation**; **CI green**
    (D046 §10.5: the Phase 30 branch has not been pushed/merged, so no CI run exists; the last green CI was PR #30
    `e28a9d3`); a full clean environment stays open and is not blocking.

### Phase R1 — Automatic hold proposals (research complete; no product code; D042 §5, D034 §1)

- 2026-10-24 — Step R1.1 (research harness; no product code):
  - Scope: on the product owner's footage, test whether holds can be proposed on a frame without clicks using the pinned
    SAM 2.1 Large ONNX model (the same model the product loads, D034 §2), the same preprocessing and the existing
    `HoldCandidateRules`.
  - Created `tools/r1-hold-proposals/` — a standalone .NET console project, deliberately not part of
    `AiVideoEditor.sln`, referencing `src/Vision` and `src/Core` only. The harness now supports configurable grid density,
    alternative ONNX encoder/decoder paths and downscaled frame input.
  - Outputs `report.md` and `summary.json` with per-frame timings, proposal counts, recall and precision.
  - Solution build verified: `dotnet build AiVideoEditor.sln -c Release -warnaserror` 0/0.

- 2026-10-24 — Step R1.2 (targeted optimization experiment; no product code):
  - Configuration chosen: **SAM 2.1 Large ONNX, 16×16 grid, frames decoded and evaluated at 1920×1080**.
    Reason: the available Tiny ONNX uses the same decoder as Large, so Tiny alone did not speed up the full pass
    (628 s vs 556 s). The biggest cost in the harness is the resolution-dependent mask work after the decoder call
    (upsampling to frame size, NMS over mask pixels, matching proposals to reference masks) — roughly two thirds of the
    per-frame wall time at 4K. Downscaling to 1080p cuts that work roughly by a factor of four while keeping comparison
    semantics valid because both proposals and reference masks are evaluated at the same resolution. The encoder still
    receives its standard 1024×1024 input via `SamImageProcessing.Preprocess` regardless of the source resolution.
  - Baseline (Large, full resolution, 16×16): 562.2 s; median encode 341 ms; median decoder loop 7 345 ms; median NMS
    14 546 ms; median reference match 10 678 ms; 84/164 refs matched (51.2 % recall); precision 9.9 % (84 matched / 851
    proposals on reference frames); 112 proposals/frame median.
  - Optimization (Large, 1920×1080, 16×16): **247.9 s** (2.27× faster); median encode 294 ms; median decoder loop
    5 856 ms; median NMS 7 570 ms; median reference match 2 424 ms; **85/164 refs matched (51.8 % recall)**; precision
    **10.1 %** (85 matched / 842 proposals on reference frames); 112 proposals/frame median.
  - Key insight: the biggest cost is not the ONNX decoder call, but the **resolution-dependent mask work** — especially the
    O(n²) mask-IoU NMS pass and the matching of proposals to reference masks at full 4K. Downscaling to 1080p roughly halves
    both NMS and match time, which is why the total time drops by more than half even though the decoder loop is only
    modestly faster.
  - A coarser grid (e.g. 8×8) would further reduce decoder and post-decoder time, but recall would likely drop below the
    useful range. A 32×32 grid at full resolution was not run to completion per the constraint; partial frames confirmed
    higher recall but also ~70–80 s of decoder loop per 4K frame before NMS/matching.
  - Reports (with timing breakdown for encode / decoder loop / NMS / reference match):
    - Baseline 16×16: `%USERPROFILE%\Desktop\AiVideoEditor-E1-Reference\r1_results\r1-hold-proposals-cs\baseline-16x16-v2\`
    - Tiny 16×16: `%USERPROFILE%\Desktop\AiVideoEditor-E1-Reference\r1_results\r1-hold-proposals-cs\tiny-16x16\`
    - 1080p 16×16: `%USERPROFILE%\Desktop\AiVideoEditor-E1-Reference\r1_results\r1-hold-proposals-cs\large-16x16-1080p-v2\`

- **R1 conclusion — conditional GO for phase D** (D042 §5):
  - The idea is technically feasible: running proposals at 1080p roughly halves the total time while preserving
    recall/precision. The main cost is the resolution-dependent mask work (upsample, NMS, reference matching), not the
    ONNX decoder call, so further speedups are available from a spatial NMS index and by deferring full-resolution work to
    accepted proposals only. With a coarser grid or 720p, the 2–3 s/frame target is reachable.
  - **Phase D must be sharply scoped** to be viable:
    1. Run proposals at reduced resolution (1080p or 720p) on the first markup frame of a clip; refine accepted holds at
       full resolution only when needed.
    2. Use a spatial index or downscaled masks for duplicate suppression so NMS does not dominate at 4K.
    3. Present ranked proposals with a simple accept / reject / reject-all UI; preserve the existing D034 click flow for
       missed holds.
    4. Continue using the shipped Large model for now; the available Tiny ONNX uses the same decoder and is not a speedup.
  - **NO-GO** if the owner requires sub-second proposal time or <10 % false positives without user review on the current
    Large model.
  - Phase D is **not started** and requires its own product-owner decision and specification.

### D048 — proposal: route selection at T, intro / final timing, the overlay strip (2026-10-27)

- The owner's new product requirements (2026-10-27) recorded: `docs/TARGET_WORKFLOW.md` (the scenario in the repository,
  from `target_climbing_video_workflow.md` plus the `T` rule, the timeline-time rule, the proportional short intro, the
  split rules, the single overlay strip); DECISIONS.md D048 *(proposed)* — what exists in the code, the owner's decisions,
  the three stages with their specifications and acceptance criteria, the template ↔ clip relation options (A recommended:
  `TemplateClip.AnchorClipId`), the v9 → v10 migration plan, the strip's segments, drags, limits and overlaps, risks and
  open questions; `docs/DEVELOPMENT_PLAN.md` (the proposed stages; an R2 → E status note — completion not marked, open for
  the owner); `ROADMAP.md` (rows D048-1…3); `docs/PHASE_HOLD_TRACKING.md` (§5.5 superseded on approval).
- Facts checked in the code for it: «Боулдер» is one template clip (plate + status from `StatusAt`) with no relation to a
  video clip and placed on the topmost video track; the D036 animation's length is derived from per-hold intervals; D032
  links are one video + one audio; the format enums refuse unknown values.
- Revision 2 after the owner's review (2026-10-27): "Place holds" at `T`; the layout a separate explicit action with the
  2 : 5 short-intro rule and frame-exact edge cases (D048 §3.4); the animation's 80 % appear / 20 % whole-route split with
  the exact per-hold formula (§3.2); the strip on a thin lane above the clip, lilac over orange, the green not movable
  (§4); delete removes the linked decorations, move carries them (§3.5); the split contradiction with D034 §6 described
  and resolved minimally without a new state (§3.6); the preliminary phase numbers 32–34 checked as unused (also in
  `feat/phase-coros`, "Phase Coros", unnumbered); the R2 → E status written out in `docs/DEVELOPMENT_PLAN.md` (not marked
  complete).
- Revision 3 after the owner's review (2026-10-27): a speed change scales every linked overlay with the clip's duration
  (exact frame formula, D048 §3.8); extension changes nothing; head / tail trim rules per side; the orange segment
  selectable and deleted by Delete (§3.9); copy / delete / Undo of a clip with its overlays (§3.10); v9 converted to v10 on
  save, no backward compatibility (§3.7); the R2 → E decision recorded — accepted for continued development, not
  complete, richer correction / hold add-remove / two NOT RUN checks deferred (`docs/DEVELOPMENT_PLAN.md`). New open
  questions §7.6–7.12 (the holds after their animation is removed, which clip state turns off, trim conflicts, the tail
  extension and Top / Attempt, speed limits, a range copy).
- Revision 4 — the owner's final clarifications (2026-10-27): option A and the split rule confirmed; no fade at `T`,
  `A = 0` and the `StatusAt` clamp decided; Delete of the orange deletes the whole hold markup (§3.9); the head-trim rules
  (green from the new boundary, no 2 : 5 rebuild) and the green's priority on a shared left edge (§4.2); the tail-trim
  protective rules and the speed rules for too short segments (§3.8); the cascade to the right for a slowed or stretched
  clip (§3.11); no range copy (§3.10). §7 now lists the conflicts with the existing model (no magnetic track exists; the
  speed change and the plain trim refuse / stop at the neighbour today; which cascade; other tracks, links, dissolves; the
  re-derived tracking after Undo) and four questions still open. D048 stays Proposed.
- Revision 5 — the owner's clarifications (2026-10-27): the magnetic track and the cascade deferred (no change of the
  existing conflict rules; a future compatibility requirement recorded, D048 §3.11; Snap is not a magnetic track); Undo
  of a deleted markup may re-analyse the derived tracking (no exact restore required); a split inside the orange deletes
  the whole markup (no shortened animation), Undo of the split restores it; an extension never stretches or moves the
  orange and carries neither the lilac nor the green; a tail trim shifts the lilac with its length kept and deletes it
  when it then intersects the orange; «Анимировать» off ≠ Delete. Residual wordings fixed (§1.9 fragment copy, §1.10,
  §4.1 orange interval, "Top / Attempt on the right", "option A preliminary"). Five questions remain (D048 §7).
- Revision 6 — the owner's clarifications (2026-10-27): a boundary change (extension or trim, split fragments
  included) never changes an overlay by itself — the protective rules apply only to segments a trim cuts into; a head
  trim reaching the lilac deletes only the lilac, the green kept down to one frame; a tail trim shifts the lilac with its
  length kept and deletes only the lilac on a conflict with the green or the orange — never the whole overlay because of
  the lilac or the green's minimal length; no lilac overlap — a manual one refused with a message (replaces "lilac over
  orange with a warning"); the template-track refusal on a slower speed recorded as a temporary limitation. Removed the
  "green extended if required" wording and the "whole overlay deleted when the green is below one frame" rule. Four
  questions remain (D048 §7.1–7.4).
- Revision 7 — the owner closed D048 §7.1–7.4 (2026-10-27): the layout's lilac never starts before `T`
  (`S = max(Ve − 5 s, T, Ps + 1 frame)`; shorter than 5 s when `T` lies in the last 5 s, none without a frame after `T`;
  the layout not refused, `T` not moved — §3.4); the trim rules confirmed as exceptions to the boundary rule; a template
  with no frame left in the clip deleted for it, the markup only by its own rule (§3.8, edge-case table); a manual orange
  edit overlapping the lilac refused like a lilac one (`Ae ≤ S`, §4.2). D048 §7 has no open question; D048 stays
  Proposed.
- Narrow-review fixes of revision 7 (2026-10-27): §3.4 — `T ∈ [Vs, Ve]` for the layout, `T = Ve` gives no lilac, only
  the lower bound of the `StatusAt` clamp is used (`S` never forced back to `Ve − 1`); §3.5 / §3.8 — a template with no
  frame left is deleted, every anchored template handled separately, a template's own edits limited to its clip; §4.2 —
  the no-overlap rule an invariant of the edit service for every manual path (strip, template clip, Inspector), the
  orange's limits checked on the resulting frame values (`ToNearestFrame`). D048 stays Proposed.
- COROS compatibility check (2026-10-27, read-only): `feat/phase-coros` has one commit (C0, `32662ee`) with new files
  only (`src/Core/Telemetry/*`, its tests, `docs/PHASE_COROS.md`); `project.json` stays v9 there, no clip ids, no
  serialization of telemetry. Its plans C2 / C3 want `project.json` v10 "only with approval" for a media timestamp and a
  per-clip alignment by source time — disjoint members; one ordered version sequence needed (the later one becomes v11).
  No conflict found; recorded for the merge of whichever comes second.
- Not done for D048: commits. Waiting for the owner's review and approval of D048.

### D048 stage 2 — implementation (2026-10-27; on the owner's instruction; D048 still Proposed; not committed)

- Done (code + tests): `HoldAnimationMode` (`Interval` / `Duration`) and `HoldAnimation.Duration`; the orders
  `LeftToRight` / `RightToLeft`; the 80 / 20 schedule of §3.2 (`HoldAnimationRule.DurationSchedule`, no fade at `T`) —
  Preview and export share it through `HoldAnimationRule.Schedule`; `TemplateClip.AnchorClipId`; `project.json` v10
  (`mode`, `durationTicks`, the new orders, `anchorClipId`; v9 read in the interval mode without anchors and saved as
  v10; a dangling anchor cleared on open); `ITimelineEditService.LayOutIntroAndFinal` (§3.4, `S = max(Ve − 5 s, T,
  Ps + 1)`, `T ∈ [Vs, Ve]`, a track above the clip) and the Inspector button «Разложить вступление и финал»; the overlay
  rules in the edit service (`TimelineEditService.RouteTiming.cs`, run from `Validate`): move carries the anchored
  templates, delete removes them, split by §3.6 (a cut inside the orange deletes the markup; templates spanning the cut
  split and re-anchored), speed scaling (§3.8 formula, one-frame green, too short orange / lilac deleted), head / tail
  trims (§3.8 protective rules, the template deleted when no frame is left), copy / duplicate / paste copy the anchored
  templates anchored to the copy; the no-overlap invariant for direct edits (template move / trim, the Inspector's
  status fields, `SetHoldAnimation`).
- Verified: `dotnet build AiVideoEditor.sln` 0 warnings / 0 errors; `dotnet test AiVideoEditor.sln` 4670 passed / 2
  skipped / 0 failed (new: `Core.Tests/HoldDurationScheduleTests` 18, `Project.Tests/RouteTimingPersistenceTests` 5,
  `Timeline.Tests/RouteTimingEditTests` 13; the existing format-version assertions moved from 9 to 10; the localization
  allowlist got the new undo name and four damaged-file messages). Not checked in the running app.
- Not done / known limits: consecutive speed changes merged into one Undo step scale from the current state, not from
  the state before the first (§3.8 asks for the first — rounding may differ by a frame); the Inspector has no Duration
  field and still shows the interval-mode fields for a Duration animation; Insert / Overwrite splits (D031) apply the
  markup rule but do not re-anchor templates; ripple moves of later clips carry their templates through the generic rule
  without dedicated tests; stage 1 (route selection at `T`) and stage 3 (the overlay strip, Delete of the orange §3.9,
  the strip handles §4.2) not started.
- 2026-10-27 — manual UI smoke test in the running Debug build (`src\App\bin\Debug\net8.0\AiVideoEditor.exe`, driven by
  Computer Use) on a fixture outside the repository (`%TEMP%\aive-d048-smoke`: a 20 s 30 fps testsrc2 clip on V1 with
  three square holds, written as v9). D048 stays Proposed.
  - PASS: the button enabled at `T = Vs`, `T = 10 s` and `T = Ve`, disabled with the playhead outside the clip (25 s);
    `T = 10 s` → animation start 5 s, «Боулдер» 3–20 s on a new V2, status moment 12 s of the template (15 s timeline),
    the status mark drawn on the template clip; `T = Ve` → template 13–20 s, status «Нет»; `T = Vs` → the message
    «До плейхеда нет времени для анимации зацепок…», no animation, template 0–20 s, status moment 15 s; one Undo removes
    the layout with its new track; Preview frame by frame matches §3.2 (holds start at 5:00 / 6:10 / 7:20, all shown
    9:00–9:29, gone at 10:00, no fade); the export (600 frames) matches the Preview on frames 149–465; save → v10 with
    `mode: Duration`, `durationTicks`, `anchorClipId`; reopened from «Недавние» unchanged, a move of the clip carries the
    template.
  - NOT CHECKED: the orange / lilac segments — not drawn in stage 2 (the overlay strip is stage 3).
  - Notes: with `T = Ve` the Inspector accepts status TOP (shown as "after the template's end: the status won't appear")
    instead of refusing it as §3.4 says — no overlap results; the layout's plate has empty texts and is invisible in the
    Preview until the route is typed; the Inspector shows the interval-mode fields for the Duration animation (known);
    the status bar keeps the previous action's message after a successful layout.
- 2026-10-27 — fix of the smoke test's note 1 (§3.4: a status set later with no frame after `T` is refused). Cause:
  `OverlayConflict` treated `S ≥ Pe` as "no lilac, no conflict", so Top / Attempt chosen in the Inspector at `T = Ve` was
  accepted silently. Now `AnchoredFieldsConflict` (the edit service's check for `SetClipProperties`, the path of the
  status buttons and «На указатель») refuses, with `Messages.Overlay_NoStatusFrame` (en + ru), choosing Top / Attempt or
  moving its moment on an anchored «Боулдер» that has no frame satisfying §4.2's limits `max(Ps + 1, Ae) ≤ S ≤ Pe − 1`;
  no data change, no Undo step. With a frame left the earlier behaviour stays (a moment after the end is still accepted,
  D045 §17); other fields, «Нет», unanchored templates and the layout itself are unchanged (the layout still makes no
  lilac at `T = Ve`). Files: `TimelineEditService.RouteTiming.cs`, `TimelineEditService.cs`, `Messages(.ru).resx`,
  `RouteTimingEditTests.cs` (+4: `T = Ve` refused / no step, `T = Ve − 1` accepted on frame 499, the layout at `T = Ve`
  over an earlier Top, an unanchored template's moment after its end). Verified: build 0 warnings / 0 errors;
  `RouteTimingEditTests` 17 / 17; `dotnet test AiVideoEditor.sln` 4674 passed / 2 skipped / 0 failed;
  `git diff --check` clean. Not re-checked in the running app.
- 2026-10-27 — manual re-check of that fix in the running Debug build (built 12:15, after the fix), driven by Computer
  Use, on a new fixture outside the repository (`%TEMP%\aive-d048-fix1`, same 20 s 30 fps clip with three holds). No
  code change during the check. D048 stays Proposed.
  - PASS — `T = Ve`, TOP: refused with «Top / Attempt не установлен: после начала подъёма на плашке не остаётся ни одного
    кадра для статуса…»; status stays «Нет», no status mark, the route «Fix1» typed before is kept.
  - PASS — `T = Ve`, «Попытка»: refused the same way.
  - PASS — the Inspector after a refusal: «Нет» selected, no status-moment row; the same after deselecting and
    reselecting the template.
  - PASS — Undo: after two refusals one Ctrl+Z removed the whole layout (V2 and the template) and left Undo disabled —
    the refusals added no step; Redo restored it. Save after the refusals: `project.json` v10 has `status: None`.
  - PASS — the layout at `T = Ve`: template 13:00–20:00, status «Нет», no lilac; run again over the existing template it
    updated it (one template, «Fix1» kept), no duplicate.
  - PARTLY — `T = Ve − 1` (19:29): the layout gives template 12:29–20:00 and TOP is accepted with the moment
    «на 7,00 с шаблона» (= 19:29), but the status is **not visible** on that frame, neither in the Preview nor in the
    export (frames 597–599 checked; the contours end correctly at 599). Cause, not a code defect of the fix: D045 §17 draws
    nothing of the status on its moment's frame (the 0.25 s appearance starts there), so a one-frame lilac
    (`S = Ve − 1`, D048 §3.4) never shows Top / Attempt. Repro: a clip with holds → playhead on the clip's last frame →
    «Разложить вступление и финал» → select the «Боулдер» → TOP → step to the last frame: no TOP in the Preview / export.
    Needs the owner's decision (D045 §17 vs D048 §3.4 — e.g. require more frames or draw the status from its first
    frame); the spec was not changed.
- 2026-10-27 — the owner decided: a manual Top / Attempt needs a lilac of at least **two frames** (D048 revision 8).
  - Spec (DECISIONS.md D048): new §1.25; §3.4's boundary conditions (`S ≤ Ve − 2` keeps a status, `S = Ve − 1` → «Нет»,
    `S ≥ Ve` → no lilac, the layout allowed, `T` never moved; a later manual status refused below two frames); §4.2's
    lilac limits `S ≤ Pe − 2` / `S + 2 ≤ Pe` and the invariant's paragraph; the stage 2 test plan; §7 — one new open
    question: whether the automatic rules (a speed-up, a trim of the template clip itself) must also drop a one-frame
    lilac (until decided they keep revision 7's one-frame bound).
  - Code: `TimelineEditService.RouteTiming.cs` — `MinStatusFrames = 2` (timeline frames of the sequence's rate,
    `ToNearestFrame`); `AnchoredFieldsConflict` refuses Top / Attempt or a moved moment on an anchored «Боулдер» when
    `Pe − S < 2` (`Messages.Overlay_StatusTooShort`, en + ru; replaces `Overlay_NoStatusFrame` and `HasStatusFrame`),
    then the no-overlap check; the layout sets «Нет» when `Ve − S < 2`. The path is `SetClipProperties` (the status
    buttons and «На указатель»); unanchored templates untouched.
  - Tests: `RouteTimingEditTests` — one frame refused / two frames accepted (`T = Ve − 1` / `Ve − 2`), the moment moved
    to one / two frames before the end, `T = Ve` refused, the layout at `T = Ve` and `T = Ve − 1` over an earlier Top,
    an unanchored template's moment after its end and one frame before it; `Core.Tests/LocalizationTests` — the message
    in en and ru.
- 2026-10-27 — the next unfinished stage 2 item: **the Inspector's fields of a Duration-mode animation** (§1.24, §4.2:
  "the animation start / duration fields of the Inspector (stage 2)"). Before, a laid-out animation showed the
  Interval-mode fields, and `AnimationFields` ignored `Mode` / `Duration` (a duration change would have been
  "unchanged").
  - Code: `HoldMarkupFields.AnimationDuration` (a mode or length change is its own Undo step, merged like the other
    settings); `SetHoldAnimation` refuses a Duration animation whose orange leaves the clip (`Vs ≤ As`, `Ae ≤ Ve` on the
    resulting frames; `Messages.Overlay_OrangeOutsideClip`, en + ru) before the existing lilac-overlap check; Interval
    animations unchanged (may still run past the clip, D036). `HoldMarkupViewModel`: `IsDurationMode`,
    `AnimationDuration` (timeline seconds, stored in whole frames of the project rate, at least one), the three Duration
    orders (§3.3, no marking order), `ShowsDisappearFade`; `InspectorView.axaml`: for a Duration animation the order
    (3), the start + «По указателю», «Длительность», «Появление» (the per-hold fade) and the summary; the interval, the
    stay, «до конца клипа» and the disappear fade hidden. Strings `Holds_AnimationDuration(Tip)` en + ru. The duration
    keeps the start (a source time), so it moves `Ae`; there is no mode switch in the Inspector (a Duration animation
    comes from the layout) — not specified by D048.
  - Tests: `RouteTimingEditTests` (+2: a duration change one Undo step, past the clip refused, `Ae = Ve` allowed; a
    longer one over the lilac refused, a touch allowed; an Interval animation past the clip still allowed);
    `HoldMarkupUiTests` (+1: the fields, the orders, whole frames, a refusal restores the field, Undo);
    `InspectorFieldStyleTests` count 26 → 27 (the new field keeps the 104 px width).
  - Checked in the running Debug app (Computer Use, `%TEMP%\aive-d048-fix1`): the Duration block shows «Порядок» (three
    orders), «Начало», «По указателю», «Длительность 5 с», «Появление 0,25 с», the summary; the Interval fields hidden.
- Verified (both items): `dotnet build AiVideoEditor.sln --no-incremental` 0 warnings / 0 errors; `dotnet test
  AiVideoEditor.sln` 4679 passed / 2 skipped / 0 failed (one interim failure — `InspectorFieldStyleTests` counting the
  new field — fixed by updating its count); `git diff --check` clean. No commit, no push; D048 stays Proposed.
- 2026-10-27 — the owner closed §7's question: the automatic and indirect edits follow the two-frame minimum too.
  - Spec (D048): §1.25 extended (a speed-up deletes a lilac under two frames; a move / trim of the template clip that
    would shorten it below two frames or cut it away is refused — a manual edit never deletes a segment; the rules
    that never shorten it unchanged: tail-trim shift, head trim reaching it, a split continuing it in the right part);
    §1.20, §3.8's "lilac shorter than two frames → deleted", §3.5's row of the template's own edits, the stage 2 test
    plan; §7 — none open in revision 8.
  - Code (`TimelineEditService.RouteTiming.cs`): `PlanScaledOverlays` deletes the lilac when `Pe' − S' < MinStatusFrames`
    (its tail at `S'`); `CheckAnchoredEdits` refuses (`Overlay_StatusTooShort`) a move / trim of an anchored «Боулдер»
    with Top / Attempt whose lilac (`LilacFrames`) ends under two frames and shorter than before — a move keeps the
    length, a split's left part (`IsSplitLeft`) is skipped (its lilac continues on the right).
  - Tests (`RouteTimingEditTests`, +2): a speed-up 2× keeps a two-frame lilac, 4× deletes a one-frame one (Undo
    restores); a tail trim of the template to one / zero frames of lilac or before `S` and a head trim moving `S` to the
    last frame refused with no Undo step, two frames accepted, a move accepted. The split tests guard the left-part
    exception.
  - Verified: build 0 warnings / 0 errors; `dotnet test AiVideoEditor.sln` 4679 → **4681 passed / 2 skipped / 0 failed**;
    `git diff --check` clean. No commit, no push; D048 stays Proposed.
- 2026-10-27 — the three remaining stage 2 items, then stage 1's Core parts (owner's instruction; D048 stays Proposed).
  - **Merged speed changes** (§3.8: "consecutive changes from the first state"): before, each `SetClipSpeed` planned the
    overlays from the rounded state in between while `SetClipSpeedCommand.TryMerge` only joined the commands — a status
    frame could end one frame off (found by the new test: 122 vs 123). Now, when the next speed change would merge with
    the open speed step of the same clip and the clip (or its partner) carries D048 overlays, the open step is undone and
    the change planned again from its first state (`ApplySpeed`; on failure the step is redone) — one step from the first
    state. Clips without overlays keep D022's merge exactly. Tests: three merged sequences equal one direct change, one
    Undo, Redo; back to 1× leaves no step. Checked that the test fails with the fix disabled.
  - **Insert / Overwrite (D031)**: they split a clip through `PlanSplitClip` (the markup's §3.6 rule applied) but never
    split, re-anchored, moved or trimmed its templates. `PlanPlacedOverlays` (called in `PlaceSourceRange`): Insert = a
    split at the point (§3.6) whose right part is moved (§3.5 move row) — templates spanning the point split, the right
    part moved and anchored to the right clip, templates wholly after it re-anchored and moved; Overwrite = a split at `a`
    whose right part's head is trimmed to `b` (§3.8 head-trim rules: green cut, orange shortened / markup deleted
    (`TrimPlacedMarkup`), reaching the lilac deletes it, no frame left deletes that part, templates inside `[a, b)`
    deleted, a left lilac under two frames without continuation loses its status, §1.25); a template on the placement's
    own track keeps D031's rule and only gets its anchor. Spec: two rows added to §3.5's table (revision 8: the least-risk
    reading of the split / move / trim rows, no new rule). Tests (+4): Insert in the green, inside the orange, before the
    template; Overwrite keeping and reaching the lilac, into the right part's orange; each with Undo / Redo, no duplicate
    or dangling anchor (`AssertAnchorsValid`); the D031 suites unchanged.
  - **Ripple shifts** (+3 tests, no defect found): ripple delete, ripple trim and Close Gap move the next clip's template,
    status and orange by the same delta (lengths and the two-frame lilac kept), anchors valid, Undo / Redo; an unanchored
    template on the template track is not moved; a ripple that would carry the template over another clip of its track is
    refused with nothing changed.
  - **Stage 1 started — Core parts** (§2, acceptance 1–2): `src/Core/Holds/RouteSelection.cs` — `RouteSelectionLocator`
    (`T` and `T − 5 s` through `HoldAnimationRule.SourceTimeAt`, exact ticks; the handle before `SourceIn`; the file's first
    frame before its start, flagged; `T` must be a frame of the clip) and `RouteSelectionTransfer` (`CameraMotionEstimator`
    with the clean frame as reference; the click mapped by the inverse; unreliable / singular / off the frame →
    `Messages.RouteSelectionTransferFailed`, en + ru). Tests `Core.Tests/RouteSelectionTests` (8): 0.5× / 1× / 2×, a
    trimmed head, the handle, before the file, NTSC exact ticks, the clip's bounds, a known motion recovered within 0.5 px,
    an unreliable pair. `CameraMotionEstimatorTests`' synthetic-wall helpers made `internal` for reuse.
  - Verified: `dotnet build AiVideoEditor.sln --no-incremental` 0 / 0; `dotnet test AiVideoEditor.sln` **4700 passed / 2
    skipped / 0 failed**; `git diff --check` clean. No commit, no push.
- Still open: stage 1 — the colour classification (S1–S2: the control hold's mask on the clean frame, the reference
  colour, colour-map prompts + the D047 grid, the tolerance), the decoding of the two frames at the analysis size (D033
  HDR rule) and the UI («Разместить зацепки», the D047 review on the clean frame, accept = one `AddHolds` step, back to
  `T`); the transfer on the owner's real clips (acceptance 2). Stage 3 (the strip) not started.

### D048 stage 1 — completion, and stage 3 started (2026-10-27; on the owner's instruction; D048 still Proposed; not committed)

- **Colour classification (§2, S1–S2)** on the D034 / D047 pieces, no parallel mechanism: `src/Core/Holds/RouteHoldClassification.cs`
  — `RouteHoldColor` (OKLab distance with L weighted ½, τ 0.08 by default, 0.02–0.20, score ≥ 0.5 — T1's numbers),
  `ColorPromptPlanner` (block-averaged map ≈ 480 px, regions within 0.10 of the reference, one prompt at each region's
  innermost block, largest first, ≤ 300), `MaskCrop`, `RouteHoldCandidate`, `RouteHoldSelector` (the control hold always,
  others by tolerance and score, rejections sticky, a fragment ≥ 80 % inside a larger selected mask dropped);
  `src/Core/Holds/RouteHoldFinder.cs` — the control hold's mask by `HoldCandidateRules` (largest component) → reference =
  `HoldColorSampler`'s surface → prompts from the colour map + the D047 grid (`HoldProposalService.GridPoints`, 15×15) →
  one mask per prompt, its surface colour → duplicates merged at the D047 NMS IoU; candidates whose centre lies in a hold
  the clip already has are left out (a second run adds no duplicate); `ToHolds` (the D034 samples, the wall ring without
  the other holds, the time `t_C`).
- **Decoding (§2, D033)**: `IRouteSelectionFrameSource` / `RouteSelectionFrameSource` (`RouteSelection.cs`) — the existing
  decoder by source time (software, the last frame at or before, `HdrColor.Classify` → the tone mapping for HLG / PQ, SDR
  unchanged); `RouteSelectionService.PrepareAsync` — locate, decode `t_T` and `t_C` at the tracking's 960 px, transfer,
  decode the clean frame inside the D047 box 1920×1080 (a 4K frame would cost megabytes per candidate mask). Every failure
  is a message (`RouteSelectionMediaUnavailable`, `RouteSelectionOutsideClip`, `RouteSelectionFrameUnavailable`,
  `RouteSelectionTransferFailed`, `RouteSelectionNoControlHold`, `RouteSelectionNothingNew`; en + ru); nothing changes.
- **UI** (`HoldMarkupViewModel.Route.cs`, Inspector, `HoldMarkupOverlay`): «Разместить зацепки» (paused on the clip,
  `T < Ve`) → click the control hold at `T` → the clean frame drawn by the overlay over the clip's picture (the playhead
  never leaves `T`; the clean frame may lie in the handle) with the D047 review: the list and dashed contours, «Отклонить»
  (sticky over tolerance changes), a missed hold added by click + Enter (into the review, not the clip), «Допуск цвета»
  (re-selects without the model) → «Принять» = one `AddHolds` step at `t_C`, then the playhead back to `T`; «Отмена» / Esc /
  any failure → nothing changed, back to `T`. The D047 accept buttons are hidden in this mode. Registered in DI.
- **Defects found and fixed during the checks**: the search's `Progress<double>` was created inside `Task.Run`, so its
  reports reached the overlay off the UI thread — the app terminated in the real UI (`Call from invalid thread`); now made
  on the UI thread (found only by the real-app run: the unit tests have no Avalonia dispatcher).
- **Tests** (+34): `Core.Tests/RouteHoldClassificationTests` (11: distance, prompts, selection of the control's colour,
  highlight robustness, monotone tolerance without model calls, rejections, fragments / score, the grid, existing holds,
  a click on the wall, cancellation, `ToHolds`), `RouteSelectionTests` (+7: SDR / PQ / HLG requests, no frame, the
  service's transfer and sizes, the 4K box, failures), `UI.Tests/RouteSelectionUiTests` (9: accept in one step at `t_C`
  and back at `T`, Undo / Redo / second run without duplicates, review edits, unreliable transfer, undecodable frames, a
  click on the wall, Cancel, the button's guards, the strip on the timeline); `InspectorFieldStyleTests` 27 → 28.
- **Real clips (owner's session 2026-09-27, `D:\Времянка для монтажа\Боулдер 27.09.2026`)**: local
  `tests/Vision.ModelTests/RouteSelectionRealClipTests` (outside the solution; real model, FFmpeg, the view model) on
  100405 (coral) and 103744 (blue), `T` = 11 s: transfer succeeded on both (103744: the control lands on the same blue
  sloper, (1138, 919) at the 1920 scale); click → review 22 / 25–28 s on the RTX 4070 SUPER; τ 0.06 / 0.08 / 0.10 →
  19 / 20 / 24 (100405) and 28 / 50 / 74 (103744) proposals; Accept = 1 step at ≈ 6.0 s, back to `T`, Undo restores.
  Visually: 100405 proposes the coral holds; 103744 at 0.08 also takes black / purple holds (the reference drifts to dark,
  as §10.2 of `PHASE_HOLD_TRACKING.md` warned). **Not an acceptance**: precision / recall need the owner's reference set
  and agreed thresholds (D048 §5 stage 1, 2 and 7).
- **UI check (Computer Use, Debug build, temp project `%TEMP%\aive-d048-route` with a 15 s copy of 100405)**: the button,
  the picking prompt, the clean frame without the climber in the Preview with the coral proposals, the tolerance field,
  «Принять» → «Добавлено зацепок: 21», the playhead at 00:00:11:00, the contours on the holds at `T` through the tracking,
  Undo → 0 / Redo → 21, «Разместить зацепки» + Esc → nothing changed. First run: the crash above; after the fix: pass.
- **Stage 3 (§4) started**: `OverlayStripState` / `FrameSpan` / `OverlayStripHandle` (`src/Core/Entities/OverlayStrip.cs`);
  `ITimelineEditService.OverlayStripOf` and `EditOverlayStrip` (`TimelineEditService.OverlayStrip.cs`) — every handle of
  §4.2 (green start, status boundary, lilac end, lilac body, orange start / end / body): the limits stop the value, an
  overlap of the lilac with the orange is refused with `Overlay_LilacOverlap`, no change → no step, each gesture its own
  step (a lone property command used to merge with an earlier Inspector edit of the template — wrapped). The timeline
  shows the strip along the top edge of the video clip (green, orange over it, lilac; tooltips with timecodes, en + ru).
  Tests: `Timeline.Tests/OverlayStripEditTests` (6), the strip in `RouteSelectionUiTests`.
- **Not done in stage 3**: dragging the strip's handles on the timeline (hit areas, preview, one gesture = one call of
  `EditOverlayStrip`), the orange's selection + Delete (§3.9), the separate thin lane above the row (now drawn inside the
  clip's top edge), snapping. The strip is only displayed; its edits exist in the service.
- Verified: `dotnet build AiVideoEditor.sln --no-incremental` 0 / 0; `dotnet test AiVideoEditor.sln` **4733 passed / 2
  skipped / 0 failed**; `git diff --check` clean; the local real-clip harness 2 / 2. HEAD `024f3fb`, no commit, no push.
### D048 stage 3 — the strip's gestures, §3.9 Delete, the thin lane, snap (2026-10-27; on the owner's instruction; D048 still Proposed; not committed)

- **Service**: `EditOverlayStrip` and the new `PreviewOverlayStrip` share one planner (`PlanOverlayStrip`): the §4.2
  limits stop the value, the lilac / orange overlap and the plan's validation refuse; the preview returns the planned
  segments also for a refusal (with its message) and applies nothing. `DeleteHoldMarkup` (§3.9): the clip's whole markup
  (holds, animation) in one step — templates and the clip stay; no markup → no step. Each strip edit and the delete are
  their own Undo step (a composite: never merged with an earlier Inspector edit of the template).
- **Timeline** (`TimelineViewModel.Strip.cs`, `TimelineView`): the strip is drawn on its own thin lane — the row's top
  4 px directly above the video clip (the row height and `TrackAt` unchanged); `StripHandleAt` takes the nearest edge
  within 6 px (the green's start first on a shared boundary with the orange, §4.2; the side of the press where the
  orange's end meets the lilac's start), else the orange / lilac body; the green's body has no handle. The drag runs in
  the timeline's gesture pipeline like a trim: past the drag threshold, whole frames, snapped as the timeline's edges
  (D037; the template's own edges excluded), each move previewed by the service — the strip, the template's rectangle and
  status mark and the interval text over the clip (with the refusal's message, the strip marked invalid); the release is
  one `EditOverlayStrip` (none when the frames are back at the start); Esc / a lost capture cancel; the pointer is
  captured, so a release outside the segment or the row still ends the gesture. A click on the orange selects it (white
  outline; not the clip's selection); Delete then deletes the markup instead of the selected clips. Magnetic track /
  cascade not touched.
- **Tests** (+16): `UI.Tests/OverlayStripGestureUiTests` — handle hit-testing incl. the shared boundary, every handle's
  drag (preview applies nothing, one step, Undo / Redo), whole frames, limits and a release far outside, the refused
  overlap shown and released with nothing changed, back-to-start / Esc / under-threshold with no step, no merge after an
  Inspector status edit, snap to the clip's start, orange selection + Delete + Undo, the ordinary move (carrying the
  strip) and trim unchanged.
- **UI check (Computer Use, Debug, `%TEMP%\aive-d048-route`)**: Place holds → layout → Top; the strip on the lane
  (green 4 s, orange 6–11 s, lilac 11–15 s); the status handle dragged by the mouse — preview «Топ / Попытка:
  00:00:12:00 – 00:00:15:00», the green, the template's status mark following, applied on release; Undo back to 11 s; the
  orange's end dragged into the lilac — the preview showed the refusal, the release changed nothing with the message; the
  orange's start dragged left; a click on the orange + Delete → «Разметка зацепок клипа удалена», the green, lilac and
  template kept; two Undo → the markup and then the orange's start restored. Found: a 3 px miss of an edge grabbed the
  lilac's body (which, at the clip's end, cannot move — no step, correct); the edge reach widened from 4 to 6 px.
- Not done: a hover cursor per handle (the lane has one ↔ cursor); the green body ignores a press (no handle) rather
  than explaining it.
### D048 stage 3 — Debug prototype: the segments inside «Боулдер»; clean frames for the stage 1 reference (2026-10-27; not committed; D048 still Proposed)

- **Assessment**: no model or edit-service change is needed — the segments inside the template are the same
  `OverlayStripState` drawn from the template's start `Ps` (the green's start) to its end `Pe`, and their inner boundaries
  map to the anchored clip's strip handles, so the drag is the existing gesture (`BeginStripDrag` → `PreviewOverlayStrip`
  → one `EditOverlayStrip`): limits, refusals, snap, Undo / Redo unchanged. Trade-offs of the variant: `Ps` and `Pe` are
  the template's own edges (its trim handles stay there, so the green's start and the lilac's end are trimmed as a clip,
  by the template's trim rules, not by the strip's); the template's body keeps its move, so the orange / lilac bodies don't
  drag and the orange can't be clicked for §3.9 Delete in this variant; an orange started before `Ps` shows clipped at
  `Ps`; the status mark line is covered by the segments (the lilac's start shows the moment); the drag's interval text
  shows over the video clip.
- **Prototype** (Debug only, off by default; the lane stays the default): «Сегменты в плашке (прототип)» in the timeline's
  bar (`TimelineViewModel.SegmentsInTemplate`, `IsDebugBuild`); `TemplateSegments` / `StripOwner` on the template's view
  model, drawn under its label (70 % opacity, a dark line at each segment's start); `TemplateHandleAt` (the orange's start
  / end and the status boundary within 6 px; the template's edges and body keep their gestures); the view routes such a
  press to the anchored clip's strip gesture. Test: `OverlayStripGestureUiTests` +1 (geometry from `Ps`, the handle
  mapping, a drag's preview and one step, Undo, switching back).
- **UI check (Computer Use, Debug, `%TEMP%\aive-d048-route` restored from its autosave)**: the switch shows the green,
  the orange over it and the lilac inside «Боулдер», the label readable; the status boundary dragged inside the plate —
  preview 00:00:12:00 – 00:00:15:00, applied on release, Undo back; a click on the plate's body still selects the template
  (yellow outline); switching off brings the lane back.
- **Clean frames for the owner's reference marking** (no algorithm run, no labels): 7 frames from 7 clips of the
  2026-09-27 session, 3840×2160, lossless PNG, bt709 → RGB without colour changes, in
  `artifacts/d048-stage1-clean-frames/` (ignored by git) with `index.md` (clip, time, short description).
### D048 stage 3 — variant B: the segments inside «Боулдер» as a working interface (2026-10-27; Debug switch kept; not committed; D048 still Proposed)

- **Decisions (no D048 rule changed)**: the plate's left edge is §4.2's green left edge (`Ps`, a head trim of the
  template with `S` and `Pe` kept, limits `Vs ≤ Ps ≤ S − 1`); its right edge is the lilac's end (`Pe`, `S + 2 ≤ Pe ≤
  Ve`) — both through `EditOverlayStrip`, so one gesture is one edit and never a template trim plus a segment edit; without
  a status the right edge stays the template's ordinary trim (`TrimClip`, §3.5's own-edit rules). Inside: the orange's
  start / end and the status boundary drag their segment; the orange's body is the orange's (a drag moves the animation, a
  click selects it alone — the clips' selection cleared — and Delete removes the markup, §3.9); the green's and the
  lilac's bodies move the template (§3.5); Alt on the lilac's body drags the lilac (§4.2's lilac body). Hit priority: the
  nearest edge within 8 px (on a tie the plate's edge first — §4.2's shared boundary), then the orange's body, then the
  template. An orange outside the plate (its start limited by the clip, not the template) is drawn beside the plate,
  translucent, and its edge / body take the press too. The drag's interval is a compact label at the plate's bottom (the
  name — on a dark tab over the segments — and the segments stay visible); a refusal marks it and the release changes
  nothing.
- **Code**: `TimelineViewModel.Strip.cs` (`TemplatePressAt`, `OnTemplateStripClicked`, the overflow, the label on the
  plate, the reach 8 px), `TimelineClipViewModel.cs` (`TemplateOverflow`, `ShowsStripLane` only for clips without an
  anchored template in variant B), `TimelineViewModel.cs` (the gesture visuals cleared on every clip),
  `TimelineView.axaml(.cs)` (the press measured on the plate itself — the lanes' canvas has its own offset; the overflow
  routed; styles for the segments, the selected orange and the label). Model and edit service unchanged.
- **Tests**: `OverlayStripGestureUiTests` — 7 variant-B tests (drawing and switching, hit-testing incl. Alt and no
  status, the plate's edges by the strip's rules in one step each, the orange's selection and Delete, the orange's drag
  never moving the template and its overflow with its handle, the plate's body move and the no-status trim, a refused
  overlap shown on the plate).
- **UI check (Computer Use, Debug, `%TEMP%\aive-d048-route`)**: orange click → selected alone (white outline, Inspector
  empty), Delete → «Разметка зацепок клипа удалена», Ctrl+Z back; orange body drag → «Анимация зацепок 00:00:05:04 –
  00:00:10:04» on the plate, applied; the left edge → «Плашка 00:00:03:02 – 00:00:12:00» (S, Pe kept); the right edge →
  «Топ / Попытка 00:00:12:00 – 00:00:14:02»; the green body moved the template (selected); the orange's start dragged
  before the plate → drawn beside it, then grabbed there and moved to 00:00:01:12; the orange's end into the lilac →
  refused with the message, nothing changed; snap of the orange's end to the playhead (11:00) in the preview, released
  unchanged → no step; Undo / Redo; the video clip's move carries the plate and its segments, Undo back. Found and fixed
  during the run: the press was measured from the content root (an offset of the lanes' canvas → the left edge became a
  move); the full-size drag label hid the segments; local XAML values overrode the selected-orange style; 6 px reach too
  tight on a wide screen (8 px now).
- **Recommendation**: variant B as the main view (owner's decision pending); the lane stays behind the Debug switch.
### D048 stage 1 — evaluation against the owner's arrows (2026-10-27; algorithm and defaults unchanged; D048 still Proposed)

- 7 pairs (clean frame / the owner's marked copy) checked identical outside the arrows (max pixel difference 0). The
  unchanged `RouteHoldFinder` run through the local `tests/Vision.ModelTests/RouteAcceptanceRunTests.cs` (frame at 1920×1080,
  τ 0.08, score ≥ 0.5, colour map 0.10, D047 grid 15×15 — and without the grid; the control hold: the owner's median-area
  hold-sized target not touching the edge, plus the smallest / largest as a sensitivity run). Arrows read by
  `scratchpad` scripts (heads by width), grouped by the model's masks (IoU ≥ 0.5); frame 04 excluded (the owner's doubt,
  converging arrows). Output in `artifacts/d048-stage1-acceptance/` (ignored by git): `README.md`, `tables.md`,
  overlays per frame and configuration, `results.json`, `run.json`, `arrows.json`.
- Result (6 frames, 83 holds): default 48 found / 31 missed / 4 to review / 187 false — precision 0.20, recall 0.58,
  17–29 s per frame; colour only 43 / 38 / 2 / 167 — 0.20 / 0.52, 8–19 s. The control hold's choice moves recall on one
  frame from 0.13 to 0.87; main misses — small holds on a panel of a close hue; main false — dark low-chroma objects,
  other shades of the hue, panels / volumes allowed by D034's ≤ 20 % rule.
### D048 stage 1 — reference project: the persistence check (2026-10-27; the six-case project not built yet; D048 still Proposed)

- Local `tests/Vision.ModelTests/ReferenceProjectPersistenceTests.cs` (outside the solution): a test project in
  `%TEMP%\aive-d048-reference-persistence` with an 8 s range of 100405 (source 5–13 s), a labelled marker at `T` (source
  11 s); "Place holds" with the real model (20 holds at the clean frame ≈ 5.989 s); the owner's kinds of edits through
  the UI's service calls (a contour corrected, a hold removed, a hold added); `SaveAsAsync`, a new `ProjectService`,
  `OpenAsync`: every hold identical (id, order, contour, Lab samples, source time), the clip's range, the media path and
  size, the marker; the project opens in the Debug app with its 20 holds. Format v10; a hold is `id`, `points` (the outer
  contour, normalized, simplified), `sourceTimeTicks`, `surfaceLab`, `wallLab`.
- **Gap reported to the owner before the six cases are prepared**: the control hold has no field of its own — it is only
  the first hold of a route accepted on an empty markup (verified: the control proposal's id = holds[0]), lost if deleted
  or if the route is accepted twice; `T` and the tolerance used are not stored (`T` can be a marker, the clean frame's
  time is each hold's `sourceTimeTicks`); a silhouette is a simplified outer polygon, not a pixel mask (the algorithm's
  candidates are made the same way). Also: the project's frame rate follows the first clip (240 fps for these files) —
  the reference project should fix 30 fps first.
### D048 stage 1 — the reference project and the original control clicks (2026-10-27; no marking; D048 still Proposed)

- Project `%TEMP%\aive-d048-reference-project` (`C:\Users\Vlad\AppData\Local\Temp\aive-d048-reference-project`), built by
  the local `tests/Vision.ModelTests/ReferenceProjectBuildTests.cs`: 60 fps locked first, cases 01, 02, 03, 05, 06, 07 as
  8 s clips one after another on V1 with the owner's source ranges, two labelled markers each (clean frame, `T`); saved,
  reopened and checked — ranges, positions, `T` / `T − 5 s` through `RouteSelectionLocator` exact in ticks, the decoded
  frames (01 / 02: the source has no frame at exactly 6 s — the app takes 5.989111 / 5.999500 s, one frame before the
  research PNG made by `ffmpeg -ss`; 03–07: exactly 1.000000 s).
- The six control clicks made in the Debug app (Computer Use): `T` marker, «Разместить зацепки», one click per case on a
  hold of the route (one the owner's arrows marked), the review's first (control) proposal checked on the clicked hold,
  cancelled. The click in the tool's coordinates from the screenshot position and the Preview picture's measured edges
  (≈ ±3 px of the 3840 source). Replayed by `ReferenceControlClicksTests.cs` through `RouteSelectionService`,
  `RouteHoldFinder` (defaults) and the markup view model (the same control) into `control-clicks.json` beside the
  project: clicks, clean-frame points, control masks, reference OKLab, every parameter, source and model hashes; the
  project file never written (hash checked); README with the marking instructions and the 02 / 06 ambiguity notes.
### D048 stage 1 — baseline against the owner's reference marking (2026-10-28; production unchanged; D048 still Proposed)

- Inputs: the owner's project `%TEMP%\aive-d048-reference-project\project.json` (saved 2026-10-28 0:03; 12/13/18/16/10/19
  holds), snapshot `artifacts/d048-stage1-baseline/reference-snapshot/` (SHA-256 checked before / after); the clicks'
  manifest; algorithm sources and model files equal to the manifest's hashes; the click replay gives the manifest's clean
  frame and control point. Local `tests/Vision.ModelTests/ReferenceBaselineTests.cs`, matching by
  `scratchpad/baseline/evaluate.py` (one-to-one by IoU ≥ 0.5 at 1920×1080; merges, poor contours 0.2–0.5 and false < 0.2
  apart; the control hold excluded).
- **01, 03, 07 not compared**: their reference holds are on another source frame (+2 / +1 / +1 frames; camera motion between
  the frames ≤ 0.09 px) — the app has two frame rules (route selection: the last frame ≤ t; Preview / markup mode: ≤ t + ½
  frame). Reported to the owner with options.
- Baseline on 02, 05, 06: 36 reference holds, 18 found, 18 missed, 76 false — precision 0.19, recall 0.50; found contours
  IoU ≈ 0.95; no merges, no poor contours; per frame decode + transfer 1.2–1.3 s, encoder 0.4–0.5 s, search 16–20 s.
- Control-hold sensitivity (05, 02; the owner's holds as controls): 05 recall 0.20–0.87, precision 0.12–0.86; 02 recall
  0.17–0.92 — the route's own colour spread is of the order of τ 0.08. Report: `artifacts/d048-stage1-baseline/README.md`.

### D048 stage 1 — six-clip baseline and the new requirements (2026-10-28; production unchanged; D048 still Proposed)

- Six clips run on the exact source frames of the reference holds (01 6.022400 s, 03 / 07 1.016667 s; 02 / 05 / 06 on the
  clean frame). Decoded by the app's frame source; time equal to the holds' time in ticks. The click is transferred from
  `T` by the app's `RouteSelectionTransfer`. Camera motion clean → reference ≤ 0.09 px; control point moved ≤ 0.06 px.
  02 / 05 / 06 reproduce the previous run exactly. Local harness `tests/Vision.ModelTests/ReferenceBaselineSixClipsTests.cs`;
  results in `artifacts/d048-stage1-baseline-6clips/` (the previous artifacts untouched).
- Reference counts: 88 in total (12/13/18/16/10/19), 82 evaluated (the control's hold excluded) — this explains "12/15/9".
- Baseline (defaults): 43 / 82 found, 129 false. Recall micro 0.52 / macro 0.55; precision micro 0.25 / macro 0.27.
  Found contours IoU median 0.95. Full time 17.6–28.2 s (mean 22.2). Recall ≥ 0.8 and ≤ 20 s only on 01 and 02.
- Cause of misses: 33 / 39 holds merged into a large colour-map region of the wall or panel colour, which gets one prompt.
  The prompt cap and the colour tolerance are not the cause. When a prompt lands in a hold, it is found (43 / 45).
  τ sweep 0.06–0.14 is not a lever. The decoder is ≈ 50 ms per prompt; the encoder is ≈ 2 % of the time.
- Proposals (not implemented):
  - split regions > 4× the control hold at 0.06 and drop the grid — offline prompt coverage 0.58 → 0.87 with 45 % fewer
    prompts;
  - a relative chroma gate (≥ 0.4× the reference) — offline false 129 → 77 on the current proposals.
- Next: a one-point experiment (the split in a research copy of the search). Report:
  `artifacts/d048-stage1-baseline-6clips/README.md`.

### D048 stage 1 — split / chroma experiment (2026-10-28; research copy only; production unchanged; D048 still Proposed)

- Research copy of `RouteHoldFinder.FindAsync` in the local `tests/Vision.ModelTests/ReferenceSplitExperimentTests.cs`.
  Checked against production: the unsplit planner equals `ColorPromptPlanner.Plan` on all six frames; on 01 the copy
  reproduces `FindAsync` (117 candidates, 20 proposals).
- Variants:
  - split: regions > 4× the control mask re-split at 0.06, one prompt per part, no grid;
  - chroma gate: candidate chroma ≥ 0.4× the control's;
  - each on the same six reference frames, clicks and matching. The baseline re-run equals the saved one.
- Results (micro over 82 evaluated holds):

  | Variant | Recall | Precision | False | Full time, mean (max) |
  |---|---|---|---|---|
  | Baseline | 0.52 | 0.25 | 129 | 22.1 s (27.2) |
  | Chroma only | 0.52 | 0.36 | 77 | 22.1 s (27.2) |
  | Split only | 0.79 | 0.33 | 132 | 12.0 s (16.5) |
  | Split + chroma | 0.78 | 0.45 | 78 | 12.0 s (16.5) |

- Per-clip recall (split + chroma) 0.56–0.93; ≥ 0.8 on 02 / 05 / 07, not on 01 (0.73), 03 (0.65), 06 (0.56).
  All clips ≤ 20 s. 03 / 05 / 07: 4→11, 3→14, 12→15 found.
- Losses:
  - the gate loses one found pale hold (03, chroma ratio 0.37);
  - dropping the grid loses 2 grid-only finds (01, 05).
- Gap: 2 holds short of 0.80 micro; same-colour false proposals remain (≈ 13 per clip).
- Proposed next: a second split level at 0.04. Report: `artifacts/d048-stage1-split-experiment/README.md`.

### D048 stage 1 — second split level (2026-10-28; research copy only; production unchanged; D048 still Proposed)

- Parts still > 4× the control after the 0.06 split are split again at 0.04; no grid; chroma gate 0.4. The one-level code
  reproduces the saved split prompts exactly, and the split + chroma re-run equals the saved run.
- Offline coverage: 71 → 72 of 82 holds get a prompt (the 300 cap is not limiting).
- Full run: 64 / 82 found (recall 0.78), 77 false (was 78), precision 0.45, full time 4.5–16.2 s (mean 11.7) — no gain.
- Remaining 18 misses:
  - 10 — no prompt reaches the hold;
  - 3 — the prompt lies inside an already-found large wall or panel mask and is skipped by the finder;
  - 4 — exact mask, colour distance > τ;
  - 1 — exact mask, cut by the chroma gate (03, ratio 0.37).
- A size limit relative to the control does not separate false proposals from found ones.
- Proposed next: do not skip prompts inside found masks larger than 4× the control (targets 3 holds); separately, an
  offline chroma-gate check at 0.3. Report: `artifacts/d048-stage1-split2-experiment/README.md`.

### D048 stage 1 — prompts inside large masks, chroma gate 0.3 (2026-10-28; research copy only; production unchanged; D048 still Proposed)

- One-level split (0.06, > 4× control), no grid. "No-skip": a prompt inside a found mask is skipped only when that mask is
  ≤ 4× the control's. Chroma gate 0.3 vs 0.4 — selection only on the same candidates. The split + 0.4 re-run equals the
  saved run.
- Results (micro over 82):

  | Variant | Found | Recall | Precision | False | Full time, mean (max) |
  |---|---|---|---|---|---|
  | Split + 0.4 | 64 | 0.780 | 0.45 | 78 | 12.1 s (17.2) |
  | Split + 0.3 | 65 | 0.793 | 0.44 | 83 | 12.1 s |
  | No-skip + 0.4 | 65 | 0.793 | 0.45 | 79 | 16.8 s (19.4) |
  | No-skip + 0.3 | 66 | 0.805 | 0.44 | 84 | 16.8 s (19.4); macro recall 0.794 |

- No-skip recovers 1 hold (01), not the expected 3: the 05 hold has no prompt at one level, and in 06 the covering mask is
  ≤ 4× the control. It costs +4.7 s per route.
- Gate 0.3 recovers the 03 pale hold for +5 false.
- 03 (0.71) and 06 (0.56) stay below target. Remaining 16 misses: 11 without a prompt (colour not separable from the wall),
  4 with exact masks beyond τ, 1 skipped prompt.
- Recommendation: split + gate 0.3 as the main variant; validate on new marked clips rather than tuning further on these
  six. Report: `artifacts/d048-stage1-noskip-experiment/README.md`.

### D048 stage 1 — held-out check: preparation (2026-10-28; nothing run on the new clips; production unchanged; D048 still Proposed)

- The owner chose split (one level, 0.06) + chroma gate 0.3. It is frozen, with file hashes, in
  `artifacts/d048-stage1-heldout/PROTOCOL.md` before any preparation.
- Candidates checked by the app's own means (local `tests/Vision.ModelTests/ReferenceHeldoutTests.cs`): frame source with
  the D033 LUT, click transfer, camera motion clean → `T` ≤ 3 px, plus a visual check.
- Chosen:
  - H1–H4 — 27.09 `100628`, `101229`, `101712`, `103026`;
  - H5–H7 — 17.05 (another gym, HDR HLG) `134900`, `140610`, `133830` (replaces `140207`, where a seated person hides
    half the frame).
- Project `%TEMP%\aive-d048-heldout-project` (60 fps, 8 s clips, clean / `T` markers) built, reopened and checked; the
  manifest skeleton is in it (routes and clicks empty).
- The 17.05 clips are portrait: the app processes them at 608 × 1080. Subgroups are pre-registered in the protocol.
- Waiting for the owner's route choice (`artifacts/d048-stage1-heldout/route-choice/`).
- 2026-10-28: routes chosen by the owner:
  - H1 red; H2 yellow; H3 blue; H4 yellow; H5 purple; H6 pink; H7 green.
  - None coincides with a tuning route. SIFT / RANSAC: H2 shares the wall of tuning 03 (green route); H4 that of 02
    (blue) and 05 (muted green); different routes.
- Control clicks chosen on the frames at `T` (first named cell, centre of a hold of the route's colour). Each replayed
  through `RouteSelectionService`, `RouteHoldFinder` and the markup view model; the UI path gives the same control hold.
  All 7 masks sit on the intended single hold.
- Written to the project's `control-clicks.json` (copy in `artifacts/d048-stage1-heldout/`); `project.json` unchanged
  (`d92524f5…e2f1`).
- Debug app rebuilt from the current sources. Marking instructions are in the project folder's `README.md`.
- Waiting for the owner's reference marking.
- 2026-10-28, reference check after the owner reported the marking saved (nothing run):
  - `project.json` saved 11:34, SHA-256 `01f26f0b8edd6d28948667f2d43af6161bee516bbcaf853e1f2b7ffeb63d2103`; app closed,
    recovery folder empty.
  - Marked: H1 6, H2 13, H3 12, H4 12, H7 8 holds. Each clip on one source time, equal in ticks to the decoded clean
    frame; the control hold present (IoU ≥ 0.98); no overlapping holds.
  - **H5 and H6 have no markup.** The protocol's run is held until the owner decides (mark them, or run on five clips).
    Details: `artifacts/d048-stage1-heldout/reference-check.md`.
- 2026-10-28, the owner marked H5 and H6 (reported: H5 did not persist on the first attempt and had to be redone —
  cause unknown, possibly Ctrl+Z; a possible save gap, not investigated, production untouched).
- Reference fixed before the run: `project.json` 11:53, SHA-256 `8d270344…99ec` (copy in
  `artifacts/d048-stage1-heldout/reference-at-run/`). All 7 clips usable (6/13/12/12/7/9/8 holds), one source time each,
  equal in ticks to the clean frame.
- **The protocol's single run, done.** New test `ReferenceHeldoutTests.Run_the_protocol_on_the_heldout_reference`
  (frozen `ResearchFindAsync` via reflection; protocol hashes matched). Matching by the frozen `evaluate_split.py`
  definitions (`scripts/evaluate_heldout.py`). GPU.

  | Group | Variant (split 0.06 + gate 0.3) | Baseline |
  |---|---|---|
  | H1–H4 (27.09) | R 0.56 (22/39), P 0.24, false 68, 12.9 s mean (15.3 max) | R 0.54, P 0.20, false 85, 22.0 s (26.4) |
  | H5–H7 (17.05 HDR) | R 1.00 (21/21), P 0.62, false 13, 4.6 s | R 1.00, P 0.58, false 15, 8.0 s |
  | All 7 | R 0.72 (43/60; CI 0.59–0.81), macro 0.77, P 0.35, false 81, 9.3 s (all ≤ 20 s) | R 0.70, P 0.30, false 100, 16.0 s |

- Caveat: the reference is built from baseline proposals. The 18 holds the owner added (baseline never proposed them)
  are found 0 by baseline and 2 by the variant. H5–H7 contain no added holds, so their recall is 1.00 by construction.
- Misses (17, all H1–H4): 12 without a candidate (H3 darker-blue holds vs a light-blue control; H4 dull small yellows),
  5 beyond τ.
- 2026-10-28, colour audit (read-only; no model call, no code / test / config change):
  `artifacts/d048-colour-audit/README.md`.
  - Confirmed: the reference is the trimmed per-channel OKLab median of the eroded SAM mask; the control mask is never
    checked.
  - Confirmed: the Euclidean τ in (½L, a, b) admits a hue rotation that grows as the reference chroma falls (≈ 57° at
    C 0.084 — H2's greens at +45°; ≈ 120° at C 0.046).
  - Confirmed: one control hold can sit 0.06–0.08 from its route's median (H2, H3).
  - Confirmed: B and D falses are colour-identical.
  - Confirmed: ranking by colour distance gives precision only 0.61–0.67 at top 4–8.
  - Not supported: chalk shifting the reference (the median is robust at 15–19 % chalk pixels).
  - Proposed next: an offline hue-aware tolerance study on the saved candidate pools, compared at equal proposals
    shown, leave-one-clip-out. Awaiting the owner's approval.
- 2026-10-28, offline hue-tolerance experiment (approved; saved pools only, no model call, nothing in the app changed):
  - Variants pre-registered in `artifacts/d048-colour-audit/hue-PREREGISTRATION.md` (SHA `8119fb93…`): V0 current;
    |Δh| ≤ 45 / 30 / 20 / 15° (15 = tuning-only p95) on top of τ; hue off below C 0.025.
  - The offline selector reproduces the saved proposals exactly (order too) on 5 pools.
  - Tuning (decision set): V2 30° cuts false 83 → 66, 0 holds lost, top-6 / top-8 unchanged → promising (V1 too).
    20° / 15° lose dull holds (C ≈ 0.03) and lower top-6 → fail the rule.
  - Held-out (diagnostic): V2 81 → 59 false, 0 lost; 19 of 28 category-A falses removed. B, C, D stay. No effect in the
    17.05 hall.
  - Top-k unchanged: the removed falses were already past rank 10. Hue tolerance shortens the tail, not the head.
  - Recommendation: keep V2 as a candidate (needs new held-out data); next study is ranking. Report:
    `artifacts/d048-colour-audit/hue-experiment/README.md`. Awaiting the owner.
- 2026-10-28, offline ranking study (approved; saved pools only, no model call, nothing in the app changed):
  - Pre-registered in `artifacts/d048-colour-audit/ranking/PREREGISTRATION.md` (SHA `299defa1…`).
  - Top-8 falses are mostly category B (other routes of the same colour): 15 / 23 tuning (manual, done before the
    strategies), 14 / 21 held-out. Category A sits in the tail.
  - Features: distance to the control separates best and holds across sets (AUC 0.20 / 0.28). Score is unstable
    (0.55 / 0.69); shape features flip sign between sets.
  - 12 configs (R0 colour, R1 score, R2 colour+score, R3 proximity, R4 all three, R5 edge-last; × hue 30° off / on).
    No config passes the rule on tuning.
  - R3: top-8 found 25 → 34 (P 0.52 → 0.71) but 06 loses 2 (stretched route, control at the bottom). Held-out effect
    ±2 only; there it lifts A / D / C near the route while B drops 14 → 5. R1 (score) is worse.
  - Recommended next: connectivity-based (nearest-neighbour chain from the control) soft ranking, offline, pre-registered;
    any result needs new held-out clips. Report: `artifacts/d048-colour-audit/ranking/README.md`. Awaiting the owner.
- 2026-10-28, offline neighbour-graph ranking (approved; saved pools only; nothing in the app changed):
  - Pre-registered: `artifacts/d048-colour-audit/ranking/graph/PREREGISTRATION.md` (SHA `cba79ee2…`, verified after).
  - Graph: nodes = current proposals; edges by mask gap — G1 3-NN, G2 ≤ 2× median NN gap, G3 ≤ 3 (r_i + r_j);
    shortest path from the control; unreachable nodes in colour order.
  - Only G2 passes the rule. Tuning top-6 / top-8 +5 / +6 (P@8 0.52 → 0.65), worst clip −1, 06 unchanged; held-out
    +3 / +2, worst −1.
  - The gain comes from 02 and 03. G2 links few nodes (21 of 65 found reachable), so 06 is unchanged because it falls
    back to colour order. The "chain follows a stretched route" hypothesis is not confirmed.
  - G1 and G3 fail on 06 and 01. Chains leak through false nodes into other routes (G1 held-out: 8 of 20 top-8 falses;
    H1 example).
  - Recommendation: stop tuning on these 13 clips. Keep G2 and hue 30° as frozen candidates; next step is a new
    held-out set with a reference not drawn from the baseline's proposals. Report:
    `artifacts/d048-colour-audit/ranking/graph/README.md`. Awaiting the owner.
- 2026-10-28, independent validation plan (nothing run or cut; nothing in the app changed):
  - Plan: `artifacts/d048-colour-audit/independent-validation/PLAN.md`. Compares V0 (current), V1 (hue 30°),
    V2 (G2 ranking), V3 (both), all offline on one saved pool per clip.
  - Owner-made reference marked before any proposal (manual D034 mode; ambiguous holds on a V2 copy of the clip);
    success / regression criteria and the decision table fixed in advance.
  - Inventory of `D:\Времянка для монтажа\Куча сырья` (53 files, 7 dates):
    `independent-validation/inventory/README.md`.
    - Used by name: six 17.05 clips and `VID_20251223_193501`.
    - Used under other names (E1 c7–c11, matched by SIFT): `video_20260808_093838`, `094316`, `094833`, `095204`,
      `102449`, `103954`.
    - Doubtful: `video_20260517_125049`.
  - Pilot candidates N1–N8 come from 5 dates / about 6 halls; no wall overlap with the 13 used clips. No HDR is
    available outside the used 17.05 hall. Awaiting the owner's approval.
- 2026-10-28, the owner approved the plan with 7 clips: `VID_20251217_195949`, `video_20260626_135453`,
  `video_20260808_100241`, `video_20260808_100519`, `VID_20251018_174046`, `VID_20251211_191204`, `VID_20251223_195009`.
  - The two new clips are unused: no name match, no E1 match, no wall overlap.
  - Window check by app code (new local test `IndependentValidationWindowTests`; no hold search; videos untouched):
    `artifacts/d048-colour-audit/independent-validation/windows/README.md`; previews in `previews/`.
    - The three vivo clips are steady (105–922 usable T).
    - All four Huawei clips are hand-held: 0 T pass the plan's ≤ 3 px rule, 6–56 pass the app's own rule (transfer ok,
      motion reliable). `195009` is also short (13 s), with the climber covering the route all the time.
  - Awaiting the owner's decision on the hand-held clips (relax §1.2 to the app's rule or replace); the project is not
    built yet.
- 2026-10-28, the owner amended the pilot: one frame per clip, no click transfer.
  - Frames chosen by sharpness, motion and occlusion: I1 `195949` 52.50 s, I2 `135453` 60 s, I3 `100241` 115 s,
    I4 `100519` 540 s, I5 `174046` 1.75 s, I6 `191204` 49.75 s, I7 `195009` 11.75 s. All 7 usable; the reserve
    `202440` was not needed.
  - Marking project `%TEMP%\aive-d048-iv-reference` built by the new local test `IndependentValidationProjectTests`
    (app services, reopened and checked, marker = frame in ticks). SHA `11d86e26…0df1`.
  - Screenshots with grids and route suggestions: `artifacts/d048-colour-audit/independent-validation/marking/`.
  - Two failed build attempts (`%TEMP%\aive-d048-iv-project`, `aive-d048-iv-marking`; bad input paths) are left
    untouched.
  - No search run. Waiting for the owner's manual reference (manual mode only).
  - Correction: «Разметить зацепки» shows D047 automatic proposals (all holds, any colour) unless the checkbox
    «Предлагать зацепки автоматически» (on by default, not persisted) is cleared first. The instructions were fixed.
  - The owner marked all 7 manually.
  - Check: 24 / 20 / 18 / 13 / 9 / 8 / 12 holds, one source time per clip. In I3–I7 that time is 1–3 frames later
    than the build-time decode; the run will decode at the holds' time and check it in ticks.
  - Ambiguous: I4 #12, I6 #4 (partial contour), I7 #2, #3, #10; plus I4 F5, a hold missing from the reference.
    Open questions: I4 #1 and #13.
  - Candidate snapshot `reference-check/project-at-check.json` SHA `3d594785…936a`. Waiting for the owner's
    confirmation before fixing the reference and running; no search run.
- 2026-10-28, the owner confirmed the reference. Rules frozen in `independent-validation/run/FROZEN.md`:
  - control point = innermost point of the largest non-ambiguous reference hold;
  - ambiguity / F5 neutral rule.
- One search per frame by the new local test `IndependentValidationRunTests`: frozen split search, frame = reference
  time in ticks (requested at +1 tick). Observation: `RouteSelectionFrameSource` can return an earlier frame for a
  time stored by the markup window (tick rounding). Not fixed.
- V0–V3 offline on the one pool (`run/scripts/compare.py`), primary count:

  | | Found | False | Top 8 |
  |---|---|---|---|
  | V0 | 56 / 93 | 73 | 31 / 20 |
  | V1 | 56 | 57 (−22 %) | unchanged |
  | V2 | 56 | 73 | 30 / 21 |
  | V3 | 56 | 57 | 30 / 21 |

  - Verdict per PLAN: V1 success; V2 and V3 not.
  - I3 (orange on orange plywood) is the main failure: 2 / 17, no prompts reach the small holds.
  - I6: the control rule hit a bolt-on hold on the volume.
  - Times 2.3–13.4 s.
  - Report: `independent-validation/run/README.md`.
- 2026-10-28, research on alternatives (no download, install or run; app and Git untouched; I1–I7 not used):
  `artifacts/d048-alternatives/README.md`.
  - Verified: Climbnet (Mask R-CNN, Apache-2.0, abandoned since 2020-05).
  - Verified: ClimbInst is a dataset only (SAM 3 masks, CC BY-NC-SA per a third party, no weights).
  - Verified: YOLO hold detectors are AGPL; `yolov8n-freeclimbs` ships ONNX.
  - Verified: SAM 3 is gated, 0.9 B params, Python 3.12 / PyTorch / CUDA 12.6, SAM License.
  - AoP-SAM and UOIS-SAM have no code or weights. "BoulderNet" and "YOLOv11 climbing-holds-detector" have no primary
    source.
  - Recommendation: keep the architecture and replace only the prompt source. First experiment: YOLO ONNX boxes as
    prompts for our SAM 2.1 vs the colour map, on 5–6 new owner-marked frames (pool recall, small holds, V1 after).
    SAM 3 is a second phase after approval. Awaiting the owner.
- 2026-10-28, YOLO-prompt experiment approved.
  - Model `yolov8n-freeclimbs-detect-2-fp32.onnx` (13.7 MB, SHA `259d1776…0ed1`, AGPL) downloaded to the session
    scratchpad. Loads in the existing r1-venv (onnxruntime-directml 1.24.4): in 1×3×2560×2560, out 1×5×134400, no new
    dependencies; checked on a dummy input only.
  - Protocol frozen before marking: `artifacts/d048-alternatives/yolo-prompts/PROTOCOL.md` (SHA `e24990fc…457f`).
    - G0 colour map vs G1 YOLO box centres vs G2 2×2 tiles (G0 prompts); one shared control / reference colour.
    - Metrics: pool recall, pool recall for small holds (< 0.05 % of frame), after-V1 recall / false, Δ pp, Δ false %.
    - go / no-go: +15 pp pool or small ×2, false ≤ 1.2×, ≤ 20 s per frame.
  - New frames J1–J6 from unused clips (5 halls). Marking project `%TEMP%\aive-d048-yolo-reference` (SHA in
    `marking/project-at-build`). No recognition run on them. Waiting for the owner's manual reference.
  - Owner marked J1–J6: 17 / 24 / 9 / 7 / 10 / 14 holds, one time per clip; 13 small holds in total.
  - Candidate snapshot `yolo-prompts/reference-check/project-at-check.json` SHA `d1d55f2e…7529`.
  - Open questions to the owner: J2 #17 (A2, contour at the frame edge); the ambiguous list (none given).
  - Risk reported: the frozen control rule picks a volume with bolt-ons in J2 and J4.
  - Waiting for confirmation before fixing the reference and running.
  - Owner confirmed (no ambiguous holds). Reference fixed (`run/FROZEN-REFERENCE.md`).
  - Technical fix to the control rule before the run: the frame edge counts as outside. Pilot points unchanged.
  - Run with the new local test `YoloPromptExperimentTests`. The loop copy reproduced G0 on all frames; the detector
    saw byte-identical pixels.

    | | Pool | Small | After V1 found / false | Time max |
    |---|---|---|---|---|
    | G0 | 47 / 75 | 4 / 12 | 36 / 96 | 9.7 s |
    | G1 YOLO | 69 / 75 (+29.3 pp) | 10 / 12 | 36 / 98 | 20.3 s (J1) |
    | G2 tiles | 47 / 75 | 4 / 12 | 35 / 98 | — |

  - Verdict per protocol: G1 uncertain (time > 20 s on J1); G2 no-go.
  - The G1 gain comes almost entirely from J2, where the control mask hit a red bolt-on on a blue volume (control IoU
    0.07; J4 too). With correct controls the pools are equal (42 / 46; small 6 vs 4).
  - After-V1 recall is unchanged everywhere: the colour selection (colour ≥ τ) is now the bottleneck.
  - Recommended next: the control-mask choice on volumes, and the route colour from more than one hold. Report:
    `artifacts/d048-alternatives/yolo-prompts/run/README.md`.
- 2026-10-28, analysis of route colour (A) and control mask (B). No model run, no tuning, app untouched:
  `artifacts/d048-control-colour/README.md`.
  - Route mode picks the highest-score offered SAM mask silently; there is no alternative cycling (that exists only in
    manual markup). The route colour = one mask's trimmed median, never updated in the review.
  - Diagnostics on saved pools:
    - type B (mask on a bolt-on): J2, J4, I6. The volume mask exists in the pool in I6 and J4 (score 0.97–0.98).
    - type A (atypical, lighter control): J5, I7, J3.
  - Oracle-colour bound: J G0 36 → 44 found, false 96 → 25; G1 pool 36 → 53; I 56 → 67.
  - Proposed, awaiting approval:
    - colour variants A1 (5 nearest accepted), A2 (2τ window), A3 (user-added holds update the colour, UX);
    - mask options B1 (flag nested + contrasting mask, user chooses) vs B2 (auto larger);
    - experiments: B diagnostic (dump the 3 masks at the control points — needs a model run on used frames); A
      diagnostic offline; then one new owner-clicked frame set for both.
- 2026-10-28, product decision (owner): manual markup stays the main scenario; «Разметить зацепки» stays;
  «Разместить зацепки» is hidden; nothing removed.
  - UI change: `src/UI/Views/Panels/InspectorView.axaml`, the button's `IsVisible="False"` (was `"{Binding !IsActive}"`)
    with a comment. Command, services, review panel and tests untouched.
  - App build: 0 errors, 0 warnings. `UI.Tests` 942 / 942 passed.
  - Offline A1 / A2 (pre-registered `artifacts/d048-control-colour/a-offline/PREREGISTRATION.md`, SHA `227425c5…`):
    J-G0 + I, 167 holds.

    | | Found | False | Manual work |
    |---|---|---|---|
    | A0 | 92 | 152 | 227 |
    | A1 | 103 | 160 | 224 |
    | A2 | 104 | 206 | 269 |

    Neither passes the rule (needed +17 and less work): do not continue in this form. Type B frames are not fixed by A,
    as expected.
  - Research summary: `docs/HOLD_AUTO_DETECTION_RESEARCH.md`.
  - Stage B (dump the 3 SAM masks at the control points) is planned there, not run. Awaiting the owner.
- 2026-10-28, stage B run (approved).
  - Pre-registered `artifacts/d048-control-colour/b-masks/PREREGISTRATION.md` (SHA `949c7b3c…`); new local test
    `ControlMaskAlternativesTests`; 20 points, 13 s, GPU.
  - Type B = I6, J2, J4. The volume mask is among the three SAM masks (IoU 0.88–0.98) but scores 0.04–0.20 and is not
    offered by D034. The B1 flag hit 0 / 3, with 0 false alarms.
  - Criterion failed: do not continue B1 in this form. Only a user choice of the contour remains (product decision).
  - Report: `b-masks/README.md`; research doc §8 updated.
- 2026-10-28, owner decision: automatic hold detection research is **paused / deferred**.
  - Manual markup stays the main scenario. A1 / A2 and B1 did not meet their criteria; no more threshold tuning on the
    used frame sets.
  - A user choice of the alternative mask remains a separate product decision, not implemented.
  - All code, services, tests and artifacts are kept.
  - The second command's caption was renamed «Разместить зацепки» → «Авторазметка» (en «Place holds» → «Auto
    markup»): values of `Holds_PlaceHolds` in `Strings.ru.resx` / `Strings.resx` only. The button stays hidden; the
    command name is unchanged.
  - Research doc §1, §9, §11 updated.
- 2026-10-28 — **D048 approved by the owner, as implemented.**
  - Stage 1: paused / deferred; «Авторазметка» hidden.
  - Stage 2: done.
  - Stage 3: done, strip variant B.
  - Implementation aligned with the decision: `TimelineViewModel.SegmentsInTemplate` now **on by default** (variant B);
    the Debug switch («Сегменты в плашке», en «Segments in Boulder», «(прототип)» dropped) turns back to the lane.
  - `OverlayStripGestureUiTests`: the lane tests set the lane explicitly; a check that variant B is the default.
  - Docs: DECISIONS.md D048 status, `docs/DEVELOPMENT_PLAN.md`, `ROADMAP.md` rows D048-1…3,
    `docs/HOLD_AUTO_DETECTION_RESEARCH.md`.
- False proposals, by eye: A colour 28, B same colour / other route 24, C non-holds 14 (floor, lights, fan, people),
  D markers 10 (H7 triangles), unclear 5.
- Report: `artifacts/d048-stage1-heldout/run/README.md`. Further research awaits the owner's go-ahead.
### Hold tracking — camera motion compensation (R2 → E; in progress)

- 2026-10-27 — implementation started on `feat/hold-tracking` (from `8e2ebc6`), by the product owner's instruction; the
  plan found: `docs/DEVELOPMENT_PLAN.md` "R2 → E" (E: outlines follow the camera in the Preview and the export
  identically, a manual correction when the tracking is wrong, D036's animation unchanged) and the R2 research with the
  owner's decisions R-1…R-9 (`docs/PHASE_HOLD_TRACKING.md`, revision 4; copied into this branch). Discrepancy recorded:
  `DEVELOPMENT_PLAN.md` / `ROADMAP.md` still say "R2 → E not started", and no DECISIONS record exists for E.
  - Done (steps S5–S6 of the research plan): Core `Motion/` (transform, track, estimator, fits, range), the outline's
    per-frame mapping by the shown frame's timestamp in the shared draw plan, `CameraMotionCoordinator` (background
    analysis, derived data, no format change), the Preview and the export preflight wired (`HoldTrackingPending`), the
    message in en + ru. Architecture: `ARCHITECTURE.md`, "Hold tracking".
  - Tests: `tests/Core.Tests/CameraMotionTrackTests.cs`, `CameraMotionEstimatorTests.cs` (synthetic wall: ≤ 0.5 px,
    a climber ignored, similarity vs homography, an unrelated frame unreliable, determinism),
    `HoldTrackingCompositionTests.cs`, `HoldTrackingPreflightTests.cs`.
  - Real clips: `tools/hold-tracking-check/` (the product's estimator and the app's ffmpeg decoder, 960 px, a sample every
    0.1 s) on the owner's 2026-09-27 session (16 clips) and the HDR pilot, two windows each (reference 0.5 s, 0.5–9 s;
    reference 6 s, 6–14.5 s); numbers in `tools/hold-tracking-check/results/summary-2026-10-27.txt`. 15 of 16 session
    clips and the pilot: 0 unreliable frames in both windows; the model chosen per clip — similarity 9 + 10, homography
    6 + 5 (similarity p95 > 6 px), plus the pilot (a lens switch, zoom ≈ 0.55, shift up to 208 px) on the homography; the
    camera moved up to 125 px (window 0.5–9) and 55 px (6–14.5) at 1920 scale; the chosen model's error on the wall points
    (median / p95, worst frame): similarity ≤ 1.2 / 4.4 px, homography ≤ 0.7 / 1.4 px (the pilot 1.3 / 2.6). The hand-held portrait clip 104651: 57–62 of 75 frames unreliable — its
    contours are hidden there, never drawn off the holds. ≈ 20–35 ms per frame (90 ms on 104651), 3–5 s per 8.5 s window
    including the decode. Visual check: contours of the route on 100405 at 14 s on the holds; the pilot's reference frame
    warped by the track overlays the frame after the zoom without ghosting.
  - 2026-10-27 — the remaining E items within the constraints (no format change, no persistence, thresholds 3 / 6 px and
    hiding unchanged): the Inspector's tracking state (analysing / fixed to the wall, with the share of hidden frames /
    failed / off) and the minimal manual correction — "Follow the camera" per clip (off: the contours as marked in the
    Preview and the export alike, the export waits for nothing) and "Retry" after a failed analysis; session state, no Undo
    step. The coordinator's worker now always hands over when work arrived while it finished (found by the new tests);
    `PreviewViewModel` unsubscribes on release. Strings en + ru. Tests: `tests/UI.Tests/HoldTrackingUiTests.cs` (5), the
    coordinator tests on a single UI-thread stand-in (`TestUiThread.cs`) — 10 / 10 stable over 10 runs; UI.Tests 909 / 909,
    Core.Tests 1359 / 1359; Release build `-warnaserror` 0 / 0.
  - 2026-10-27 — the product owner's manual check in the live Release application built from `C:\AiVideoEditor-tracking`
    (a fixture project, outside the repository, written by the app's serializer: clip 100405 with the R2 research's route
    marked on the frame at 6 s and animated (D036) from 6 s; the hand-held clip 104651 with three test contours):
    - PASS: the test project opens; the tracking states in the Inspector are shown correctly; on clip 100405 the hold
      outlines are shown and follow the camera; "Follow the camera" off and on again works; on clip 104651 (many
      unreliable frames) the outlines behave as expected; the export completed; the tracking lines are in the log.
    - NOT RUN: an export started while a clip's tracking analysis is running (the `HoldTrackingPending` refusal);
      "Retry" after a real analysis failure. Both are covered by automated tests only.
    - Quality note (not blocking this stage): on clip 100405 the hold set mixed pink and orange holds of close hues. The
      set came from the R2 research's variant-B prototype (colour selection; not product code, not part of this stage) —
      recorded as a separate future task: accuracy of the hold selection and its manual correction. The colour selection
      was not changed.
  - Open: persistence across sessions and a key-frame correction (both need stored data — D-7, to be agreed with Phase
    Coros); the agreed thresholds (D-15) and the details on unreliable frames (D-9: now hidden, no fade); the owner's
    check in the real app and a manual test plan; occlusion stays a separate later stage.

### Phase 31 — Automatic hold proposals (D047 approved 2026-10-25; technically complete 2026-10-26)

- 2026-10-24 — Step D.0 (specification only; no product code; conditional GO accepted):
  - Prepared the specification DECISIONS.md D047 on the basis of D042, D034–D036, the R1 results and the project
    architecture.

- 2026-10-25 — D047 approved by the product owner with clarifications:
  - Performance: ≤8 s on a 4K frame is the acceptance criterion; ≤5 s is desired but not a blocker.
  - Refinement runs automatically after Accept; on failure the user is informed and no incorrect Hold is created.
  - Proposal pass resolution is the internal default 1920×1080; no 720p/1080p user setting in Phase 31.
  - Scope unchanged: optional automatic hold proposals on the first markup frame of a clip; ranked accept / reject /
    accept-all / reject-all UI; full-resolution refinement; existing D034 manual flow preserved.
  - Default proposal pass: 1920×1080, 16×16 grid, SAM 2.1 Large ONNX; efficient duplicate suppression; top-30 proposals
    shown by default (10–100 configurable per session).
  - Quality target orientir: ≥45 % recall on E1 at IoU≥0.50.
  - Acceptance criteria: end-to-end scenario works on owner footage; accepting a single proposal and accept-all are each
    one Undo step (accept-all = one step for the batch); reject/reject-all discard ephemeral proposals and are not Undo
    steps; refinement failure does not create an incorrect Hold; manual D034 flow unchanged; accepted proposals become
    valid `Hold` entities with Preview/export parity; `project.json` v9 round-trip unchanged; D039 localization for all
    new strings.
  - Non-goals: no new model, no camera tracking/occlusion (R2/E), no multi-frame proposals, no persistent proposal state,
    no `project.json` format change, no change to D034–D036 hold rendering/animation rules.
  - Manual test plan: `docs/PHASE31_MANUAL_TEST_PLAN.md`.
  - Implementation steps: `docs/DEVELOPMENT_PLAN.md`, "Phase 31 — Automatic hold proposals: steps".

- 2026-10-25 — Step 31.1 complete (Core proposal types, `IHoldProposalService`, pipeline, unit tests with fake backend):
  - Added `src/Core/Holds/HoldProposal.cs` — `HoldProposal`, `ProposalPipelineOptions`, `ProposalGenerationResult`.
  - Added `src/Core/Interfaces/IHoldProposalService.cs`.
  - Added `src/Core/Holds/HoldProposalService.cs` — pipeline: grid generation, prediction per point, `HoldCandidateRules`
    filtering, greedy NMS by approximate mask IoU, ranking by score, top-N return. Includes mask-to-contour tracing,
    Douglas-Peucker simplification and polygon centroid.
  - Added `tests/Core.Tests/HoldProposalServiceTests.cs` — 26 unit tests with a fake `IHoldFrame` covering grid generation,
    options validation, end-to-end pipeline, NMS, ranking, MaxProposals limiting, contour extraction, centroid, cancellation.

- 2026-10-25 — Step 31.2 complete (proposal generation at downscaled resolution; integration with existing decoder and
  `OnnxHoldSegmentationService`):
  - Added `src/Core/Interfaces/IHoldProposalGenerator.cs` and `src/Core/Holds/HoldProposalGenerator.cs` — orchestrates:
    decode the markup frame at 1920×1080 (preserving aspect ratio via `VideoDecodeRequest.MaxWidth/MaxHeight`), encode +
    run the proposal pipeline through `IHoldSegmentationService`/`IHoldProposalService`, return ranked proposals.
  - Added progress reporting (0 → 0.25 → 0.35 → 1.0) and `CancellationToken` propagation through all phases.
  - Error handling: `VideoDecodeException` on decode failure; `InvalidOperationException` when the asset has no metadata
    or the segmentation service reports the model is not ready; empty proposals returned as a valid empty result.
  - Registered `IHoldProposalService` and `IHoldProposalGenerator` in DI (`src/App/Composition/ServiceCollectionExtensions.cs`).
  - Added `tests/Core.Tests/HoldProposalGeneratorTests.cs` — 8 integration tests with fake decoder, segmentation service
    and proposal service: decode at proposal resolution, progress order, decoder failure, model failure, empty result,
    cancellation, request bounds (1920×1080), coordinate mapping to source space.
  - Performance: measured ffmpeg decode of one 4K 60 fps frame to 1920×1080 at ~0.5 s. The R1 1080p/16×16 baseline
    gives ~16.5 s/frame total (median encode 0.3 s, decoder loop 5.9 s, NMS 7.6 s, harness-only reference match 2.4 s).
    A full end-to-end measurement on 4K footage requires the UI layer (Step 31.4/31.6) to feed a real clip/asset and is
    deferred to the manual test phase.
  - Build `dotnet build AiVideoEditor.sln -c Release -warnaserror`: 0 warnings, 0 errors.
  - Full test suite: 4562 passed / 2 skipped / 0 failed.
  - Added `src/Core/Holds/HoldProposalGenerator.cs` error string to the localization allowlist
    (`tests/UI.Tests/Localization/untranslated-allowlist.txt`) pending final UI localization in Step 31.4/31.7.

- 2026-10-26 — Step 31.3 complete (full-resolution refinement of accepted proposals):
  - Added `src/Core/Interfaces/IHoldProposalRefiner.cs` and `src/Core/Holds/HoldProposalRefiner.cs` — re-decodes the markup
    frame at the asset's full display size, re-prompts SAM 2 at the proposal's normalized centroid, selects the best mask
    with `HoldCandidateRules`, traces the contour with `MaskContour.Outer`, samples colours with `HoldColorSampler` and
    returns a valid `Hold`.
  - Coordinate mapping uses the decoded full-resolution frame's actual pixel dimensions, so portrait, landscape and
    non-standard aspect ratios stay in display-oriented source space (D019/D034).
  - Error handling: on failure the result has `Hold = null` and an `ErrorMessage`; no incorrect `Hold` is created.
    Empty/invalid masks are reported as failure; decoder and model exceptions propagate.
  - Added localized user-facing strings in `src/Core/Localization/Messages.resx` and `.ru.resx`:
    `Holds_NoFrameProduced`, `Holds_RefinementFailed`, `Holds_RefinementFewPoints`, `Holds_RefinementInvalid`.
  - Registered `IHoldProposalRefiner`/`HoldProposalRefiner` in DI (`src/App/Composition/ServiceCollectionExtensions.cs`).
  - Added `tests/Core.Tests/HoldProposalRefinerTests.cs` — 9 unit tests with fake decoder/segmentation backend covering:
    successful refinement, coordinate transform (landscape/portrait/non-standard aspect), empty mask, model error, decoder
    error, cancellation and progress reporting.
  - Smoke test: one 4K 60 fps frame refined at full 3840×2160 resolution completed in ~6.75 s using the pinned SAM 2.1
    Large ONNX model and the existing `FfmpegVideoDecoder`. This is a single-frame data point, not the broad end-to-end
    measurement planned for Step 31.6.
  - Build `dotnet build AiVideoEditor.sln -c Release -warnaserror`: 0 warnings, 0 errors.
  - Full test suite: 4579 passed / 2 skipped / 0 failed.

- 2026-10-26 — Step 31.4 complete (proposal review UI / ViewModel; accept/reject/accept-all/reject-all; automatic refinement):
  - Added `IHoldProposalRefiner.RefineBatchAsync` and `HoldProposalRefiner.RefineBatchAsync` — one full-resolution decode +
    encode, then re-prompt at each accepted proposal's centroid; results ordered like the input.
  - Added `ITimelineEditService.AddHolds` and `TimelineEditService.AddHolds` — adds several valid holds in a single Undo step;
    invalid / null / duplicate holds are skipped; empty or all-invalid input is a no-change.
  - Extended `HoldMarkupViewModel` with proposal review state (ranked list, selection, progress, generation/refinement flags),
    `AcceptSelectedProposalCommand`, `RejectSelectedProposalCommand`, `AcceptAllProposalsCommand`, `RejectAllProposalsCommand`,
    unified `ConfirmOrAccept` / `RejectOrDelete` / `NextItem` / `PreviousItem` handlers, and automatic proposal generation on
    entering markup mode for a clip without holds.
  - Added proposal overlay drawing in `HoldMarkupOverlay` (translucent dashed contours; selected proposal highlighted).
  - Added the proposal review panel to `InspectorView.axaml` (toggle, progress, ranked list, accept/reject/accept-all/reject-all).
  - Wired proposal-aware shortcuts in `ShortcutRouter` (Enter/Delete/Tab/Shift+Tab/Ctrl+A/Ctrl+D).
  - Added localized user-visible strings in `src/UI/Localization/Strings.resx` and `.ru.resx` for the proposal UI and status messages.
  - Added `tests/UI.Tests/HoldMarkupProposalUiTests.cs` — 11 tests covering generation, ranked display, accept/reject,
    accept-all/reject-all, Undo semantics, visible-list limit, click-to-select, shortcuts and refinement failure.
  - Added `TimelineEditService.AddHolds` tests in `tests/Timeline.Tests/HoldMarkupEditTests.cs`.
  - Updated `untranslated-allowlist.txt` with the new "Add Holds" undo description.
  - Build `dotnet build AiVideoEditor.sln -c Release -warnaserror`: 0 warnings, 0 errors.
  - Full test suite: 4615 passed / 2 skipped / 0 failed.

- 2026-10-26 — Step 31.5 complete (integration with the manual D034 flow and project mutation):
  - Entering markup mode on a clip without holds offers proposals; on a clip with holds it skips generation.
  - Rejected proposals and cancelled generation leave the project unchanged (no Undo step, no persisted state).
  - `HoldMarkupRules.MaxHolds` is enforced by `AddHolds` and by the accept-all refinement path.
  - Added integration tests for skip-on-holds, persistence-of-rejection, cancel-during-generation and the existing manual
    click flow after rejecting all proposals.
  - Build `dotnet build AiVideoEditor.sln -c Release -warnaserror`: 0 warnings, 0 errors.
  - Full test suite: 4617 passed / 2 skipped / 0 failed.

- 2026-10-26 — Step 31.6 (manual test plan, quality check and performance optimization; headless surrogate):
  - Environment: development machine (AMD Ryzen 7 7800X3D, GeForce RTX 4070 SUPER), pinned SAM 2.1 Large ONNX model in
    `%LOCALAPPDATA%\AiVideoEditor\models\sam2.1-large\`, real E1 4K clip and a 1080p clip.
  - Created `tests/Vision.ModelTests/Phase31ManualSurrogateTests.cs` — a headless surrogate that drives
    `HoldMarkupViewModel` and `HoldProposalGenerator` with the real decoder, segmentation service, generator and refiner.
    Added `ProposalGenerationDiagnostics` timing breakdown to `ProposalGenerationResult`.
  - Profiling showed the prediction loop dominates (ONNX decoder + upsample + contour extraction), not video decode or NMS.
    Decoder batching is not viable: the exported SAM 2.1 decoder returns only one set of three masks per multi-point prompt,
    so batched points are treated as a single combined prompt and produce wrong proposals.
  - Quality comparison on the E1 set at 1920×1080 (R1 harness, same reference masks for all grid sizes):
    | Grid | Recall (E1, IoU≥0.5) | Precision | Median decode | Median proposals |
    |---|---|---|---|---|
    | 16×16 | 51.8 % | 10.1 % | 5201 ms | 112 |
    | 15×15 | 53.7 % | 11.0 % | 4377 ms | 110 |
    | 14×14 | 45.1 % | 10.4 % | 3975 ms | 95 |
    | 12×12 | 36.6 % | 10.2 % | 2761 ms | 75 |
  - **Decision:** change the default prompt grid from 16×16 to 15×15. It is faster than 16×16, improves recall on E1, and
    meets both the ≤8 s acceptance criterion and the ≥45 % recall orientir. The 16×16 R1 baseline is kept as historical
    context in DECISIONS.md D047.
  - Performance after the grid change (Release, DirectML, surrogate, warm proposal pass unless noted):
    - 4K E1 clip `clips/12x10/1014(6).mp4` (3840×2160): model cold start 3.91 s, proposal pass cold 8.72 s, proposal pass
      warm 7.46 s (generator) / 8.33 s (`HoldMarkupViewModel` end-to-end), accept-all refinement for 30 proposals ~2.84 s.
    - 1080p clip `Phase28_Step28.1/s1_same_wall_horizontal.mp4` (1920×1080): proposal pass warm 6.53 s (generator) /
      6.80 s (`HoldMarkupViewModel`).
  - The **≤8 s criterion is met for both 4K and 1080p** on the development machine. The ≤5 s aspirational is not met on 4K
    (7.46 s generator, 8.33 s ViewModel), but it was explicitly non-blocking.
  - **Defects found and fixed during 31.6:**
    - `HoldMarkupViewModel.AcceptAllProposalsAsync` was refining the full generated `_proposalSource` instead of only the
      visible `Proposals`. Fixed to refine only the shown top-N proposals, matching D047's "accept-all accepts only the
      shown proposals" clarification. Verified by the surrogate and by `tests/UI.Tests/HoldMarkupProposalUiTests.cs`.
    - `src/UI/Views/Panels/InspectorView.axaml` is the only text file in the repository with CRLF line endings in the
      index (`i/crlf`). This caused `git diff --check` to flag every changed line in the file as "trailing whitespace".
      Added `.gitattributes` with `src/UI/Views/Panels/InspectorView.axaml whitespace=-trailing-space` as a targeted
      workaround so the diff stays reviewable and `git diff --check` passes. The proper long-term fix is to renormalize
      the file to LF (requires a commit).
    - `src/Core/Holds/HoldProposal.cs` was accidentally corrupted during local whitespace experiments (escaped parens and
      trailing spaces on `Validate()`). Restored to valid C#.
  - Automated checks PASS: default top-30 limit, accept-all batch length equals shown proposals, Undo removes the whole
    batch, Redo restores it, save/reload keeps accepted holds in `project.json` v9, rejected proposals are not persisted,
    and the existing manual D034 flow remains available after rejecting all proposals.
  - **NOT RUN — require the product owner's own footage and/or manual UI actions (Computer use unavailable):**
    `docs/PHASE31_MANUAL_TEST_PLAN.md` A1–A10 (proposal generation UI, drawing, shortcuts, accept/reject/accept-all/reject-all,
    empty-state and cancel), B1–B5 (interaction with the manual D034 flow), C2–C4 (recall, precision and contour quality by
    eye), E1 (Preview vs export parity by eye), E2 (Russian labels by eye).
  - Gates: `dotnet build AiVideoEditor.sln -c Release -warnaserror` 0 warnings, 0 errors; full suite
    4597 passed / 2 skipped / 0 failed (one unrelated `MediaBrowserThumbnailTests` flake failed on the first parallel run
    and passed on rerun); `tests/Vision.ModelTests` surrogate 3 passed / 0 failed. The 2 skipped are the opt-in 4K
    `ExportParityScaledTests` without `AIVE_HEAVY_TESTS=1`.

- 2026-10-26 — Step 31.7 (final verification and closeout):
  - Verified implementation against DECISIONS.md D047: proposal scenario, grid/NMS/ranking, accept/reject/accept-all/reject-all,
    full-resolution refinement, Undo semantics, D034 flow preservation, `project.json` v9 compatibility, D039 localization,
    and performance criteria.
  - Final gates: `dotnet build AiVideoEditor.sln -c Release -warnaserror` 0 warnings, 0 errors; full suite 0 failed /
    2 skipped; `git diff --check` 0 errors (`.gitattributes` workaround for the CRLF-in-index anomaly in
    `src/UI/Views/Panels/InspectorView.axaml`); `project.json` v9 round-trip covered by surrogate D2; Preview/export parity
    unchanged because accepted proposals become normal D034 holds.
  - Documentation synchronized: `DECISIONS.md` D047, `ROADMAP.md`, `docs/DEVELOPMENT_PLAN.md`, `progress.md`,
    `docs/PHASE31_MANUAL_TEST_PLAN.md`.
  - **Status: Phase 31 technically complete.** Full user acceptance remains pending the interactive A/B/E checks listed in
    `docs/PHASE31_MANUAL_TEST_PLAN.md`.

### Phase 29 — Visual templates and the music scenario (merged 2026-10-22, PR #30, `e28a9d3`)

- 2026-10-21 — after the merge: `origin/main` verified (the merge commit, both parents, `ebdbad9` and `3c45c9d` in its
  history, the tree equal to `git merge-tree` of the parents and to `ebdbad9`'s tree); a first sketch of Phase C (five colour
  effects) proposed; **the product owner replaced it**: five visual templates made for bouldering videos (REC / Camcorder,
  VHS, Competition overlay, Highlight, WASTED) and an audit of the existing music path with no new audio functions.
- 2026-10-21 — Step 29.0 (documentation only): the branch; D045 (draft: the audit of `4f0e66a`, the brief, the research,
  the architecture proposal — a template clip on a video track, a treatment pass of everything below and graphics in the
  shared draw plan, a built-in sound span —, the fields, the music audit, the steps, the acceptance criteria, the questions,
  the risks); DEVELOPMENT_PLAN (C refined, the steps 29.0–29.6); ROADMAP (Phases 27 / 28 merged, Phase 29 current); the
  manual plan's skeleton with the music audit (part B: inputs, objective defect criteria, B1–B10); `docs/README.md`. No
  product code.
- 2026-10-21 — Step 29.1 (research and prototypes; no product code):
  - Research: two World Climbing broadcasts (Seoul 2025 World Championships boulder final, Innsbruck 2026 boulder final)
    examined frame by frame in the built-in browser (cookies declined), the 2025 scoring rules read (D045 §2); local frame
    references in `VideosForTest/Phase29_Step29.1/research`. No published description of the graphics package was found.
  - A scratch harness (`VideosForTest/Phase29_Step29.1/harness`, a console project referencing Core, UI and Vision; excluded
    from git with `VideosForTest/`): hold contours from the real SAM 2.1 model on the GPU (five holds of the black route on
    the horizontal wall, five on the vertical overhang — the markup's own mask choice and contour tracing), each frame drawn
    by the app's `CompositionPainter` with D036's default appearance of the holds, then the template's pixel pass and its
    graphics, encoded by ffmpeg with the clip's sound (+ the WASTED sting, synthesised by the harness).
  - Rendered (`VideosForTest/Phase29_Step29.1/out`, 60 fps, 8.5–9 s each): REC, VHS, Competition (full and minimal
    fields), Highlight — horizontal and vertical; WASTED horizontal with the sound and muted, vertical with the sound. Two
    prototype defects found by Claude's review and fixed before handing over: the condensed font stretch broke the letter
    spacing (Highlight, WASTED — regular stretch used), the name lost its space and an empty name left an empty row
    (Competition).
  - Costs (Ryzen 7 7800X3D, 1080p frames): the app's frame + outline 9.1–10.4 ms; VHS pass 4.8–4.9 ms; WASTED pass ≈ 2 ms
    while on screen; graphics 2.6–3.3 ms (4.6–7.4 ms with a treatment). The sting peaks at −2.6 dBFS in the mix (the clip's
    sound −16 dBFS).
  - **Stop at the gate**: the product owner's review of the prototypes and D045 §11 pending.
- 2026-10-21 — the product owner's review of revision 1: REC, VHS, Highlight accepted in principle (unchanged); the
  Competition overlay too heavy for hobby bouldering → one compact plate «Боулдер» (route, grade, a manual TOP / ПОПЫТКА);
  the broadcast-style layout kept as a possible future «Соревнование» (not implemented); WASTED → a close reconstruction of
  the original device. Revision 2 (no product code):
  - WASTED research: GTA V story-mode deaths examined frame by frame (a compilation on YouTube, cookies declined): a ≈ 1.8 s
    slow-motion «death cam» with muted colour, then **in one frame** black and white with hard contrast, blown highlights and
    a heavy oval vignette, a translucent dark band at mid-height (≈ 20 % of the height) and the red lowercase «wasted»
    (Pricedown, thin dark outline, ≈ 24 % of the width) in it; held ≥ 4 s, then a fade out. The sound was not analysed
    (not accessible to the tools). Licences: Pricedown is Typodermic's commercial face (desktop use covers pre-rendered
    graphics; embedding needs another licence — the exact terms for this product open); the game's sound and images are
    Rockstar's. Details and sources: D045 §13. Reference frames local only (`research/gta_reference_local_only`).
  - Harness: `boulder` and `wasted` (revision 2) templates, the revision-1 WASTED kept as `wasted1`; a push-in of the treated
    picture; a new own sting (sub boom + noise hit + a low dissonant swell, 3.4 s). Slow motion made as the app would: the
    clip split at the drop, the right part at 0.3× (ffmpeg, source frames repeated) — `render_rev2.sh`.
  - Rendered: `3_boulder_h_top`, `3_boulder_h_attempt`, `3_boulder_v_top`, `3_boulder_v_plain`, `5_wasted_h_sound`,
    `5_wasted_h_muted`, `5_wasted_v_sound`, `5_wasted_v_muted`; revision 1's Competition and WASTED renders moved to
    `out/archive_rev1`. Claude's review: the grading of the first rev-2 render too flat → contrast and the oval vignette
    strengthened and re-rendered; a side-by-side with a GTA V frame (local only) matches the composition, band, word
    position, colour and grading — the face differs (Impact stand-in).
  - Costs: «Боулдер» ≈ 3 ms of graphics; WASTED pass ≈ 4.5 ms while on screen, its graphics 9.4–10 ms in the harness
    (glyph geometry rebuilt per frame there). The sting peaks at −3.1 dBFS in the mix (the clip's own sound −17 dBFS).
  - **Stop at the gate** again: the acceptance of revision 2 and D045 §11 (revision 2) pending.
- 2026-10-21 — revision 2 accepted by the product owner with two corrections of WASTED; «Боулдер», REC, VHS, Highlight
  accepted; «Соревнование» a documented idea only; slow motion not part of WASTED; the template architecture accepted
  provisionally. Revision 3 (no product code):
  - The word as plain red letters (the outline removed; size, position, colour, moment unchanged).
  - Sound: the app itself stretches a slowed clip's sound (D022 `atempo`, pitch kept) — the eerie part of revision 2 was
    that stretched sound running on under the sting. Now the template's local logic (harness `WastedAudio`): a new own
    sting (thump + slam + a bright minor stab + a short wash, 1.6 s, no drone) at the switch at 1×, the clips' sound
    attenuated to −22 dB under it (60 ms down, hold, 0.45 s back) and restored after; the sound off — nothing changed.
  - Verified on the 48 kHz mix before encoding: the sting at lag 0 samples (correlation 0.998) with the clip at 0.3× and at
    1× (`5_wasted_h_sound_speed1.mp4` — the control); the clip's sound under the sting −22 dB, after it at its own level.
  - Product feasibility checked: the mixer's gain and fades are applied by the shared Core `AudioMix.Add`
    (`AudioPlacement.cs`, Preview and export) — the attenuation is one more envelope there, the sting a span without speed;
    no obstacle.
  - Rendered (`render_rev3.sh`): `5_wasted_h_sound`, `5_wasted_h_muted`, `5_wasted_h_sound_speed1`, `5_wasted_v_sound`,
    `5_wasted_v_muted`; the sting alone `out/wasted_sting_rev3.wav`; revision 2's WASTED in `out/archive_rev2` (all moved
    later into `out/archive_wasted_deferred/`).
  - **Stop**: the product owner's review of revision 3 and the separate confirmation of the implementation pending.
- 2026-10-21 — **implementation** after the product owner's approval (D045 §16: the reduced scope, VHS strength fixed, the
  Highlight default «ЛУЧШАЯ ПОПЫТКА» in yellow, the music audit with confirmed defects only). The branch checked first: equal
  to `origin/main` `4f0e66a`, nothing to synchronise.
  - 29.2 music audit: `tests/ExportEndToEnd.Tests/MusicScenarioAuditTests.cs` (+ `E2EMedia.Generated`) on generated MP3 /
    M4A / FLAC 44.1 kHz and WAV 48 kHz through the real export — placement ±0.2 ms in all formats, levels exact (±0.001 dB),
    a split sample-identical, a removed part exact silence, linear click-free fades, the end on the last frame, save /
    reopen sample-identical, a 10-min VBR MP3 from 5:00 within 0.05 ms (heavy). **No defect**; observation O1 (200 % of a
    loud source clips — no limiter, by design). The audio path unchanged.
  - 29.3–29.5 (D045 §16 implementation notes): `TemplateClip`, `TemplateRules`, `TemplateProperties`; `AddTemplateClip`,
    template fields in `SetClipProperties` (`ClipPropertyFields : long`), Split / Duplicate / copy; transitions refused next
    to a template; `project.json` v9; `TemplateSpan` / `TemplateLayer` / `TemplateClock` / `TemplateDraw`;
    `TemplatePainter`; `TemplateTreatment.Vhs`; `CompositionPainter` offscreen treatment with `TreatmentSurface`; the
    «Шаблон» menu, the Inspector's ШАБЛОН section, `Icons.Template`, Strings / Messages en + ru. Tests: `TemplateEditTests`
    (18), `TemplateCompositionTests` (9), `TemplatePersistenceTests` (13), `TemplateRenderingTests` (19, Preview = export
    byte for byte for every kind, horizontal and vertical), `ExportTemplateEndToEndTests` (3: the audio sample-identical with
    and without templates, the Preview's pipeline = the export), `TemplateUiTests` (8), `TemplateViewTests` (4), the music
    audit (9). Existing tests: the format literal 8 → 9 (20 files), the timeline icon count 14 → 15, the transition menu test
    picks its menu by key, the D039 allowlist (+9 technical literals) and same-in-both keys (REC, VHS, TOP).
  - Harness check of the product's drawing (`VideosForTest/Phase29_Step29.1/render_app.sh`, `out/app`): the four templates
    on the gate's scenes match the accepted prototypes; the PLAY triangle found half as wide and corrected. Export
    rasterizer per 1080p frame: 9.5 ms without a template, REC ≈ 10.5, «Боулдер» / «Хайлайт» ≈ 10, VHS 18–20 ms.
  - Real app (Debug build in a scratch folder, an isolated profile; window shots only, no input sent): the v9 fixture
    (`tools/manual/New-Phase29TemplateFixture.ps1`) opens; the Preview shows VHS at 5 s and the «Боулдер» plate on the
    vertical canvas at 9.5 s; the timeline names the templates.
  - Gates: Release / Debug `--no-incremental -warnaserror` 0 / 0 (a first attempt failed on NU1900 — nuget.org unreachable
    for the audit; passed once it was back); the full suite 4499 / 3 / 0 (Core 1287, Timeline 967, Project 537, UI 881,
    Export 122, Rendering 166, Video 354, ExportEndToEnd 161 + 3, Vision 24); `AIVE_HEAVY_TESTS=1` 4502 / 0 / 0; three
    `--blame-hang --blame-hang-timeout 5m` runs 4499 / 3 / 0, no hang, no dump; `git diff --check` clean (with the CRLF
    of `InspectorView.axaml` as stored).
  - Not done / limits: no commit (none permitted for this phase); the app's gestures (menu, Inspector, Split, playback,
    export) not driven in the real app — covered by the automated suites; the product owner's music (M1) not provided —
    listening by ear left to the product owner; fonts Bahnschrift / Consolas assumed present (Windows 10 / 11).
- 2026-10-21 — **WASTED deferred** by the product owner: not in Phase 29, not blocking it, no more sound synthesis (reason:
  the sound accent's quality unsatisfactory, no suitable sound chosen). Six requirements for a return recorded (D045 §15:
  no source sound under it, an own accent of real quality, 1× whatever the clip's speed, sound off = no accent and no
  attenuation, not in the product before a resource is chosen and its rights checked). Materials **moved, nothing deleted**
  into `VideosForTest/Phase29_Step29.1/out/archive_wasted_deferred/` (rev1 / rev2 / rev3 renders and stings, review frames,
  `research_gta_local_only`, `sources_slowmo`, `harness_snapshot` = a copy of the harness code, scripts and logs; a README
  index): 123 files before, 138 after (15 copies), `out/archive_rev2`, `review/rev3`, `research/gta_reference_local_only`
  and `work/` left empty and removed. The live harness keeps its WASTED code (shared file with the other templates).
  D045 (§1, §3, §5, §6, §8–§11, §13–§15, consequences, status), DEVELOPMENT_PLAN, ROADMAP and the manual plan updated;
  the scope without WASTED (four templates, no template sound) and the revised criteria 1 and 4 **proposed, awaiting the
  product owner's approval**. No product code, no commit.

- 2026-10-21/22 — **Fixes after the product owner's manual check** (D045 §17): (1) the text of «Боулдер» and «Хайлайт»
  centred on its block by the font's glyph metrics (`TemplatePainter.InkOf`: the cap height, the ink's bearings) — within
  0.5 px (one case 1.0) on the pixels, `TemplateTextAlignmentTests` (9); (2) the route block and the status as two blocks
  (navy route, yellow TOP, muted blue ПОПЫТКА with white text) and (3, approved by the product owner) the status moment
  `TemplateClip.StatusAt` set by «На указатель» from the playhead, on the template's clock, `statusAtTicks` required in the
  unreleased v9, one undo step, kept by Split / Duplicate, never moved by a trim, no status beyond the end; a 0.25 s
  appearance from the moment's frame, the same frame in the Preview and the export; a line on the clip in the timeline.
  Tests: Timeline +6, Core +2, Project +3, Rendering +3, ExportEndToEnd +3, UI +3. REC and VHS unchanged.
  - Gates: Release / Debug `--no-incremental -warnaserror` 0 / 0; the full suite 4526 / 3 / 0 (a first run had one
    unnamed Video.Tests failure, not reproduced in the next five runs of that project); `AIVE_HEAVY_TESTS=1` 4528 / 0 / 1 —
    `FfmpegExportEncoderFailureTests.A_failing_encoder_fails_the_export…(audio, read-then-fail, code 5)`, run while the
    harness rendered review clips; the heavy Video.Tests then 3 × 354 / 0; three `--blame-hang` runs 4526 / 3 / 0, no hang.
  - Review material (local): `VideosForTest/Phase29_Step29.1/review/fix` (before / after), `out/app/status_at` and
    `review/status_at` (TOP / ПОПЫТКА appearing at a set moment, horizontal and vertical).
- 2026-10-22 — **Phase 29 accepted by the product owner** after the manual check (the templates work correctly; the
  centring and the status moment satisfactory). Closeout: the diff reviewed (only Phase 29 code, tests and documentation;
  `.claude/` untracked and not staged, both `.claude/worktrees` clean at `7b118a7` / `a246f9f`, the WASTED archive
  `VideosForTest/Phase29_Step29.1/out/archive_wasted_deferred` (git-excluded) unchanged since 2026-10-21 18:30); the status
  in D045, DEVELOPMENT_PLAN, ROADMAP, this file and the manual plan aligned. Final gates: Release / Debug `--no-incremental
  -warnaserror` 0 / 0; the full suite 4526 / 3 / 0; `AIVE_HEAVY_TESTS=1` 4529 / 0 / 0; three `--blame-hang --blame-hang-timeout
  5m` runs 4526 / 3 / 0, no hang. Flaky episodes recorded, not hidden: (1) the first full run after §17 — one Video.Tests
  failure, its name not captured; that project then passed 5 times; (2) the heavy run concurrent with the harness's
  renders — `FfmpegExportEncoderFailureTests.A_failing_encoder_fails_the_export_and_leaves_the_existing_destination_untouched
  (audio, read-then-fail, code 5)`; the heavy Video.Tests then 3 × 354 / 0 and the final heavy run green. Neither touches
  the templates; both look timing-dependent under load — open as a known flake, not fixed in this phase. Committed on
  `feat/phase-29-templates` at the product owner's command; not pushed. Not part of Phase 29 (the product owner): hold
  tracking, camera motion compensation, contour smoothing, occlusion — to be researched and scoped separately.

*Before the merge (kept as written):* Phase 28 — the transition library (D042 Phase B), branch `feat/phase-28-transitions` from Phase 27's accepted tip `3c45c9d`
(variant B; Phase 27 not yet published); DECISIONS.md D044, approved 2026-10-20. Steps: `docs/DEVELOPMENT_PLAN.md` "Phase 28
— Transition library: steps"; manual plan `docs/PHASE28_MANUAL_TEST_PLAN.md`. Steps 28.0 and 28.1 done (28.1 accepted by the
product owner: Zoom and Flash as specified); Steps 28.2–28.5 done (28.2 accepted); **the phase was accepted by the
product owner on 2026-10-21 at `fd2e04b`**; the real-app run and re-run done (`docs/PHASE28_MANUAL_TEST_PLAN.md`; the NOT RUN rows named there);
D1–D8 fixed; the export refusal for a Dissolve / Push without source frames implemented (D025 §4, D044). Phase 28's pull request
only after Phase 27 is merged; if Phase 27 changes before its merge, no rebase on Claude's own — the difference is reported
with a safe synchronisation plan first. No push, pull request or merge without the product owner's command.

Phase 27 (D043): Steps 27.0–27.6 done on `feat/phase-27-text-animation` (up to `3c45c9d`); **accepted by the product owner
(2026-10-20)**, not yet published.

### Phase 28 — Transition library (merged 2026-10-21, PR #29, `4f0e66a`)

- 2026-10-20 — Phase 27 accepted by the product owner (local commits up to `3c45c9d`; publication on command). Phase 28
  prepared, documentation only: a first draft (Dissolve, Dip to black / white, Wipe, Push) revised after a research of what
  editors use (Reddit not reachable by the tools; forums and guides: the cut by default, dissolve / dip for calm changes,
  zoom / push / a short flash for sports material); D044 written with the owner's answers (§11: Наплыв, Затемнение,
  Вспышка, Наезд, Сдвиг; no Wipe, no motion blur; the defaults and limits; the 1.0 s rule between fill peaks, rejecting; the
  longest that fits; a type change keeps or clamps the duration; Zoom's gate 28.1) and a consistency check against D025 /
  D043 (§12: Step 10.8's 2-frame minimum, the rejecting 1.0 s rule against D025's clamped trims, the re-grid; D043's
  rounding of 0.1 s left unchanged by the owner — no follow-up). D042 "Recorded later": the automatic rough cut as a
  long-term direction (not a phase; the order Phase 28 → C → G unchanged; D / E / F not authorised; COROS not started).
- 2026-10-20 — readiness check: no contradiction in the decisions; the branch base blocked by "after Phase 27 is merged"
  → the owner chose variant B; corrections 1–4 of D044 confirmed (the status, §12's D043 point, §5's wording on what is
  validated, §11's "shorter duration").
- 2026-10-20 — Step 28.0: `feat/phase-28-transitions` from `3c45c9d`; the uncommitted preparatory documentation carried
  onto it unchanged (the diff's hash identical before and after the switch); D044 approved with corrections 1–4 and variant
  B (§10); DEVELOPMENT_PLAN — the list, B, the steps 28.0–28.5; the manual plan's skeleton
  `docs/PHASE28_MANUAL_TEST_PLAN.md`; `docs/README.md`; ROADMAP. Documentation only; no product code.
- 2026-10-20 — Step 28.1 (tests and records only): Zoom 0.3 s and Flash 0.2 s rendered by a scratch ffmpeg harness on four
  real cuts of the product owner's session of 2026-09-27 (16 clips, 4K HEVC ≈ 60 fps SDR, one vertical; no 25 / 30 fps
  source, no second camera on one attempt), MP4s and frame strips local in `VideosForTest/Phase28_Step28.1`; zone frames
  checked numerically (Zoom 81–98, Flash's white frame = the cut frame) after correcting the harness for ffmpeg 9.0.1's
  1-based `perspective` / `blend` counters. **Accepted by the product owner**: Zoom `K = 1.25` 0.3 s with the change at the
  peak, Flash 0.2 s; Z2 / Z3 not needed; no 30 fps visual check (rounding covered by 28.2's tests). D044 "Refined in Step
  28.1"; manual plan row 1. Separately, without commits: the session's FIT read for structure only
  (`VideosForTest/R3_COROS_preliminary/notes.md` — the watch is a COROS APEX 4, 14 climbing splits, the heart rate at 1 s;
  the grade and the flash not found in the file); no synchronisation work.
- 2026-10-20 — Step 28.2 (D044 "Implementation notes (Step 28.2)"): `Transition.Direction`; `TransitionRules` — the five
  types, `Allows`, `RequiresHandles`, `IsFill`, the defaults and ranges in whole frames (`ceil` minimum, `floor`
  maximum), `ClampFrames`, `ValidateFillPeaks`, the direction rule; `project.json` v8 (`direction` for a push only, v7 read
  unchanged, library types refused before v8, §4 checked on load); the edit service — `AddTransition(…, typeId)`,
  `SetTransitionType`, `SetTransitionDirection`, `MaxTransitionFrames(…, typeId)`, the type ranges on every duration input,
  handles only where needed, the 1.0 s rule in `Validate` for every edit; `TransitionState` with the type and direction
  (type / direction changes never merged); Core messages en + ru; the D039 allowlist (three undo descriptions, two file
  reasons). Tests: `Core.Tests/TransitionLibraryRulesTests` (42: D044 §5's table on eight rates, the limits never promise
  more than the frames give, the 0.1 s grid strictly increasing and reading back), `Timeline.Tests/TransitionLibraryEditTests`
  (40: each type's default, no-handle cuts, the longest that fits, ranges, type change keep / clamp and its own step,
  direction, locked and audio tracks, split, the 1.0 s rule on add / type change / move / ripple delete / ripple trim /
  frame-rate re-grid — 25 → 29.97 fps rounding two peaks 1.0 s apart to 0.968 s — and a speed change only separating a
  cut), `Project.Tests/TransitionLibraryPersistenceTests` (17); mutation checks: the 1.0 s rule off → 7 failures, handles
  for every type → 5. Earlier tests: the format literals 7 → 8, the dissolve minimum 2 → 3 frames at 30 fps in two
  `DissolveEditTests`, the 2-frame dissolve of `FrameRateEditTests` placed in the model as an older project would.
  Gates: Release / Debug `--no-incremental -warnaserror` 0 / 0; the full suite 4264 / 2 / 0 (Core 1243, Timeline 894,
  Project 524, UI 841, Export 108, Rendering 147, Video 354, ExportEndToEnd 129 + 2, Vision 24); `AIVE_HEAVY_TESTS=1`
  4266 / 0 / 0; three `--blame-hang --blame-hang-timeout 5m` runs 4264 / 2 / 0 each, no hang, no dump. Known until 28.3 /
  28.4: every video transition drawn as a dissolve; the interface creates dissolves only.
- 2026-10-20 — Step 28.2 accepted by the product owner; Steps 28.3–28.5 permitted to run on their own (stop on a need to
  change D044 in substance, the format beyond v8 or D025 / D032 / D043).
- 2026-10-20 — Step 28.3 (D044 "Implementation notes (Step 28.3)"): `TransitionPresentation` (the curves),
  `CanvasMotion` on every composition layer, `SolidLayer` / `SolidDraw`, the zone with its type and direction, the shown
  range only for Dissolve and Push, `LayersAt`'s library branch (the dissolve's code untouched), the painter's fill, the
  Preview's placeholder moved with its layer, `DiffersOnlyInPresentation` without type / direction. Tests:
  `Core.Tests/TransitionCompositionTests` (34: §2's curves, the layers of each type and direction, occlusion, the fill
  under an upper title, PO-8 for every type, presentation-only changes, the motion in the draw plan for the frame and its
  outline, `None` unchanged); `ExportEndToEnd.Tests/ExportTransitionLibraryEndToEndTests` (17, real ffmpeg: Preview = export
  canvas byte for byte on the zone frames of every type and direction, and composed with rotation, scale, crop, opacity,
  Fill, a hold outline, a lower and an upper track on a vertical canvas; independently a fill frame = ffmpeg's frame
  blended at α (max 1), a push frame = the source shifted by whole pixels (max 0), a zoom frame ≈ ffmpeg's frame scaled
  by k (mean 2.4–2.9 against 36–47 unscaled); missing handles hold the first frame in both; a vanished source fails with
  DecodeFailed; a cancel inside a zone leaves nothing; the sound unchanged). D044 §9's "`transitions[].type`" corrected to
  the actual `transitionTypeId` (documentation only).
- 2026-10-20 — Step 28.4 (D044 "Implementation notes (Step 28.4)"): «Переход» in the timeline header with the menu of the five
  types (the crossfade at once on an audio track), `AddTransitionCommand(typeId)` with the status of the default / the longest
  that fits; the Inspector's TRANSITION section for a video transition (type buttons disabled with the reason, a push's
  direction, the seconds field and slider on whole frames with the 0.1 s arrow grid, the stored seconds and frames, the
  longest that fits, Remove), the crossfade's frames field unchanged; the zone's mark per type; en + ru strings (the unused
  `Timeline_Dissolve` pair removed). Tests: `UI.Tests/TransitionLibraryUiTests` (16: the menu vs. the audio crossfade, each
  type's default and status, the longest that fits, no handles with the disabled buttons' reasons, type change keep / clamp
  with its status and Undo / Redo, the direction, the seconds field at 24 fps — 0.29 s for 7 frames, the arrow 0.29 → 0.42
  (10 frames) and back to 7, typed 0.75 → 18, above Zoom's 1 s refused and the field restored —, a locked track and a
  running export, Delete, the audio crossfade's frames field, the section's bindings, the menu's five items). Earlier UI
  tests moved to the seconds field / the new messages (`TimelineDissolveUiTests` ×3, `FadeViewBindingTests`, the Inspector's
  numeric fields 25 → 26). The new test class shares `AvaloniaControlsCollection` (views built in parallel collections
  raced in Avalonia's binding parser).
- 2026-10-20 — Step 28.5 (D044 "Verification (Step 28.5)"): gates — Release / Debug `--no-incremental -warnaserror` 0 / 0; the full suite 4331 / 2 / 0 (Core 1277, Timeline 894, Project 524, UI 857, Export 108, Rendering 147, Video 354, ExportEndToEnd 146 + 2, Vision 24); `AIVE_HEAVY_TESTS=1` 4333 / 0 / 0; three `--blame-hang --blame-hang-timeout 5m` runs 4331 / 2 / 0 each, no hang, no dump. v7 dissolves against the Phase
  27 code: a console harness (`git archive 3c45c9d` and this branch, the export's rasterizer, deterministic synthetic frames;
  a 10-frame dissolve, a legacy 2-frame one, two texts dissolving over a rotated, scaled, translucent clip with a hold
  outline) — 17 zone frames byte-identical; the v7 project saved again by this branch differs only in `formatVersion`; the
  v8 file opened by the Phase 27 code refused by the newer-version message. The real-app run: the fixtures
  `tools/manual/New-Phase28TransitionFixture.ps1` (excerpts of the product owner's session: two attempts on one wall with and
  without handles, two attempts of one route on a vertical canvas) and the app built to the scratch folder; started and
  stopped before any input — the product owner was using the computer (another application in the foreground), so no
  synthesized input was sent and every app row of the manual plan is NOT RUN with what the automated suites cover named.
  ARCHITECTURE: the transition library. Open for the product owner: the real-app run of the manual plan; whether an export
  with missing handles (media changed after the edit) should be refused instead of D025 §4's held frames.
- 2026-10-20 — the real-app run of the manual plan (the product owner freed the computer): rows 2–4, 8–11 PASS with
  defects, 5–7 partly, 13 FAIL (D1), 14 NOT RUN; the export of the five types and of a vertical push watched in PotPlayer.
  Defects D1–D6 and observations O1, O2 with their steps in `docs/PHASE28_MANUAL_TEST_PLAN.md`.
- 2026-10-21 — the fixes of D1–D6, O1, O2 allowed by the product owner (D044 "Corrections after the real-app run"): the
  TRANSITION section wraps in the Inspector's width; messages name the type (en + ru); a disabled type shows its reason;
  the zone's mark selects the transition over the trim handles; the duration field's spinner steps through a command to
  the next 0.1 s mark, a typed value is the nearest frame; no limit shown below the stored duration. Tests:
  `TransitionMessageTests` (34), `TransitionLibraryUiTests` (+9). Gates — Release / Debug `--no-incremental -warnaserror`
  0 / 0; the full suite 4374 / 2 / 0 (Core 1277, Timeline 928, Project 524, UI 866, Export 108, Rendering 147, Video 354,
  ExportEndToEnd 146 + 2, Vision 24); heavy 4376 / 0 / 0; three blame-hang runs clean. No rendering or format code
  changed (the parity suites and the v7 tests pass unchanged). The repeated real-app checks: NOT RUN (the product owner
  was at the computer). Found: D7 (trim and slip keep handles for every type) — not fixed. Open: the export refusal for
  missing source frames (variant (b)) — the D025 §4 / D044 wording proposed, awaiting the product owner's approval.
- 2026-10-21 — D7 fixed (the product owner's permission; D044 "Corrections after the real-app run"): ripple trim outward
  and slip keep source handles only for Dissolve, Push and the audio crossfade. `TransitionHandleReservationTests` (17;
  7 fail without the fix). Variant (b): the export refusal for Dissolve / Push only (the crossfade stays as D032); the
  wording of D025 §4 / D044, the message and the relink warning shown to the product owner — not written, not implemented.
  Gates — Release / Debug `--no-incremental -warnaserror` 0 / 0; the full suite 4391 / 2 / 0 (Timeline 945); heavy
  4393 / 0 / 0; blame-hang runs 1, 2 clean, run 3 4390 / 2 / 1 — `WasapiAudioOutputDeviceTests.Clock_CountsPlayedFrames…`
  (the real audio device: 15414 played frames against the upper bound 15360, ~1 ms; Video code not touched; the runs went
  at below-normal priority while the product owner used the computer); the test 3 / 3 again alone; a fourth blame-hang run
  4391 / 2 / 0, no hang, no dump.
- 2026-10-21 — the real-app re-run (the product owner freed the computer; Debug build of `c722a20`, fresh fixtures): D1–D6,
  O1, O2 and D7 PASS in the app; rows 5 (24 / 25 / 30 fps), 6 (type change, ripple trim), 7 (split inside a zone), 8 (a
  title over a Dip), 13, 14 PASS; NOT RUN: moving a pair / speed / frame-rate refusals, hold outlines, the v7 export from
  the app (offline media). New: D8 (a refused type change leaves the clicked type button checked) — not fixed. Results in
  `docs/PHASE28_MANUAL_TEST_PLAN.md` (not committed yet).
- 2026-10-21 — Phase 28 finished in the product owner's limits (autonomous): D8 fixed (two-way `IsChecked`, re-sync after a
  refused or empty type / direction change); the export of a Dissolve / Push without the source frames its zone needs is
  refused — `ExportTransitionSourceCheck` decodes each zone's farthest extended frames before the encoder starts (no file),
  `ExportPictureReader` fails on any held extended frame while rendering (the unfinished output deleted, the destination
  kept); `ExportFailure.TransitionSourceMissing` + `MissingTransitionSource`; the UI message names the type, clips, track
  and cut (en + ru); the relink warning counts Dissolve / Push only and says the export will be refused. D025 §4, D044,
  ARCHITECTURE updated. Tests: Core `EndsAfter`; Export 14 (before / while rendering, the exact handle, types without
  handles, a range, a clip's own hold-last); ExportEndToEnd 4 new (a file replaced by a shorter one whatever its metadata,
  a decoder running out mid-render with the destination kept, a v7 project exporting exactly as built) and the two
  held-frame tests turned into refusals with the Preview still holding; Timeline relink (4); UI (D8 × 2, the message).
  Gates — Release / Debug `--no-incremental -warnaserror` 0 / 0; the full suite 4417 / 2 / 0; `AIVE_HEAVY_TESTS=1` 4419 / 0 / 0; three `--blame-hang` runs 4417 / 2 / 0, no hang, no dump. v7 dissolves against the Phase 27 code re-run: 17 / 17 frames byte-identical. Real app: D8, the
  relink warning, the refused export (message, destination unchanged, no temporary file) and the Flash export after it —
  PASS.

### Phase 27 — Text animation and readability (merged 2026-10-21, PR #28, `36a1a58`)

- 2026-10-20 — after the merge of PR #27: `origin/main` = `41dadf2` (its tree identical to `a05236c`); CI green on the pull
  request; the run on `main` (39385604762) still in progress when checked — not confirmed green. Local `main` fast-forwarded
  `58c48cb` → `41dadf2`; the documentation edited on `main`, uncommitted. Worktrees `.claude/worktrees/*` left as they are.
- 2026-10-20 — the product owner's decisions recorded (D042 "Refined after the merge of Phase 26"): the order A → B → C → G;
  R1 / R2 in parallel with A–C without product code, D / E agreed separately; R3 a separate research of real files, F only
  after its feasibility is confirmed and a separate agreement; COROS Pace 4 only, FIT not final and the timestamp
  synchronisation not confirmed until real exports and a video of the same session are examined; H last; S1 = a portable
  Windows build (no installer) that starts outside the development environment and completes the main path.
- 2026-10-20 — audit of the text (read only, `41dadf2`): colour (`#RRGGBB`), size, font, alignment, position, scale,
  rotation, opacity and the D025 fades exist; the Preview's Move tool moves text; no motion, no outline / background, no
  bold, no quick placement or colour swatches. D043 written (Proposed): In / Out kinds over the clip's fades (Q2-a), Обводка
  / Подложка, swatches, top / centre / bottom, bold, defaults of "+ Text", `project.json` v7; questions Q1–Q6; the steps
  27.0–27.6 (27.1 the outline's feasibility first). ROADMAP: Phase 26 merged, Phase 27 current (proposed); DEVELOPMENT_PLAN's
  list, planned phases and the Phase 27 steps. No code.
- 2026-10-20 — D043 **accepted by the product owner**: Q1, Q2, Q5, Q6 as proposed; Q3 changed — the outline and the
  background both allowed, each on its own; Q4 changed — a 3 × 3 grid, the free move in the Preview kept; 27.1 a separate
  technical check of the outline (quality, export cost, off the UI thread, parity) that stops for the owner's decision when
  not satisfactory; acceptance criteria added (v6 texts look as before, one rendering model, Undo / Redo, save / reopen,
  en / ru, export regressions, nothing beyond the scope). Recorded with it: a stored v6 fade outside 0.1–3 s is kept and
  shown as it is (the range limits the block's input, not the file).
- 2026-10-20 — Step 27.0: the branch `feat/phase-27-text-animation` from `41dadf2` (the uncommitted planning documentation
  carried onto it); D042's refinement, D043 accepted; ROADMAP (Phase 26 merged, Phase 27 current), DEVELOPMENT_PLAN (the
  list, the planned phases, the Phase 27 steps), this file; the manual plan's skeleton `docs/PHASE27_MANUAL_TEST_PLAN.md`;
  `docs/README.md`. Documentation only; no product code.
- 2026-10-20 — Step 27.1 (the outline's feasibility; tests only, `Rendering.Tests/TextOutlineFeasibilityTests`, 31 cases):
  D043's candidate (`FormattedText.BuildGeometry` in the painter) throws «Call from invalid thread» on the export's thread
  (an `AvaloniaObject`); drawing a UI-thread `Geometry` off it throws too; the thread-free glyph-run route needs private API.
  Variant B — the geometry built and drawn once on the UI thread, then drawn on any thread — passes: export = Preview byte
  for byte in 11 styles, parallel exports identical, the geometry within 1 px of the glyphs, +0.1–0.6 ms per frame cached.
  The fill over an outline from the glyph geometry (ClearType fringes and a hinting offset with `DrawText`). Gallery in the
  session's scratch folder. **Stopped for the product owner's decision** (D043 "Refined in Step 27.1"): B's dependency on
  the UI thread and on an undocumented Avalonia caching. `Rendering.Tests` 123 / 0 / 0 (Release, `-warnaserror` 0 / 0).
- 2026-10-20 — the product owner chose **variant B** (the geometry prepared on the UI thread and cached; the outlined text
  filled from it; its slight softening accepted), with conditions recorded as D043 "Refined in Step 27.1" 1–7: only
  outlined text changes (v6 texts byte for byte), cache invalidation and a bound, thread safety (a shared entry), export
  cancellation and application closing never hanging, the guard tests kept, the quality / parity / parallel / cost checks
  kept, stop on a failed guard. Step 27.4 in `docs/DEVELOPMENT_PLAN.md` extended accordingly. The Step 27.1 results (the
  test harness and these records) committed separately; no product code. Next steps only on the owner's confirmation.
- 2026-10-20 — the owner's go for the whole implementation. Pre-start check: the branch holds `621c61d` and `b06a966`, the
  tree clean (`.claude/` aside); D043, the steps and the harness consistent with the text architecture; the 16-thread
  test shows only that no difference was observed (Avalonia documents no thread safety for drawing one geometry at once)
  → one glyph cache per drawing consumer, so no geometry is drawn by two threads (condition 3 met without that guarantee;
  D043 implementation notes). No blocker.
- 2026-10-20 — Steps 27.2–27.3 (`03168e2`): the model and `project.json` v7, `TextMotionRule`, `TextPlacement`, the D043 §4
  defaults of "+ Text", `CloneClip` copying the style (a gap found and fixed: split / duplicate / paste would have dropped
  it); the earlier tests' format-version literals moved to 7. Tests: `TextStylePersistenceTests` (22),
  `TextMotionRuleTests` + `TextPlacementTests` (39), `TextStyleEditTests` (15).
- 2026-10-20 — Step 27.4 (`13f48db`): the painter (a plain text by the unchanged path, tested against a replica of the old
  routine), `TextGlyphCache` (key, bound 64, lock, one per consumer, the UI-thread build with the export's token, shutdown
  and 60 s timeout → `ExportFailure.RenderFailed`), `ICompositionRasterizer.Render(…, ct)`. `TextStyleRenderTests` (23):
  Preview = export for every style, 16 px, rotation / scale / opacity and every frame of a motion; a cancel while the UI
  thread is busy ends in < 5 s (cache and rasterizer); shutdown and timeout fail as render failures; the cost per frame
  at 1080 × 1920 / 1920 × 1080: a bold text 0.74–0.76 ms, with outline and background 1.19–1.20 ms.
- 2026-10-20 — Step 27.5 (`7fb0d3d`): the Inspector («Анимация» for a text, the style rows, swatches, the 3 × 3 grid),
  `ITextBoxMeasurer` injected (found: a view model calling the painter fails without a platform in tests), the canvas in
  `TimelineClipSelection`, resources en + ru. `TextStyleUiTests` (10), `TextStyleViewTests` (3, in the Avalonia controls
  collection — found running in parallel with the other view tests); the Inspector's numeric fields 21 → 25.
- 2026-10-20 — Step 27.6 (verification & closeout):
  - Gates: `dotnet build AiVideoEditor.sln --no-incremental -warnaserror` Release and Debug 0 / 0; `dotnet test` Release
    passed 4164, skipped 2 (the 4K scenes), failed 0 (Core 1201, Timeline 854, Project 507, UI 841, Export 108, Rendering 147,
    Video 354, ExportEndToEnd 128 + 2, Vision 24); `AIVE_HEAVY_TESTS=1` 4166 / 0 / 0; three `--blame-hang
    --blame-hang-timeout 5m` runs 4164 / 2 / 0 each, no hang, no dump. Then `ExportTextStyleEndToEndTests` added (real
    ffmpeg: Preview = export canvas byte for byte on frames of the appearance, rest and disappearance; MP4 vs canvas mean
    |Δ| max 2.04; the text comes from below) — 1 / 0 / 0. `git diff --check` clean.
  - v6 against the Phase 26 code (`git archive 41dadf2`, a console tool built against each source): a v6 project with four
    texts (plain, two lines with fades, rotated / scaled / translucent Times, 16 px) written by the Phase 26 code; 12
    frames from the export's rasterizer of both builds byte-identical; saved again by this branch only `formatVersion`
    6 → 7 differs.
  - Real app (`docs/PHASE27_MANUAL_TEST_PLAN.md`, 13 rows; the Debug build in the scratch folder, UI Automation): "+ Текст"
    with its defaults, outline and background together, the grid, a kind change, Undo / Redo, Save As → v7 → close → reopen,
    an export from the app (frames looked at), an export cancelled from the progress window (no file left), closing with
    unsaved changes, 1024 × 640 and 1440 × 900 in `ru` — PASS; the product owner's gym clip, a video player, `en` in the app,
    the other cells / kinds / limits in the app — NOT RUN or auto only (named per row). Side effect: an automation step
    pressed «Справка» in the native save dialog and opened a Windows help search in the user's Edge (left open).
  - State: Phase 27 implemented and verified by Claude; the product owner's acceptance pending. Local commits only — no
    push, pull request or merge.

### Phase 26 — Vertical video and framing (merged 2026-10-20 as `41dadf2`, PR #27)

- 2026-10-20 — audit (read only) after the merge of PR #26: `origin/main` = `58c48cb` (its tree identical to `1a1ea76`); CI
  green on the pull request (run 39324613809); the run on `main` (39325624702) still shown as in progress by `gh` — not
  confirmed green. Worktrees `.claude/worktrees/*` left as they are (`fix/preview-refresh-beyond-end` holds one unmerged
  commit `7b118a7` of the Phase 15 time). The specification (variant A, Q1–Q4) accepted by the product owner the same day
  (D041).
- 2026-10-20 — Step 26.0: local `main` fast-forwarded `d3df0ba` → `58c48cb`; the branch; D041 and D040's merge status; the
  Phase 26 steps; the manual plan's skeleton; Phase 25 recorded as merged (ROADMAP, DEVELOPMENT_PLAN's list, this file).
- 2026-10-20 — Step 26.1 (`c01f93d`): `ProjectSettingsRules.SuggestedCanvas` (+ `DefaultCanvasWidth / Height`, used by
  `ProjectSettings`), `CompositionMath.FillScale / FitScale`, `ExactRational.ToDoubleAtLeast / AtMost / Max`;
  `Core.Tests/FramingRulesTests` (37).
- 2026-10-20 — Steps 26.2–26.3 (`4aedaf4`): `ITimelineEditService.FrameClip` + `ClipFraming` (`TimelineEditService.Framing`,
  a `ClipPropertyGesture` per command; `Messages.Frame_*`); `TimelineViewModel.Framing` (the canvas offer after
  `AddMediaAt` / Insert / Overwrite from the Source viewer, the session flag; `FillFrame` / `FitFrame` for the menu);
  `TimelineView` opens the clip's context menu on a right click (the timeline had none: built in code, `ClipMenu`); the
  Inspector's two buttons under Масштаб; `Strings.Canvas_Offer*` / `Frame_*` (en + ru); the undo descriptions in the
  localization allowlist. Tests: `FrameClipTests` (11), `VerticalVideoUiTests` (21), `FramingViewTests` (3),
  `FramingRenderTests` (8 — Preview ↔ export parity of Fill / Fit). Full suite 4020 / 2 / 0.
- 2026-10-20 — Step 26.4 (verification & closeout):
  - Found in the real-app run and fixed: the offer's sizes broke across lines («1080 / × 1920») — non-breaking spaces
    around «×» in `Canvas_OfferMessage` / `Canvas_OfferApplied` (en + ru).
  - Gates: Release / Debug `--no-incremental -warnaserror` 0 / 0; the full suite 4020 / 2 / 0 (Core 1162, Timeline 839, Project 485, UI 828, Export 108, Rendering 92, Video 354, ExportEndToEnd 128 + 2, Vision 24); `AIVE_HEAVY_TESTS=1` 4022 / 0 / 0; three `--blame-hang --blame-hang-timeout 5m` runs 4020 / 2 / 0 each, no hang, no dump; `git diff --check` clean.
  - `project.json` v6 against `58c48cb`: the base built from `git archive 58c48cb` (Debug); a fresh Phase 10 fixture saved
    by it (v6); three copies opened and saved without an edit — by the base, by this build with `ru` and with `en` —
    11 774 bytes each, byte-identical (SHA-256 `79ECB9FBB210…`).
  - Real app (`docs/PHASE26_MANUAL_TEST_PLAN.md`, 16 rows) with the product owner's Vivo / Huawei clips and two ffmpeg
    fixtures (45°, mirrored): 1–11 and 16 PASS; 12 auto only; 13–15 PASS in part. NOT RUN: watching the export in a video
    player (the file checked: 1080 × 1920, `cropdetect` full frame, frames looked at), the dialog and the menu at
    1024 × 640, closing the dialog without a button, Overwrite from the Source viewer, an audio clip and a running export
    in the real app (all covered by automated tests).
  - State: Phase 26 implemented and verified by Claude; the product owner's acceptance pending. Local commits only — no
    push, pull request or merge.
- 2026-10-20 — **Phase 26 accepted by the product owner**; push of `feat/phase-26-vertical-video` and a pull request
  permitted (the NOT RUN rows of the manual plan stay as they are).
- 2026-10-20 — planning, documentation only (the product owner's request, outside Phase 26's steps): D042 — the product
  concept (a simplified editor for bouldering videos, the main path of eight steps), its boundaries (no parity goal, ≈ 5
  transitions and ≈ 5 effects, no audio studio / multicam / motion design, a large function only through a new decision) and
  the provisional order of the remaining phases A–H with the research stages R1–R3; the COROS Pace 4 phase (R3 → F, FIT
  recorded as the preliminary format — it was nowhere in the repository before) and the Final UX Pass (H) as the last phase.
  `docs/DEVELOPMENT_PLAN.md` "Planned phases after Phase 26 (D042)"; `ROADMAP.md` "Product concept" and "Remaining plan";
  the old "Future phases" candidates put under D042 §3–§4. No code, no format change; Phase 26's scope and its uncommitted
  work (ARCHITECTURE.md, the manual plan, `Strings*.resx`) untouched; committed separately as `c926c04` at the owner's
  request.
- 2026-10-20 — PR #27 merged into `main` as `41dadf2` (CI green on the pull request).

### Phase 25 — Technical backlog and small UX improvements (merged 2026-10-19 as `58c48cb`, PR #26)

- 2026-10-19 — audit (read only) after the merge of PR #25: `origin/main` = `d3df0ba` (its tree identical to `e8a67b0`), CI
  green on the pull request (run 39268732382) and on `main` (run 39270377059); locally on `e8a67b0` Release `--no-incremental
  -warnaserror` 0 / 0, the full suite 3892 passed, 2 skipped, 0 failed. The next phase was not defined in the documentation;
  the specification accepted by the product owner the same day (D040).
- 2026-10-19 — Step 25.0: local `main` fast-forwarded `c652667` → `d3df0ba`; the branch; D040, the Phase 25 steps, the manual
  plan skeleton; the documentation brought in line with the merges (DEVELOPMENT_PLAN's list: Phases 19, 22, 24 checked,
  Phase 20 added; ROADMAP: Phase 24 merged, Phase 25 current, FU-24.2 recorded).
- 2026-10-19 — Step 25.1 (`3fbdf5e`): `App/Composition/AppHostBuilder` — the content root `AppContext.BaseDirectory`, the
  `args` to the builder; `UI.Tests/AppConfigurationTests` (3, in a non-parallel collection: they change the current
  directory). UI.Tests 773 / 0 / 0.
- 2026-10-19 — Step 25.2 (FU-21.1): reproduced in a test — Next to a marker past the end left the playhead at the end (the
  Preview reported the clamped end frame back after the first seek past the end); cause and fix in D040 "Refined in Step
  25.2"; `Marker_Reached` (en + ru); `UI.Tests/MarkerNavigationTests` (7). UI.Tests 780 / 0 / 0, Timeline.Tests 828 / 0 / 0.
- 2026-10-19 — Step 25.3 (FU-22.1): not reproduced in code — nothing moves the playhead while the frame is prepared;
  replayed with the real shell and playback (`HoldMarkupUiTests`, 2 cases: the mode stays on, a step back still leaves it).
  Most likely cause: stray arrow keys of the Step 22.6 harness (09:23 is two frames back; not proven). No product code and
  no D034 change (D040 "Refined in Step 25.3"); the real-app check in the manual plan (row 5).
- 2026-10-19 — Step 25.4: sliders under Fade In / Fade Out (every clip kind with fades) and the hold line width (1–32),
  the same `Slider.under` style and `DecimalDouble` as Opacity / Volume; the Fade maximum bound to the field's
  `MaxFade*Frames` (the clip's length). `SliderViewBindingTests` 1 → 6 (Fade on a video and an audio clip, the maximum after
  a trim, Volume — the Phase 24 gap —, the line width; each drag one undo step, typing moves the slider). UI.Tests 787 / 0 / 0.
- 2026-10-19 — Step 25.5: eleven icons in `Icons` (video / audio track, text, ripple delete, close gap, paste, duplicate,
  dissolve, link, unlink, fit; the D039 §7 line style) on the timeline's tool bar with their labels and tooltips; Unlink taken
  with Link (one pair of buttons; its label stays bound, «Отделить звук» / «Разъединить»); − / + stay glyphs. The product
  owner's «Insert» is the bar's «Вставить» (Paste) — the bar has no Insert. `IconViewTests` + 1 (the AXAML: every command an
  icon, a resource label and a tooltip). Real app (Debug, the Phase 10 fixture): two rows at 1024 × 640 and at 1440 × 900,
  nothing cut. UI.Tests 788 / 0 / 0.
- 2026-10-19 — Step 25.6 (verification & closeout):
  - Gates: `dotnet build AiVideoEditor.sln --no-incremental -warnaserror` Release and Debug 0 / 0; `dotnet test` Release passed
    3910, skipped 2 (the 4K scenes), failed 0 (Core 1111, Timeline 828, Project 485, UI 788, Export 108, Rendering 84, Video
    354, ExportEndToEnd 128 + 2, Vision 24); `AIVE_HEAVY_TESTS=1` 3912 / 0 / 0; three `--blame-hang --blame-hang-timeout 5m`
    runs 3910 / 2 / 0 each, no hang, no dump; `git diff --check` clean. The parity suites (Rendering, ExportEndToEnd) and
    every expected value unchanged; the undo-step counts covered by the slider tests and the real-app rows 6–8.
  - `project.json` v6 against `d3df0ba`: the base built from `git archive d3df0ba` (Debug); a fresh Phase 10 fixture saved by
    it (v6); three copies opened and saved without an edit — by the base, by this build with `ru` and with `en` (the
    exe's folder as the current directory) — 11 678 bytes each, byte-identical (SHA-256 `6DD5EF8B…`).
  - Real app (`docs/PHASE25_MANUAL_TEST_PLAN.md`, 15 rows): 1–11, 15 PASS; 13 and 14 PASS in part (the Open dialog path and
    the warnings dialog NOT RUN); 12 NOT RUN (it needs the installed model damaged); 8's audible part NOT RUN. FU-22.1 not
    reproduced in the real app either. Found outside the scope, not changed: FU-25.1 (the Inspector's numeric fields cut
    «100» to «10(»).
  - State: Phase 25 implemented and verified by Claude; the product owner's acceptance pending. Local commits only — no push,
    pull request or merge.
- 2026-10-19 — **Phase 25 accepted by the product owner — PASS WITH NOTES** (the NOT RUN rows stay; FU-22.1 not reproduced,
  no product code or D034 change). Before publishing: FU-25.1 fixed on the branch in its own commit.
- 2026-10-19 — FU-25.1: Fluent's two spinner buttons (≈ 35 px each) left a 104 px Inspector field ≈ 19 px of text; plain
  selectors lost to Fluent's theme styles (they carry an activator), so the Inspector's two styles carry `:not(.theme-size)`
  — the buttons 22 px, the text padding smaller: text ≈ 49 px, width / height / behaviour unchanged (all 21 fields).
  `UI.Tests/InspectorFieldStyleTests` (2). Real app (manual plan rows F1–F9): values 0 … 1000 / 0 … 100 / 0 … 200 whole at
  1440 and 1024, out-of-range input not applied (as in `d3df0ba`), the spinner buttons, Undo / Redo, a save and reopen;
  Volume's rendered sound measured in exports at 50 / 100 / 200 % (−30,11 / −24,09 / −18,07 dB RMS, ±6,02 dB); listening by
  ear NOT RUN (no capture device, no listener). Found, not changed: FU-25.2 (a field with a slider loses a typed fraction,
  since Phase 24). Gates: Release / Debug `--no-incremental -warnaserror` 0 / 0; the full suite 3912 / 2 / 0; heavy 3914 /
  0 / 0; three `--blame-hang` runs 3912 / 2 / 0, no hang; `git diff --check` clean. Not pushed.
- 2026-10-19 — FU-25.1 accepted by the product owner. FU-25.2, their variant 1: Opacity, Volume and the hold line width take
  whole values. Cause: `DecimalDouble.ConvertBack` rounded every slider write-back (also the one after the field moved the
  slider), so a typed fraction became whole as a side effect and a saved fraction was hidden (0,505 showed as 50); removing
  the slider's snapping alone did not help (tested). Fix: the converter passes values through; `InspectorViewModel` /
  `HoldMarkupViewModel` round a typed value, a half up; the three fields step 1, format «0.####» (a saved fraction shown as it
  is). Tests: `SliderViewBindingTests` + 13 (rounding theories, a saved fraction shown and never changed by showing it,
  typing ↔ dragging with Undo / Redo, the other fields keep fractions), `InspectorFieldStyleTests` + 1 (formats, steps and
  the `Slider.under` snapping read from the AXAML — a test view has no styling root, which made the first check of the
  sliders' properties fail). Real app: manual plan rows G1–G8 PASS. Gates: Release / Debug `--no-incremental -warnaserror`
  0 / 0; the full suite 3926 / 2 / 0; heavy 3928 / 0 / 0; three `--blame-hang` runs 3926 / 2 / 0; `git diff --check` clean.
  Not pushed.
- 2026-10-19 — FU-25.2 accepted by the product owner (PASS WITH NOTES). The last check before publishing: the Inspector at
  1024 × 640 in the real app with the build of `b869c13` (manual plan row G9) — PASS, no defect; no code changed, the suite
  not rerun. The branch holds Phase 25 (`01dbb92` … `62620f9`), FU-25.1 (`1cf6505`) and FU-25.2 (`b869c13`); not pushed.
- 2026-10-19 — pushed at the product owner's command; PR #26 green (run 39324613809) and merged into `main` as `58c48cb`, its
  tree identical to `1a1ea76`.

### Phase 24 — Russian localization and interface polish (merged 2026-10-19 as `d3df0ba`, PR #25)

- 2026-10-19 — audit (read only): no localization infrastructure, ~700 English user-visible strings (AXAML, view-models,
  service layer), ~675 test assertions on English text, the OS UI culture ru-RU here and en-US on CI; fixed 80 px Inspector
  labels, an unwrapped main tool bar, an untrimmed status bar. The specification accepted by the product owner the same day
  with Q1–Q4 as recommended, the icon pass and the slider inventory added (D039).
- 2026-10-19 — Step 24.0: local `main` fast-forwarded `7318ba8` → `c652667`; the branch; D039, the Phase 24 steps, the
  manual plan skeleton, ROADMAP (Phase 23 merged, Phase 24 current, FU-24.1).
- 2026-10-19 — Steps 24.1–24.7 (`9d2c6bb`, `246aead`, `7cdf952`, `932027a`):
  - 24.1: `Core/Localization` (`Messages.resx` + `.ru`, `UiLanguage`, `Plural`), `UI/Localization` (`Strings.resx` + `.ru`),
    classes generated by MSBuild (`StronglyTyped*`, no package); `App:Language` applied at start; the neutral English
    pinned by module initializers in Core and UI (the OS here is ru-RU, CI en-US); the three guards in
    `UI.Tests/Localization/LocalizationGuardTests` with an allowlist; `Core.Tests/LocalizationTests`.
  - 24.2–24.6: every AXAML text (`{x:Static}`), the view-models' statuses, dialogs and labels, the drop-downs (alignment
    names through `AlignmentText`), the media kind (`MediaKindText`), units; the service layer: edit refusals, relink, export
    preflight, project file / autosave errors, analysis, the hold model; new text clips «Текст», a new project «Новый
    проект». Tests: `RussianMessagesTests` (Timeline), `RussianTextsTests`, `UiTextsTests` (UI). English assertions
    unchanged; three tests touched for structure only (two find the tool bar as a wrap panel, one `[InlineData]` held a
    constant that became a property).
  - 24.7: `Controls/Icons` + `IconPath`, the wrapping main tool bar, the Inspector's label column, the Opacity / Volume
    sliders (`DecimalDouble`), status trimming; `SliderViewBindingTests`, `IconViewTests`.
- 2026-10-19 — Step 24.8 (verification & closeout):
  - Gates: `dotnet build AiVideoEditor.sln -c Release --no-incremental -warnaserror` and the same in Debug 0 / 0; `dotnet test
    AiVideoEditor.sln -c Release --no-build` on `932027a` passed 3892, skipped 2 (the 4K scenes), failed 0 (Core 1111,
    Timeline 828, Project 485, UI 770, Export 108, Rendering 84, Video 354, ExportEndToEnd 128 + 2, Vision 24); after the
    fixes of `1e43e26` both builds again 0 / 0 and the full suite again 3892 / 2 / 0.
  - `project.json` v6 against `c652667`: the base built from `git archive c652667` (Debug). Source: the Phase 23 fixture
    opened in the base build and saved (Ctrl+S) — a v6 file with the analysed metadata. Three copies of that folder were each
    opened and saved without any edit — by the base build, by this build with `App:Language` = `ru`, and with `en` (the
    exe's own folder as the current directory, so `appsettings.json` is read; screenshots show the old English interface,
    the Russian one and the new English one, each with its "saved" status). The three files have new write times and are
    byte-identical to each other and to the source (SHA-256 `f59a6d43…`, `cmp`). `modifiedAt` is not touched by a save
    (only by an edit), so an unchanged project saves identically; nothing else in the file depends on the time or the
    language.
  - Real app (`docs/PHASE24_MANUAL_TEST_PLAN.md`, 21 rows): every row run in part or in whole, the parts not reached marked
    "auto only". Found and fixed (`1e43e26`): the hold markup bar at 1024 px (the buttons over Move / Crop; the progress bar
    covering the buttons), «Найти файлы…» cut in the offline strip, the status tooltip moved to the bar, two wordings
    («из 1 офлайн-медиафайла», «оставлены»). Observation recorded, not changed: `appsettings.json` is read from the current
    directory.
  - The allowlist reviewed: 228 entries in six groups, no user-visible interface sentence among them; the Russian resources
    hold no stray English apart from technical tokens (a config key, a file name, SHA-256).
  - State: Phase 24 implemented and verified by Claude; the product owner's acceptance pending. Local commits only — no push,
    pull request or merge.
- 2026-10-19 — **Phase 24 accepted by the product owner.** Push of the branch and a pull request into `main` permitted; the
  merge stays with the product owner.

### Phase 23 — Direct Move, Scale and Crop in the Preview (merged 2026-10-19 as `c652667`, PR #24)

- 2026-10-16 — audit (read only) and the specification; accepted by the product owner the same day with Q1–Q7 as
  recommended and Scale by the frame's corner handles added (D038).
- 2026-10-16 — Step 23.0: `origin/main` = `1aaedc8` (PR #23 merged; the local `main` still at `7318ba8`, not touched); the
  branch created from `origin/main`; D038, the Phase 23 steps, the manual plan skeleton, ROADMAP (Phase 22 merged, Phase 23
  current).
- 2026-10-16 / 19 — Steps 23.1–23.6 implemented (commits `2584104`, `589b66f`, `8c34f65`; 23.3–23.6 in one commit — the
  view-model, overlay, Scale and Crop share one control and were built together):
  - 23.1 (`Core`): `Composition/PreviewTransformMath` (`TransformFrame`, Move, ScaleFromCorner, AnchoredCrop) —
    `Core.Tests/PreviewTransformMathTests` (the anchoring checked on 320 layouts: two canvases × four sources × five
    visuals incl. 37° / −123.5° and scales 0.5–2 × eight drags; the limits, rounding, frames).
  - 23.2 (`Core`, `Timeline`): `ClipPropertyGesture` / `ClipPropertyChange.Gesture`, the merge rule of
    `SetClipPropertiesCommand` (X | Y now named "Change Position") — `Timeline.Tests/ClipPropertyGestureTests` (10).
  - 23.3–23.6 (`UI`, `App`): `PreviewTransformViewModel`, `PreviewTransformOverlay`, the Move / Crop buttons and the bar
    text in `PreviewView.axaml`, `ShortcutRouter` (Esc / swallowed keys), `ProjectFileWorkflow.BeforeSave`,
    `TimelineViewModel.SelectClipFromPreview`, `PreviewViewModel.Transform`, the shell wiring and the DI registration —
    `UI.Tests/PreviewTransformUiTests` (34 test cases), `HoldMarkupUiTests` (+1: the exclusion),
    `Rendering.Tests/PreviewTransformParityTests` (6: the anchored crop's pixels in the export, the 2 × 2 composition
    Preview = export, the text box hit test).
  - A save during a gesture: the gesture is cancelled first (its start written back, no step), then saved — the save point
    is always a completed step (test: `A_save_during_a_gesture_cancels_it_first_and_the_save_point_is_a_completed_step`).
- 2026-10-19 — Step 23.7 (verification & closeout):
  - Real app (Debug, `tools/manual/New-Phase23TransformFixture.ps1`, system input and UI Automation): the 24 rows of
    `docs/PHASE23_MANUAL_TEST_PLAN.md` — 23 PASS (parts left to the automated tests named in the rows), 1 NOT RUN (row 23,
    holds after a crop: no holds in the synthetic fixture). Found and fixed (`99b3118`): a frame past the canvas drawn
    over the neighbouring panels (the overlay now clips to its bounds); the corner handles of a full-canvas clip half cut
    off on the overlay's edge (the overlay reaches over the Preview's 16 px margin, `Inset`). Preview vs export: frame 1 of
    the exported 2 × 2 composition (moved, cropped, scaled) against the Preview — mean difference 2.5 / 255.
  - Gates: `dotnet build AiVideoEditor.sln -c Release --no-incremental -warnaserror` and the same in Debug 0 / 0;
    `dotnet test AiVideoEditor.sln -c Release --no-build` passed 3846, skipped 2 (the 4K scenes), failed 0 (Core 1085,
    Timeline 826, Project 485, UI 752, Export 108, Rendering 84, Video 354, ExportEndToEnd 128 + 2, Vision 24) — base
    `1aaedc8` 3446 / 2 / 0; `AIVE_HEAVY_TESTS=1` 3848 / 0 / 0; three runs with `--blame-hang --blame-hang-timeout 5m`
    3846 / 2 / 0 each, no hang, no dump; `git diff --check` clean.
  - State: Phase 23 implemented and verified by Claude; the product owner's acceptance pending. Local commits only — no
    push, pull request or merge.
- 2026-10-19 — **Phase 23 accepted by the product owner: PASS WITH NOTES** (23 / 24 rows PASS, row 23 NOT RUN). Two test
  additions requested before publishing, no product code changed (no defect found):
  - `PreviewTransformUiTests.The_hold_markup_stays_and_follows_the_picture_after_a_Move_and_a_Crop_and_survives_a_save`
    and `…Undoing_a_Move_and_a_Crop_leaves_the_hold_markup_untouched` — the markup object untouched by both gestures and
    their undo / redo; the route outline in the Preview's draw plan through the frame's own transform, moved with the
    picture, kept in place by the anchored crop and clipped to it; the same hold and place after a save and an open (v6).
  - `A_text_clip_moves_and_scales_but_has_no_crop` now drags the text's corner handle: Scale 1.5 → 2 around the centre,
    the position kept, the Inspector 200 %, one undo step "Scale Clip", Undo / Redo exact, no crop.
  - Row 23 of the manual plan stays NOT RUN (not checked in the real app); its automated coverage column names the new
    tests. Push of the branch and a pull request into `main` permitted; the merge stays with the product owner.
  - Gates after the additions: Release and Debug `--no-incremental -warnaserror` 0 / 0; the full suite passed 3848, skipped
    2 (the 4K scenes), failed 0 (UI 754); `AIVE_HEAVY_TESTS=1` 3850 / 0 / 0; three `--blame-hang --blame-hang-timeout 5m`
    runs 3848 / 2 / 0 each, no hang, no dump; `git diff --check` clean.

### Phase 22 — Timeline selection, snapping and making room (merged 2026-10-16 as `1aaedc8`, PR #23)

- 2026-10-15 — pre-flight (read only): local `main` was 3 commits behind `origin/main` (a fast-forward), the working tree
  clean except the untracked `.claude/`. Found in the code: Ctrl+click multi-selection with the link partner (AQ1), group
  moves in time (to another track only from one track), drag snapping by the group's outer edges (0, playhead, markers,
  clip edges; 8 px; on by default, N); no Ctrl+A, no marquee, no keyboard nudge, no auto-scroll, no snap of a drop; every
  overlap of a move, drop, paste, duplicate or text rejected. The specification (revision 2) and Q1–Q11 accepted by the
  product owner the same day (D037).
- 2026-10-15 — Step 22.0: `main` fast-forwarded to `7318ba8`; branch created; D037, the Phase 22 steps, the manual plan
  skeleton, ROADMAP (Phase 21 merged, Phase 22 current; the backlog FU-21.1, FU-21.2 and the vertical-video export kept
  outside Phase 22; the magnetic main track a future candidate).
- 2026-10-15 — Steps 22.1–22.5 implemented:
  - 22.1 / 22.2 (`UI`): `TimelineViewModel.Selection.cs` — Select All (unlocked tracks, partners, the earliest clip the
    primary), Escape (marquee → gesture → selection), the marquee (intersect, live, Ctrl adds, locked tracks skipped, Esc
    restores, a click without a drag clears / with Ctrl keeps); `TimelineClipSelection.SelectedCount` → the Inspector's
    "(1 of N selected)"; `ShortcutRouter` Ctrl+A (off in the markup mode) and Esc; the marquee overlay in
    `TimelineView.axaml`. In the markup mode a marquee leaves the mode as a click does — D037 §1 refined.
  - 22.3 (`Timeline`): `TimelineEditService.MakeRoom.cs` — the push on one track by the overlap, a gap absorbing it; the
    left collision, a push into a placed clip, a pushed partner without room / on a locked track, a dissolve of an
    unmoved clip refused; used by `MoveClips` (after `PlanPartnerShifts`, so the partners that follow a move are placed
    too), `AddClip` at a position, `PasteClips` / `DuplicateClips`, `AddTextClip`; `PreviewMove` for the drag preview.
  - 22.4: `Snap(…, accept)` and `SnapEngine.FindAll` — a target that would push a clip (or refuse the move) where the
    pointer's place would not is skipped; the drop snaps its start / end with the indicator while dragging
    (`ShowDropPreview`, `AddedClipDuration`), onto an empty track at 0 (Q8), exactly under the pointer with Snap off; the
    drag preview lays out every clip the move changes.
  - 22.5: `NudgeLeft` / `NudgeRight` (1 frame), `…Second` (the Shift+← / → step), Alt / Alt+Shift + arrows; the
    auto-scroll rule `AutoScrollStep` and a 16 ms timer in the view for a clip / edge drag and a marquee.
  - Tests: `Timeline.Tests/MakeRoomEditTests` (14), `UI.Tests/TimelineSelectionUiTests` (25 test cases with the theory rows),
    `ShortcutRoutingTests` (6 rows of its table). Changed by the refined rule (D037 §3): `EditOperationTests`, `ClipboardEditTests` ×2,
    `LinkedEditTests`, `TimelineClipboardUiTests` now assert the push or the left-collision refusal.
  - Found while writing the tests: none in the product code — three test setups were wrong (positions computed on the
    default 30 fps grid before the first 25 fps video fixed the rate; pointer moves under the 3 px drag threshold; the
    right auto-scroll zone's first pixel).
- Verification (Windows, Claude, 2026-10-15): `dotnet build AiVideoEditor.sln -c Release --no-incremental -warnaserror`
  0 errors / 0 warnings (Debug with `-warnaserror` also 0 / 0); full `dotnet test` (Release) passed 3446, skipped 2 (the
  4K heavy scenes), failed 0 — base `7318ba8` 3407 / 2 / 0; `git diff --check` clean. Not run: the heavy scenes, the
  `--blame-hang` runs, and every row of `docs/PHASE22_MANUAL_TEST_PLAN.md` in the real app (the marquee drawing, the
  drop indicator, the auto-scroll timer and the Alt keys on Windows are checked only there) — Step 22.6.
- 2026-10-15 / 16 — Step 22.6 (verification & closeout), on `f4383c3`; no product code changed:
  - Gates: `dotnet build AiVideoEditor.sln -c Release --no-incremental -warnaserror` and the same in Debug 0 / 0; `dotnet
    test AiVideoEditor.sln -c Release --no-build` passed 3446, skipped 2 (the 4K scenes), failed 0; `AIVE_HEAVY_TESTS=1`
    the same command 3448 / 0 / 0; three runs with `--blame-hang --blame-hang-timeout 5m` 3446 / 2 / 0 each, no hang, no
    dump; `git diff --check` clean.
  - Real app (Debug, the Phase 10 fixture, UI Automation and system mouse / keyboard input, results read from the saved
    `project.json`, the status bar, the Inspector and screenshots): the 25 rows of `docs/PHASE22_MANUAL_TEST_PLAN.md` PASS —
    Ctrl+A with locked tracks and a partner, Ctrl+A in a text box and in the markup mode, Esc, the marquee (live, Ctrl,
    Esc), the commands on such selections, Snap of a clip and a group, a skipped snap that would push, the snapped drop
    (an edge, an empty track at 0, Snap off), the push with its preview and a gap, the left collision, a linked partner
    following / refusing, dissolves kept / refusing, Paste / Duplicate / + Text, Insert / Overwrite unchanged, Alt nudges
    with the Preview, the auto-scroll (clip, marquee, edge), a locked track, a running export (the modal progress window
    blocks the main window), trims / Close Gap / Ripple Delete, the 1024 / 1440 px layouts. Regression: the fixture saved
    by the Phase 21 build (`7318ba8` from `git archive`) and by Phase 22 is byte for byte the same v6 file; Phase 21 opens
    the Phase 22 save.
  - Found: no product defect. A harness error first looked like one — Alt+Shift+arrow moving by one frame: the arrows were
    sent without `KEYEVENTF_EXTENDEDKEY`, so Windows treated them as numpad arrows and released Shift before them (a key
    log in a temporary, reverted line of `MainWindow.OnKeyDown` showed `Right Alt`); with the flag the app receives
    `Right Alt, Shift` and moves one second. Observation outside D037: FU-22.1 (ROADMAP) — the hold markup mode left on its
    own once after entering it at 00:00:10:00 (the playhead then on 00:00:09:23).
  - Side effects on this machine: the app writes its logs, recovery files and the recent-projects list under the real
    `%LOCALAPPDATA%\AiVideoEditor` (the `LOCALAPPDATA` variable does not move it) — the fixture folder was added to
    "Recent"; every run closed normally, no recovery file left.
  - State: Phase 22 implemented and verified by Claude.
- 2026-10-16 — **Phase 22 accepted by the product owner** (the manual plan passed, the gates green). Push of
  `feat/phase-22-timeline-ux` and a pull request into `main` permitted; the merge stays with the product owner. FU-21.1,
  FU-21.2, the vertical-video export and FU-22.1 stay outside the phase.
- Not merged branch noticed, untouched: `fix/preview-refresh-beyond-end` (`7b118a7`, worktree `.claude/worktrees/
  modest-albattani-c2ae6e`) — probably superseded by PR #16.

### Phase 21 — Animation of the hold outlines (merged 2026-10-15 as `7318ba8`, PR #22)

- 2026-10-15 — `main` = `origin/main` = `a657bff` (PR #21 merged, Phase 20). Branch created from it. Read: the D036
  specification and the five answers, D025 (the frame-grid fades), D034, D035, the snapshot / draw plan / painter path, the
  markup view-model and overlay, the serializer.
- Done (Steps 21.1–21.5): `HoldAnimation` on `HoldMarkup` (null = off) with limits; `Core/Playback/HoldAnimationRule`
  (start frame from the source time, exact at every rate and speed; `n0 + Frames(r · Interval)`; the D025 ramps; area
  centroid order) and `HoldSchedule`; `HoldOutline.Schedule` built with the clip's timing; `LayersAt` sets
  `PictureLayer.OutlineOpacities`; `OutlineDraw.PolygonOpacities` (hidden contours left out); `CompositionPainter` composites
  each opacity group through an opacity mask; `SetHoldAnimation` + `HoldMarkupFields.Animation*` (one setting merges, on / off
  never); `project.json` v6; the Inspector's "Animation" block (summary, past-the-end warning, Set to playhead, export lock);
  the markup overlay's dashed outlines of every contour while the route is animated.
- Found by the tests and fixed in the phase: Avalonia's Skia `PushOpacity` multiplies each draw call's alpha (no layer), so a
  fading keyline showed through its core (143 instead of ≈ 160 on the test) → the outline groups are composited through
  `PushOpacityMask` with the combined hold × layer opacity. This also changes, for the better, an outline with a keyline on a
  translucent or fading clip (D036 §4).
- Tests added: `Core.Tests/HoldAnimationRuleTests`, `HoldAnimationSnapshotTests` (20); `Timeline.Tests/HoldAnimationEditTests`
  (5); `Project.Tests/HoldAnimationPersistenceTests` (18); `Rendering.Tests/HoldAnimationRenderTests` (7); `UI.Tests/
  HoldMarkupUiTests` Phase 21 section (4); `ExportEndToEnd.Tests/ExportHoldAnimationEndToEndTests` (1). The current-version
  assertions of older persistence tests moved from 5 to 6.
- Cloud verification environment (not Windows): Ubuntu 24.04, .NET SDK 8.0.131 from apt, Xvfb for the Avalonia rendering
  tests, ffmpeg 7.0.2 static (PyPI `imageio-ffmpeg`) with the distribution's ffprobe 6.1. The baseline on `a657bff` there:
  201 failing tests, all environment-specific (Windows paths `C:\…`, `.cmd` scripts, a missing font, AAC sample counts of
  the ffmpeg / ffprobe pair in the end-to-end harness). The comparison with this baseline is in "Verification" below.
- Verification in the cloud (2026-10-15): `dotnet build AiVideoEditor.sln -c Release --no-incremental -warnaserror`
  0 errors / 0 warnings; the full `dotnet test AiVideoEditor.sln` (Debug): 3409 run, 3205 passed, 2 skipped, 202 failed —
  the 201 baseline failures unchanged, none fixed or added by the phase, plus the new end-to-end test, whose every
  animation check passes (Preview = export canvas bytes on frames 4 / 7 / 12 / 20 / 34 / 40, the schedule's pixel values,
  MP4 vs canvas mean |Δ| ≤ 2.02) and which then fails in the harness's `AssertValidMp4` on the AAC sample count (96256 vs
  96000) — the same environment failure as 88 baseline end-to-end tests. Core / Timeline / Project / Rendering / UI again in
  Release after the last edits: no failure outside the baseline. The Phase 20 tests (`HoldMarkupUiTests`,
  `HoldMarkupEditTests`, `ContourEditingTests`, `HoldMarkupPersistenceTests`, `HoldOutlineRenderTests`) pass. `git diff
  --check` clean.
- 2026-10-15 — verification on Windows (Claude, a separate check of `8e28d32`, no file changed): Release build with
  `-warnaserror` 0 errors / 0 warnings; full `dotnet test AiVideoEditor.sln` (Release) passed 3407, failed 0, skipped 2
  (the 4K heavy scenes); on the base `a657bff` 3352 / 0 / 2 — the +55 are exactly the new Phase 21 tests, no test lost, no
  new failure. The cloud's end-to-end AAC failure does not occur on Windows.
- 2026-10-15 — the product owner checked Phase 21 in the real app and accepted the main functionality: the outline
  animation and fades in the Preview, the dashed contours in the markup mode, the manual contour correction, Trim / Slip /
  speed change / Split, the timeline display, the export with the exported video reopened, save and reopen of the project
  (manual plan rows 3, 10, 11, 14–17, 22, 23). The other rows stay NOT RUN in the real app.
- Follow-ups recorded, not in the scope of Phase 21 (`ROADMAP.md` "Follow-ups and backlog"): FU-21.1 the "Previous marker"
  status message; FU-21.2 markers staying in place when a clip moves — by D027 the decided behaviour of sequence markers, a
  product question whether clip-bound markers are wanted; the export of vertical video without unwanted black bars — the
  framing to be decided before any code change.
- Next: the pull request into `main` (no merge without the product owner's confirmation).

### Phase 20 — Manual correction of hold contours (merged 2026-10-15 as `a657bff`, PR #21)

- 2026-10-15 — PR #20 (Phase 19) merged into `main` as `2d0a10b`, CI green (the product owner). Branch
  `feat/phase-20-hold-contour-editing` created from `origin/main` = `2d0a10b`. Read: D034, the "Hold contour correction"
  proposal (DEVELOPMENT_PLAN "Future ideas"), ROADMAP, ARCHITECTURE, the markup code (`HoldMarkupViewModel`,
  `HoldMarkupOverlay`, `TimelineEditService.HoldMarkup`, `SetHoldMarkupCommand`, `MaskContour`).
- Decision D035 (from the assignment): the gestures (drag, Alt+click insert, Delete over a handle / double-click remove,
  at least three, no self-crossing), dense contours with a display subset of handles and lossless geometry (a drag moves
  the hidden vertices by a falloff, every other vertex exact), the same hold id and samples, the colour unchanged, one
  undo step per gesture, never merged, locked track / export refused, `project.json` stays v5 (no format change needed:
  a corrected contour is an ordinary polygon). A deliberate difference from the proposal: the proposal edited the coarse
  polygon (lossy); D035 keeps every vertex, as the assignment requires.
- Steps 20.1–20.3 (`7b2616d`): Core `ContourEditing` (+ `MaskContour.SimplifyIndices`); `ReplaceHoldContour` +
  `HoldMarkupFields.Contour`; the view-model and overlay gestures; tests in Core / Timeline / Project / Rendering / UI.
  Full suite (Release): passed 3349, skipped 2 (the 4K heavy scenes), failed 0.
- Step 20.4 — real-app run (Claude, 2026-10-15; `docs/PHASE20_MANUAL_TEST_PLAN.md`): scenarios 1–12 passed; three
  defects found and fixed in the run: (1) a small hold in the Preview showed overlapping handles → handles thinned to at
  least 14 screen pixels apart (`ContourEditing.Handles(..., minSpacingPixels)`, `HoldMarkupViewModel.SetHandleSpacing`
  from the overlay); (2) Alt+click on a dense contour (edges shorter than a pixel) was silently ignored → the vertex there
  becomes a handle; (3) Alt+click near a handle was taken as a handle press → with Alt the outline wins; Alt+click away
  from the outline now says where to click. Export checked with ffmpeg: the saved 14-vertex contour drawn exactly (381 of
  381 edge samples on the line), no handles in the video.
- Closeout verification after the fixes: `dotnet build AiVideoEditor.sln -c Release --no-incremental -warnaserror`
  0 errors / 0 warnings; full suite (Release) passed 3352, skipped 2 (the 4K heavy scenes), failed 0; `git diff --check`
  clean. Not run in this phase: the local real-weights suite (`tests/Vision.ModelTests` — Phase 20 changes no inference
  code), the `--blame-hang` repeats.
- 2026-10-15 — the product owner checked the correction on their own clips: everything correct, the implementation
  accepted (manual plan row 16). Push of the branch and a pull request into `main` permitted; merge and Phase 21 only
  after a separate confirmation.

### Phase 19 — AI hold markup (merged 2026-10-15 as `2d0a10b`, PR #20)

- 2026-10-14 — read-only pre-flights after the Phase 18 merge (timeline / media / Preview / localization UX; the roadmap
  revision with AI as the main product direction — no AI code existed; the AI MVP pre-analysis). No repository change.
- 2026-10-14 — experiments outside the repository (a separate Python environment; nothing added to the solution):
  E1 — SAM 2.1 Large, one click per hold, graded by the product owner on numbered sheets: 164 SDR clicks on 7 clips,
  155/164 without marked problems (О 4: c6 №16, c1 №16, c8 №8, c8 №24 — the wall instead of a hold; К 5: c0 №19 — an
  occluded edge, c1 №3 / №8 / №18, c8 №16); HDR pilot 22/24 (biased sample, separate). ONNX (samexporter) + DirectML
  works; DirectML = CPU on the E1 set. E2 — 12 SDR clips: static contours drift ≤ 6.3 px (p95 ≤ 4.2 px) at 1080p; a
  global 2D compensation deferred. RF-DETR-Seg not tried (no dataset with a verifiable licence). Licences of everything
  downloaded recorded.
- 2026-10-14 — D034 accepted (specification revision 5); ROADMAP / DEVELOPMENT_PLAN: AI is the main direction, the
  route animation recorded as a future idea (not a phase).
- 2026-10-14 — branch `feat/ai-hold-markup` created from `origin/main` = `c29a767`; the D034 / ROADMAP / plan changes
  carried over from the working tree (identical to a backup patch); not committed.
- 2026-10-14 — the E1 / E2 reference data moved out of the temporary folder to
  `%USERPROFILE%\Desktop\AiVideoEditor-E1-Reference\` (never in the repository): 2424 files identical by SHA-256 to the
  source, plus the owner's marks, the environment lock, the reference ONNX masks, the protocol, `README.md`,
  `MANIFEST.sha256`.
- 2026-10-14 — criterion-10 protocol checked: with SAM 2's own preprocessing the pinned ONNX model matches the graded
  (PyTorch bf16) masks with median IoU 0.9955; 126 of 164 SDR clicks reach IoU ≥ 0.98, 38 do not → variant B (product
  owner): the 38 re-graded once on the ONNX masks before the implementation; re-check sheets prepared; the owner's
  re-grade pending.
- 2026-10-14 — Step 19.0 (documentation): the Phase 18 merge recorded, Phase 19 and its steps, the manual plan's skeleton;
  not committed.
- 2026-10-14 — the product owner's re-check of the 38 clicks (kept apart from the original marks; reference folder
  `recheck/`): 32 without problems, О 3 (c1 №19, c6 №16, c8 №8 — clicks on the wall), К 3 (c1 №3, №8, №18). With the 126
  inherited marks (122 without problems): **154/164** for the pinned ONNX model on the E1 set — one below the D034
  criterion-10 bar of 155. For c1 №16 (inherited О) and c1 №19 all three masks exceed 2 % of the frame: the sheets showed
  the highest-scoring (wall) mask, while D034 §1 hides masks over 2 % (no candidate).
- 2026-10-14 — E1 final (product owner): c1 №16 and c1 №19 graded on the D034 behaviour (sheet `nomask_c1`): no
  candidate is shown — without problems. Two views, both recorded in the reference folder (`recheck/summary_final.json`,
  `recheck/protocol_d034_behaviour.csv`; the original marks and protocols unchanged): segmentation quality of the pinned
  ONNX model **154/164** (О 5, К 5); user-visible behaviour under D034 **156/164** (О 3: c6 №16, c8 №8, c8 №24; К 5:
  c0 №19 — occlusion, c1 №3, №8, №18, c8 №16) — **criterion 10 (≥ 155/164) met on the E1 set**. D034 unchanged. The
  implementation not started — it needs the product owner's separate permission.
- 2026-10-14 — the product owner's permission to implement Phase 19 by D034 rev. 5 (scope and criteria unchanged).
- Steps 19.1–19.2 (`4a83032`): Core `HoldMarkup` / `Hold` / OKLab / `RouteColor` (palette of 12 + white + black, maximin,
  keyline T = 0.20 until 19.6); `project.json` v5 (v4 read, a newer version refused, damaged markup refused; the samples
  of every hold round-trip exactly); `AddHold` / `RemoveHold` / `SetHoldStyle` as undoable commands (style changes
  merge, holds never); Split / Duplicate / Paste copy the markup.
- Step 19.3 (`90de6f4`): the outline in the playback snapshot and one `OutlineDraw` in `CompositionDrawPlan`, painted by
  `CompositionPainter` for the Preview and the export (layer-local, clipped to the crop, the layer's opacity, the stroke on
  the canvas's short side, keyline 50 / 25 / 25; 1 px minimum in the Preview only).
- Step 19.4 (`8f2c0dc`): `src/Vision` — `OnnxHoldSegmentationService` (ONNX Runtime DirectML 1.24.4, SHA-256 check of
  the pinned files, CPU fallback with one retry, cancellation), SAM 2 pre- / postprocessing in C#; Core
  `HoldCandidateRules` (masks > 2 % hidden), `MaskContour`, `HoldColorSampler`; `tests/Vision.Tests` (in the solution, no
  weights) and `tests/Vision.ModelTests` (local, outside the solution). Local run `results/20261014-215129`: the three
  alternatives equal to the Python reference (median IoU 1.0000, order 188/188), criterion 10 156/164, DirectML = CPU,
  GPU frame 368 ms / CPU 8.4 s, click 45 ms (median).
- Step 19.5: the markup mode — `HoldMarkupViewModel` (the Inspector's "Holds" section: width, colour Auto / Manual with
  the palette and #RRGGBB, keyline Auto / On / Off; "Mark holds": guards, model check and frame preparation with progress
  and cancellation, click → candidate with its visible alternatives (Tab / Shift+Tab / wheel), Shift+click refines to one
  mask, Enter confirms (contour + colour samples, one undo step), Esc, a click on a hold selects it and Delete removes it;
  seek / Play / Source / another clip / an export / another project leave the mode), `HoldMarkupFrameSource` (the
  Preview's frame under the playhead at full display size through the app's decoder, software, the D033 HDR rule),
  `HoldMarkupOverlay` over the Preview (click mapping through the viewport and the layer geometry, candidate, selected
  hold, loupe), `ShortcutRouter` keys of the mode first; App: `AppPaths.ModelsFolder`, the service registrations
  (copying the x64 `DirectML.dll` redistributable next to the app was tried and withdrawn at 19.7 — see there). Tests: `tests/UI.Tests/HoldMarkupUiTests.cs` (13); the local `MarkupPipelineTests` — the markup frame of
  c6 at 0.5 s is bit-identical to the E1 reference frame and a reference click gives a valid hold. Full solution suite:
  3295 passed, 2 skipped (the known 4K scenes). The scenario in the real app — the manual plan (product owner).
- Step 19.6: keyline threshold calibrated outside the repository (`<E1>/results/calibration-20261014-224451/`): the
  colour samples of the 164 E1 clicks through the app's own pipeline (local `KeylineCalibrationTests`; 162 sampled, c1
  №16 / №19 no candidate), 24 routes (holds grouped by surface colour); the Auto colour scores ≥ 0.50 on every route, so
  T matters for manual colours (scores 0.028–0.773). Example sheets per score band with and without the keyline: below
  ≈ 0.12 the plain line merges with the holds, from ≈ 0.15 it reads alone → **T = 0.12** in `RouteColor` with a test;
  the product owner's acceptance pending (manual plan #16). Observation for the owner: the Auto colour is mostly black or
  white on the E1 walls (the maximin favours lightness contrast) — D034 allows adjusting the palette at this step; left
  unchanged.
- Step 19.7: `docs/AI_MODEL.md` — the files and checksums, installing, the messages, the runtime, the multi-point
  decision (the pinned decoder always returns three masks; a refined candidate shows the best visible one), the licences
  checked 2026-10-14 (SAM 2 at `2b90b9f`: Apache-2.0, **no NOTICE file** — confirmed through the GitHub API listing of
  the commit's tree; `LICENSE_cctorch` BSD-3 not part of the ONNX; the checkpoint Apache-2.0 per the commit's README;
  samexporter 0.5.0 MIT with the OpenAI CLIP MIT licence; onnx, PyTorch, ONNX Runtime) and the export recipe with the
  checkpoint's SHA-256. Found while checking: the `DirectML.dll` redistributable is under the Microsoft Software License
  Terms (Windows / Xbox only, usage data collection) — not a permissive licence, so it is **not shipped**; ONNX Runtime
  uses the Windows copy (as in the 19.4 measurements), the CPU fallback covers its failure; shipping it is left to the
  product owner. ARCHITECTURE (Vision, the AI section, format v5), CLAUDE.md (20 projects), `docs/README.md`.
- Step 19.8 (closeout, Claude): `dotnet build --no-incremental -warnaserror` Release and Debug 0 / 0 (also the local
  suite's project); the full suite 3296 passed / 2 skipped (the 4K scenes) / 0 failed, three `--blame-hang` runs the same,
  no hang; `AIVE_HEAVY_TESTS=1` ExportEndToEnd 129 / 0 / 0; after the fix below 3297 / 2 / 0 and three more
  `--blame-hang` runs (see the closeout note). Local real-weights suite 9 / 9 (report `<E1>/results/20261014-230816/`):
  C# = Python reference (median IoU 1.0000, order 188/188), **criterion 10: 156/164** (О 3, К 5, RECHECK 0), DirectML =
  CPU (median IoU 1.0000), GPU frame 417 ms median / CPU 8.0 s, click 49 ms; the calibration samples identical between
  runs (system vs redistributable DirectML). Real app (Debug, isolated profile, fixture
  `tools/manual/New-Phase19MarkupFixture.ps1` with c6): the Holds section, Mark holds with progress (5.9 s with the first
  SHA-256 check), a candidate under the click, "Outline 1 of 3" → Tab → "2 of 3", the "No hold there" message, the loupe
  matching the frame, Enter adding a hold drawn by the composition in the Auto colour (black). Of five quick click / Enter
  pairs only one hold was added; not reproduced headlessly with the real model (new local `MarkupScenarioTests`, 6 of 6);
  the click-during-confirm race closed anyway (a click waits for a running confirm; Tab / wheel / Esc don't cancel it;
  UI test). The mode's hint moved below the picture (it covered holds). The run was stopped early because the product
  owner was using the desktop (synthesized input could reach other windows; the last Esc and click may have gone to a
  browser window — no visible effect). D034 status and implementation notes recorded (decision text unchanged).
- Step 19.8 phase review (independent, read-only): FAIL with four small corrections, no architectural issue — all fixed:
  the missing-model message names the expected version `sam2.1-large-v1`; only known DirectML failures of a run (DXGI
  device removed / hung / reset, out of memory, D3D12 / DirectML) move to the CPU, an unknown one aborts on the device
  (test of the mapping); view-model tests for Play, the Source mode, an export (style edit refused, mode left), another
  project and Esc while preparing; the manual plan's statuses corrected; a stale ROADMAP line. Also from its notes: an
  Enter pressed while the model is still predicting is applied when the candidate appears (the likely cause of the
  real-app #9 result); a late `Start` continuation never acts on a newer session; a faulted confirm is reported, never
  thrown into the pointer handler; a style edit keeps the stored Auto colour (D034 §5: recomputed only when the holds
  change or on switching to Auto), the test now able to see a recompute. Open questions for the product owner: which
  statistic the §7 performance bounds use (medians meet them; the first GPU frame after loading took 3.8 s, the slowest
  click 155 ms); whether a Shift+click leaving every mask over 2 % should keep the earlier candidate (now discarded).
- Step 19.8 final verification (after the review corrections): `-warnaserror` Release and Debug 0 / 0; the full suite
  **3307 passed, 2 skipped (the 4K scenes), 0 failed**, three `--blame-hang` runs the same, no hang; `AIVE_HEAVY_TESTS=1`
  ExportEndToEnd 129 / 0 / 0; the local real-weights suite 9 / 9, criterion 10 156/164 (report
  `<E1>/results/20261014-232154/`). On the way one `--blame-hang` run hung in
  `ProjectCommandsTests.Edit_made_while_saving_from_the_prompt_is_not_lost` (Phase 6, untouched by Phase 19): a test
  deadlock when the file writes complete synchronously — `BeforeCommit` then blocks the test thread before the close
  task is returned; the close (and the same pattern in `AutosaveServiceTests`) now runs off the test thread. A timing
  race in the new early-Enter UI test fixed too (15 of 15 repeats green).
- 2026-10-15 — real-app acceptance run by Claude with the product owner's permission (GUI; results per row in
  `docs/PHASE19_MANUAL_TEST_PLAN.md`, "real-app run 2"): Debug build, isolated profiles, fixtures for c6, c8 and the HLG
  clip; synthesized input only after a foreground / window-under-point check (it stopped the run once — no input sent).
  PASS: 1–3, 5–11, 12 at the markup frame, 13 (1080p, 1080 × 1920, 4K), 14, 15, 17–23, 26 (three clips), R1 (the v4
  project exported byte-identical by the Phase 18 and the Phase 19 builds), R2 for the tools run. #9: 7 of 7 quick
  click / Enter pairs, twice. BLOCKED: #4 (no way to force a DirectML failure in the GUI). NOT RUN: 720p canvas; in R2
  slip, ripple trim, J / L cuts, unlink, sound-only insert. Not accepted (the owner's): #16 (T), the human time to mark
  a route (#26). Limitation seen: the HLG clip reframes after ≈ 1 s, so static outlines leave the holds — camera motion,
  not in the MVP (D034).
  Defects found and fixed (with tests): the markup hint below the picture shrank the Preview by a quarter → status and
  buttons in the Preview bar; Mark holds was offered on a locked track where every confirm is refused → off there, and
  locking leaves the mode (`9c145ca`); the missing-model message named a relative folder under an unset profile → full
  path (`8f2ff61`); the fixture script took a phone clip's odd average frame rate → `r_frame_rate` (`8f2ff61`).
- 2026-10-15 — performance profile (local `PerformanceProfileTests`, no GUI, RTX 4070 SUPER, E1 4K frames; report
  `<E1>/results/perf-20261015-002945/perf.md`, repeated in `perf-20261015-110442`; ms, median / p95 / max): model check (SHA-256) 476 / 496 / 496; session
  creation 3279 / 3600 / 3600; fresh service `EnsureReady` (check + sessions) 4088 / 4089 / 4089 — once per session;
  first `PrepareFrame` after it 444 / 450 / 450, then 237; warm encode 191 / 194 / 195, preprocess 43 / 58 / 60; the
  app's 4K markup frame decode 682 / 853 / 853; click (decode + upsample of three masks) 37 / 64 / 125 over 164 clicks;
  confirm (component + contour + colour samples) 27 / 48 / 1128 (the maximum on a whole-wall mask, which the app never
  offers). The earlier "first frame 3.8 s" and "slowest click 155 ms" of the local suite were taken while xUnit ran
  the other GPU test classes in parallel — not representative (a parallel rerun even showed a 2.4 s click); the local
  suite now runs one class at a time (`xunit.runner.json`). Open for the owner: whether "frame preparation ≤ 1 s"
  includes the 4K decode (with it ≈ 0.9–1.3 s) and the once-per-session start (≈ 4–6 s in the app).
- 2026-10-15 — Shift+click proposal (not implemented, the owner decides): when a refinement (two or more points) leaves
  no mask under 2 % of the frame, keep the previous candidate (its points, masks and shown outline) and drop only the
  new point, with the status "No smaller outline with that point — kept the previous one."; today the candidate is
  discarded. Change: `HoldMarkupViewModel.PredictAsync` restores the saved state instead of `ClearCandidate()` when
  `points.Count > 1`; a UI test (fake model: walls only on the second prediction) checks the candidate and its points.
- 2026-10-15 — final verification after the real-app fixes: `-warnaserror` Release and Debug 0 / 0; the full suite
  **3309 passed, 2 skipped, 0 failed**, three `--blame-hang` runs the same (no hang, no dump); `AIVE_HEAVY_TESTS=1`
  ExportEndToEnd 129 / 0 / 0; the local real-weights suite **10 / 10** (one class at a time; report
  `<E1>/results/20261015-110340/`): criterion 10 156/164, C# = Python reference, DirectML = CPU, frame preparation
  median 350 / max 472 ms (first 379 ms), click median 41 / max 122 ms, CPU 7.4 s. Stray app data written to the
  repository root during the no-model run (an unset profile makes the app's data folder relative) removed; the model
  folder itself is named in full since `8f2ff61`.
- 2026-10-15 — the product owner's closing items:
  - Shift+click (`5dc65f3`): a refinement leaving no mask under 2 % keeps the previous candidate (masks, outline, the
    alternative shown), drops only the new point and says so; an Enter pressed during it is dropped; nothing is
    confirmed. UI tests: the rejected refinement, the following normal refinement, the early Enter, Shift+click without
    a candidate (a plain click; "No hold there").
  - D034 §7 reading (`416a71a`): frame preparation = decoded frame → ready for the first click, GPU median ≤ 1 s; the
    decode and the cold start reported separately; the full user scenario reported. Recorded as a D034 implementation
    note (§7 text and thresholds unchanged); `docs/AI_MODEL.md` "Performance": frame preparation median 350 ms (max
    472; the first after loading 428), CPU 7.4 s, click 41 ms median / 122 ms max through the service; decode 699 ms
    median; cold start 3.96 s (SHA-256 455 ms + sessions 3.25 s); full scenario ≈ 5.1 s first in a session (5.8 s
    observed in the app), ≈ 1 s later. The cold start is now said in the progress ("Loading the hold model…").
  - T: report for the owner (`<E1>/results/calibration-20261014-224451/T_REPORT.md`, `T_examples.png`,
    `zoom_bands.png`). Revised finding: in 0.12–0.20 both versions read — a trade-off, not a clear win for 0.12; routes
    outlined in their own colour score 0.03–0.30 (keyline on for 5 / 24 at 0.12, 16 / 24 at 0.20). The real-app
    observation (Auto black, Auto keyline never on) is explained by the scores (Auto 0.39–0.62, best saturated colour
    0.33–0.42), confirmed by an independent recomputation and a ring analysis on c8's dark panels — no check error; the
    E1 walls have no very dark wall or mixed-colour route. T unchanged (0.12), not accepted; the code comment reworded.
  - Verification: UI.Tests 680 / 680 after each change (the changes touch the UI view model and documentation only);
    criterion 10 unchanged at 156/164 — no code on the model path (Core, Vision) changed since the last real-weights run except a comment
    (`<E1>/results/20261015-110340/`), so the suites were not rerun (the product owner's instruction).
- 2026-10-15 — the product owner's final decisions:
  - T = 0.16 (`56e0fbc`), checked first on the same samples and protocol: own-colour routes with the keyline 9 / 24
    (5 at 0.12, 16 at 0.20; added c10 blue 0.147, c10 yellow 0.141, c6 red 0.160, c7 teal 0.148); the Auto colour none.
    Examples `T016_examples.png` with the calibration.
  - Auto colour saturated first: the maximin over the 12 saturated colours when it reaches T, else white / black when
    they reach T, else the maximin over all 14 with the keyline; the readability bound is T itself (calibrated on E1),
    no new weight. E1: saturated on 24 / 24 routes (lime 14, magenta 7, yellow 2, indigo 1; before black 14, white 5,
    lime 5); the minimum route score 0.325–0.659, median 0.460 (before 0.502–0.773, 0.545) — ≥ 2 × T, no keyline; the
    app projects c6 / c8 / HLG black → magenta. `palette_old_vs_new.png`; scripts in the calibration's `scripts/`. Tests:
    a saturated colour over black, the reserve, the keyline when nothing reads, 500 pseudo-random routes (never below T
    when a readable colour exists). Stored Auto colours of existing markups stay until their holds change (§5).
  - The human time to mark a route: not measured yet (manual plan #26), not blocking Phase 19.
- 2026-10-15 — large holds (the product owner's report on `VID_20251223_193501.mp4`, frame at 0.600 s): three holds of
  2.48 / 3.39 / 6.18 % of the frame; the model's best mask for each (score 0.99, IoU ≈ 0.95 with the owner's outline) was
  hidden by the 2 % rule, so only parts (IoU 0.07–0.71) or nothing were offered and Shift+click converged on the same
  hidden mask. Investigation data `<E1>/results/large-holds-20261015/`. Variant A chosen: masks up to 2 % as before,
  2–20 % with score ≥ 0.9, over 20 % hidden (`HoldCandidateRules.IsOffered`; tests for the 2 % / 20 % / 0.9 bounds, a
  large correct mask, the wall, small masks; status messages no longer say "2 %"). Checks: the problem frame (local
  `LargeHoldsTests`) 14 of 15 clicks give the hold at once, the logo click after one Shift+click, 40 wall clicks no
  candidate over 2 %; E1 original rule 156/164 (accepted) and amended rule 156/164 (`20261015-121935`, no choice
  changed). Known wrong large candidates on four more close-ups (clips 5, 15, 29, 32): wall panel 18.7 %, floor 9.0 /
  18.4 %, ceiling 5.6 / 2.3 %, wall-bottom strip, graffiti areas, people 2.3–4.9 % — recorded in D034 (a high score does
  not guarantee the right object; bounds provisional). Next product stage proposed: vertex editing of a hold's contour
  (`docs/DEVELOPMENT_PLAN.md`, "Future ideas"; ROADMAP).

### Phase 18 — HDR → SDR of phone footage (complete; PR #19 merged as `c29a767`, CI green)

Steps (D033): 18.1 pre-flight · 18.2 sync after the merge & scope formalization · 18.3 colour rule & LUT generator ·
18.4 colour metadata · 18.5 decoder & LUT cache · 18.6 parity, export & measurement · 18.7 UI · 18.8 closeout.

- Step 18.1 done (2026-10-13) — pre-flight on `origin/main` = `fa96468` (PR #18 merged; tree = `1564c02`); local `main`
  fast-forwarded `79e4e78` → `fa96468`. Candidates reported: A keyframes, B on-canvas manipulation + text styling, C HDR →
  SDR (recommended), D freeze frame / reverse, E stabilization; an independent phase-reviewer pre-flight (PASS WITH NOTES:
  10 of 11 claims confirmed, the leftover-branch claim partly). The product owner chose C. Measurements (scripts and
  results in the session's scratch folder, outside the repository; no code, no test run of the project):
  - Inventory of the product owner's 13 files in `VideosForTest/` (excluded locally by `.git/info/exclude`): all HEVC
    Main 10, 4K, HLG / BT.2020 NCL / limited; Vivo: Dolby Vision 8.4, 60 fps; Huawei: HDR Vivid, mastering 1000 nit,
    30 fps; 9 portrait; 3 with dropped frames.
  - 25 moments of 5 clips × 12 variants (current chain, gamut-only diagnostic, clip / hable / mobius / reinhard at `npl`
    100 / 203, `desat` 2): the current picture washed out; hable dull, clip blows highlights, `desat=2` washes out.
  - The warm shift of the `zscale` candidates traced to zimg's per-channel HLG OOTF (`agamma=1`, the default; source and
    measurement); the BT.2100 OOTF on luminance (`agamma=0` or a LUT) matches the product owner's gallery screenshots in
    relative saturation; the per-channel tone curve shifts saturated hues (rejected); gamut compression changes only
    near-edge colours. L2 chosen.
  - The 65³ LUT against a double-precision reference: ΔE76 ≤ 1.0 on real 4K crops, ≤ 1.5 on synthetic gamut-edge colours,
    neutral ≤ 0.03 LSB; no visible artifact. Throughput (ffmpeg): L2 at 4K about 56 fps, at the Preview bound about 140
    fps; hardware = software bit for bit (`dxva2`, one machine).
  - Superwhites: up to 0.9 % of pixels above 1.0 (max 1.18); with a 1000 nit peak neutral highlights render white either
    way and the footage carries no detail above 1000 nit; kept to 1.1 by the LUT domain (`DOMAIN_MAX`, verified), the gain
    for coloured light sources not shown on real footage. PQ checked for feasibility on synthetic files (formulas, the
    reference white consistent with HLG, mastering / CLL read by ffprobe).
  - Found for the implementation: the Preview bound gives odd portrait sizes that `zscale` refuses on 4:2:0.
- Step 18.2 done (2026-10-13) — documentation only: the PR #18 merge (ROADMAP, README, DEVELOPMENT_PLAN, D032 "After the
  merge", this file), the ROADMAP's two undefined stabilization items removed (D032 "Context"), D033, the Phase 18 steps,
  `docs/PHASE18_MANUAL_TEST_PLAN.md` (skeleton), `docs/README.md`. Product owner decisions recorded in D033 §2 (HQ1–HQ6,
  superwhites, LUT generated at 65³, PQ in scope). Independent phase review of the documents: PASS WITH NOTES, no
  blocking issue; its notes taken into D033 (T1 probes, T2 / T3 the "colour probed" marker and no export block for
  SDR / untagged / unprobeable assets, the step-0 options, `Lpeak` = 203, the LUT cache location, the HQ5 wording); OQ1
  (a preflight warning for unsupported HDR variants) answered by the product owner: yes, non-blocking, the file and the
  reason named, never for SDR or untagged files. Committed on `feat/phase-18-hdr-sdr` (`abb2254`); no build or test run.
- Step 18.3 done (`bb7da2e`) — the rule in Core (D033 §3): `Core.Color.HdrToSdr` (double precision, each step once; the
  BT.2020 → BT.709 matrix derived from the primaries so neutral stays exactly neutral — the rounded 4-decimal matrix
  tinted grey by ~10⁻⁴), `HdrColor` (which assets, unsupported reasons, the PQ peak, the Inspector text, bit depth from
  the pixel format), `HdrLut` (the 65³ `.cube`, deterministic). `Core.Tests/HdrToSdrTests` (63, against independently
  evaluated BT.2100 / ST 2084 values and a step-by-step reference); 13 mutations caught. Core 601 / 0.
- Step 18.4 done (`a5a6d2f`) — colour metadata (T1–T3, OQ1): ffprobe colour, HDR10 static metadata (stream, else the first
  frame — that probe now also runs for HLG / PQ), Dolby Vision profile, HDR Vivid; optional `MediaMetadataDto`
  properties (v4); the background colour probe of Phase 17 metadata with the runtime `MediaAsset.IsMetadataRefreshing`;
  the preflight wait (only while a used video's colour probe is pending) and the `HdrNotConverted` warning (OQ1); the
  Inspector's "Color" row. Tests: Video `FfprobeColorMetadataTests` (synthetic HLG / PQ ± HDR10 / SDR / HLG-709 files made
  by libx265 — `HdrMedia`), Project `MediaColorPersistenceTests`, UI `MediaColorRefreshTests`, Core preflight tests; the
  orientation refresh test's "current metadata" got its pixel format (current metadata always has one since 18.4). 10
  mutations caught. Subsets run at the time (Core, Project, UI, the new Video class) — the full suite was run at 18.5.
- Independent review of 18.3–18.4: FAIL on records only — no full-suite run recorded, `progress.md` not updated, the
  manual plan's 18.4 texts differing from the Inspector's; the formulas confirmed against D033 §3, `vf_tonemap.c` and ACES
  1.3. Taken in at 18.5: the full suite run and recorded (below), these entries, D033 "Refined in Steps 18.3–18.5", the
  manual plan aligned; its notes fixed — the Dolby Vision compatibility id read and shown ("Dolby Vision 8.4"), float
  pixel formats without a bit depth, a missing `pix_fmt` written as "unknown" (probed once, not at every Open).
- Step 18.5 done (`0532e76`) — HDR decoding (§3 "Graph", T3–T5): `VideoDecodeRequest.Hdr`, `PlaybackAsset.Hdr`,
  `AssetState.Hdr`; the decoder's HDR graph (even sizes, zscale R'G'B' only, `lut3d` tetrahedral; the LUT path escaped for
  both graph levels); no LUT → the open fails (no silent SDR); `IHdrLutStore` / `HdrLutStore` (`%LOCALAPPDATA%\AiVideoEditor\
  cache\color-luts`); thumbnails rule version 2 with the conversion in the name, made again after the probe finds HDR.
  Tests: Video `HdrDecodeTests` (the SDR arguments pinned; decoded HLG / PQ / PQ+HDR10 patches equal the rule within
  ΔE76 ≤ 0.74, neutral neutral; odd bounds; a hostile LUT folder name; no fallback), `HdrLutStoreTests`, `HdrThumbnailTests`,
  Core `HdrSnapshotTests`, UI coordinator restart; `ThumbnailServiceTests` expects rule version 2 (D033 T4). 11
  mutations caught. Gates: `dotnet build --no-incremental -warnaserror` 0 / 0; the full suite 3147 passed, 2 skipped (the
  4K scenes), 0 failed (Core 618, Timeline 782, Project 446, UI 660, Export 108, Rendering 58, Video 350, ExportEndToEnd
  125 + 2) — the Preview ↔ Export parity suite and the L1-c tests among them, unchanged.
- Re-review of 18.3–18.5: PASS WITH NOTES; its notes fixed in 18.6 — the LUT store's clean-up runs once before any write
  (two keys prepared at once could lose a temporary file), a thumbnail of a newly imported HDR file is made once (only
  analysed videos count as seen by the colour check); tests for both (the coordinator's mutation caught).
- Step 18.6 done — parity, export, measurement: `ExportEndToEnd.Tests/ExportHdrEndToEndTests` (HLG, PQ with HDR10): the
  export canvas byte for byte the Preview's, its patches the rule within ΔE76 ≤ 0.74, the thumbnail's flat colours equal
  to the export's (0.00 code values); the E2E harness's decoders share one LUT store (as the app). `HdrMedia` (with
  `DeltaE`) linked into ExportEndToEnd. M (in-app, the app's decoder + LUT store on the Vivo 4K 60 fps clip, 600 frames,
  software): SDR graph at the export bound 12.7 fps, HDR 12.5 fps — the 4K cost is the BGRA pipe, not the conversion; the
  Preview bound SDR 159 fps, HDR 162 fps, HDR with `-hwaccel auto` 182 fps; the LUT prepared in 208 ms. Hardware vs
  software (HQ5): 20 / 20 frames identical byte for byte on the Vivo and the Huawei clip at both bounds (`dxva2`, this
  machine). Scratch measurement program outside the repository.
- Step 18.7 done — UI: the Inspector's "Color" row (18.4) — its value text now wraps (the longest, "HDR · HLG · BT.2020 ·
  10-bit · Dolby Vision 8.4 (not applied)", is wider than the 300 px Inspector); no switch (HQ4); the OQ1 warning uses the
  export's existing warnings dialog. UI 660 / 0. The real-app check at 1024 / 1440 px: closeout run.
- Step 18.8 (closeout, 2026-10-13):
  - Gates at `ff57787` (the machine idle, no app driven meanwhile): `dotnet build --no-incremental -warnaserror` Release
    and Debug 0 / 0; the full suite 3150 passed, 2 skipped (the 4K scenes), 0 failed (Core 618, Timeline 782, Project 446,
    UI 660, Export 108, Rendering 58, Video 351, ExportEndToEnd 127 + 2); three `--blame-hang-timeout 5m` runs the same,
    no hang, no dump; `AIVE_HEAVY_TESTS=1` 3152 / 0 / 0; `git diff --check fa96468` clean.
  - Real app (Debug builds, isolated profile, UI Automation; the helpers of Phases 15–17 in this session's scratch
    folder): the HDR fixture — the five comparison clips, saved Phase 17-style (no colour) — opened: the background probe
    ran, the title stayed clean, the LUT was written, the Preview showed the converted picture, the Inspector's Color row
    read "… Dolby Vision 8.4 (not applied)" / "… HDR Vivid (not applied)", one line at 1440 px, wrapped at 1024 px; the
    fixture exported through the UI — its frames at the five reference moments match the pre-flight's L2 renders by eye.
    Regression against the Phase 17 build (`fa96468`, built from `git archive`): R1 the SDR fixture saved by Phase 18
    differs only by `pixelFormat` (and the D014 `relativePath` of the copy); R2 its default export byte for byte the Phase
    17 build's (SHA-256 3F0E9DB7…A59811); R3 the Phase 18 save opens in Phase 17; R4 no ffmpeg — opens, the reason shown.
    Details: `docs/PHASE18_MANUAL_TEST_PLAN.md`.
  - Found and fixed in the run: with an isolated profile `LocalApplicationData` was empty and the LUT folder relative —
    the path reached ffmpeg relative to its working directory (it worked only because ffmpeg inherits the app's);
    `HdrLutStore` now uses a full path (`7463aec`, test + mutation). Video 351 → 352 after it (the LUT store tests 7 / 0).
  - Gates again on the final code (`9c8785e`, after the LUT path fix): `dotnet build --no-incremental -warnaserror`
    Release and Debug 0 / 0; the full suite 3151 passed, 2 skipped (the 4K scenes), 0 failed (Video 352); `git diff
    --check fa96468` clean. (The three blame-hang runs and the heavy run are those at `ff57787`; 7463aec changed only
    `HdrLutStore`'s constructor and added its test.)
  - Measurement note: the 4K figure of D033 HQ6 (about 56 fps) is ffmpeg alone writing to null; in the app's decoder 4K
    frames come through the BGRA pipe at about 12.5–12.7 fps with or without the conversion — the conversion adds
    nothing measurable. Not measured: an export's own throughput and hardware decoding at 4K (M, no pass / fail).
  - Independent closeout review: FAIL on one record (the gates were at `ff57787`, before 7463aec) — the run above
    recorded; its notes taken in (the ΔE wording, R3's wording, the plan's open item). Its questions for the product
    owner are in the final report.
  - Not run: the product owner's visual check of an exported HDR clip on an SDR screen (manual plan 12); scenario 3 and
    11 in the app (automated); R5 on HDR clips in the app (the Phase 15–17 suites unchanged). Known limitations: D033 §8.
- The product owner's visual check of the L2 export **failed** (too bright, washed out) → D033 **Revision R1**, the rule
  S1 ("Telegram-match-sat100"), and Steps 18.9–18.12 (docs `1e07a73`, 2026-10-13).
- Step 18.9 (2026-10-14) — first **stopped on the LUT accuracy criteria** (D033 §5 R1), then accepted for HLG:
  - Done: `HdrToSdr` per S1 (no OOTF on HLG; PQ ÷ 1000 → inverse OOTF on luminance; exposure k = 1.77843; mobius j 0.375,
    peak k · P, skipped at k · P ≤ 1; no saturation step; the BT.709 OETF; `RuleVersion` 2); `HdrToSdrTests` rewritten
    (the §3 check values, the 501 / 502 boundary and its continuity — 0.18 code, the PQ peak rows, the approved LUT's
    nodes within 1e-6). 12 mutations, each caught. Full suite 3194 passed, 2 skipped, 0 failed; build -warnaserror 0 / 0.
  - LUT accuracy (harness in the session's scratch folder: the app's `.cube` through ffmpeg `lut3d` tetrahedral vs
    `HdrToSdr` on identical float32 signal triplets): C1 (black) and C2 (near black, ≤ 0.2 LSB everywhere) pass for HLG
    and PQ 203 / 1000 / 4000; HLG real crops ΔE76 ≤ 0.72. Fail: C3 — HLG 0.52 LSB at code 1019 (the knee's top), PQ 203
    3.9 LSB at the 501-nit clip corner, PQ 1000 1.1 / 1.7, PQ 4000 0.33 / 1.5 (coloured, a 10 000-nit red); C4 — 63–92
    drops of ≤ 0.07 LSB on coloured ramps (neutral ramps monotonic); C5 — PQ only (up to 4 codes at PQ 203); synthetic
    ΔE76 PQ 2.6–7.0; the 1.1 domain 2.001. Every failure sits where the rule reaches its clamp at 1 (a kink inside a
    LUT cell). A diagnostic 129³ LUT: HLG passes all but C4; PQ still fails C3 / C5; each decoder start +1.25 s (65³:
    +0.16 s). Reported to the product owner with the options; no option chosen.
  - Study (outside the repository, 2026-10-14): the LUT's error lies at the kinks of the rule (the max(R, G, B) ridge with
    the knee active, the top clamp, the clamp to 0); where the rule is smooth the LUT is accurate. A soft top (A1) did not
    reduce it on real content; a 129³ LUT halves it at +1.25 s per decoder start; L2 (accepted in 18.8) had up to 12.4
    codes on the same frames. Real-footage bench, all 13 HLG clips (39 frames, three per clip, 80.9 M pixels): max e 3.84
    code, e > 2 codes 0.014 %, max ΔE76 1.65 (smooth cells ≤ 0.61 / 0.13).
  - Decision (product owner, 2026-10-14): S1 + 65³ accepted for HLG; criteria refined (D033 §5 "Refined after Step
    18.9", docs `dae89b4`): C3 ≤ 1 code only in clip cells (0.52), C4 neutral strict / no 8-bit reversal / largest
    channel never decreasing / minor drop ≤ 0.1 code (0.0094), the 1.1 domain 2.0 kept (2.001 a borderline deviation),
    the real-footage bench added. PQ: not verified on real PQ footage; its bench results recorded, not passed.
- Step 18.10 (2026-10-14) — decoder, cache keys, thumbnails: the decode graph unchanged except the LUT name, now
  `hdr-r2-…` through `RuleVersion`; the LUT store's clean-up (once per session, before its first write) removes the rule-1 (L2) files (test with an
  `hdr-r1-hlg-1000.cube`); an HDR thumbnail's colour tag carries the colour rule's version (`…-v2-r2hlg1000.thumb`), so
  HDR thumbnails are made again once, the old file replaced (test), SDR names unchanged (`ThumbnailServiceTests`). Mutation
  (the rule version dropped from the tag) caught by 2 tests. Build -warnaserror 0 / 0; full suite 3196 passed, 2 skipped,
  0 failed.
- Step 18.11 (2026-10-14) — end to end and the real footage (no code change): `ExportEndToEnd.Tests` green (the HLG and
  PQ scenes, every SDR scene unchanged); the generated LUT vs the approved cube: 274 624 nodes within 1e-6, one node
  2.48e-4 (0.06 code, on the BT.709 OETF's break at 0.018); the app's decoder with its own LUT vs the approved cube on all
  13 clips (20 frames each, 1280 × 720 and 4K): ≤ 1 code, 0.0073 % of the values; hardware = software (3 clips × 2 bounds ×
  20 frames, byte-identical). Real app (the S1 Debug build, isolated profile): the HDR fixture's Preview at 1440 / 1024,
  the Inspector, the L2-era thumbnails replaced by `…-r2hlg1000`, the L2 LUT removed before the first LUT write, the UI export
  bit-identical to the scripted export and within the encoder's noise of the approved render (PSNR 46.5 dB); R2: the SDR
  fixture's export byte for byte the Phase 17 build's. PQ: not verified on real footage. Details:
  `docs/PHASE18_MANUAL_TEST_PLAN.md` "Revision R1".
- Step 18.12 (2026-10-14) — closeout of R1: `dotnet build --no-incremental -warnaserror` Release and Debug 0 / 0; the
  full suite passed 3196, skipped 2 (the 4K scenes), failed 0; three `--blame-hang-timeout 5m` runs the same, no hang;
  `AIVE_HEAVY_TESTS=1` 3198 / 0 / 0; `git diff --check fa96468` clean. Documentation: ARCHITECTURE (the S1 rule, the
  thumbnail name, the accuracy), D033 R1 final state, ROADMAP, README, DEVELOPMENT_PLAN, the manual plan, this file. The
  independent phase review of R1 (18.9–18.12): PASS WITH NOTES, no blocking issue — its notes taken in (stale L2 / "not
  pushed" wording, the accuracy qualifiers in ARCHITECTURE, "HLG measured" instead of "verified" while the visual check is
  open, the rule-1 LUT clean-up worded as "before the first LUT write of a session"); not changed: the mobius curve test
  keeps its vf_tonemap reference case (the S1 j / peak are pinned by `MobiusJ` / `KneePeak` and the chain's check values).
  Its question for the product owner: the one LUT node 2.48e-4 off the approved cube (plan 18.11's 1e-6 bound). Open: the product owner's visual check of the S1 export (manual plan 12); PQ on real
  PQ footage. Known limitations: D033 §8.
- After the merge (2026-10-14): PR #19 merged into `main` as `c29a767` (tree = `adddfb2`), CI green on `main` (run
  38479318881). Still open, not part of the merge: the product owner's visual check of the S1 export (manual plan 12) and
  PQ on real PQ footage.

### Phase 17 — Audio editing (complete; PR #18 merged as `fa96468`, CI green)

Steps (D032): 17.1 pre-flight · 17.2 sync after the merge, audit & scope formalization · 17.3 model & format v4 · 17.4
Unlink Audio / Link / Unlink · 17.5 linked editing · 17.6 audio crossfade & fades · 17.7 sound-only Insert / Overwrite ·
17.8 UI · 17.9 closeout.

- Step 17.1 done (2026-10-08) — pre-flight on `main` = `79e4e78` (PR #17 merged; tree = `f5a1ec2`), no change in the
  repository apart from the local `main` (fast-forward `1bdeb95` → `79e4e78`). CI green: PR #17 run 37776542826, `main`
  after it 37778354822. Baseline: `dotnet build --no-incremental -warnaserror` Release and Debug 0 / 0; `dotnet test`
  2894 passed, 2 skipped (the two 4K scenes), 0 failed (Core 526, Timeline 697, Project 426, UI 646, Export 101,
  Rendering 58, Video 322, ExportEndToEnd 118 + 2). An independent phase-reviewer pre-flight: the merge sound, the
  documents stale on the merge (fixed in 17.2), variants A–F mapped to the code; the product owner chose A with L1–L7.
- Step 17.2 done (2026-10-08) — documentation only. The pre-implementation audit of the audio / `VideoClip` / `EditPlan`
  model found **no contradiction** with the approved model (D032 "Context"): the playback and export layers already play
  an `AudioClip` of a video asset (`PlaybackSnapshotBuilder.AudioStatus`) and share `AudioPlacement` / `AudioFadeEnvelope`
  / `AudioMix`; what blocks it is the serializer's kind rule and `CreateClip`; transitions are refused on audio tracks only
  by `TransitionRules` and `DissolveHandles` gives audio clips unlimited handles; fades and split / trim of audio clips
  already exist; links fit `EditPlan` like transitions (planned, reconciled, validated). The ROADMAP items "In / Out update
  order" and "deep-seek decoding" are not defined anywhere and nothing in Phase 17 depends on them — not tasks. Written:
  the Phase 16 merge (ROADMAP, README, docs/README, DEVELOPMENT_PLAN, D031 "After the merge", this file), D032 (L1–L7,
  R1–R13, the open questions AQ1–AQ10 with proposals), the D008 refinement pointer, the Phase 17 steps, the manual plan's
  skeleton. Independent phase review of `4c86b39`: PASS WITH NOTES — the audit claims verified against the code, no
  architectural contradiction; its notes taken in (R3: byte for byte only where no other sound overlaps — the float mix
  order — and AQ11 for a fade on a dissolve edge; R5: `DeleteTrack` builds no `EditPlan` and must clear links itself;
  AQ12 a locked partner of a removed clip; AQ13 Insert / Overwrite splitting a linked clip; the reader / preflight places
  of the crossfade named in 17.6). The product owner then accepted AQ1–AQ13 as proposed and the smaller R3 / R5 / R11 / §6
  choices (AQ11: the effective fade — Unlink never changes the sound) and asked for the whole phase without a stop between
  steps.
- Step 17.3 done — model and `project.json` v4 (D032 R1, R2): `MediaBackedClip.LinkId`, `VideoClip.IsAudioDetached`,
  `LinkRules` (Core; in `TimelineValidator.ValidateSequence` and on load), `TransitionRules.Crossfade` / `TypeFor` (the
  type per track kind), `DissolveHandles` for `AudioClip`; `ProjectSerializer` v4 (`linkId` / `isAudioDetached` written
  only when set, an audio clip of a video file and a crossfade only from v4, links validated); the snapshot gives a
  detached video clip no sound. Tests: `Project.Tests/AudioEditingPersistenceTests` (a v3 file saved as v4 differing only
  in `formatVersion`; v4 round trip byte for byte; damaged links / kinds / transitions; v5 refused), `Core.Tests/LinkRulesTests`,
  `TransitionRulesTests` (the D025 audio-track test replaced by the per-kind rule, D032 §5), `PlaybackSnapshotBuilderTests`
  (unlinked sound), `Timeline.Tests/AudioModelTests` (handles, the validator). The tests pinning `formatVersion` 3 on save
  changed to 4 (D032 §5: Project 7, Timeline 6, UI 1 — only the number and the test names). Four serializer mutations
  caught (v3 link read, v3 audio-of-video kind, load link check, v3 detached read). `-warnaserror` 0 / 0; the full suite
  2927 passed, 2 skipped, 0 failed.
- Step 17.4 done — Unlink Audio, Link, Unlink (D032 R3, R4, R5, R11, AQ8, AQ9, AQ11, AQ12): `ITimelineEditService.UnlinkAudio`
  / `GetUnlinkAudioBlockReason` / `LinkClips` / `UnlinkClips` in `TimelineEditService.Links.cs` (a `partial` file);
  `EditPlan.SetLink` / `ReconcileLinks` / `EffectiveLinks` and `SetClipLinkCommand`; the service's `Validate` reconciles
  and checks links; Remove Media and Delete Track clear a partner's link in the same step, refused on a locked track;
  `AddTrack`'s naming shared as `NewTrack`. Tests: `Timeline.Tests/LinkEditTests` (10: the audio clip, Undo / Redo, speed,
  mute, effective fades, the target track and the new track in one step, every refusal, Link / Unlink, a locked partner,
  track delete, media removal), `MediaRelinkServiceTests` (R11: the "no sound" warning for an unlinked sound),
  `ExportEndToEnd.Tests/ExportUnlinkAudioEndToEndTests` (4: the export before and after Unlink Audio identical — every
  canvas and every mixed sample — at 1×, at 1.5×, with a dissolve and fades on its edges, on a muted track; a new media
  generator `PatternWithTone`). Mutations caught: the snapshot ignoring the unlinked sound (3 tests), stored instead of
  effective fades, the muted-track copy. `--no-incremental -warnaserror` 0 / 0; the full suite 2942 passed, 2 skipped,
  0 failed.
- Step 17.5 done — linked editing (D032 R5, R6, L5, AQ1–AQ7, AQ13; D032 "Refined in Step 17.5"): `TimelineEditService.Linked.cs`
  (`FollowingPartner`, `PlanPartnerShifts` in `Validate`, `LinkSplitParts`, `WithPartnersCovering`, `RoomAfter`) and the
  partner in the existing planners — Move (target track by kind), Trim (clamped as one; `alone` for Alt + edge),
  Q / W, ripple trim (`PlanRippleTrim` split into `RippleTrimmedState` + `PlanRippleTrimAlone`, local refactoring), Split,
  Speed, Slip, Delete, Ripple Delete, Insert / Overwrite (`PlanInsert` / `PlanOverwrite` collect their splits), Copy /
  Paste; `EditPlan.Updates` / `Changes` / `Removes`. Tests: `Timeline.Tests/LinkedEditTests` (46: each linked edit compared
  tick for tick with the same edit made to both clips unlinked, Undo / Redo exact as one step; the ripple partners and the
  untouched clips of their tracks; J / L cuts; the clamp; 14 edit kinds refused by a locked partner; Alt + edge with a locked
  partner; an unlinked pair as before). Twelve mutations of the partner rules caught (one — the ripple partner's room — after
  a test was added for it). `--no-incremental -warnaserror` 0 / 0; the full suite 2988 passed, 2 skipped, 0 failed.
- Step 17.6 done — audio crossfade and fades (D032 R8, R9, R10; D032 "Refined in Step 17.6"): the transition edits on audio
  cuts (type by track kind, messages and undo names by kind, a separate crossfade removal note); `AudioSpan.CrossfadeIn` /
  `CrossfadeOut` / `PlayStart` / `PlayEnd` and `CrossfadeZone`; `AudioPlacement` over the played range with the clip's own
  source offset; `AudioFadeEnvelope` with the crossfade ramps; `AudioPipeline` window and reader key by the played range.
  Tests: `Export.Tests/ExportAudioContractTests` (6 new: the export equals the Preview's mix sample for sample for crossfades
  of 2, 9, 30 frames; two constants follow the linear ramps exactly and sum to one; the extension is the clip's own source
  mapping on both sides; playback started inside the zone — also with a look-ahead shorter than the extension — equals the
  export; a video dissolve's sound still a hard cut), `Timeline.Tests/CrossfadeEditTests` (6: add / undo, limits and
  messages, D025 §5 reconciliation, the far-edge clamp, the suppressed fades and the spans' zones, an audio clip of a video
  file), `ExportEndToEnd.Tests/ExportCrossfadeEndToEndTests` (2, real decoder: the crossfade equals the two extended sounds
  exported alone, weighted by the ramps, sample for sample; the picture unchanged). Six mutations caught (the placement, the
  out ramp, the builder's zone, both look-ahead bounds — the start bound after the short look-ahead test was added).
  `--no-incremental -warnaserror` 0 / 0; the full suite 3003 passed, 2 skipped, 0 failed.
- Step 17.7 done — sound-only Insert / Overwrite (D032 R7, AQ10; D032 "Refined in Step 17.7"): `soundOnly` on
  `InsertClip` / `OverwriteClip` (interface, service, both stubs); `SourceViewerService.SoundOnly` / `CanSoundOnly` /
  `PlacesSoundOnly`; the source bar's "Sound only" toggle (`PreviewViewModel.CanSourceSoundOnly` / `IsSourceSoundOnly`);
  `TimelineViewModel.PlaceSource` targets an audio track. Tests: `Timeline.Tests/SoundOnlyInsertTests` (9: Insert /
  Overwrite of the sound give A1 exactly the shape the whole file gives V1, Undo; refusals; the target; AQ4 partners; the
  rate lock), `UI.Tests/SourceViewerTests` (the toggle, the target, the status, the toggle without sound),
  `ExportEndToEnd.Tests/ExportInsertOverwriteEndToEndTests` (a sound-only insert exports byte for byte like the whole file
  inserted, unlinked and its picture deleted). Mutations caught (the service flag, the UI flag). `--no-incremental
  -warnaserror` 0 / 0; the full suite 3014 passed, 2 skipped, 0 failed.
- Step 17.8 done — UI (D032 R12, R9, AQ1, AQ3, AQ9; D032 "Refined in Step 17.8"): `TimelineViewModel.Links.cs` (Unlink /
  Unlink Audio, Link, `UnlinkLabel`), the linked selection (`SelectionGroup`, `PartnerViewModel`,
  `SelectionWithoutPrimaryPartner`), `DissolvePair`, Alt + edge (`IsTrimAlone`, `Gesture.Alone`, the partner's preview),
  `TimelineClipViewModel.IsLinked` / `Label`, no waveform for a detached video clip, the Inspector's audio group and
  `TransitionHeader` / `RemoveTransitionLabel`, the two toolbar buttons and the source bar's toggle. Tests:
  `UI.Tests/TimelineLinkUiTests` (6). Five mutations caught (the selection group, Alt + edge, the Inspector's detached
  check, the Dissolve pair, Close Gap's count). `--no-incremental -warnaserror` 0 / 0; the full suite 3020 passed, 2
  skipped, 0 failed. The real-app check of the new controls at 1024 / 1440 px is part of the closeout run.
- Step 17.9 (closeout, 2026-10-12):
  - The real-app run (`docs/PHASE17_MANUAL_TEST_PLAN.md`, Debug build, isolated profile, UI Automation, at 1440 and 1024 px)
    — Unlink Audio, Link, the trim of a linked pair, Alt + edge (an L cut), the move of a pair, Split of a pair, a crossfade
    by Dissolve on an audio cut (the Inspector's CROSSFADE), Sound only from Source, a locked partner refusing a move, Copy
    / Paste of a pair, Sound only hidden for a silent video, checked by the saved `project.json` — found one defect: at
    1024 px the two new toolbar buttons pushed −, + and Fit past the window's edge; fixed (the timeline tools wrap: a
    `WrapPanel`, D032 "Refined in Step 17.9"), re-checked at 1024 and 1440 px. Regression against the Phase 16 build
    (`79e4e78` from `git archive`): R1 a Phase 16 save opened and saved by Phase 17 differs only in `formatVersion` (3 → 4);
    R2 the default export byte for byte (216 586 bytes, the same SHA-256); R4 no ffmpeg — the v4 project opens, the reason
    shown; R5 the Phase 16 build refuses the v4 file ("saved by a newer version"). R10 (a real audio device) NOT RUN — for
    the product owner.
  - Gates: a first run while the real-app session was driving ffmpeg had 3 Video.Tests failures in its third
    `--blame-hang` run (Video.Tests alone then 322 / 0 / 0) — contention, not a product defect; every gate was run again
    with the machine idle after the toolbar fix: `dotnet build --no-incremental -warnaserror` Release and Debug 0 / 0; the full suite 3020 passed, 2 skipped (the 4K scenes), 0 failed; three `--blame-hang-timeout 5m` runs 3020 / 2 / 0 each, no hang, no dump; with `AIVE_HEAVY_TESTS=1` 3022 / 0 / 0; `git diff --check 79e4e78` clean.
  - Documentation: ARCHITECTURE (the links paragraph, the Audio sentence, the format line, the Project row), D032
    refinements, final state and status, ROADMAP, README, this plan.
  - Independent phase review of `f52180f`: FAIL on one missing test — the AQ12 refusal of an Overwrite that removes a
    linked clip whose partner is locked (the `Validate` cleared-link check) had no test that a mutation would fail. Fixed:
    `LinkedEditTests.An_overwrite_removing_a_linked_clip_is_refused_when_its_partner_is_locked` (picture and sound-only;
    the check's mutation caught by both). Its note on Shift + Alt + edge fixed too: Alt now changes only a linked clip's
    edge, so Shift + Alt on an unlinked clip ripples as before (`TimelineLinkUiTests`, mutation caught). Its question —
    Ripple Delete of an offset pair closing each track by its own lengths (AQ2 vs AQ4) — left for the product owner.
    Gates again after the fixes, the machine idle: build --no-incremental -warnaserror Release and Debug 0 / 0; the full suite 3023 passed, 2 skipped, 0 failed; three --blame-hang-timeout 5m runs 3023 / 2 / 0 each; AIVE_HEAVY_TESTS=1 3025 / 0 / 0.
  - Re-review of `b29fade`: PASS WITH NOTES — no blocking issue; open for the product owner: the Ripple Delete question
    above and R10 (a real audio device).
- After the closeout (2026-10-12): the product owner accepted Phase 17 on the checks and asked, before publishing, for
  Ripple Delete of a linked pair to close **both tracks by the same frames — the target clip's length** (D032 "Changed
  by the product owner"); R10 stays an open manual check that does not block the pull request. Done in
  `RippleDeleteClips` (each removed clip's close-up: its own length, a linked pair's both the target's — the one named
  last); the existing ripple tests unchanged and green. Tests: `LinkedEditTests` (5: the video or the sound as the
  target of a J-cut pair with a later J-cut pair keeping its offset, Undo / Redo exact as one step, the target when both
  are named, the locked track and the overlap refusals, unlinked clips by their own lengths), `TimelineLinkUiTests` (the
  clicked clip is the target, Undo). Mutations caught (per-track lengths: 4 tests; the first named instead of the last:
  1). Gates: build --no-incremental -warnaserror Release and Debug 0 / 0; the full suite 3029 passed, 2 skipped, 0 failed; --blame-hang-timeout 5m: runs 1 and 2 3029 / 2 / 0, run 3 aborted — the Video.Tests and ExportEndToEnd.Tests hosts stopped at the same instant in ffmpeg integration tests (their Sequence files, no failure, no hang dump; cause not determined), then three further full `--blame-hang-timeout 5m` runs 3029 / 2 / 0 each, no abort; AIVE_HEAVY_TESTS=1 3031 / 0 / 0; git diff --check clean.
  The audit of this change (`ba95614`, `3a4c488`): PASS WITH NOTES; its notes taken in — a test of two linked pairs in one
  Ripple Delete (each closes by its own target; the per-track-lengths mutation caught), the pointer in D032's (7), the
  wording above, the aborted run under Known issues. After that test-only addition: `--no-incremental -warnaserror`
  0 / 0, the full suite 3030 passed, 2 skipped, 0 failed.

### Phase 16 — Source viewer & three-point editing (complete; PR #17 merged as `79e4e78`, CI green)

Steps (D031): 16.1 pre-flight · 16.2 sync after the merge & scope formalization · 16.3 insert / overwrite core · 16.4 the
source playback · 16.5 the source viewer UI · 16.6 insert / overwrite from the UI · 16.7 closeout.

- Step 16.1 done (2026-10-08) — pre-flight on `main` = `1bdeb95` (PR #16 merged; tree = `a246f9f`), no change in the
  repository apart from the local `main` (fast-forward `a3793a4` → `1bdeb95`). CI green: PR #15 run 37743022102, `main`
  after it 37743623800; PR #16 run 37756880756, `main` after it 37757808666. Baseline: `dotnet build --no-incremental
  -warnaserror` Release and Debug 0 / 0; `dotnet test` 2856 passed, 2 skipped (the two 4K scenes), 0 failed (Core 526,
  Timeline 678, Project 426, UI 629, Export 101, Rendering 58, Video 322, ExportEndToEnd 116 + 2). An independent
  phase-reviewer pre-flight mapped variants A–G to the code; the product owner chose A (source viewer, insert /
  overwrite) and approved SQ1–SQ16 and the A ↔ D boundary (D031).
- Step 16.2 done (2026-10-08, `392db82`) — documentation only: the stale "not yet merged" statements of Phase 15
  (ROADMAP, README, DEVELOPMENT_PLAN, D030, this file), the Known issue fixed by PR #16, D031, the Phase 16 steps, the
  manual plan's skeleton.
- Step 16.3 done (`cb50435`) — Insert / Overwrite core: `ITimelineEditService.InsertClip` / `OverwriteClip` in
  `TimelineEditService.Insert.cs` (a `partial` file), built only from the existing rules — `PlanSplitClip` (the per-clip
  split of `Split`, extracted unchanged), `TrimmedState`, `ShiftedState`, `PlanFirstVideoRate` (the rate lock of `AddClip`,
  extracted unchanged), `EditPlan` with `Validate` / `Commit`; the two interface stubs return no change. Tests:
  `Timeline.Tests/InsertOverwriteTests` (17 at the step, each result compared tick for tick with Split / MoveClips /
  TrimClip / DeleteClips); five rule mutations caught (shift boundary, the right part's zone check, both trim minimums,
  removal). `dotnet build -warnaserror` 0 / 0; Timeline.Tests 695 / 0 / 0, UI.Tests 629 / 0 / 0.
- Steps 16.4–16.6 done (`22d2ef4`) — the Source viewer: `GetSourceGrid` (SQ12), `PlaybackSnapshotBuilder.BuildSource`
  (`Build` of a transient one-clip project), `SourceViewerService` (session state), the Source mode in
  `PreviewViewModel.Source.cs` (one `PlaybackService`; positions never reach the timeline playhead; Timeline mode rebuilds
  and seeks to the playhead on the way back; one snapshot version counter), the source bar (`SourceRangeBar`, In / Out / ✕,
  Insert / Overwrite), the keys by mode in `ShortcutRouter`, Insert / Overwrite commands in `TimelineViewModel.Source.cs`
  (SQ8 target from the selection, the latest entry first; SQ10), a double click on a video / audio item opens Source (an
  image is still added). Tests: `UI.Tests/SourceViewerTests` (13 at the step; five mutations caught — the seek guard, the
  timeline-change guard, the position report, the key map, the target), `ExportEndToEnd.Tests/ExportInsertOverwriteEndToEndTests`
  (2: Insert / Overwrite export byte for byte like the same timeline laid out directly). `-warnaserror` 0 / 0; full suite
  2888 passed, 2 skipped (the 4K scenes), 0 failed.
- Step 16.7 (closeout, 2026-10-08):
  - The real-app run (`docs/PHASE16_MANUAL_TEST_PLAN.md`, Debug build, isolated profile, UI Automation, at 1440 px and at
    1024 px) found one defect: after the double click the media list kept the focus and took the arrows / Home / End —
    fixed in `ac0e3ac` (opening in Source clears the focus), then every scenario PASS. Regression against the Phase 15
    build: R1 a Phase 15 save opened and saved byte for byte (`formatVersion` 3); R2 the default export byte for byte
    (216 586 bytes); R3 W, I / O, the loop; R4 no ffmpeg — no crash, the reason shown.
  - An independent phase review of 16.2–16.6: code sound (Split / AddClip unchanged line by line, the reuse of the
    existing rules, the mode switching, no change of `project.json`, `PlaybackService`, rendering or export); missing
    records and tests — corrected in `2216865` (insert at the start / in a gap, Overwrite across a zone covering its cut,
    the SQ12 re-grid and the SQ3 range drop of `SourceViewerService` with their mutations caught, Redo in the UI test, the
    Media Browser double click) and in this documentation (D031 "Refined in Steps 16.3–16.7", this record, the manual
    plan at 1440 / 1024 px).
  - Gates at `2216865`: `dotnet build --no-incremental -warnaserror` Release and Debug 0 / 0; the full suite 2893 passed,
    2 skipped (the 4K scenes), 0 failed; three `--blame-hang-timeout 5m` runs 2893 / 2 / 0 each, no hang, no dump; with
    `AIVE_HEAVY_TESTS=1` 2895 / 0 / 0; `git diff --check 1bdeb95` clean. After the second review (PASS WITH NOTES): a test
    for the source range kept per asset and cleared by another project (`SourceViewerTests`, its two mutations caught),
    the manual plan's rows marked "auto only" / "NOT RUN" where the run did not cover them; `-warnaserror` 0 / 0 and the
    full suite then 2894 passed, 2 skipped, 0 failed. (The "another project clears the ranges" line of
    `SourceViewerService` is a second guard: the ranges of the old project's assets also go with its media change, so its
    mutation alone is not caught.)
  - Notes for later (not changed): the reason shown when an unanalysed asset can't open in Source reuses the Add message
    ("… can't be added: its duration is unknown …"); the transport row's duration text is cut at 1024 px, as in Phase 15;
    Insert / Overwrite with a provisional rate that re-grids clips on the target track and the one-tick source-end rule at
    a non-integral rate are covered by the shared rules' own tests, not by Insert / Overwrite tests.

### Phase 15 — Editing tools (complete; PR #15 merged as `a3793a4`)

Steps (D030; each accepted by the product owner before the next, never started automatically): 15.1 pre-analysis ·
15.2 sync after the merge & scope formalization · 15.3 track controls · 15.4 trim to the playhead (core, plain and
ripple) · 15.5 ripple trim by dragging · 15.6 slip · 15.7 In / Out range (loop, range export) · 15.8 the D029 §3 UX fixes
· 15.9 closeout. Working rules from the product owner (kept from Phases 11–14): no build or test run without a separate
command; no push, pull request or merge without direct permission; no next step without the product owner's go.

- Step 15.1 done and accepted (2026-10-07) — repository audit and Phase 15 pre-analysis, no change in the repository
  apart from the local `main` (one `git fetch`, then `git checkout main` + `git merge --ff-only origin/main`: `ed40b74`
  → `7200976`).
  - Git: PR #14 (head `0482b80`) merged as `7200976` "Merge pull request #14 …", its tree identical to `0482b80`; clean.
    CI: PR #14 run 37590085671 green on attempt 1; the first run on `main` after the merge, 37590661647, green on attempt
    1. Local on `main` (`7200976`): `dotnet build` 0 warnings / 0 errors; `dotnet test` 2600 passed, 2 skipped (the two
    4K scenes), 0 failed (Core 513, Timeline 497, Project 426, UI 574, Export 100, Rendering 58, Video 322,
    ExportEndToEnd 110 + 2). 18 projects (10 `src`, 8 `tests`), as `CLAUDE.md` states.
  - Findings: `Track.IsMuted` / `IsHidden` / `IsLocked` are in the model, `project.json` v3 and the playback snapshot,
    and the edit service rejects edits on locked tracks, but no command or UI sets them; no ripple trim, trim to the
    playhead or slip; no In / Out range (loop plays the whole sequence, `ExportJob` has no range); no source viewer;
    positions only numeric (no pointer handling in the Preview); a video clip's sound cannot be separated; no marker
    labels, marquee selection or filmstrips; `TimelineEditService.cs` (1420 lines) and `TimelineViewModel.cs` (1092) are
    the largest files — new trim modes land there. Stale documentation after the merge: "push and pull request on the
    product owner's command" (ROADMAP, DEVELOPMENT_PLAN, D029, this file), the D028 §8 policy "until the Phase 14 pull
    request's CI run".
  - Candidates reported: A editing tools (trim, track controls, slip, In / Out; recommended, L), B source viewer and
    three-point editing (L–XL, touches the Preview's architecture), C timeline polish (M), D text and overlays (L),
    E keyframes (XL); dependencies: In / Out and the ripple planner before B; keyframes before audio envelopes.
- Product owner decisions (2026-10-07), recorded in D030: variant A in full — track controls, trim to the playhead
  (plain / ripple), ripple trim UI, slip, In / Out range, and the two D029 §3 UX fixes; the In / Out range is **session
  state, not serialized**, no `project.json` field and no format change; keys `I` / `O` / `Q` / `W`, no separate ripple
  keys unless confirmed; `FontSize = 48 × canvasHeight / 1080`; the D030 §3 non-goals; before the trim / ripple core
  the D022 / D025 / D027 semantics are inspected and every edge case identified, nothing invented silently. Only Step
  15.2 allowed.
- Step 15.2 done (2026-10-07) — sync after the merge and scope formalization, documentation only (no production code,
  no test changed, no build or test run). Branch `feat/phase-15-editing-tools` from `7200976`.
  - Phase 14 recorded as merged (PR #14 → `7200976`, both CI runs green on the first attempt): ROADMAP (Current →
    Phase 15, Previous, Future phases), README (two status lines), DEVELOPMENT_PLAN (Phase 14 checkbox line, the Phase 15
    entry), D029 ("After the merge", status), this file (Phase 14 heading, Known issues).
  - D028 §8 closed ("Closed" paragraph): every CI failure is a real failure, no rerun counts.
  - D030 written: the decision, the audit context, §1 scope, §2 constraints, §3 non-goals, §4 track controls, §5 trim to
    the playhead, §6 ripple drag, §7 slip, §8 the In / Out range as transient session state (not serialized, not dirty,
    not undoable, cleared on New / Open / Recover), §9 the UX fixes with the exact formula, §10 the inventory of the
    existing semantics (D006 / D007 / D008 / D015 / D022 / D025 / D027) every Phase 15 edit preserves — read from the
    decisions and checked against `PlanTrim` / `PlanTrimAtSpeed` / `Validate` / `PlaybackSnapshotBuilder` /
    `PreviewViewModel` at `7200976` — §11 keys, and the open questions Q1–Q16.
  - Derived from the code at 15.2 (recorded in D030, no code changed): hide is picture only and mute sound only (the
    snapshot); the sequence length counts hidden / muted tracks; the preflight checks what the snapshot exports; the
    lock is checked when an edit is planned, not on Undo / Redo; a plain trim to the playhead equals `TrimClip` of that
    edge (inward, so only the far-edge dissolve clamp can apply); D025 names no rule for a ripple trim of a dissolve's
    cut edge (Q4); D028's canvas scaling (`ContainFactor`) and the new-text formula differ on a portrait canvas (Q14).
  - `docs/DEVELOPMENT_PLAN.md` "Phase 15 — Editing tools: steps" (gates, 15.1–15.9 with PR / QG / decisions / depends);
    `docs/PHASE15_MANUAL_TEST_PLAN.md` (scenarios 1–32 per step, regression R1–R10, status "planned");
    `docs/README.md` (the new plan).
  - Not done (by the scope of 15.2): no code, no test, no build or test run; ARCHITECTURE unchanged (no code changed).
  - Committed as `d1296be`; accepted by the product owner (2026-10-07).
- Product owner decisions at the start of Step 15.3 (2026-10-07), recorded in D030: Q13 — mute and hide may be changed on
  a locked track (the lock blocks ordinary editing of clip / timeline content only); video tracks mute / hide / lock,
  audio tracks mute / lock, no hide control; flags in the existing v3 fields, no format bump; hidden = picture only, muted
  = sound only, the length unchanged; the lock checked when an edit is planned, Undo / Redo not blocked; one undo step
  per command with the dirty / save-point semantics, blocked during an export. Only Step 15.3.
- Step 15.3 done (2026-10-07) — track controls (D030 §4, "Refined in Step 15.3").
  - Core / Timeline: `ITimelineEditService.SetTrackMuted` / `SetTrackHidden` / `SetTrackLocked`; `SetTrackStateCommand`
    + `TrackStateFlag` (`TimelineCommands.cs`): one flag, Undo writes the value found; same value → `NoChange` (no
    step); missing track refused; hiding an audio track refused ("… is an audio track: it has no picture to hide.");
    no lock check (Q13). The two other `ITimelineEditService` implementations (the design-time stub in
    `MainWindow.axaml.cs`, a test stub) got the three members. No change to the snapshot, the mix, the export, the
    preflight or the format — they already honoured the flags.
  - UI: `TimelineTrackViewModel` mirrors `IsMuted` / `IsHidden` / `IsLocked` (`SyncState` at every timeline refresh,
    so Undo / Redo / Open update the header), `CanHide` (video only), `Label` = the name (the old "🔒" suffix dropped —
    the lock toggle shows it); `TimelineViewModel.ToggleTrackMute` / `ToggleTrackHidden` / `ToggleTrackLock` commands
    (disabled while an export runs; hide only for video), status "Track V1 muted / unmuted / hidden / shown / locked /
    unlocked"; `TimelineView.axaml`: M / 👁 / 🔒 buttons right of the name in the 84 px header (audio: M / 🔒), off dim,
    on red / blue / amber; `trackRow.locked` (tinted lane) and `trackRow.hidden` (clips at 35 %).
  - Tests (+21): `TrackStateEditTests` (Timeline, 13): video mute / hide / lock with the snapshot, audio mute / lock, no
    hide on audio, same state → no step, missing track, dirty / save point for every toggle, mute / hide on a locked
    track, every ordinary edit refused on a locked track (18 edits: move, move to a track, trim, split, delete, ripple
    delete, close gap, paste, duplicate, properties, speed, dissolve remove / length, add clip, delete / move track, move
    past it, remove media), Undo / Redo not blocked by the current lock, save / reopen / save byte for byte in v3.
    `TimelineTrackStateUiTests` (UI, 6): rows offer the right toggles, one step each with the row following Undo / Redo,
    mute / hide on a locked track, a header track edit refused when locked, disabled during an export, headers after
    Open. `ExportTrackStateEndToEndTests` (ExportEndToEnd, 2): a hidden video track absent from the picture with a
    locked track drawn, the length kept, the Preview = the export canvas byte for byte; a muted audio track and a muted
    video track absent from the PCM, a locked one heard, the length kept, the picture unchanged by mute.
  - Mutations (each restored, `--no-incremental` rebuild): a lock check added to the state commands → 2 tests fail; the
    audio-hide guard removed → 1 fails; Undo writing the new value → 7 fail.
  - Verification: `dotnet build AiVideoEditor.sln -warnaserror` 0 / 0; the full suite 2621 passed, 2 skipped (the two 4K
    scenes), 0 failed — Core 513, Timeline 510 (+13), Project 426, UI 580 (+6), Export 100, Rendering 58, Video 322,
    ExportEndToEnd 112 + 2 (+2).
  - Manual (`docs/PHASE15_MANUAL_TEST_PLAN.md`, scenarios 1–6, 8, R1 partly; details in its results log): the Phase 14
    R5 fixture opened in place and saved byte for byte; toggles, Undo / Redo and the title's `*`; lock refusing ✕ / ▲;
    mute / hide on a locked track; save → v3 with only the flags (and `modifiedAt`) changed against the Phase 14 save;
    reopen; an export through the UI with V1 hidden / muted / locked and A1 muted / locked — V1 absent, silence, 27 s /
    675 frames as without the flags; the Phase 15 file opened and saved byte for byte by the Phase 14 build; the header
    at 1024 and 1440 px. Scenario 7 (during an export) automated only.
  - Committed as `1d26165`; accepted by the product owner (2026-10-07).
- Product owner decisions at the start of Step 15.4 (2026-10-07), recorded in D030: Q1 selected clips with the playhead
  strictly inside, nothing implicit; Q2 Q / W plain, Shift+Q / Shift+W ripple; Q4 a dissolve on the trimmed edge is kept
  and the trim limited, never removed silently; Q5 the playhead to the clip's new start after a ripple of the start; Q6
  a trim stopped by a dissolve is applied up to the limit with a message. Reconciliation before the code: a plain inward
  trim of a dissolve's cut edge always opens the gap (D025 §5 removes the dissolve there; D030 §5 had "plain = exactly
  `TrimClip`"), so Q4 could not be applied as worded — reported, and the product owner chose: a plain Q / W does not
  trim that edge (limit 0, a message pointing to Shift+Q / Shift+W); with several clips Shift+Q puts the playhead at the
  earliest start. Only Step 15.4.
- Step 15.4 done (2026-10-07) — trim to the playhead (D030 §5, "Refined in Step 15.4").
  - Reconciled first (code and tests): `PlanTrim` / `PlanTrimAtSpeed` (clamps, the 1× and `≠ 1×` source rules,
    `minFrames` = the far edge's dissolve part), `DissolveParts`, `DissolveHandles`, `Validate` (`ReconcileTransitions`,
    `ClampFades`, zones, handles of touched dissolves), `Split` (eligibility `start < p < end`, the multi-selection
    convention), `RippleDeleteClips` / `PlanShift` / `ShiftedState`, `CheckEditable`, markers (never moved), the D015
    save point. No conflict besides the Q4 one above.
  - Timeline: `PlanTrim`'s timing part factored out as `TrimmedState` (the drag unchanged — all 510 Timeline tests green
    before any new code); `ShiftedState` also over a planned state; `TrimToPlayhead` (per clip `allowed = min(wanted,
    N − minFrames)`, `minFrames` from the dissolve parts — plain: the far edge, ripple: both, plain on a cut edge: no
    trim; ripple: the clip back at its start, the later clips of its track by `PlanShift`; one `Commit`).
    `TimelineEditResult.Playhead` (Core) for Q5. Stubs of `ITimelineEditService` (design-time, a UI test) extended.
  - UI: `TimelineViewModel.TrimStartToPlayhead` / `TrimEndToPlayhead` / `RippleTrimStartToPlayhead` /
    `RippleTrimEndToPlayhead` (disabled during an export; the result's playhead applied with a seek; status messages);
    `ShortcutRouter` Q / W / Shift+Q / Shift+W with exact modifiers.
  - Tests (+76): `TrimToPlayheadTests` (Timeline, 67 incl. two 25-case theories: plain = the edge trim and ripple = trim
    + move at 23.976 / 25 / 29.97 / 30 / 60 fps × 0.25× / 0.5× / 1× / 2× / 4×, both edges, tick for tick; eligibility
    and boundaries; one frame inside, down to one frame; several clips, some eligible; Q5 with several clips; gaps,
    other tracks, markers; adjacent clip; fades; a plain trim on a cut edge refused / skipped among others; ripple on a
    cut edge kept, stopped at the zone; far-edge limits; a clip between two dissolves; a locked target refused, a locked
    other video / audio track never rippled; hidden / muted tracks; text and image clips; undo / redo / save point / no
    step on refusal). `TimelineTrimToPlayheadUiTests` (UI, 4); `ShortcutRoutingTests` (the table +4 rows, +4 non-shortcut
    cases). `ExportRippleEndToEndTests` (+1): Shift+Q and Shift+W through the service, the export's 21 frames and colours,
    the Preview equal to the export canvas on both sides of each cut.
  - Mutations (each restored, `--no-incremental` rebuild after): start / end target swapped → 65 fail; Q4 ignored → 2;
    the dissolve zone limit ignored → 3; the lock check removed → 1; ripple of every video track (a locked one included)
    → first survived (the test's other locked track was audio, which the mutant skipped), the test then got a locked and
    an unlocked V2 / V3 with later clips → 1 fails; the playhead after Shift+Q left at the playhead → 27 fail.
  - Verification: `dotnet build AiVideoEditor.sln --no-incremental -warnaserror` 0 / 0; the full suite 2697 passed, 2
    skipped (the two 4K scenes), 0 failed — Core 513, Timeline 577 (+67), Project 426, UI 588 (+8), Export 100, Rendering
    58, Video 322, ExportEndToEnd 113 + 2 (+1).
  - Manual (`docs/PHASE15_MANUAL_TEST_PLAN.md`, scenarios 9–14, R7 partly; the results log): Q / W / Shift+Q / Shift+W on
    the Phase 14 R5 fixture's red, 2× and 0.5× clips, eligibility refusals, the dissolve's cut edge (Q refused with the
    hint, Shift+Q keeping the dissolve), a far-edge stop, a locked V1, undo back to the save point.
  - Committed as `f122c9a`; accepted by the product owner (2026-10-07).
- Product owner decisions at the start of Step 15.5 (2026-10-07), recorded in D030: Q3 — the ordinary edge drag unchanged
  (D025 §5 included), Shift + edge drag = ripple trim, Alt + body drag left to slip (15.6), Ctrl unchanged; Shift+drag
  and Shift+Q / Shift+W share the planning, an equivalent edge gives an identical project state; Q4's no-trim rule is
  for Q / W only. Recorded in D030 before the code ("Decided at the start of Step 15.5"): the mode fixed at the press;
  a drag never moves the playhead (the existing drag rule; Q5 is Shift+Q's); outward ripple limited by the source and a
  dissolve's handle; the preview only plans. Only Step 15.5.
- Step 15.5 done (2026-10-07) — ripple trim by dragging an edge (D030 §6, "Refined in Step 15.5").
  - Timeline: `PlanRippleTrim` — the one ripple planner (inward: the dissolve parts of both edges; outward: the source
    clamp and a dissolve's handle on the dragged edge; the start planned in the clip's own frame of reference; the
    later clips of the track by `PlanShift`); `TrimToPlayhead`'s ripple branch now calls it (its 67 tests unchanged
    and green); `RippleTrimClip` / `PreviewRippleTrim` (+ `RippleTrimPreview`, Core) for the drag; `TrimmedState` /
    `PlanTrimAtSpeed` over a clip state and a neighbour list (the ordinary drag passes the same neighbours as before).
  - UI: `TimelineGestureModifiers` (Ctrl toggle, Shift ripple — read at the press); `BeginTrim(…, ripple)`; the ripple
    preview lays out the planned clips and the dissolve zones; `EndGesture` commits `RippleTrimClip` once; Esc / a lost
    capture / an export starting rebuild the layout from the unchanged model (the existing `CancelGesture`).
  - Tests (+49): `RippleTrimDragTests` (Timeline, 42 incl. a 25-case theory: drag = Shift+Q / Shift+W on the whole
    timeline at 5 rates × 5 speeds × 3 frames × 2 edges; the dissolve limits and messages equal; the pointer between
    frames; outward end / start at four speeds, the source limits, a clip at 0; outward on a dissolve edge; past the
    other edge; other tracks (locked or not), markers, the playhead; a locked track; hidden / muted; the preview
    applies nothing and equals the release; fades; one undo step, the save point, the same frame no step; the ordinary
    trim still removes a dissolve). `TimelineRippleDragUiTests` (UI, 7: the modifiers; the preview with the model
    unchanged and one step on release; Esc; drag = Shift+Q / Shift+W through the view model; the ordinary drag
    unchanged; a locked track; the dissolve zone in the preview).
  - Mutations (each restored, `--no-incremental` rebuild after): Shift ignored in the modifier helper → 1 fails; the
    gesture committing the ordinary trim → 3; the ripple on every track of the kind → 2; the lock not checked → 1 + 1;
    the pointer floored instead of the nearest frame → 1; Esc still committing → 1; every pointer move committing → 3;
    the drag with the ordinary trim's semantics → 3; the outward dissolve handle ignored → 1; the inward dissolve parts
    ignored → 3. None survived.
  - Verification: `dotnet build AiVideoEditor.sln --no-incremental -warnaserror` 0 / 0; the full suite 2746 passed, 2
    skipped (the two 4K scenes), 0 failed — Core 513, Timeline 619 (+42), Project 426, UI 595 (+7), Export 100,
    Rendering 58, Video 322, ExportEndToEnd 113 + 2.
  - Manual (`docs/PHASE15_MANUAL_TEST_PLAN.md`, scenarios 16–19, the results log): real pointer drags on the Phase 14 R5
    fixture — the ordinary drag stopping at the neighbour, Shift+drag of the end and the start inward, outward on the
    0.5× clip, Esc, a locked V1, the dissolve's cut edge with and without Shift, 1024 px, undo / redo.
  - Committed as `efecd24`; accepted by the product owner (2026-10-07).
- Product owner decisions at the start of Step 15.6 (2026-10-07), recorded in D030: Q12 — the planned Source In / Out on
  the clip during the drag, no live Preview, the commit on release refreshes it; Esc / a lost capture / an export start
  cancel with nothing changed; a limit clamps with a message; slip a true slip (only the source mapping changes); Alt read
  at the press; Ctrl unchanged; images and text refused. Recorded in D030 before the code (reconciled with D022 and
  `TrimmedState` / `PlanTrimAtSpeed` / `DissolveHandles`): the amount is the start-trim rule (1× `FromFrame(S + k) −
  FromFrame(S)`, other speeds `±SourceLength(|k|)`), `SourceOut` moves by the same amount (the width and `N` unchanged —
  §7's "follows the clip's rule" made exact), positive = later content and the content follows the pointer, the limits
  are the source and the dissolve handles, video and audio clips as §7 states (the product owner's message named video
  clips; audio clips have the same mapping and §7 includes them — reported). Only Step 15.6.
- Step 15.6 done (2026-10-07) — slip (D030 §7, "Refined in Step 15.6").
  - Timeline: `SlipClip` / `PreviewSlip` (+ `SlipPreview`, Core) over `PlanSlipOf` (refusals, the allowed interval by
    binary search of the monotone limits, the clamp note, `Validate`, one `Commit`), `SlippedState`.
  - UI: `TimelineGestureModifiers.IsSlip`; `TimelineView` starts a slip on an Alt press on a clip's body (a dissolve zone
    no longer takes that press); `TimelineViewModel.BeginSlip` / `UpdateSlip` (planned Source In / Out as
    `TimelineClipViewModel.SlipText`, "(limit)", "Can't slip"), `EndGesture` → `SlipClip`, `CancelGesture` clears it;
    the clip template shows the text over the clip body.
  - Tests (+49): `SlipTests` (Timeline, 41 incl. a 25-case theory over 5 rates × 5 speeds × four slips with the full
    invariant set and D022's amount computed in the test; the explicit speed table; the source start / end at four
    speeds; dissolve handles on both edges; no room → no step; images, text, an unknown length, a locked track; hidden
    / muted tracks and an audio clip; the preview applies and notifies nothing and equals the release; one undo step,
    the save point, 0 frames). `TimelineSlipUiTests` (UI, 7: the modifiers; the feedback with geometry, model, Preview
    notification, undo and dirty unchanged and one step on release; pointer rounding; Esc / lost capture / export start;
    image and text; a locked track; the limit shown). `ExportRippleEndToEndTests` (+1): slip parity, picture and sound.
  - Mutations (each restored, `--no-incremental` rebuild after): the source direction reversed at other speeds → 25
    fail, at 1× → 9, in the view model → 3; the speed ignored → 26; the source start not clamped → 7 + 1; the dissolve
    constraint ignored → 1; the duration changed → 39; the start moved → 32; the preview mutating → 1 + 3; Alt ignored → 1;
    Esc committing → 1; every pointer move committing → 3. None survived.
  - Verification: `dotnet build AiVideoEditor.sln --no-incremental -warnaserror` 0 / 0; the full suite 2795 passed, 2
    skipped (the two 4K scenes), 0 failed — Core 513, Timeline 660 (+41), Project 426, UI 602 (+7), Export 100, Rendering
    58, Video 322, ExportEndToEnd 114 + 2 (+1).
  - Manual (`docs/PHASE15_MANUAL_TEST_PLAN.md`, scenarios 20–23, the results log): Alt + body drags with a real pointer
    on the Phase 14 R5 fixture — the planned Source In / Out during the drag with the Preview unchanged, the Preview
    updated on release, 1× and 0.5×, the source start, a dissolve, Esc, image / text, a locked V1, 1024 px, undo / redo.
  - Committed as `aa94da0`; accepted by the product owner (2026-10-07).
- Product owner decisions at the start of Step 15.7 (2026-10-07), recorded in D030: Q7 (O includes the playhead's frame,
  `[In, Out)`), Q8 (the new point kept, the other cleared, no message), Q9 (Loop on: exactly `[In, Out)`, from outside
  at In; Loop off: free), Q10 (Range / Entire sequence / Cancel), Q11 (an ✕ on the bar, no key), Q16 (the range's media
  only); the range never saved, cleared on New / Open / Recover, never dirty or undoable; Q15 (the stale audio status)
  taken into this step. Only Step 15.7.
- Step 15.7 done (2026-10-07) — In / Out range (D030 §8, "Refined in Step 15.7").
  - Core: `InOutRange` (+ `PlaybackRange`), `ExportRange`; `ExportOutput.For(snapshot, range)` with `FirstFrame` /
    `FirstSample`; `ExportJob.Range`; `ExportPreflight.Check(…, range)` (clamp, `EmptyRange`, the range's pictures — with
    dissolve zones — sounds and texts only); `IPlaybackService.SetPlaybackRange` / `PlaybackEnd`.
  - Export / Timeline: `ExportFrameSource` / `ExportAudioSource` offset by the output (the service passes `job.Output`);
    `PlaybackService` (Play outside the range at its start, the end of playing), `AudioMixer.SetEnd` (silence from Out).
  - UI: `InOutRangeService` (singleton; DI), the timeline's `SetIn` / `SetOut` / `ClearInOut`, the range bar, lines, ✕
    and playhead-in-range shade; I / O in `ShortcutRouter`; the Preview applies the range only with Loop on and loops at
    `PlaybackEnd`; `ExportWorkflow` asks Range / Entire sequence / Cancel and passes the range to both preflights; the
    Q15 fix in `PreviewViewModel`.
  - Tests (+51 and 4 more cases): Core `InOutRangeTests` (6), `ExportRangeTests` (7); UI `InOutRangeUiTests` (5),
    `LoopPlaybackTests` (+3), `ExportWorkflowTests` (+3), `PreviewSoundStatusTests` (3), `ShortcutRoutingTests` (+2 table
    rows, the non-shortcut cases I / O with Shift and X); Timeline `AudioPlaybackServiceTests` (+1: the range's start and
    the silence from Out); ExportEndToEnd `ExportRangeEndToEndTests` (1: at 29.97 fps across a cut, a fade, a 2× clip, a
    hidden and a muted track the range export's 38 frames and its samples are byte for byte the whole export's at the same
    positions; the Preview equal).
  - Mutations (16, each restored, `--no-incremental` rebuild after): Out without the playhead's frame → 5 + 7 fail; In
    rounded up → 5; Q8 ignored → 1; no clamp → 1; Range / Entire swapped → 2; Cancel exporting → 1; the frame source not
    offset → 1; the audio from sample 0 → 1; the first sample rounded to the nearest → first survived (the tested
    frames rounded the same both ways), a frame where they differ added → 1; the preflight ignoring the range → 2 + 1;
    dissolve zones not counted → 1; the range surviving another project → 1; the range confining playback with Loop off
    → 1; Play before In not starting at In → first survived (only "after Out" was tested), a start before In added → 1 +
    1; the sound running past Out → 1; Out not ending playback → 2 + 1. None survives now.
  - Verification: `dotnet build AiVideoEditor.sln --no-incremental -warnaserror` 0 / 0; the full suite 2826 passed, 2
    skipped (the two 4K scenes), 0 failed — Core 526 (+13), Timeline 661 (+1), Project 426, UI 618 (+16), Export 100,
    Rendering 58, Video 322, ExportEndToEnd 115 + 2 (+1).
  - Manual (`docs/PHASE15_MANUAL_TEST_PLAN.md`, scenarios 25–29, the results log): I / O by keyboard and after a ruler
    click, the bar and the ✕, Loop off / on with sampled timecodes, Range (76 frames, 3.04 s) and Entire sequence (675
    frames) exports, a range export not blocked by media offline only outside it, the project clean and v3 throughout.
    Not run by hand: the audio status (Q15) — it needs a real device removed and restored.
  - Committed as `46eae30`; accepted by the product owner (2026-10-07).
- Product owner decision at the start of Step 15.8 (2026-10-07), recorded in D030: Q14 — a new text's `FontSize = 48 ×
  canvasHeight / 1080`; D028 Variant B unchanged for existing text on a canvas change (× `min(W'/W, H'/H)`, Scale kept).
  Only Step 15.8.
- Step 15.8 done (2026-10-07) — a new text's font size (D030 §9, "Refined in Step 15.8").
  - Core `ProjectSettingsRules.NewTextFontSize`; `TimelineEditService.AddTextClip` uses it (the only creator of text).
  - Tests (+9): `NewTextFontSizeTests` (Timeline) — 720 → 32, 1080 → 48, 1440 → 64, 2160 → 96, 360 → 16, portrait 85.333…
    exactly (no rounding); an existing text on 1920 × 1080 → 1080 × 1920: 27, its Scale 1.5, rotation, opacity kept,
    positions × 0.5625, a new text there 85.333, undo back; copies keep their size; save / open / save byte for byte in v3.
  - Mutations (7, each restored, `--no-incremental` rebuild after): the width instead of the height → 8 fail; a fixed 48
    → 7; 1920 as the reference → 8; rounding → 3; D028 max instead of min → 10; D028 also scaling Scale → 8; D028
    replaced by the new-text formula → 16. None survived.
  - Verification: `dotnet build AiVideoEditor.sln --no-incremental -warnaserror` 0 / 0; the full suite 2835 passed, 2
    skipped (the two 4K scenes), 0 failed — Core 526, Timeline 670 (+9), Project 426, UI 618, Export 100, Rendering 58,
    Video 322, ExportEndToEnd 115 + 2.
  - Manual (scenario 31): new text 48 / 85,33 / 64 / 96 on 1920 × 1080 / 1080 × 1920 / 2560 × 1440 / 3840 × 2160, the
    existing 48 → 27 on the portrait canvas; the 15.7 build gave 48 on 4K.
  - Committed as `f9a2253`. Phase-reviewer (2026-10-08): FAIL on missing evidence for two QG items (a custom canvas
    height; the saved file changed only by the new clip) and a misplaced XML summary in `ProjectSettingsRules`.
  - Correction (2026-10-08, no production behaviour changed; the formula and D028 as they were, no clamp added):
    `NewTextFontSizeTests` +7 — custom canvases 1000 × 810 → 36, 2000 × 1530 → 68, 1660 × 2970 → 132 and 1234 × 1000 →
    44.444… unrounded; the canvas limits 128 × 64 → 2.844… and 2304 × 4096 → 182.044…, inside 1 … 1000 and accepted by
    `ClipPropertyValidator`; `Adding_a_text_changes_the_saved_file_only_by_the_new_clip` (a saved baseline with a video,
    an audio and a text clip on 1280 × 720; one + Text; saved again: v3, the new clip 32, and without it and `modifiedAt`
    the JSON equals the baseline). The summaries of `NewTextFontSize` / `ContainFactor` put back on their methods. D030 §9
    and its 15.8 refinement, DEVELOPMENT_PLAN 15.8: the 1 … 1000 range holds for every canvas the settings accept,
    without a clamp. Mutations (5, each restored): a clamp to [3, 180] → 2 fail; a clamp plus rounding → 6; presets only →
    6; the add also renaming the track → 1; also changing the zoom → 1.
  - Phase-reviewer re-review of `46eae30..9de14c6`: PASS WITH NOTES (both findings closed). Accepted by the product owner
    (2026-10-08).
- Step 15.9 done (2026-10-08) — final verification & closeout (the product owner's go, 2026-10-08; phase-reviewer as the
  quality gate).
  - Audit `7200976..HEAD`: the seven step commits plus `9de14c6`, the agreed scope only (src: Core, Timeline, Export, UI;
    tests; documents); no new skip, no test weakened or re-baselined (the only removed test lines: constructor arguments
    of three UI fixtures, and the "plain I is no shortcut" case — `I` sets In since 15.7, D030 §11); mutation campaigns
    of 15.3–15.8 recorded above, no surviving mutant accepted as behaviour (the first-round survivors — one in 15.4, two
    in 15.7 — were closed by new tests).
  - Gates first run on `9de14c6`: Release / Debug `--no-incremental -warnaserror` 0 / 0; the full suite 2842 passed, 2
    skipped (the two 4K scenes), 0 failed (`Assert-TestResults.ps1`); `AIVE_HEAVY_TESTS=1` 2844 / 0 / 0; three
    `--blame-hang --blame-hang-timeout 5m` runs 2842 / 2 / 0 each, no dump; `git diff --check` clean.
  - Manual regression (`docs/PHASE15_MANUAL_TEST_PLAN.md`, its 15.9 log): R1, R3–R9 passed (R8 partly); R2 on generated
    stand-ins found a defect; R10's device part and scenario 32 **NOT RUN — requires physical audio-output
    interruption**; playback with muted / hidden tracks checked.
  - Defect found by R2 (product owner: fix both): a still image entered far into its clip was not decoded — a range
    export failed ("'overlay.png' could not be decoded (FrameNotReached) … within a 10 s preroll") when a long image clip
    crossed In more than ~10 s after its start, and the Preview showed a placeholder after a seek into it (since Phase
    5; the readers unchanged by Phase 15). Fix: `SourceFrameSelector.StillImage` — `ExportPictureReader` and the
    Preview's `SpanReader` open a still at its file's start. Tests (+3): `ExportFrameSourceTests` (a range starting 20 s
    into a 30 s still asks for the still's point), `PlaybackServiceTests` (a seek into a still the same),
    `ExportRangeEndToEndTests` (a range 16 s into a 20 s PNG clip: frames equal to the whole export's, the Preview there
    equal, real ffmpeg). Mutations: each reader's old line back → its unit test and the end-to-end test fail. In the app:
    R2's range export 181 frames equal to the full export's (PSNR 49.8 dB), the Preview shows the overlay at 3:36; R1's
    default export still byte-identical to Phase 14's.
  - Final gates on the fixed tree: Release / Debug `--no-incremental -warnaserror` 0 / 0; the full suite 2845 passed, 2
    skipped, 0 failed — Core 526, Timeline 678 (+1), Project 426, UI 618, Export 101 (+1), Rendering 58, Video 322,
    ExportEndToEnd 116 + 2 (+1); `AIVE_HEAVY_TESTS=1` 2847 / 0 / 0; three blame-hang runs 2845 / 2 / 0 each, no dump;
    `git diff --check 7200976` clean.
  - Documents: D030 (the Step 15.2 proposals marked as superseded where answered otherwise, "Found and fixed in Step
    15.9", "Final state at the Phase 15 closeout", status complete), ARCHITECTURE (text size, audio status, the still
    rule, verification note), DEVELOPMENT_PLAN (Phase 15 checked, 15.8 accepted, 15.9 done), ROADMAP, README, the manual
    plan, this file. `project.json` stays v3; no Phase 16 started or defined.
- After the merge (recorded at Step 16.2, 2026-10-08): accepted by the product owner; PR #15 merged into `main` as
  `a3793a4` (tree = `4ded033`); CI green on the first attempt on the pull request (run 37743022102) and on `main` (run
  37743623800). The Preview fix that followed (the playhead parked past the end, below in "Known issues") merged as PR
  #16 (`a246f9f`, merge `1bdeb95`; CI run 37756880756 on the pull request, 37757808666 on `main`).

### Phase 14 — Stabilization / technical debt (complete; PR #14 merged as `7200976`)

Steps (D029; each accepted by the product owner before the next, never started automatically): 14.1 audit · 14.2 sync
after the merge & scope formalization · 14.3 flaky autosave test · 14.4 flaky ffprobe / PATH-probe tests · 14.5
`F(end − start)` helpers + guard · (14.6 not taken) · 14.7 `src/Effects` removal · 14.8
closeout. Working rules from the product owner (kept from Phases 11–13): no build or test run without a separate
command; no push, pull request or merge without direct permission; no next step without the product owner's go.

- Step 14.1 done and accepted (2026-10-06) — audit, no change in the repository (one `git fetch origin`, which moved only
  the remote-tracking `origin/main` to `ed40b74`).
  - Git: on `feat/phase-13-project-export-settings` at `7d4f6d8`, clean, its tree identical to `origin/main` = `ed40b74`
    "Merge pull request #13 …" (parents `c0cb600`, `7d4f6d8`); the local `main` at `c0cb600`, 10 commits behind, none
    ahead. PR #13 CI green (attempt 1); the run on `main` was still running during the audit. No build or test run.
  - No phase planned after Phase 13; candidates reported: stabilization / technical debt (chosen), keyframes, AI
    features, colour / HDR, distribution.
  - Documentation outdated by the merge: "complete locally / not published / CI pending" (ROADMAP, README,
    DEVELOPMENT_PLAN, this file, D028 status); the 13.4 heading "awaiting acceptance" and no acceptance line for 13.4 in
    this file; no CI line in the Phase 13 manual plan.
  - Technical debt found: the three known flaky CI tests (D028 §8) and the watched `Project.Tests` hang / failure; the
    `F(end − start)` helpers (`TrackEditTests.cs:35`, `RippleEditTests.cs:27`, `TimelineRippleUiTests.cs:42`); a new
    text clip's `FontSize` 48 (`Clip.cs:92`); the audio status after a device returns; the empty `src/Effects`; no
    TODO / FIXME / HACK in `src/` or `tests/`.
- Product owner decisions (2026-10-06), recorded in D029: Phase 14 = variant A, stabilization / technical debt without
  new user functionality — 14.2, 14.3, 14.4 (no user-visible change without a separate confirmation), 14.5, 14.8; 14.6
  (font size of a new text clip, the audio status) **not taken**, out of scope as deferred product / UX changes; 14.7
  first analysed — `src/Effects` not removed automatically, the decision shown in the 14.2 report; goal: a more
  deterministic CI and less technical debt without changing the user functionality. Only Step 14.2 allowed.
- Step 14.2 done (2026-10-06) — sync after the merge and scope formalization, documentation only (no production code,
  no test changed, no build or test run). `git checkout main` + `git merge --ff-only origin/main` (`c0cb600` →
  `ed40b74`), branch `feat/phase-14-stabilization` created from it.
  - CI on `main` after the merge (run 37470605596, push of `ed40b74`, attempt 1): **failed** — Video.Tests 315 passed, 1
    failed: `ExecutableLocatorTests.RealLocator_FirstCallCancelledMidProbe_SecondCallStillFindsFfmpeg` (7 s,
    `Assert.NotNull() Failure: Value is null` at line 89 — the second, uncancelled call got "not found"); the other seven
    assemblies green (2584 passed, 2 skipped, 1 failed in all; the skip gate reported only this test). It matches the
    known cause of the D028 §8 list: the real `-version` probe's 5 s timeout (`ExecutableLocator.IsExecutableAvailableAsync`)
    answering "not available" on a loaded runner — the 7 s are the cancelled first call plus a probe that ran into the
    5 s limit. Not rerun (a rerun is not part of this step; the product owner decides). Its fix is Step 14.4.
  - Phase 13 synced with its real state: accepted by the product owner on the Step 13.10 verification, PR #13 merged as
    `ed40b74`, CI green on the pull request, the failed first run on `main` — ROADMAP (Current, Previous, Future
    phases), README (three status lines), DEVELOPMENT_PLAN (the Phase 13 line, the 13.4 and 13.10 headings), this file
    (Current phase, the Phase 13 heading, the 13.4 acceptance, "Last known state", "Completed", "Known issues"), D028
    (an "After the merge" note and the status), ARCHITECTURE (verification note), `docs/PHASE13_MANUAL_TEST_PLAN.md` (a CI
    line). The historical step logs are left as they were written.
  - DECISIONS: D029 (context from the audit; §1 scope, §2 constraints — no user-visible change without a separate
    confirmation, a flaky test never loosened / skipped / retried, §3 out of scope incl. 14.6, §4 rules for the flaky
    tests and helpers, §5 the measure — CI green without a rerun, §6 the `src/Effects` analysis; two questions open for
    the acceptance: `src/Effects` removed or kept, the NUL character in `ExportSettingsEndToEndTests.cs`).
  - `src/Effects` analysis (D029 §6): one `internal` class (`ModuleInfo`), referenced only by `App.csproj`, used by no
    code; `Effect` / `Clip.Effects` live in Core and are persisted by Project — untouched by a removal. Proposal: remove
    at 14.7 (the solution entry, the `App` reference, the folder; ARCHITECTURE and the project counts of `CLAUDE.md`
    corrected). Awaiting the product owner's decision.
  - Found while syncing: `tests/ExportEndToEnd.Tests/ExportSettingsEndToEndTests.cs` holds a literal NUL character (a
    char literal), so Git shows it as binary (`Bin 0 -> 5018 bytes` in the merge's stat) — D029 question 2.
  - `docs/DEVELOPMENT_PLAN.md`: the Phase 14 line and the section "Phase 14 — Stabilization / technical debt: steps"
    (gates, steps 14.1–14.8 with PR / QG / M / Impl items and dependencies; 14.6 marked not taken).
  - `docs/PHASE14_MANUAL_TEST_PLAN.md` (skeleton, regression only: R1–R5), `docs/README.md`.
  - Accepted by the product owner (2026-10-06) with D029 and its answers: `src/Effects` removed at 14.7; the NUL
    replaced by `'\0'` at 14.5; run 37470605596 not rerun (fixed by 14.4). Committed as one commit on the product
    owner's command (`0a50fe5`).
- Step 14.3 done (2026-10-06) — the flaky autosave-timer test (D029 "Refined in Step 14.3").
  - Measurement: the failing test, from the CI logs of the reruns —
    `AutosaveServiceTests.Timer_autosaves_periodically_and_stop_ends_it` (PR #12 run 37319512750, attempt 1, 705 ms, `Assert.False() Failure`
    on its last line: the recovery file back after `Stop`, 100 ms, a delete and 150 ms). The other reruns in the history
    were `Video.Tests` (`WaveformIntegrationTests`, `AnalysisConcurrencyIntegrationTests`, the locator) — Step 14.4.
  - Cause, in the product: `Stop` disposed a `System.Threading.Timer`, which does not recall a callback already queued
    (thread pool, or posted to the UI thread); a late callback ran a whole autosave after `Stop`. The test guessed
    100 ms for it. The same window in the app: a tick posted just before a "Don't Save" shutdown could write the
    recovery file again after `ShutdownAsync` deleted it — against the `IAutosaveService.Stop` / `ShutdownAsync`
    contract.
  - Fix (`src/Project/AutosaveService.cs`): the timer from a `TimeProvider` (.NET 8 BCL; the public constructor passes
    `TimeProvider.System`, the internal one takes the interval and the provider; DI unchanged); a run token per
    `Start`, cleared by `Stop` under a lock; a tick starts only with the current token, under the same lock;
    `RunningTick` (internal) read under the lock, awaited by `ShutdownAsync`. Unchanged: the 2-minute interval, the
    first tick one interval after `Start`, ticks on the UI thread, one tick at a time, every recovery rule, the public
    API.
  - Tests (`Project.Tests`): `ManualTime.cs` — `ManualTimeProvider` (timers fire only on `Advance`, in due order; a
    disposed timer's callback can be fired as a late one) and `QueueingSynchronizationContext`; `AutosaveServiceTests`
    — the real-timer test replaced by: first tick exactly after one interval and then every interval, a clean project
    writes nothing, `Stop` ends it (timer disposed), a callback queued before `Stop`, a tick posted to the UI thread and
    `Stop` before it runs, `Shutdown_stops_the_timer` (manual clock + a late callback), a late tick after a "Don't Save"
    shutdown, and one real-timer test (30 s liveness limit; after `Stop` it awaits `RunningTick` instead of a guessed
    delay). A `StartOn` helper sets the `SynchronizationContext` for `Start` (xUnit's own context would otherwise defer
    the ticks). `Project.Tests` 420 → 426.
  - Mutations (each reverted, all caught): no stopped-timer check → 4 (the queued callback, the UI post, Shutdown, the
    "Don't Save" late tick); first tick at once → 2; period doubled → 1; `Stop` keeping the timer → 1; the tick not
    posted to the UI context → 1.
  - Verification: `dotnet build AiVideoEditor.sln --no-incremental -warnaserror` 0 / 0 (also after the mutations);
    `AutosaveServiceTests` + `RecoveryTests` 39 / 39. Stress (8 CPU-load workers, each ending itself after 60 min; a
    5-minute limit per run; a log line per run): `AutosaveServiceTests` 50 / 50 runs green (23 tests each), the full
    `Project.Tests` 10 / 10 green (426 each), no hang, the load stopped at the end. A first stress attempt with 16
    workers on 16 cores starved the machine and was stopped by the product owner without results; not counted. The
    watched `Project.Tests` hang / failure of Steps 8.4 / 9.3d was not reproduced in these runs. `UI.Tests` (the users of
    `AutosaveService` through `ProjectFileWorkflow`) 573 / 573. The full solution suite was not run at this step (only
    `Project` changed) — it runs at 14.8.
  - Committed as `ed35f1f`; accepted by the product owner (2026-10-06).
- Step 14.4 done (2026-10-06) — the ffprobe / PATH-probe tests (D029 "Refined in Step 14.4"; the product owner allowed
  test-only limits where the limit is not the subject and kept the app's limits).
  - Measurement (CI logs): the locator test on `main` (run 37470605596: `Value is null` after 7 s — the real probe over
    5 s); `WaveformIntegrationTests.A_container_start_time_is_the_origin_of_the_peaks` twice — PR #12 attempt 1 "FFprobe
    took too long to respond" (the analysis' 20 s), PR #11 attempt 1 a `NullReferenceException` after 33 s (the audio
    decoder's 20 s first frame, the waveform `null`); Phase 9 "FFprobe could not be found" (a fresh locator's 5 s probe).
  - Cause: tests whose subject is not a limit took their verdict from the app's limits on a loaded runner — a new
    `FfprobeLocator` (5 s PATH probe) per analysis in seven helpers (`TestMedia`, `EndToEndHarness`, `DisplayOrientation`,
    `FfmpegAudioDecoderIntegration`, `MediaRelinkIntegration`, `ThumbnailIntegration`, `FfmpegTools`' ffprobe), the
    real locator test, the 20 s analysis and first-frame limits. Latent: `FfmpegTools` probing once with 5 s — a miss
    would have skipped every ffmpeg test (CI fails on the skip gate).
  - App unchanged: `ExecutableLocator.DefaultProbeTimeout` 5 s (the public constructors), the cached "not found",
    `ProcessTimeout` 20 s, `FirstFrameTimeout` 20 s. Seams (internal): a probe-limit constructor on `ExecutableLocator`,
    `FfmpegLocator`, `FfprobeLocator`; `ProbeTimeout` the one source of the limit, read by the default probe;
    `ProbeAsync` (the resolution's probe); `IsExecutableAvailableAsync(file, timeout, ct)`; `Infrastructure` visible to
    `ExportEndToEnd.Tests`.
  - Tests: `FfmpegTools` — one ffmpeg and one ffprobe locator per run with a 60 s probe limit, `Analysis()` (120 s) and
    `AudioDecoderSettings` (120 s first frame); the seven helpers, the waveform tests (decoder and analysis) and the real
    locator test use them; their result checks unchanged. Tests of the limits unchanged with their short limits
    (`FfmpegDiagnosticsTests`, `FfprobeTerminationTests`, `AnalysisConcurrencyIntegrationTests`, the seam tests of
    `ExecutableLocatorTests`). New `ExecutableProbeTimeoutTests` (6, media collection — its slow tool waits with ping):
    the app's 5 s on both locators; the seam changing only its own locator; the app's 20 s / 20 s and the helpers'
    120 s; a scripted tool slower than 500 ms counted missing and available within 60 s; a locator probing with its
    own limit. `Video.Tests` 316 → 322.
  - Mutations (each reverted, all caught): the app limit 5 → 60 s → 1; the public constructor with a long limit → 2; a
    locator ignoring its own limit → 1; the process probe ignoring the limit → 2; a cancelled probe cached as missing
    (the old bug) → 2 (incl. the real locator test); `FfmpegTools.Analysis()` without its limit → 1. (A restore by
    `Copy-Item` kept the old file time, so an incremental build reused the mutated test assembly once; rebuilt with
    `--no-incremental`, everything green — every verification after the mutations is on a `--no-incremental` build.)
  - Verification: `dotnet build AiVideoEditor.sln --no-incremental -warnaserror` 0 / 0; the limit tests together 27 / 27.
    Stress (8 CPU-load workers ending themselves after 90 min, a 10-minute limit per run, a log line per run):
    `ExecutableLocatorTests` + `ExecutableProbeTimeoutTests` + `WaveformIntegrationTests` 50 / 50 runs green (15 tests
    each), the full `Video.Tests` 10 / 10 green (322 each, about 1 m 35 s per run under load), no hang, the load
    stopped at the end. `ExportEndToEnd.Tests` once without load: 110 passed, 2 skipped (only the 4K scenes). The full
    solution suite runs at 14.8.
  - Committed as `0a4e6fe`; accepted by the product owner (2026-10-07).
- Step 14.5 done (2026-10-07) — the `F(end − start)` test helpers and the NUL (D029 "Refined in Step 14.5").
  - Helpers: `TrackEditTests.Text`, `RippleEditTests.Text`, `TimelineRippleUiTests.Text` — `Duration = F(end) − F(start)`
    instead of `F(end − start)`. Measured before the change: of the 42 calls in these classes, 6 gave a clip end a tick
    off the grid at 30 fps (`RippleEditTests` lines 61, 81, 231, 307, 339; `TimelineRippleUiTests` line 75); the tests
    passed because they read edges with `ToNearestFrame` / compare snapshots. No expected value changed: the outcomes
    of the 36 existing tests compared by name before / after (TRX) — identical.
  - Guard: `The_text_helper_puts_both_edges_of_a_clip_on_the_frame_grid` in each class — the helper over every span of
    1–30 frames from starts 0–29, both edges equal to `F(start)` / `F(end)`, and a check that the rate makes the two
    formulas differ (so the guard can't pass vacuously).
  - Mutations (each restored, `--no-incremental` rebuild): the old formula back in each helper → that class's guard
    fails (3 / 3), every other test passes, as expected.
  - `ExportSettingsEndToEndTests.cs`: the literal NUL (`IndexOf('<NUL>', at)`) → `'\0'`; content diff only that line
    (`git diff --text --ignore-cr-at-eol`); the blob moves from CRLF to LF, as Git stores every other text file; its 3
    tests pass.
  - Verification: `dotnet build AiVideoEditor.sln --no-incremental -warnaserror` 0 / 0; `Timeline.Tests` 497 / 497
    (+2), `UI.Tests` 574 / 574 (+1), `ExportSettingsEndToEndTests` 3 / 3. No stress: no timing involved.
  - Committed as `b8e6aac`; accepted by the product owner (2026-10-07).
- Step 14.6 not taken (D029 §3) — out of scope, not implemented.
- Step 14.7 done (2026-10-07) — `src/Effects` removed (D029 answer 1, "Refined in Step 14.7").
  - `dotnet sln remove src/Effects/Effects.csproj` (the project entry, four configuration lines, the solution-folder
    line); `dotnet remove src/App/App.csproj reference ../Effects/Effects.csproj`; `git rm` of `Effects.csproj` and
    `ModuleInfo.cs`, the folder (with its ignored `bin` / `obj`) deleted.
  - Untouched: `Effect` and `Clip.Effects` (Core), `EffectDto` / `ProjectSerializer` (the `effects` array of
    `project.json`), the copy of a clip's effects in `TimelineEditService` — no file of Core, Project or Timeline in the
    diff.
  - Documentation: `CLAUDE.md` 19 → 18 projects, 11 → 10 application; ARCHITECTURE (10 application projects, the
    `Effects` row replaced by a note on where fades / dissolves and `Clip.Effects` live and that the empty project was
    removed here; verification note); README (the `Effects/` line of the tree); D029; DEVELOPMENT_PLAN.
  - Verification: `dotnet build AiVideoEditor.sln --no-incremental -warnaserror` 0 / 0 (Debug) and the same with
    `-c Release` 0 / 0; `dotnet sln list` 18 projects (10 `src`, 8 `tests`), 10 folders in `src`; the Debug and Release
    `AiVideoEditor.deps.json` without `Effects` (an `AiVideoEditor.Effects.dll` from a Release build of 2026-09-29 is
    still in the ignored `src/App/bin/Release` — a stale build output, not referenced). Tests: `Project.Tests` 426 / 426
    (incl. the serializer round-trip / validation and clip-property persistence classes, 115 / 115, which cover
    `effects`), `Timeline.Tests` 497 / 497, `UI.Tests` 574 / 574 (incl. the App composition tests). The full suite and R5
    of the manual plan at 14.8.
  - Committed as `90caae9`; accepted by the product owner (2026-10-07).
- Step 14.8 done (2026-10-07) — final verification & closeout at `90caae9` (D029 "Closeout").
  - Git: `feat/phase-14-stabilization`, clean; the Phase 14 commits `0a50fe5` (14.2), `ed35f1f` (14.3), `0a4e6fe` (14.4),
    `b8e6aac` (14.5), `90caae9` (14.7) on `ed40b74` (= `origin/main`). Not pushed.
  - Builds: `dotnet build AiVideoEditor.sln --no-incremental -warnaserror` — Release 0 / 0 and Debug 0 / 0 (18 projects
    each).
  - Tests (each run with TRX results and the CI gate `.github/scripts/Assert-TestResults.ps1`: 8 TRX files, only the two
    known 4K scenes may skip): the full suite 2600 passed, 2 skipped (the 4K scenes), 0 failed — Core 513, Timeline 497,
    Project 426, UI 574, Export 100, Rendering 58, Video 322, ExportEndToEnd 110 + 2; three runs with `--blame-hang
    --blame-hang-timeout 5m` 2600 / 2 / 0 each, no hang, no dump; the full suite with `AIVE_HEAVY_TESTS=1` 2602 passed,
    0 skipped, 0 failed. No retry, no rerun, no test or bound changed. Against Phase 13's 2585 / 2: +6 autosave (14.3),
    +6 probe-limit (14.4), +3 guards (14.5).
  - Manual (`docs/PHASE14_MANUAL_TEST_PLAN.md`; the Phase 14 Debug build against the Phase 13 build from `git archive
    ed40b74`, UI Automation, an isolated data folder): R1 a project saved by Phase 13 (640 × 360, 25 fps, Compact / Slow /
    320, an `effects` entry) opened with every setting, and a plain Save wrote it byte for byte; R2 the default export
    through the UI byte-identical to Phase 13's; R3 the timer autosave after 2 min, a killed process, the recovery offer,
    Recover and Save; R4 with ffmpeg everything as before, without it the same messages as Phase 13, no crash; R5 every
    Phase 7–13 property and `effects` with parameters kept through open / save / edit / save, the saved files and the
    export identical to Phase 13's. All PASS (details in the plan's results log).
  - Documentation audit: Phase 14 complete in ROADMAP, README, DEVELOPMENT_PLAN (checkbox), D029 (closeout, status),
    ARCHITECTURE (verification note), this file; 14.6 recorded as out of scope; no TODO / FIXME / HACK added by Phase 14
    (the only match in its diff is this file's audit text); no reference to the removed `Effects` project in code or
    project files (only historical documentation).
- After the merge (recorded at Step 15.2, 2026-10-07): accepted by the product owner; PR #14 merged into `main` as
  `7200976`; CI green on the first attempt on the pull request (run 37590085671) and on `main` (run 37590661647) — the
  D029 §5 measure met; the D028 §8 policy closed by the product owner.

### Phase 13 — Project & export settings (complete; PR #13 merged as `ed40b74`)

Steps (D028; each accepted by the product owner before the next, never started automatically): 13.1 audit · 13.2 sync
after the merge & scope formalization · 13.3 settings model & format · 13.4 canvas size · 13.5 frame rate · 13.6 project
settings UI · 13.7 export settings core · 13.8 L1-c codec-leg criteria · 13.9 export settings UI · 13.10 closeout.
Working rules from the product owner (kept from Phases 11–12): no build or test run without a separate command; no
push, pull request or merge without direct permission; no next step without the product owner's go.

- Step 13.1 done and accepted (2026-10-06) — audit, no change in the repository (one `git fetch origin`, which moved
  only the remote-tracking `origin/main` to `c0cb600`).
  - Git: on `feat/phase-12-editing-essentials` at `6761c1d`, clean; `origin/main` = `c0cb600` "Merge pull request #12 …"
    (parents `47ed2fa`, `6761c1d`), its tree identical to `6761c1d`; the local `main` at `47ed2fa`, 9 commits behind,
    none ahead. No build or test run (static audit, the product owner's request).
  - No phase was planned after Phase 12 (ROADMAP, DEVELOPMENT_PLAN, DECISIONS); candidates reported with their code
    state: project & export settings (chosen), AI features (no AI code at all), colour / HDR, distribution, editing
    continuation, technical debt.
  - Code: `ProjectSettings.FrameWidth / FrameHeight` are assigned only by `ProjectSerializer` — a new project is always
    1920 × 1080 (D018 "never taken from a video"), so a portrait video can't get a portrait canvas without editing
    `project.json`; `ExportFormat` constants (CRF 18, medium, AAC 192 kbps); `ExportSettings` session-only.
  - Documentation outdated by the merge of PR #12: "CI pending / not published / complete locally" (ROADMAP, README,
    DEVELOPMENT_PLAN, this file, D027 status); the Phase 12 acceptance not recorded.
  - L1-c relevant only to export settings (CRF-18 sanity bounds such as `ExportCompositionEndToEndTests` "mean |Δ| ≤ 3");
    the known flaky CI tests need a gate policy.
- Product owner decisions (2026-10-06), recorded in D028: Phase 13 = project & export settings — remove the fixed
  1920 × 1080 canvas, real project / export settings; L1-c inside the phase if the quality becomes configurable, the old
  CRF-18 parity bounds not kept artificially; no v3 → v4 migration and no requirement to read old v3 user projects — v4
  only if architecturally needed (first check whether v3 can be extended), then the repository fixtures / examples
  rewritten in v4; the known flaky CI tests out of scope, with an explicit rerun policy; no implementation before 13.2
  is done and D028 accepted.
- Step 13.2 done (2026-10-06) — sync after the merge and scope formalization, documentation only (no production code,
  no test changed, no build or test run). `git checkout main` + `git merge --ff-only origin/main` (`47ed2fa` →
  `c0cb600`), branch `feat/phase-13-project-export-settings` created from it.
  - Phase 12 synced with its real state: accepted by the product owner on the Step 12.9 verification, PR #12 merged as
    `c0cb600` (2026-10-05), CI green — ROADMAP (Current, Previous, Future phases), README (three status lines),
    DEVELOPMENT_PLAN (the Phase 12 line, the 12.9 heading), this file (Current phase, the Phase 12 heading, "Last known
    state", "Completed"), D027 (an "After the merge" note and the status), `docs/PHASE12_MANUAL_TEST_PLAN.md` (a CI
    line). The stale Phase 11 CI line of `docs/PHASE11_MANUAL_TEST_PLAN.md` (CI green on PR #11 is recorded elsewhere
    since Step 12.2) corrected too. The historical step logs are left as they were written.
  - DECISIONS: D028 (context from the audit; §1 scope, §2 constraints incl. the explicit changes of D007 / D018 / D023,
    §3 out of scope, §4 project settings rules, §5 project format — v3 kept unless impossible, v4 without backward
    migration, repository project JSON rewritten in v4 — §6 L1-c, §7 export settings rules, §8 the flaky-test policy;
    three questions open for the acceptance: a canvas from the first video, an export size of its own, export settings
    per project or application-wide).
  - Format finding (D028 §5): the canvas, the rate and `IsFrameRateLocked` are already in v3 (`ProjectSettingsDto`), so
    the project settings need no format change; only export settings saved per project could need one, decided at 13.3
    by D028 §5's rule.
  - `docs/DEVELOPMENT_PLAN.md`: the Phase 13 line and the section "Phase 13 — Project & export settings: steps" (gates,
    constraints, steps 13.1–13.10 with PR / QG / M / Impl items and dependencies).
  - ARCHITECTURE (verification note), `docs/README.md`, `docs/PHASE13_MANUAL_TEST_PLAN.md` (skeleton: scenarios per
    step, status "planned"), Known issues (the flaky CI tests and the D028 §8 policy).
  - Committed as `226c7f2`.
- Step 13.2 and D028 accepted by the product owner (2026-10-06): the canvas never from a video (D018 default only), no
  export resolution of its own, the export settings saved in `project.json`, no v4 in advance — recorded in D028.
- Step 13.3 done (2026-10-06) — settings model, validation and persistence (the analysis first, no code; the product
  owner confirmed F-1, M-1, L-1, L-2, CS-2, FR-1…FR-4, EX-1…EX-4, deferred CS-1 to 13.4 and M-2 to 13.4 / 13.5 — D028
  "Refined at the start of Step 13.3").
  - Core: `ExportEncoding` (record: `ExportQuality` Maximum / High / Standard / Compact → CRF 14 / 18 / 23 / 28,
    `ExportSpeedPreset` fast / medium / slow, `AudioBitrateKbps` 128 / 160 / 192 / 256 / 320; `Default` = High / medium /
    192 = the `ExportFormat` constants; `Crf`, `PresetName`, `Validate`); `ProjectSettingsRules` (`CanvasError`: even,
    64–4096 per side, area ≤ 9 437 184; `SelectableFrameRates`, `IsSelectableFrameRate`); `ProjectSettings.Export`.
  - Project: `ProjectSettingsDto.Export` (`ExportEncodingDto`, strings for the names, omitted when null);
    `ProjectSerializer` writes it only when not the default and reads it strictly (`ReadExportEncoding`: absent / null →
    default; a missing field, a name that is not exactly an enum name, a bitrate not offered → damaged). `formatVersion`
    stays 3; load rules for the canvas and the rate unchanged.
  - Not done here, by the step's limits: no UI, no canvas / rate command, `FrameRateRegrid` unchanged, the encoder
    still reads `ExportFormat` (13.7), no export / preflight change. FR-1's regression test needs the production fix of
    the dissolve-handle check (`ValidateTransitions` / `IsTouched`), so both go to 13.5; the preflight's canvas limits go
    to 13.4. CS-1 not implemented: a canvas change will touch no clip property until 13.4 decides; no
    `IProjectSettingsService` or other new interface.
  - Tests: `Core.Tests/ProjectSettingsRulesTests` (46: canvas sizes valid / odd / out of range / above the area limit,
    the eight rates, the export levels / presets / bitrates, defaults = `ExportFormat`, validation),
    `Project.Tests/ExportEncodingPersistenceTests` (round trip of every non-default value, JSON shape and names, default
    not written, absent / null / explicit default → default and saved unchanged, 19 invalid values + 3 non-objects →
    damaged, recovery round trip / default / invalid, output path and `lastExportSettings` never written, an old
    `lastExportSettings` never read as export settings, canvas and rates outside the user limits still open; 49).
    Existing tests unchanged.
  - Verification: `dotnet build AiVideoEditor.sln --no-incremental -warnaserror` 0 / 0; the step's tests (Core 46,
    Project 139 incl. the serializer, recovery and export-settings classes) green; the full `dotnet test` once: 2419
    passed, 2 skipped (only the two 4K scenes), 0 failed — Core 494 (+46), Timeline 425, Project 420 (+49), UI 541,
    Export 99, Rendering 58, Video 294, ExportEndToEnd 88 + 2; `git diff --check` clean.
  - Committed as `4514f09`; accepted by the product owner (2026-10-06).
- Step 13.4 done (2026-10-06) — canvas change (the analysis of the canvas semantics first, no code; the product owner
  chose CS-1 B and confirmed B-1…B-4, P-1 and M-2 — D028 "Refined at the start of Step 13.4").
  - Analysis: positions are canvas pixels from the centre, a picture's `Scale` is relative to its contain-fit, text is
    absolute (`FontSize` px, `Scale` multiplier); keeping every value (A) puts corner elements off the canvas on an
    aspect change and breaks the composition even at the same aspect ratio (1080p → 4K); B (× `min(W'/W, H'/H)`) keeps
    it exactly at the same aspect ratio and contains the old frame in the new canvas otherwise.
  - Timeline: `ITimelineEditService.SetCanvasSize` / `TimelineEditService.SetCanvasSize` (rules first; same size =
    no change; positions of every picture / text clip and font sizes × s, locked and hidden tracks too; refused whole
    with the clip, the track and the reason when a scaled value leaves the limits; one `CompositeCommand` "Set Frame
    Size" = `SetCanvasSizeCommand` + `SetClipPropertiesCommand`s in one `NotifyingCommand`); `TimelineClipboard.Canvas`
    and the paste refusal after a canvas change. Core: `ExportPreflight` checks `ProjectSettingsRules.CanvasError`.
    Design-time / test stubs of `ITimelineEditService` got the new member.
  - Not in 13.4: no UI (the `EditingLock` comes with the dialog's command at 13.6, as for every edit — the service does
    not know the lock), no frame-rate change, no export settings / encoder change.
  - Tests: `Timeline.Tests/CanvasEditTests` (28: one step scaling only positions and font sizes, Undo / Redo exact,
    dirty / save point, one `TimelineChanged`, no media event; seven transitions incl. the five of the analysis, centre
    and corners; the round trip 16:9 → 9:16 → 16:9 = × 0.31640625 and Undo restoring it; same size; six refused sizes;
    the largest canvas; three out-of-limits cases atomic with the clip and track named; locked / hidden tracks; no
    clips; a hand-written odd canvas changed to a valid one; clipboard refused and copied again; Undo making the old
    clipboard valid; snapshot canvas, `DiffersOnlyInPresentation` both ways, text transform, picture fit / centre;
    save → reopen); `Core.Tests/ExportPreflightTests` (+12: seven refused canvases with their reason, five accepted
    incl. 4096 × 2304); `UI.Tests/PreviewLayersTests` (+1: the paused Preview gets the new canvas, the pipeline, the
    seek generation and the decoder requests unchanged, also after Undo); `ExportEndToEnd.Tests/
    ExportCanvasChangeEndToEndTests` (+2: 320 × 180 changed by the real service to 180 × 320 and 240 × 240 — the MP4 at
    the new size, the green box at its scaled position, the red solid contained, the portrait letterbox black, the
    export canvas = the Preview byte for byte on frames 0 and 9). Existing tests unchanged.
  - Mutations (each reverted): no font scaling → 14 failures; no clipboard canvas check → 1; the factor always from the
    width → 3; a clip changed before the refusal → 3; the preflight back to the even check → 7; the canvas made a decoding
    change in `DiffersOnlyInPresentation` → 1 (the Preview test).
  - Verification: `dotnet build AiVideoEditor.sln --no-incremental -warnaserror` 0 / 0; the full `dotnet test` once: 2462
    passed, 2 skipped (only the two 4K scenes), 0 failed — Core 506 (+12), Timeline 453 (+28), Project 420, UI 542 (+1),
    Export 99, Rendering 58, Video 294, ExportEndToEnd 90 (+2) + 2; `git diff --check` clean.
  - Committed as `ec51247`; accepted by the product owner (2026-10-06; recorded at Step 14.2 — 13.5 started only after
    it, by the step rule).
- Step 13.5 done (2026-10-06) — frame-rate change and FR-1 (D028 "Refined in Step 13.5").
  - Timeline: `ITimelineEditService.SetFrameRate` / `TimelineEditService.SetFrameRate` (only the offered rates; the
    current rate locks an unlocked project in one step, of a locked one no change; otherwise `EditPlan.SetFrameRate(rate,
    locked: true)` + `FrameRateRegrid.Plan` + `Validate` as one "Set Frame Rate" step, refused whole on any failure; the
    playhead snapped to the grid in the command's notification on Execute / Undo / Redo). `EditPlan.IsTouched`: every
    dissolve is touched when the rate changes (FR-1), for the user's change and the first video's lock alike.
    `FrameRateRegrid`'s summary corrected (speed clips are re-gridded, not refused; user changes; every track). Stubs of
    `ITimelineEditService` got the new member. No UI (13.6), no export change (13.7), `project.json` unchanged.
  - Tests: `Timeline.Tests/FrameRateEditTests` (20: 25 → 29.97 re-grid with exact edges, fades / dissolve kept in time,
    markers kept, playhead to its nearest frame, one step, dirty / save point, one `TimelineChanged`, Undo / Redo exact
    incl. the playhead; locked / hidden tracks re-gridded; a 2× clip keeps source range and speed; two markers on one
    frame after 60 → 24; FR-4 lock-only step and the first video then keeping the rate; locked same rate = no change;
    five rates not offered and an invalid one refused; an impossible re-grid refused; a 2-frame dissolve at 60 → 24
    refused; FR-1: 30 → 60 with a one-frame handle refused although no clip moves, the same through the first video's
    lock refused, enough source → kept; clipboard refused after a rate change and valid after Undo; snapshot rate;
    save → reopen) and `ExportEndToEnd.Tests/ExportFrameRateChangeEndToEndTests` (+1: 25 → 30 by the real service — 24
    frames at 30 fps, the cut at frame 12, export canvas = Preview byte for byte on frames 0, 11, 12, 23).
  - Mutations (each reverted, all caught): FR-1 reverted → 2 failures (both FR-1 regressions); playhead not snapped → 1;
    the new rate not locked → 2; the same unlocked rate a no-change → 1; any valid rate accepted → 5; locked tracks
    skipped by the re-grid → 1; no validation after the re-grid → 2.
  - Verification: `dotnet build AiVideoEditor.sln --no-incremental -warnaserror` 0 / 0; the full `dotnet test` once: 2483
    passed, 2 skipped (only the two 4K scenes), 0 failed — Core 506, Timeline 473 (+20), Project 420, UI 542, Export 99,
    Rendering 58, Video 294, ExportEndToEnd 91 (+1) + 2; `git diff --check` clean.
  - Committed as `010a1b8`; accepted by the product owner (2026-10-06).
- Step 13.6 done (2026-10-06) — Project Settings dialog (the UI audit first, no code; the product owner decided:
  `SetProjectSettings` as one atomic step, New unchanged, errors inside the dialog — D028 "Refined at the start of Step
  13.6").
  - Timeline / Core: `ITimelineEditService.SetProjectSettings`; `TimelineEditService` split into `PlanFrameRate` /
    `PlanCanvas` (planning without touching the model) used by `SetFrameRate`, `SetCanvasSize` and `SetProjectSettings`;
    canvas property commands carry only the picture / text groups; `ProjectSettingsRules.ContainFactor`.
  - UI: `ProjectSettingsViewModel` (draft, presets, Swap, rates incl. "(provisional)" / "(current)", live rule message,
    scale and rate notices, Apply / Cancel, the lock re-check), `ProjectSettingsWorkflow`, `IProjectSettingsDialog` /
    `AvaloniaProjectSettingsDialog`, `Views/ProjectSettingsView.axaml`, toolbar "Project Settings…" with the settings
    tooltip, `Common/RateFormat` (the timeline's rate label uses it); DI registrations; stubs of `ITimelineEditService`.
  - Tests: `Timeline.Tests/ProjectSettingsEditTests` (11: canvas + rate one step with one notification, Undo / Redo exact
    incl. a fade cut by the re-grid and a position scaled by the canvas; only canvas / only rate delegated; nothing → no
    change; provisional + canvas locks in the same step; a refused re-grid or a refused scaled value or an invalid part
    changes nothing), `UI.Tests/ProjectSettingsUiTests` (11: the workflow through the real shell — one step, Undo / Redo
    followed by the Preview canvas, the timeline's rate label, the Inspector and the tooltip; only canvas / only rate;
    draft + Cancel; Apply without a change; live rules; a service refusal in the open dialog then corrected; the lock;
    provisional and "current" rates; presets / Swap; New) and `UI.Tests/ProjectSettingsViewBindingTests` (2: the toolbar
    button's place, tooltip and lock; the dialog's bindings). Existing tests unchanged.
  - Mutations (each reverted, all caught): canvas commands with every group (fade written back) → 1; the rate executed
    before the canvas check → 1; both parts as two public calls → 3; Apply ignoring the lock → 1; Cancel applying → 2; a
    kept rate sent as chosen → 2; the draft written to the project while editing → 5.
  - Real app (results log of `docs/PHASE13_MANUAL_TEST_PLAN.md`): the first attempt ran a UI build left over from the last
    mutation check (a preset dirtied the project) — rebuilt, everything run again. Found and fixed: the size fields cut
    off four-digit values at 1024 px (Swap moved next to the presets). Passed at 1024 / 1440 px: 13–17 and the
    regression 4–12 and 8a (12a not run separately).
  - Verification: `dotnet build AiVideoEditor.sln --no-incremental -warnaserror` 0 / 0; the full `dotnet test` once: 2507
    passed, 2 skipped (only the two 4K scenes), 0 failed — Core 506, Timeline 484 (+11), Project 420, UI 555 (+13),
    Export 99, Rendering 58, Video 294, ExportEndToEnd 91 + 2; `git diff --check` clean.
  - Committed as `66a0871`; accepted by the product owner (2026-10-06).
- Step 13.7 done (2026-10-06) — export settings core (the export pipeline audit first, no code; accepted by the product
  owner — D028 "Refined in Step 13.7").
  - Core: `ExportJob(snapshot, outputPath, ExportEncoding? encoding = null)` with `Encoding` (null → default, validated);
    `ExportPreflight` passes `project.Settings.Export`; `IExportEncoder.StartAsync(output, encoding, destination, ct)`;
    `ExportFormat.VideoCrf / VideoPreset / AudioBitrateBps` removed. Export: `ExportService` passes `job.Encoding` (and
    logs it). Video: `FfmpegExportEncoder` builds `-crf`, `-preset`, `-b:a` from the encoding (invariant culture), every
    other token unchanged, the settings validated before ffmpeg starts. Test doubles: `FakeEncoder` and
    `RecordingEncoder` record the settings they get; the encoder harness and the failure tests pass the default.
  - Golden first: the full Phase 12 audio / video command lines were written as literals and checked against the Phase 12
    code (a temporary test, `66a0871` encoder) before the code changed; the same strings now pin the default.
  - Tests: `Video.Tests/FfmpegExportEncoderTests` (golden default; each level / preset / bitrate changes only its token;
    culture-independent numbers; settings not offered refused before ffmpeg; real encodes at every level and preset —
    valid MP4, frames, duration, audio length, `crf=` / `subme=` in the x264 options string; every AAC bitrate valid, 128–
    256 kbps within 10 %), `Core.Tests/ExportOutputTests` (the fixed format only; job default / explicit / refused),
    `Core.Tests/ExportPreflightTests` (the job takes the project's settings; changing them after the preflight leaves the
    job's), `Export.Tests/ExportServiceTests` (the encoder gets the job's settings), `ExportEndToEnd.Tests/
    ExportSettingsEndToEndTests` (default through the chain; Compact / fast / 128 reaching the encoder with the canvases
    = the Preview byte for byte; settings changed after the preflight not reaching a real export). Existing export /
    parity tests unchanged.
  - Observation (not changed, for 13.8 / 13.9): ffmpeg's native AAC gives ≈ 243 kbps for a 320 kbps request on stereo
    noise (FFmpeg 9.0.1), less than for 256 kbps (≈ 259 kbps).
  - Mutations (each reverted, all caught): the preflight ignoring the project's settings → 2; the service sending the
    default → 1; `-b:a` as "192k" → 15 (of the 15 argument tests); CRF / preset / bitrate from the default instead of the
    job → 3 / 2 / 4; `-crf` before `-preset` → 15; a culture-formatted number → 15; the job not validating → 3. (A first
    run of the encoder mutations had a filter that left out the level tests; rerun with the right filter.)
  - Verification: `dotnet build AiVideoEditor.sln --no-incremental -warnaserror` 0 / 0; the full `dotnet test` once: 2540
    passed, 2 skipped (only the two 4K scenes), 0 failed — Core 513 (+7), Timeline 484, Project 420, UI 555, Export 100
    (+1), Rendering 58, Video 316 (+22), ExportEndToEnd 94 (+3) + 2; `git diff --check` clean.
  - Committed as `adf85e4`; accepted by the product owner (2026-10-06), with the AAC decision: 320 kbps stays; the
    request and a valid track are the contract, not the bitrate reached.
- Step 13.8 done (2026-10-06) — L1-c measured and decided (D028 "Refined in Step 13.8"), in one pass as the product
  owner asked. Baseline: `adf85e4`, clean tree.
  - Measurement (M): `ExportEndToEnd.Tests/CodecLegMetrics` (the Step 8.6 method: total = MP4 vs canvas, floor = a
    lossless `-qp 0` reference of the same canvases through the same conversion vs canvas, quant = MP4 vs reference; mean,
    p99, p99.9, max, PSNR, worst frame) in `ExportCodecLegTests` — 11 scenes × 6 settings (the four levels at medium, fast
    / slow at High), each line in the test output with the file size and the export time. Two runs gave identical numbers.
    Lowest per-frame quant PSNR: Maximum 41.3, High 37.5, Standard 33.3, Compact 29.9, fast 37.6, slow 37.8 dB; levels
    ≥ 3.4 dB apart on every scene; the total is the floor's (24.3 dB worst, mixed layers, at every level); sizes vs High
    ≈ 1.3 / 0.7 / 0.45; export time flat (slow +10–20 %).
  - Criteria (pass / fail, `ExportCodecLegTests`): quant per-frame PSNR ≥ 39.0 / 35.0 / 31.0 / 27.5 dB by level (presets
    meet their level's); each level ≥ 2.0 dB above the next on every scene with detail; flat colour max |Δ| ≤ 2 through the
    leg at every setting. Sound: `ExportParityEncodedTests.Sound_through_the_codec_at_every_offered_bitrate` — the D023
    sound checks (length, lag / onsets within 10 ms, SNR ≥ 20 dB) at all five bitrates on three scenes (SNR 24.5–38.4 dB).
    Nothing depends on the AAC bitrate reached.
  - Kept: the canvas-level parity, Steps 8.3–8.5 criteria, the composition bound "mean |Δ| ≤ 3" (the High total sanity
    bound on its nine scenes), the 13.7 golden command lines; no existing test file changed except an added theory in
    `ExportParityEncodedTests`.
  - Mutations (each reverted): High → CRF 23 → 10 of 11 L1-c tests fail; Standard → 18 → 10; Maximum → 18 → 10; Compact →
    23 → 10; Compact → 35 → 2; the encoder without `-crf` → 10; BT.601 matrix → 11; full range tagged limited → 11; one
    damaged frame in the encoder → 9; AAC bitrate × 0.1 → 5 of 5 sound tests. Not caught by L1-c by design: the fast preset
    as `ultrafast` — caught by the 13.7 tests (Video.Tests 2, Core.Tests 1).
  - Verification: `dotnet build AiVideoEditor.sln --no-incremental -warnaserror` 0 / 0; the full `dotnet test` once: 2556
    passed, 2 skipped (only the two 4K scenes), 0 failed — Core 513, Timeline 484, Project 420, UI 555, Export 100,
    Rendering 58, Video 316, ExportEndToEnd 110 (+16) + 2; `git diff --check` clean.
  - Committed as `3d08c1b`; accepted by the product owner (2026-10-06); the AAC 320 kbps decision is final.
- Step 13.9 done (2026-10-06) — export settings UI (D028 "Refined in Step 13.9").
  - Timeline / Core: `SetProjectSettings(width, height, FrameRate? rate, ExportEncoding? export = null)` (a null rate keeps
    the current one; every part checked first; one part → its own method; several → one "Change Project Settings" step);
    `SetExportSettings` + `SetExportEncodingCommand` (one step, dirty, no step for the same settings, refused when not
    offered, no timeline notification). Stubs of `ITimelineEditService` updated.
  - UI: `ProjectSettingsViewModel` — `ExportChoice<T>` options (label + secondary detail), the current values selected,
    `DraftExport`; Apply = one `SetProjectSettings` call with the draft (the old "kept rate → `SetCanvasSize`" branch is now
    the service's); `ProjectSettingsView` — an EXPORT section (Quality, Encoding speed, Audio bitrate). No export / encoder
    / L1-c code changed.
  - Tests: `Timeline.Tests/ExportSettingsEditTests` (11: one step / dirty / undo / redo, no change, not offered refused —
    also inside `SetProjectSettings`, export alone delegated, kept rate + same values = no change, canvas + rate + export
    one step with one Undo, canvas + kept provisional rate + export, a refused canvas part keeps the export settings,
    saved and taken by the next job), `UI.Tests/ProjectSettingsUiTests` (+16: current values and every offered label,
    Default for a project without `settings.export`, every value applied and shown again, draft + Cancel with no step per
    combo box, the three in one step, with size and rate in one step, a refused size leaves them unapplied, the lock, the
    next export job), `ProjectSettingsViewBindingTests` (the three combo boxes bound to the draft).
  - Mutations (each reverted, all caught): Apply without the export draft → 12; a combo box writing to the project → 6;
    the dialog opening on the default → 4; Apply ignoring the lock → 2; the export applied before the other parts are
    checked → 2; the export part left out of the combined step → 1; the same settings making a step → 1; a kept rate
    locked anyway → 2.
  - Real app (1024 px, 125 %): the EXPORT section fits; draft → title clean; Apply → `*` and the status message; one Undo
    back to High / Medium / 192; Redo; reopening shows the applied values; Save wrote `settings.export` Compact / Slow /
    320.
  - Verification: `dotnet build AiVideoEditor.sln --no-incremental -warnaserror` 0 / 0; the full `dotnet test` once: 2585
    passed, 2 skipped (only the two 4K scenes), 0 failed — Core 513, Timeline 495 (+11), Project 420, UI 573 (+18), Export
    100, Rendering 58, Video 316, ExportEndToEnd 110 + 2; `git diff --check` clean.
  - Committed as `5c01aed`; accepted by the product owner (2026-10-06).
- Step 13.10 done (2026-10-06) — final verification & closeout at `5c01aed` (D028 "Closeout").
  - Git: `feat/phase-13-project-export-settings`, clean; the eight Phase 13 commits `226c7f2` … `5c01aed` on `c0cb600`
    (= `origin/main`).
  - Automated QG: build `--no-incremental -warnaserror` 0 / 0; the full suite 2585 passed, 2 skipped (only the two 4K scenes), 0 failed; three `--blame-hang` runs 2585 / 0 / 2 each, no hang, no
dump; the full suite with `AIVE_HEAVY_TESTS=1` 2587 passed, 0 skipped, 0 failed — every assembly (Core 513,
    Timeline 495, Project 420, UI 573, Export 100, Rendering 58, Video 316, ExportEndToEnd 110 + 2 / 112 heavy); results
    of the blame runs in the session's scratch folder. No failure, nothing fixed, no criterion changed.
  - Real app (Debug, isolated profile): R1 with a project saved by the Phase 12 build (`git archive c0cb600`, built apart):
    default export settings, a plain Save byte-identical, only `settings.export` added after a change, reopened with it,
    the Phase 12 app opening the new file; R2: Compact / Slow / 320 — draft, Apply (dirty), Undo / Redo, a real export with
    `crf=28.0`, `subme=8`, `-b:a 320000` and a valid AAC track (Project Settings… off during it); R3 at 1080 × 1080 / 30 fps
    — tracks, marker, copy / duplicate, ripple, recent, relink (offline on activation, Relink…, Undo / Redo); saved with the
    dissolve, fades and marker. (Automation notes: a first relink attempt renamed a copy the project did not reference —
    the fixture copy points at the original media by absolute path; a Ripple Delete attempt hit the Media Browser row of the
    same name — both automation mistakes, redone correctly.)
  - Manual plan: see its "Step 13.10 closeout" log — final-state runs and the scenarios carried from 13.6 / 13.9.
  - Documentation: D028 (closeout, status), DEVELOPMENT_PLAN (Phase 13 checked — complete locally, 13.9 / 13.10),
    ROADMAP (Current / Previous / Future), README, ARCHITECTURE (verification note), this file, the manual plan.

### Phase 12 — Editing essentials (complete; PR #12 merged as `c0cb600`, CI green)

Steps (D027; each accepted by the product owner before the next, never started automatically): 12.1 audit · 12.2 sync
after the merge & scope formalization · 12.3 tracks · 12.4 media removal · 12.5 ripple delete / close gap · 12.6 copy /
paste / duplicate · 12.7 markers · 12.8 New during an import · 12.9 closeout. Working rules from the product owner (kept
from Phase 11): no build or test run without a separate command; no push, pull request or merge without direct
permission; no next step without the product owner's go.

- Step 12.1 done and accepted (2026-10-05) — audit, no change (no `git fetch`).
  - Git: the local `origin/main` = `47ed2fa` "Merge pull request #11 …", its tree identical to `f30885d` (Phase 11
    accepted); the local `main` was at `2e758f1`, 12 commits behind, none ahead; working tree clean. CI of PR #11 green
    (the product owner; not checked from here).
  - Build and tests (with `--artifacts-path` in the session's scratch folder, the product owner's audit request):
    `dotnet build AiVideoEditor.sln --no-incremental -warnaserror` 0 errors / 0 warnings; `dotnet test` (once) 2213
    passed, 2 skipped (the 4K heavy scenes), 0 failed — Core 448, Timeline 361, Project 371, UI 496, Export 99,
    Rendering 58, Video 294, ExportEndToEnd 86 + 2.
  - Code: no TODO / FIXME / HACK in `src/` or `tests/`; `src/Effects` is an empty placeholder (`Clip.Effects` only
    persisted); `Sequence.Markers` is persisted in v3 (`MarkerDto`) but never created or shown; no track removal or
    reordering, no media removal, no ripple, no clipboard (`ITimelineEditService`, `IProjectService`).
  - Documentation outdated by the merge: "CI pending — the branch is not published" (ROADMAP, README,
    DEVELOPMENT_PLAN, this file), this file's "Last known state" (2026-10-01) and "Completed" (no Phase 11), the
    ARCHITECTURE verification note (no 11.7–11.9).
  - Candidates reported: editing essentials (chosen), export settings, colour / HDR, AI features, distribution,
    technical debt.
- Product owner decisions (2026-10-05), recorded in D027: Phase 12 = 12.2–12.8 as above; ripple delete only (no ripple
  trim), clips right of the removed span on the same track move left, no overlap, fully undoable, dissolves kept valid
  by D025's rules with the exact rule fixed in D027 before the code; media removal with a confirmation for used
  assets, atomic and undoable, caches consistent, files on disk untouched; track delete (confirmation with clips) and
  reorder, undoable, the layer order the same in the Preview and the export; copy / paste / duplicate with all clip
  properties and fades, no dissolve, paste at the playhead with the distances kept, on the source tracks when
  possible, rejected rather than overlapping, hotkeys optional; markers: add, remove, show, next / previous, snapping
  optional, no new `formatVersion` unless needed; the import bound to its project, the solution recorded in D027; L1-c
  stays open; AI, export settings, HDR / colour, installer, timeline virtualization and an undoable import out.
- Step 12.2 done (2026-10-05) — sync after the merge and scope formalization, documentation only (no production code,
  no test changed, no build or test run). `git checkout main` + `git merge --ff-only origin/main` (`2e758f1` →
  `47ed2fa`, no fetch), branch `feat/phase-12-editing-essentials` created from it.
  - DECISIONS: D027 (context from the audit; §1 scope and constraints, §2 ripple delete with the dissolve rule, §3
    tracks, §4 media removal, §5 copy / paste / duplicate, §6 markers, §7 New during an import; the sub-decisions left
    to each step's start).
  - The dissolve rule for ripple (D027 §2) follows from D025 without a new choice: a dissolve of a removed clip is
    removed (D025 §5 "Delete"); every other dissolve has both clips moved by the same distance (they meet, so nothing
    removed lies between them) and keeps its length, zone and handles (D025 §5 "Move"); no dissolve is created where
    clips meet only because of the ripple. Two alternatives were considered and excluded because they contradict D025
    (an automatic dissolve across the removed clip; refusing the ripple of a clip with a dissolve).
  - The import fix (D027 §7): the workflow keeps the project it started in and adds nothing when another project is
    current after an await (the identity pattern of D026); a cancellation token and blocking New / Open were considered
    and not taken.
  - `docs/DEVELOPMENT_PLAN.md`: the Phase 11 line (PR #11 / `47ed2fa`, CI green), the Phase 12 line and the section
    "Phase 12 — Editing essentials: steps" (gates, constraints, steps 12.1–12.9 with PR / QG / Impl items).
  - ROADMAP (Current: Phase 12; Phase 11 merged; future phases), README (status), ARCHITECTURE (verification note),
    `docs/README.md`, this file (this section, the Phase 11 heading, "Last known state", "Completed", "Known issues").
  - `docs/PHASE12_MANUAL_TEST_PLAN.md` — skeleton: scenarios per step, status "planned".
  - Interpretation to confirm: "ripple delete of a clip / range" is read as the selected clips (one or several, on one
    or several tracks) plus close gap (an empty span of one track); a time range cutting through clips would need an
    in / out selection, which does not exist and is out of scope.
- Step 12.2 accepted by the product owner (2026-10-05), with the ripple interpretation, the dissolve rule (D027 §2) and
  the import fix (D027 §7) confirmed — recorded in D027 "Confirmed at the Step 12.2 acceptance". Committed as
  `8e2b109`.
- Step 12.3 done and accepted (2026-10-05) — tracks: delete and reorder (D027 §3; the product owner's rules at its
  start and the implementation in D027 "Refined at the start of Step 12.3"; the four open points of the report — at
  least one track of either kind, no move past a locked neighbour, equal orders numbered anew, the 84 px header — and
  the manual check of the header bindings / the E2E scene through `SetTrackOrderCommand` confirmed by the product
  owner).
  - Core: `ITimelineEditService.DeleteTrack`, `GetDeleteTrackBlockReason`, `MoveTrack(trackId, ±1)`.
  - Timeline: `RemoveTrackCommand` (the same track object back at its index on Undo), `SetTrackOrderCommand` /
    `TrackOrderChange` (absolute orders); `TimelineEditService` — refuses a locked track, the last track of the
    timeline, a move past a locked neighbour; no neighbour = no change; equal orders numbered anew.
  - UI: `TimelineTrackViewModel.HasTrackAbove` / `HasTrackBelow`; `TimelineViewModel` — `MoveTrackUp/Down` (video ▲ =
    +1, audio ▲ = −1), `DeleteTrack` (asks through `IDialogService` when the track has clips; skips the question when
    the service would refuse; ignores the answer when an export started meanwhile), the video rows listed by the
    snapshot's rule for equal orders; `TimelineView.axaml` — ▲ / ▼ / ✕ in the track header, the column 84 px. DI: the
    optional `IDialogService` of `TimelineViewModel` comes from the container.
  - Tests (new): `Timeline.Tests/TrackEditTests` (13: empty track deleted and back at its place; a track
    with clips, a fade and a dissolve deleted and restored exactly; locked not deleted; the last track kept; no audio
    track → audio refused, a new one accepted; unknown track; a move swaps only the orders and the snapshot composites by
    them, undo / redo; audio among audio only; no neighbour = no change; locked / past locked refused; equal orders
    numbered anew, undo; a dissolve stays with its moved track; delete + move survive save / reopen in v3);
    `UI.Tests/TimelineTrackUiTests` (10: arrows only towards the same kind; up / down for video and audio and the rows
    after Undo; a refused move's message; an empty track without a question; a track with clips after Delete Track only
    (Cancel, closed); a selected clip on the deleted track leaves the selection; no question for a refused deletion; the
    last track kept; an export started during the question; disabled during an export);
    `ExportEndToEnd.Tests/ExportTrackOrderEndToEndTests` (1: two solids, the order swapped — the export shows the other
    colour on top and the Preview draws the same bytes).
  - Not automated: the header buttons' bindings in the real view (the UI test project has no headless platform to
    realize item templates) — manual scenarios 1–7 (run in the real app at 12.9 at the latest).
  - Verification (on the product owner's command; built with `--artifacts-path` in the session's scratch folder): the
    first build failed (CS0535) — two other implementations of `ITimelineEditService` lacked the new members, the
    design-time stub `MainWindow.DesignTimeTimelineEditService` and the test stub
    `MediaOrientationRefreshTests.TimelineEditServiceStub`; both completed (design time: "Design time."; the stub:
    `No` / null), nothing else changed. Then `dotnet build AiVideoEditor.sln --no-incremental -warnaserror` 0 errors /
    0 warnings; `dotnet test` (whole solution, once) 2237 passed, 2 skipped (the 4K heavy scenes), 0 failed — Core 448,
    Timeline 374 (+13), Project 371, UI 506 (+10), Export 99, Rendering 58, Video 294, ExportEndToEnd 87 (+1) + 2; then
    three runs with `--blame-hang --blame-hang-timeout 5m`, each 2237 passed / 2 skipped / 0 failed, no hang, no dump.
    Parity suites unchanged. Not run: the heavy 4K scenes, CI (not pushed), the manual scenarios 1–7.
  - Committed as `5bcdcbb` (the product owner's permission, 2026-10-05; not pushed).
- Step 12.4 done and accepted (2026-10-05) — removing media from the project (D027 §4; the implementation and the
  points made precise in D027 "Refined in Step 12.4", all confirmed by the product owner — the analysis rule written
  into §4 before the checks, no code change for it). Started on the product owner's instruction right after the 12.3
  commit.
  - Audit before the code: assets are referenced by clips through `MediaBackedClip.MediaAssetId` only; the media list is
    `Project.MediaAssets` (import adds through `IProjectService.AddMediaAssets`, the only duplicate check, not undoable);
    `MediaCacheCoordinator` keeps results per asset id and generation (requests on `MediaAssetsChanged`, once per
    generation); `MediaAnalysisCoordinator` writes its result into the asset object it started for; confirmations go
    through `IDialogService` (the track deletion of 12.3, the relink workflow); a plain clip delete removes dissolves by
    `EditPlan.ReconcileTransitions`.
  - Core: `ITimelineEditService.CountClipsUsing`, `GetRemoveMediaBlockReason`, `RemoveMedia`.
  - Timeline: `RemoveMediaAssetCommand` (the same object back at its index on Undo, `NotifyMediaAssetsChanged` both
    ways); `TimelineEditService.RemoveMedia` — the clips of every track through an `EditPlan` with their dissolves, then
    the asset, one `CompositeCommand` (`NotifyingCommand` for `TimelineChanged` only when clips go); refused when the asset
    is not in the project or a clip of it is on a locked track.
  - UI: `MediaBrowserViewModel.RemoveCommand` (optional `ITimelineEditService`, `IDialogService`, `StatusService` from the
    container) — the service's block reason without a question, "Remove Media" / "Remove" / "Cancel" when clips use the
    asset, the answer ignored when an export or a relink started meanwhile, status messages; `MediaBrowserView.axaml` —
    ✕ on the selected row. The coordinators needed no change (their results are kept per asset id). The design-time
    stub and the `MediaOrientationRefreshTests` stub of `ITimelineEditService` completed.
  - Tests (new, 18): `Timeline.Tests/MediaRemovalTests` (9: an unused asset in one step, back at its place,
    no timeline change, clean after Undo; a used asset with three clips on two tracks, a dissolve and a fade, another
    asset's clip kept, the snapshot without it, Undo exact; metadata / analysis state / size back; offline asset; the
    file on disk untouched; a locked track blocks, its count still made; a locked track without its clips doesn't; an
    asset no longer in the project; save / reopen in v3 without it); `UI.Tests/MediaRemovalUiTests` (9: unused without a
    question, the selection and the Inspector cleared, Undo brings the row back; used only after Remove (Cancel, closed),
    the question's text, Undo; refused without a question; an export started during the question; selection needed and
    disabled during an export; no Remove without the edit service; the thumbnail shown again after Undo and made once;
    a thumbnail still being made ends and is there after Undo; an analysis still running completes into the removed
    asset, which comes back analysed).
  - Not automated: the ✕ button's bindings in the real view (no headless platform, as in 12.3) — manual scenarios 8–13.
  - Verification (on the product owner's command; `--artifacts-path` in the session's scratch folder): `dotnet build
    AiVideoEditor.sln --no-incremental -warnaserror` 0 errors / 0 warnings at the first attempt (both other
    implementations of `ITimelineEditService` were completed with the change); `dotnet test` (whole solution, once)
    2255 passed, 2 skipped (the 4K heavy scenes), 0 failed — Core 448, Timeline 383 (+9), Project 371, UI 515 (+9),
    Export 99, Rendering 58, Video 294, ExportEndToEnd 87 + 2; three runs with `--blame-hang --blame-hang-timeout 5m`,
    each 2255 passed / 2 skipped / 0 failed, no hang, no dump; `git diff --check` clean. The Preview ↔ Export parity
    suites unchanged and green. No fix needed. Not run: the heavy 4K scenes, CI (not pushed), the manual scenarios 8–13.
  - Committed as `097e555` (the product owner's permission, 2026-10-05; not pushed); D027 §4 and this plan's 12.4 text
    made to say what the implementation does for running work (before the checks).
- Step 12.5 done and accepted (2026-10-05) — ripple delete and close gap (D027 §2; the product owner's rules at its
  start and the implementation in D027 "Refined in Step 12.5", confirmed: Close Gap through the selected clip, a ripple
  refused when a moved dissolve's handles no longer fit, no hotkeys). Started on the product owner's instruction right
  after the 12.4 commit.
  - Core: `ITimelineEditService.RippleDeleteClips`, `CloseGap(trackId, at)`, `CloseGapBefore(clipId)`.
  - Timeline: `TimelineEditService` — the move's per-clip timing rule extracted into `PlanShift` (Move unchanged in
    behaviour, now its user); ripple: per track, the removed clips into the `EditPlan` and every other clip shifted
    left by the removed frames before it; close gap: the span containing the point, every later clip of the track
    shifted by its length; both through `Validate` (`ReconcileTransitions` removes a removed clip's dissolves, keeps
    the others with their two clips, validates zones / handles) and one `Commit`. No new command class: the plan's
    `RemoveClipCommand` / `UpdateClipsCommand` / transition commands in one `CompositeCommand`.
  - UI: `TimelineViewModel.RippleDeleteCommand` / `CloseGapCommand` (refreshed with the selection like Dissolve);
    `TimelineView.axaml` — "Ripple Delete" and "Close Gap" next to Delete. The design-time stub and the
    `MediaOrientationRefreshTests` stub completed.
  - Tests (new, 24): `Timeline.Tests/RippleEditTests` (17: one clip, undo / redo exact; gaps kept; several
    clips of one track; two tracks with the third, the playhead and a marker untouched; a removed clip's dissolve
    removed with the note, none created at the new cut; a dissolve after the removed clip moved with anchors, length
    and fades kept and drawn at the new cut by the snapshot; a dissolve before it untouched; a 2× clip keeps speed and
    source range; 29.97 fps stays on the grid; locked track refused; nothing selected / a missing clip; close gap
    between clips (a later gap kept, undo / redo), before the first clip, only an existing gap (in a clip, after the
    last, an empty track, an unknown track), locked refused, a dissolve moved with its clips and another track
    untouched, the gap right before a clip); `UI.Tests/TimelineRippleUiTests` (6: Ripple Delete needs a selection and
    is off during an export; two tracks closed, the selection cleared, one Undo; a refused one's message, the selection
    kept; Close Gap needs exactly one clip and is off during an export; it closes the gap before the clip, the
    selection kept; no gap → the service's message).
  - The QG "an export after a ripple matching its Preview" (the product owner asked for it before the checks):
    `ExportEndToEnd.Tests/ExportRippleEndToEndTests` (1) — red [0, 10), green [10, 20), blue [20, 30) on V1, the green
    one removed by the real `TimelineEditService.RippleDeleteClips` (through a minimal `IProjectService` stand-in over
    the scene's project, as in `Video.Tests`); the real export has 20 frames, red then blue without a gap, and the
    Preview from the export's snapshot draws the same bytes at frames 9 and 10 (D023's canvas rule; no new criterion).
    It ran (not skipped) and passed. The existing parity scenes unchanged.
  - Not automated: the two header buttons' bindings in the real view — manual scenarios 14–21.
  - Verification (on the product owner's command; `--artifacts-path` in the session's scratch folder): `dotnet build
    AiVideoEditor.sln --no-incremental -warnaserror` 0 errors / 0 warnings at the first attempt; `dotnet test` (whole
    solution, once) 2279 passed, 2 skipped (only the two 4K heavy scenes), 0 failed — Core 448, Timeline 400 (+17),
    Project 371, UI 521 (+6), Export 99, Rendering 58, Video 294, ExportEndToEnd 88 (+1) + 2; three runs with
    `--blame-hang --blame-hang-timeout 5m`, each 2279 passed / 2 skipped / 0 failed over all 8 test assemblies, no hang,
    no dump; `git diff --check` clean. The Preview ↔ Export parity suites unchanged and green. No fix needed. Not run:
    the heavy 4K scenes, CI (not pushed), the manual scenarios 14–21.
  - Committed as `a2f8c7c` (the product owner's permission, 2026-10-05; not pushed).
- Step 12.6 done and accepted (2026-10-05) — copy / paste / duplicate (D027 §5; the rules chosen and the edge cases in
  D027 "Refined in Step 12.6", all confirmed by the product owner: copy from a locked track, offline media pasted, media
  removed after the copy blocks the paste until its Undo, another frame rate needs a new copy, one problem rejects the
  whole paste / duplicate, the clipboard only for the current project, no system clipboard, nothing saved). Started on
  the product owner's instruction right after the 12.5 commit.
  - Audit before the code: clips refer to media only through `MediaBackedClip.MediaAssetId`; `TimelineEditService`
    already clones a clip with every property for Split (`CloneClip`: a new id, the same asset); new clips go into an
    `EditPlan` (`Insert`) and are validated (no overlap) and committed as one `IUndoableCommand`, as Add does; the
    selection lives in `TimelineViewModel` (`SelectAdded` selects new clips); `ShortcutRouter` is a key → command table
    with the text-input guard.
  - Core: `ITimelineEditService.CopyClips` (→ `TimelineClipboard` / `TimelineClipboardEntry`), `PasteClips`,
    `DuplicateClips`.
  - Timeline: `TimelineEditService` — `ShiftedState` (the move's timing rule, out of `PlanShift`), `CopyClips`
    (`CloneClip` per clip, its track, the rate), `PasteInto` (rate, track, lock and media checks, `CloneClip` + the
    shifted state, `Insert`, `Validate`, `Commit`) for Paste and Duplicate. No new command class.
  - UI: `TimelineViewModel.Clipboard` (emptied on another project), `CopyCommand` / `PasteCommand` /
    `DuplicateCommand` (status messages, the new clips selected); `TimelineView.axaml` — Paste and Duplicate in the
    header (Copy by Ctrl+C only, after the 1024 px check below); `ShortcutRouter` — Ctrl+C / Ctrl+V / Ctrl+D. The design-time stub and the `MediaOrientationRefreshTests`
    stub completed.
  - Tests (new, 25): `Timeline.Tests/ClipboardEditTests` (16: copy is no project change, nothing / a missing
    clip copies nothing; a video clip at 2× with transform, crop, volume, fades pasted with a new id, the same asset
    and source range; a text clip's text and style; clips of two tracks keep tracks and distances, one Undo; a copy is
    detached from later edits; no dissolve copied; an overlap rejects the whole paste; a locked target rejects, copying
    from it is allowed; a deleted track rejects; media removed after the copy rejects, its Undo lets the paste work;
    offline media pasted, in the snapshot; another frame rate rejects; the paste snapped to the grid and in the
    snapshot; pasted clips survive save / reopen in v3; duplicate after the selection on two tracks, one Undo;
    duplicate rejected for an overlap, a locked track, a missing clip, nothing); `UI.Tests/TimelineClipboardUiTests`
    (5: what each command needs, Copy allowed during an export; Paste at the playhead selecting the copies, a second
    one at the same place refused; Duplicate after the selection, selected, Undo; a refused Duplicate's message and the
    selection kept; another project empties the clipboard). Changed: `UI.Tests/ShortcutRoutingTests` (the table +3
    rows — also checked against a focused text box — and C / V / D without Ctrl, Ctrl+Shift+C not shortcuts).
  - Not automated: Ctrl+C / Ctrl+V / Ctrl+D and the copy / paste flows in the running app — manual scenarios 22–28.
  - Verification (on the product owner's command; `--artifacts-path` in the session's scratch folder): `dotnet build
    AiVideoEditor.sln --no-incremental -warnaserror` 0 errors / 0 warnings. The first full run had 1 failure —
    `ClipboardEditTests.Clips_of_several_tracks_keep_their_tracks_and_distances_from_the_earliest`, "Clip edges must lie
    on the project frame grid": the test helper gave clips the length `F(end − start)`, at 30 fps a tick off
    `F(end) − F(start)`, so a clip's end was off the grid and the validator rightly refused the paste onto its track.
    Fixed in the two 12.6 test helpers (`ClipboardEditTests`, `TimelineClipboardUiTests`: `F(end) − F(start)`), no
    production change (the same helper in the committed 12.3 / 12.5 tests left alone — a separate cleanup, product
    owner). Then: `dotnet test` 2304 passed, 2 skipped (only the two 4K heavy scenes), 0 failed — Core 448, Timeline
    416 (+16), Project 371, UI 530 (+9: 5 + 4 new `ShortcutRoutingTests` cases; the 3 new table rows checked by the
    existing facts), Export 99, Rendering 58, Video 294, ExportEndToEnd 88 + 2; three runs with `--blame-hang
    --blame-hang-timeout 5m`, each 2304 / 0 / 2 over all 8 test assemblies, no hang, no dump; `git diff --check` clean.
    The Preview ↔ Export parity suites unchanged and green; the pasted clips are asserted in the playback snapshot.
  - Real-app UI check (the product owner's permission; the Debug build from the scratch artifacts, an isolated profile
    — `USERPROFILE` / `LOCALAPPDATA` in the scratch folder —, the Phase 10 fade fixture project with V2 / V1 / A1 and
    media, 125 % display scaling): at 1440 × 900 everything fits with room to spare. At the minimum width (1024 px,
    reached by dragging the window border) the timeline header overflowed: Fit cut at the right edge and "+ Video
    Track" right against "25 FPS". As the product owner had decided for that case, only the Copy button was removed
    (Ctrl+C stays). Rebuilt (0 / 0) and checked again at 1024 px: the whole header fits — Fit complete with its margin,
    a gap after "25 FPS"; −, + and Fit work (the ruler went to 5 s, then 2 s steps, Fit showed 0:00–0:34); the 84 px
    track headers show ▲ ▼ ✕ whole; the Media Browser's ✕ on the selected row (260 px panel) is whole. Full suite again
    after the change: 2304 / 0 / 2. Not checked: the minimum height (640) — setting the window size from outside
    (SetWindowPos) left the window taller than requested (an interplay of Avalonia's size limits with the scripted
    resize on this multi-monitor, mixed-DPI desktop; dragging works), and dragging the bottom border to its minimum
    did not take; the header row does not depend on the height.
  - Committed as `518730c` (the product owner's permission, 2026-10-05; not pushed).
- Step 12.7 done and accepted (2026-10-05) — markers (D027 §6; the rules in D027 "Refined in Step 12.7", confirmed by
  the product owner: one marker per frame, remove only on the playhead's frame, markers keep their time when the rate
  changes, no edit moves them, no label / colour editing, drag, click or hotkeys, the buttons a compact block in the
  corner left of the ruler). Started on the product owner's instruction right after the 12.6 commit.
  - Audit before the code: `Sequence.Markers` (`Marker`: id, position, label, colour) is read and written by
    `project.json` v3 and used nowhere else; the snap targets are one list in `TimelineEditService.Snap`; the ruler is
    an ItemsControl on a Canvas laid out in `TimelineViewModel.Relayout` (also after every timeline change and zoom).
  - Core: `ITimelineEditService.AddMarker`, `RemoveMarkerAt`, `NextMarker`, `PreviousMarker`;
    `TimelineEditResult.MarkerId`; the markers added to the snap targets.
  - Timeline: `AddMarkerCommand` (sorted insert), `RemoveMarkerCommand` (index kept), through `NotifyingCommand` so the
    panel refreshes; `TimelineEditService` — one marker per frame of the current grid, the playhead's frame for remove,
    strictly after / before for the queries.
  - UI: `TimelineMarkerViewModel` (left, colour); `TimelineViewModel.Markers` (rebuilt in `Relayout`),
    `AddMarkerCommand` / `RemoveMarkerCommand` (disabled during an export) and `PreviousMarkerCommand` /
    `NextMarkerCommand` (through `SetPlayhead`, so the Preview seeks); `TimelineView.axaml` — the marker buttons in the
    corner left of the ruler, the markers on the ruler. The design-time stub and the `MediaOrientationRefreshTests`
    stub completed.
  - Tests (new, 15): `Timeline.Tests/MarkerEditTests` (9: added on the grid in one step with the default look,
    undo / redo the same marker, clean after Undo; sorted, one per frame; before zero → zero; removed and back in its
    place; nothing to remove refused; next / previous strictly after / before, none at the ends; markers are snap
    targets; markers change no clip and don't lengthen the timeline; saved and reopened in v3);
    `UI.Tests/TimelineMarkerUiTests` (6: drawn at the zoom, laid out again after a zoom, Undo; the same frame refused;
    remove at the playhead or the message; previous / next with seeks and the messages at the ends; add / remove off
    during an export, going to a marker not; a project's markers shown, another project has its own).
  - Not automated: the corner buttons and the drawing in the real view — manual scenarios 29–32.
  - Verification (on the product owner's command; `--artifacts-path` in the session's scratch folder): `dotnet build
    AiVideoEditor.sln --no-incremental -warnaserror` 0 / 0 at the first attempt; `dotnet test` 2319 passed, 2 skipped
    (only the two 4K heavy scenes), 0 failed — Core 448, Timeline 425 (+9), Project 371, UI 536 (+6), Export 99,
    Rendering 58, Video 294, ExportEndToEnd 88 + 2; three runs with `--blame-hang --blame-hang-timeout 5m`, each 2319 /
    0 / 2 over all 8 test assemblies, no hang, no dump; `git diff --check` clean.
  - Real-app UI check (the product owner's permission; the Debug build from the scratch artifacts, an isolated profile,
    the Phase 10 fade fixture project, 125 % display scaling; the window narrowed by dragging its border): the four
    buttons worked (two markers added and drawn, ▶ / ◀ to them with the end messages, ◆− removed one; zoom and Fit kept
    the markers at their time), but the block was wider than the 84 px column at 1440 and 1024 px alike — ▶ partly
    under the ruler, ◀ against the left edge. The product owner chose variant A: in the block's button style Padding
    3,0 → 1,0 and Spacing 2 → 1, nothing else. Then again: build 0 / 0, `dotnet test` 2319 / 0 / 2, three
    `--blame-hang` runs 2319 / 0 / 2 (no hang, no dump), `git diff --check` clean; in the real app at 1440 and 1024 px
    all four buttons whole, ▶ clear of the ruler, nothing over the ruler, TIMELINE or the track headers; all four
    clicked (◆+ added, ▶ / ◀ moved the playhead with the end messages, ◆− removed the marker on the playhead); zoom + and
    Fit moved neither the block nor a marker off its time. The test edits undone (title without `*`) before closing.
  - Committed as `5a7edae` (the product owner's permission, 2026-10-05; not pushed).
- Step 12.8 done and accepted (2026-10-05) — New during a running import (D027 §7, confirmed again by the product owner
  at the step; D027 "Refined in Step 12.8"). Started on the product owner's instruction right after the 12.7 commit.
  - Audit before the code: `MediaImportWorkflow.RunAsync` awaits the picker, then a dispatcher yield (`showStatus`,
    Step 9.8) and `IMediaImportService.ImportManyAsync` (synchronous in the app), then calls
    `IProjectService.AddMediaAssets` on whatever project is current and queues the analysis — a New / Open / Recover
    during one of the awaits got the picked files (the known issue since Step 9.3). The relink workflow and service
    already guard with the identity of the project they started in (D026).
  - UI: `MediaImportWorkflow` — the project taken before the picker, `ProjectChanged(project)` after each of the three
    awaits (status message `ProjectChangedMessage`, a log line, return before anything is added or analysed). No other
    file changed.
  - Tests (new, 5): `UI.Tests/ImportProjectChangeTests` (5: New while the files are checked — nothing in the
    new project nor the old, still clean, no analysis, the message; New while "Importing N files…" is shown; another
    project while the picker is open — the files not even checked; without a change as before — both added and
    analysed; the next import into the new project works). The existing `ImportStatusTests` (status order, cancelled
    picker, failing check) unchanged.
  - Verification (on the product owner's command; `--artifacts-path` in the session's scratch folder): `dotnet build
    AiVideoEditor.sln --no-incremental -warnaserror` 0 / 0 at the first attempt; `dotnet test` 2324 passed, 2 skipped
    (only the two 4K heavy scenes), 0 failed — Core 448, Timeline 425, Project 371, UI 541 (+5), Export 99, Rendering 58,
    Video 294, ExportEndToEnd 88 + 2; three runs with `--blame-hang --blame-hang-timeout 5m`, each 2324 / 0 / 2 over all
    8 test assemblies, no hang, no dump; `git diff --check` clean.
  - Real-app attempt at the race (manual scenarios 33–34; the Debug build, an isolated profile, a new empty project,
    the four fixture media files picked in the Windows file dialog by a script — click into the name box, paste,
    Enter — and New clicked right after the Enter, with 0 to 250 ms between them; 9 attempts): the race was never hit.
    In the running app the check of the picked files is synchronous on the UI thread, so a New can only come in during
    the one-frame yield between the picker closing and "Importing N files…"; the click was either lost while the dialog
    closed (0 and 40 ms) or came after the import — the files went into the project the import started in (title with
    `*`, "Added 4 media asset(s)") and New asked "Unsaved changes" (answered Don't Save, the next project empty). In no
    attempt did the files reach the new project; "Import stopped: …" never appeared (0 lines in the log). The plain
    import (scenario 34's baseline) worked: 4 files added and analysed. Open / Recover can't race at all from the UI —
    Open needs its folder picker first and Recover is offered at startup; their replacement is the same project-object
    change the tests cover with New. The guarded path itself is covered by the automated tests only.
  - Committed as `d467a84` (the product owner's permission, 2026-10-05; not pushed).
- Step 12.9 done (2026-10-05) — final verification & closeout (the product owner's decisions: the manual plan run by
  Claude, the step-time real-app checks counted, R1 from the Phase 11 state, R2 / R3, the full local QG, the test-helper
  cleanup left for later, no push / pull request / change of `main`).
  - Audit before the checks: 7 commits on the branch (12.2–12.8), clean tree, not published; the manual plan had 1–28,
    31, 32 and part of 29 run only as automated tests; ARCHITECTURE still said "Phase 12 changes nothing here yet".
  - Automated QG (`--artifacts-path` in the session's scratch folder): `dotnet build AiVideoEditor.sln --no-incremental
    -warnaserror` 0 errors / 0 warnings; `dotnet test` once: 2324 passed, 2 skipped (only the two 4K scenes), 0 failed —
    Core 448, Timeline 425, Project 371, UI 541, Export 99, Rendering 58, Video 294, ExportEndToEnd 88 + 2; three runs
    with `--blame-hang --blame-hang-timeout 5m`: each 2324 / 0 / 2 over all 8 test assemblies, no hang, no dump; the
    4K scenes once with `AIVE_HEAVY_TESTS=1` (`tests/ExportEndToEnd.Tests`): 90 passed, 0 skipped, 0 failed;
    `git diff --check` clean. No failure, nothing fixed.
  - Manual plan (`docs/PHASE12_MANUAL_TEST_PLAN.md`, results log "Step 12.9 formal run"): the Debug build, an isolated
    profile, small fixture projects copied from the Phase 10 fade fixture (V2 / V1 / A1, fades, a dissolve; variants
    with a locked V2, an offline image, an extra unused media), every action through the UI (UI Automation for the
    buttons and dialogs, real clicks for clips, rows and the Windows file dialogs), every result checked on the saved
    `project.json`, the window title, the status bar, the dialogs and screenshots. Passed: 1–4, 6–11, 13–25, 27–32, 34
    (30 scenarios; 29 / 30 / 34 partly from the Step 12.7 / 12.8 runs); partly: 5 (the order, the sound not listened)
    and 26 (overlap, locked track and removed media — the deleted-track case automated only); not reproducible by hand:
    12 (removing media during its analysis) and 33 (New during an import) — automated tests only.
  - R1: the Phase 11 state extracted with `git archive 47ed2fa` into the scratch folder and built there (no worktree,
    branch or commit); the Phase 11 app opened a copy of the fixture, added a text clip and saved; Phase 12 opened it
    (4 media, 0 missing, 13 clips), a plain Save wrote the same file, and after a marker the saved file was
    `formatVersion` 3 with clips, media, tracks and the dissolve identical to the Phase 11 file; the Phase 11 app opened
    that file again (13 clips).
  - R2 (`docs/EXPORT_MANUAL_TEST_PLAN.md`): 1 / 14 — two exports (34 s after a track move, 30 s after a ripple) H.264
    640 × 360 25 fps + AAC 48 kHz stereo, video = audio duration, decode clean, the 6.6 s frame red as the Preview after
    the move; 7 — Cancel in Audio (74 %): "Export cancelled.", no file, no leftovers; 10 — an offline image: "Export not
    possible" naming it, no picker, nothing written; 11 — "Replace file?": Cancel leaves the file byte-identical,
    Replace replaces it after the export; 12 — the picker closed: nothing; 13 — the main window disabled during the
    export (and every Phase 12 command off, navigation on), everything back afterwards, no Undo step from exporting.
    Not re-run: 2, 3, 5, 6, 8 (rendering — no export / render / playback / audio code changed in Phase 12; parity suites
    and 4K green); 9 optional.
  - R3: relink of an offline image through Relink… (linked, the OFFLINE row gone, undoable); `Recent ▾` (10 entries,
    newest first; opening one asks about unsaved changes and moves it to the top); a fade in the Preview (the fade-in
    start dark — brightness 18 against 125 in the clip); a dissolve selected on its zone (after a zoom in — see the
    observation below), removed, added with Dissolve ("Dissolve added: 25 frames."), both undone.
  - Observation (not a Phase 12 change, D025 Step 10.8): at the default zoom a 0.4 s dissolve zone is covered by the trim
    handles of its two clips, so a press there acts on a clip; the zone is selectable after zooming in.
  - Documentation: ARCHITECTURE (the Timeline section's Phase 12 paragraphs, the verification note), README, ROADMAP,
    this file, D027 (closeout), `docs/DEVELOPMENT_PLAN.md` (the Phase 12 checkbox — complete locally), the manual plan
    (statuses and the results log).

### Phase 11 — Media relink & recent projects (complete; PR #11 merged as `47ed2fa`, CI green)

Steps (D026; each accepted by the product owner before the next): 11.1 audit · 11.2 scope formalization · 11.3 media
availability re-check · 11.4 relink core · 11.5 batch search · 11.6 relink UI · 11.7 recent projects core · 11.8 recent
projects UI · 11.9 closeout. Working rule from the product owner for this phase: no build or test run without a separate
command; no push, merge, pull request or branch deletion without direct permission.

- Step 11.1 done and accepted (2026-10-01) — audit, no change (only `git fetch origin`).
  - Git: `origin/main` = `2e758f1` "Merge pull request #10 from Proskagit/feat/phase-10-transitions-effects"; `ee0527d`
    is in it and the trees of `ee0527d` and `2e758f1` are identical. The local `main` was at `409240b` (PR #8), 23
    commits behind and none ahead; working tree clean, no stash.
  - Persistence (D014): `MediaAsset.FilePath` absolute, `IsMissing` runtime only; `project.json` stores `FilePath` and
    `RelativePath` (none on another volume, `ProjectFileDto`); `ProjectSerializer.ResolveMediaPath` — absolute, else
    relative, else the absolute path kept and the asset missing; a project moved with its media opens without a relink;
    missing media keeps its saved references on Save.
  - Missing detection: `ProjectService.MarkMissingMedia` (`File.Exists`) on Open and Recover, before the project
    replaces the current one; nothing re-checks later. `IProjectService.DetectMissingMedia()` has no production caller
    (only the design-time stub in `MainWindow.axaml.cs`, a fake in `Video.Tests` and one `Project.Tests` test) and raises
    no event — its XML comment promises more than it does.
  - Offline handling: `MediaAnalysisCoordinator` never probes missing media (`QueueWhereNeeded`, `QueueAnalysis`);
    `MediaCacheCoordinator.CanMake` / `SourceFileCache` — cached thumbnails / waveforms only; `PlaybackSnapshotBuilder`
    placeholder "The media file is missing."; `MediaBrowserItemViewModel` "Media offline"; `ExportPreflight` error
    `MediaOffline` (also its own `File.Exists`); `TimelineEditService` refuses to add missing media; the Open / Recover
    status message counts the missing files (`ProjectFileWorkflow.MissingSuffix`).
  - Relevant mechanics: the playback snapshot rebuilds when an asset's `FilePath` or `IsMissing` changes
    (`AssetState`; `DiffersOnlyInPresentation` compares the assets); `MediaCacheCoordinator` handles an asset once per
    generation by id and a generation starts only on `ProjectChanged` (a relinked asset would keep its old thumbnail /
    waveform); the cache key (asset id, size, last-write time, rule) already tells a new file apart; the analysis
    coordinator skips `Completed` assets and holds `_inFlight` per asset; `TimelineValidator` rejects `SourceOut` beyond
    `Metadata.Duration` (a relink to a shorter file would block every later edit of the clip); `AddMediaAssets`
    deduplicates by path (a relink could create two assets with one path).
  - Open path and window: `ProjectFileWorkflow` (New / Open with the folder picker / Save / Save As / Close, the
    unsaved-changes prompt, `StartSessionAsync` — unsaved caches cleaned, recovery offer, autosave start) has a public
    non-interactive `OpenAsync(folder)`; the toolbar is a row of buttons, no menu bar and no context menus;
    `Program.Main` hands its arguments to Avalonia, and only the Debug-only `--open-project <folder>` of `DevStartup`
    reads them (a development option, not a product feature — the audit report said no argument was handled; corrected
    here).
  - Reusable: `AppPaths.ConfigFolder` (unused), `ProjectFileStore.WriteAtomicAsync`, `RecoveryStore` (an app-wide store
    with damaged-file handling and other-process awareness), `IFilePickerService.PickFilesAsync` (single file, filters),
    the import's extension rules (`MediaImportService`).
  - Already out of scope before: D014 ("Relink is out of scope"), the Phase 6 deferred list (relink, recent projects,
    re-checking missing media), D024 Steps 9.4 / 9.5 (media back online not re-checked), README "Not planned yet".
    Nothing of Phase 11 exists yet.
  - Documentation findings: ROADMAP / DEVELOPMENT_PLAN without the PR #10 merge; this file's "Current phase", the Step
    10.9 pull-request sentence, "Last known state" (2026-09-29) and "Completed" (no Phase 10) outdated; README "Not
    planned yet"; ARCHITECTURE "Verification note" without the Phase 10 closeout; `docs/README.md` without the manual
    test plans; `CLAUDE.md` "11 projects" (the solution has 19 projects: 11 under `src/`, 8 under `tests/`); the comments
    of `DetectMissingMedia` and `MediaAsset.IsMissing` ("on project load"), the unused `AppPaths.ConfigFolder` /
    `ProjectMediaFolder` (code — not changed at 11.2).
- Product owner decisions PO-1…PO-9 (2026-10-01), recorded in D026 and summarised in `docs/DEVELOPMENT_PLAN.md`: PO-1
  relink undoable, dirty, consistent undo of path + metadata + analysis state; PO-2 hard rejects (missing file, wrong
  type, too short for the used source range, path of another asset) and warnings with confirmation (resolution, frame
  rate, no audio, other characteristics, short dissolve handles), no adaptation of clips; PO-3 relink allowed without
  ffprobe (`Pending`); PO-4 batch search in the chosen folder only, no recursion, exact name, summary, confirmation;
  PO-5 re-check on window activation (throttled), no `FileSystemWatcher`, always before export / relink, both
  directions, never on the UI thread; PO-6 online media out of scope; PO-7 `Recent ▾` next to Open, 10 entries, no start
  screen / auto-open / menu bar / redesign; PO-8 added after successful Open, Save As, Recover with a folder, unavailable
  entries kept and removable; PO-9 a path of another asset rejected, no merge. Step order 11.3–11.9 confirmed (relink
  before recent projects). The documentation keeps its current split into documents (product owner).
- Step 11.2 done (2026-10-01) — scope formalization, documentation only (no production code, no test changed, no build
  or test run). `git checkout main` + `git merge --ff-only origin/main` (`409240b` → `2e758f1`), branch
  `feat/phase-11-relink-recent-projects` created from it.
  - DECISIONS: D026 (context from the audit, §1 scope and constraints, §2 re-check, §3 relink, §4 batch, §5 relink UI,
    §6 recent projects, consequences); D014's "once per Open … Relink is out of scope" and the D024 9.4 / 9.5 "not
    re-checked" notes marked superseded by D026 (not rewritten).
  - `docs/DEVELOPMENT_PLAN.md`: the Phase 10 line (closeout `ee0527d`, PR #10 / `2e758f1`), the Phase 11 line and the
    section "Phase 11 — Media relink & recent projects: steps" (the scope stated as based on PO-1…PO-9, gates,
    constraints, steps 11.1–11.9 with PR / QG / Impl items and the sub-decisions left to a step's start).
  - ROADMAP (Current: Phase 11; Phase 10 merged; future phases), README (status), ARCHITECTURE (the missing-media
    behaviour as it is now, the planned Phase 11 changes, the verification note), `docs/README.md` (every document in
    `docs/`), `CLAUDE.md` (project count), this file (this section, the Phase 10 heading, "Last known state",
    "Completed").
  - `docs/PHASE11_MANUAL_TEST_PLAN.md` — skeleton: scenarios per step, status "planned".
  - Left to the step that changes the code: the comments of `IProjectService.DetectMissingMedia` and
    `MediaAsset.IsMissing` (11.3); `AppPaths.ConfigFolder` gets its user at 11.7; `AppPaths.ProjectMediaFolder` stays
    unused (copying media into the project is out of scope).
  - Sub-decisions left to a step's start (D026): 11.3 the throttle interval; 11.4 the compared characteristics, a later
    incompatible analysis, a failed probe of an existing file; 11.5 the batch's undo granularity and duplicate names;
    11.6 the placement of Relink; 11.8 a "Clear list" item.
- Step 11.2 accepted by the product owner (2026-10-01) and committed as `ba6762e` (the Step 10.9 pull-request sentence
  marked as a historical record).
- Step 11.3 done (2026-10-01) — media availability re-check (D026 §2; choices recorded as D026 "Refined in Step 11.3").
  - Core: `IProjectService.RecheckMediaAsync(ct)` and `MediaAvailabilityChanged` (`MediaAvailabilityChangedEventArgs`:
    `Returned`, `Gone`); `DetectMissingMedia` (no production caller, no event) removed — the design-time stub, the
    `Video.Tests` fake and one `Project.Tests` call follow. `MediaAsset.IsMissing`'s comment says what it is now.
  - Project: `ProjectService` — an injectable file check (`Func<string, bool>`, `File.Exists` in the app; also used by
    Open / Recover), `RecheckMediaAsync`: project and paths captured on the caller's thread, `File.Exists` in one
    `Task.Run`, applied on the caller's context only to the same project and to assets with the same path, an error =
    missing; a loop under a lock folds requests during a running check into one more check; the event, then
    `MediaAssetsChanged`; no dirty flag, no history, no `SaveStateChanged`.
  - UI: `MediaAvailabilityMonitor` (new, singleton) — `OnWindowActivated` from `MainWindow.Activated` through
    `MainWindowViewModel.OnWindowActivated`; interval 3 s from the last check's start, one trailing check for activations
    inside it; `Stop()` from `MainWindowViewModel.PrepareToCloseAsync`; status-bar messages for the changes.
    `ExportWorkflow` awaits `RecheckMediaAsync` before its preflight. `MediaAnalysisCoordinator` — returned `Pending` /
    `Failed` assets analysed, the display-size refresh as after Open; an analysis / refresh whose asset is missing or has
    another path when the probe ends writes nothing (missing: the status and error from before the queueing restored).
    `MediaCacheCoordinator` — `Restart(ids)` on `MediaAvailabilityChanged.Returned` (forget as handled, request again);
    each handling has an identity checked before publishing, so work from before a restart publishes nothing; the
    result shown while offline stays until the new one is ready. Preview / Media Browser / export preflight: no change
    needed (snapshot `AssetState.IsMissing`, rows rebuilt on `MediaAssetsChanged`, `IsMissing` + `File.Exists`).
  - Interval choice: 3 s — activation is the moment a user returns from Explorer; the trailing check makes a file
    restored within 3 s of the last check visible without another switch; on a slow share a check may take seconds, so
    a check per activation would pile up (they are folded anyway); no timer while the window stays active (PO-5: no
    watcher, activation only).
  - Tests (new): `Project.Tests/MediaRecheckTests` (12: gone, returned, nothing changed, never dirty / no history / file
    unchanged, off the caller's thread and not blocking it, replaced project dropped, path changed meanwhile left alone,
    requests folded into one more check, consecutive checks, an error = missing, Open uses the same check, no media);
    `UI.Tests/MediaAvailabilityTests` (13: analysis of returned `Pending` / `Failed`, saved metadata not probed again,
    display-size refresh, analysis dropped when the file went meanwhile and run again on return, dropped for another
    path; offline thumbnail made on return, cached thumbnail kept until replaced, work from before a restart
    publishes nothing, nothing made again for files that stayed; offline waveform made on return; the Preview shows
    the placeholder and the frame again; the Media Browser row); `UI.Tests/MediaAvailabilityMonitorTests` (6: first
    activation checks, one trailing check for activations inside the interval — it sees a change made meanwhile, after
    the interval at once, nothing after Stop, status messages, no message without a change). Changed:
    `ExportWorkflowTests` (+2: a file gone since the last check blocks with "offline" and is marked; a file back is
    online for the preflight), `OpenMissingMediaTests` (`DetectMissingMedia` → `RecheckMediaAsync`, assertion unchanged).
  - Mutations (each reverted): no handling identity check → 1 failure; no cache restart → 5; analysis ignoring a changed
    asset → 2; no analysis on return → 4; no replaced-project drop → 1; no path check in the re-check → 1; export without
    the re-check → 2; no trailing check → 1; no request flag (no fold) → 7.
  - Build: the running `AiVideoEditor.exe` (PID 38056 — not started in this step, left running) locks
    `src/App/bin/Debug`, so builds and tests ran with `--artifacts-path` in the session's scratch folder (same sources,
    same configuration). Verification: `dotnet build AiVideoEditor.sln --no-incremental -warnaserror` 0 errors / 0
    warnings; `dotnet test` (whole solution, once) 2021 passed, 2 skipped (the 4K heavy scenes), 0 failed — Core 448,
    Timeline 314, Project 331 (+12), UI 394 (+21), Export 99, Rendering 58, Video 291, ExportEndToEnd 86 + 2; parity
    suites unchanged. Not run in this step: `--blame-hang` repeats, the 4K scenes, CI (the branch is not pushed), the
    manual scenarios in the real app.
  - Manual plan: scenarios 1–6 filled in (automated coverage named), status "manual pending".
- Step 11.3 preliminarily accepted on the automated results (product owner, 2026-10-01), then the real-app run of the
  manual scenarios 1–6 by Claude (2026-10-01, `db0feba`, Debug from the artifacts folder; another running instance —
  PID 38056, `src/App/bin` — left alone): all passed — details in `docs/PHASE11_MANUAL_TEST_PLAN.md` "Results log". With
  that, Step 11.3 is accepted (the product owner's condition). No code changed. Notes (not 11.3 defects, nothing done):
  a file the Preview is decoding can't be renamed on Windows (OS lock — in practice such a file goes only with its
  drive); opening a project with media on an unreachable share took ≈ 47 s (Open's file-by-file checks before the
  project is shown, unchanged since Phase 6; the window stayed responsive); Ctrl+E sent by `SendKeys` did not start the
  export in this run (the toolbar button did) — not investigated; an offline video without metadata is drawn as a
  full-canvas placeholder over the lower layers (its size is unknown; existing behaviour).
- Step 11.3 accepted in full by the product owner (2026-10-01); the run committed as `69ce4b7`.
- Step 11.4 done (2026-10-01) — relink core (D026 §3; the sub-decisions confirmed by the product owner at its start and
  the implementation in D026 "Refined in Step 11.4").
  - Technical analysis first (no code), plan approved: reuse the re-check, `IUndoRedoService`, `IMediaAnalysisService`,
    the import's extension table, the `TimelineValidator` length rule, `DissolveHandles`, `AssetState`, the 11.3 guards.
    Confirmed: the compared characteristics; a failed probe (ffprobe available) is a reject, ffprobe unavailable is not;
    a later incompatibility is a message, never undone automatically; no old metadata kept without ffprobe (`Pending`,
    the validator / preflight limits stand until the analysis).
  - Core: `MediaFileTypes` (the extension → kind table, now also the import's); `IMediaRelinkService` (`CheckAsync`,
    `ApplyAsync`, `RelinkedMediaFoundIncompatible`), `RelinkCheck`, `RelinkResult`, `RelinkRejection`
    (AssetNotFound, NotOffline, FileNotFound, WrongMediaType, UnreadableMedia, TooShort, PathInUse, Stale),
    `RelinkWarningKind` (NotChecked, DisplaySize, FrameRate, NoAudio, Rotation, StartTime, VideoCodec, AudioCodec,
    SampleRate, Channels, DissolveHandles); `IProjectService.MediaRelinked` + `NotifyMediaRelinked` (implemented in
    `ProjectService`, the design-time stub and the `Video.Tests` fake).
  - Timeline: `MediaRelinkService` (the checks, the probe, the warnings, `ApplyAsync`'s re-validation, the watcher of
    later analyses) and `Commands/RelinkMediaCommand` (`MediaFileState` / `MediaRelink`, a list per command for 11.5).
    Placed in Timeline, not Project as the plan's scope line said: the rules it applies are the timeline's; the plan's
    line was adjusted.
  - UI: `MediaCacheCoordinator.Restart(…, dropResults)` on `MediaRelinked` (thumbnail / waveform of the old file dropped,
    the new requested; work for a replaced file publishes nothing); `TimelineViewModel` refreshes clip waveforms on
    `MediaAssetsChanged`; `MainWindowViewModel` shows `RelinkedMediaFoundIncompatible` in the status bar. DI:
    `IMediaRelinkService` → `MediaRelinkService` (singleton). No relink UI yet (11.6).
  - Tests (new): `Timeline.Tests/MediaRelinkServiceTests` (32: success keeps id / clips / speed and updates path, size,
    metadata, dirty, one step; exact undo / redo incl. the save point; save → reopen with absolute and relative path;
    online asset, missing file, wrong type ×3, no video stream, no audio stream, failed probe ×4, too short with the exact
    boundary, the longest range over tracks, a 2× clip, no clips / images, path in use (case); the warnings (video set,
    audio set, none when equal / longer / no earlier metadata), dissolve handles; ffprobe unavailable (`Pending`, no
    metadata, validator still refusing, undo); later incompatibility reported once, nothing undone; fitting media not
    reported; Apply re-validation: path taken, file changed / gone, old file back, clip lengthened, another project;
    unknown asset); `UI.Tests/MediaRelinkUiTests` (7: old thumbnail dropped at once and the new made, undo; work before an
    undo not published; the timeline waveform gone for a file without sound; the Preview decodes the new file and is
    offline again after undo; the export preflight passes; unprobed relink not analysed and reported as not analysed;
    the status message of a later incompatibility); `Video.Tests/MediaRelinkIntegrationTests` (3, real ffprobe: shorter
    rejected, sound-only mp4 rejected, another resolution warned, the same kind applied with its probed metadata — a
    small project-service stand-in: Video.Tests can't reference Project, whose namespace hides the `Project` type there).
  - Mutations (each reverted): old thumbnail kept on relink → 3 failures; no timeline waveform refresh → 1; Apply without
    the length check → 1; a failed probe accepted → 4; no duplicate-path check → 2; online media relinked → 2; no later
    report → 1; ffprobe unavailable rejected → 2; no re-check in Check → 13; too short accepted → 5.
  - Verification (built with `--artifacts-path` in the session's scratch folder — `src/App/bin` is still locked by the
    other running instance, PID 38056, left alone): `dotnet build AiVideoEditor.sln --no-incremental -warnaserror` 0 errors /
    0 warnings; `dotnet test` (whole solution, once) 2063 passed, 2 skipped (the 4K heavy scenes), 0 failed — Core 448,
    Timeline 346 (+32), Project 331, UI 401 (+7), Export 99, Rendering 58, Video 294 (+3), ExportEndToEnd 86 + 2; parity
    suites unchanged. Not run: `--blame-hang` repeats, the 4K scenes, CI, a real-app run (no relink UI before 11.6).
  - Manual plan: relink scenarios 7–14 name their automated coverage, status "auto (core, 11.4); manual with the UI
    (11.6)"; the real-app relink run belongs to 11.6 (no relink UI exists before it).
- Step 11.4 accepted by the product owner (2026-10-01), `0e002dc` its final commit; the manual relink scenarios 7–14 are
  run once the UI exists (11.6).
- Step 11.5 done (2026-10-01) — batch relink search (D026 §4, PO-4 as restated at the start of 11.5; D026 "Refined in
  Step 11.5").
  - Decisions within PO-4 (no new product decision): a file name shared by two or more offline items is given to none of
    them (listed as ambiguous, "relink them one by one"); the confirmed batch is one undoable step; items that fail the
    re-validation at Apply are reported and stay offline while the still-valid ones are applied together. The folder is a
    parameter: how the UI chooses it is 11.6's.
  - Flow (one implementation of the rules — no second relink path): `SearchFolderAsync(folder)` → re-check once (PO-5) →
    list the folder's own files off the UI thread → per offline item: exact name (case-insensitive) → `NotFound` /
    `Ambiguous` / the 11.4 check `CheckCoreAsync` (the code `CheckAsync` runs after its re-check) → `Found` or
    `Rejected` → `RelinkSearch` (`Entries`, `Applicable`, `Summary()`); the user confirms → `ApplyAllAsync(Applicable)` →
    re-check once, every file's size in one `Task.Run`, per item the 11.4 re-validation plus the batch's own (one file per
    item, an item once) → one `RelinkMediaCommand` ("Relink N Media Files") for the valid items → per-item
    `RelinkResult` (now with `AssetId`) in a `RelinkBatchResult`. `ApplyAsync(check)` became `ApplyAllAsync` with one item.
  - Tests (new): `Timeline.Tests/MediaRelinkBatchTests` (15: exact names directly in the folder — subfolder, `.bak`,
    "(1)" not matched, only the match probed, nothing changed; the real listing without subfolders and names ignoring case;
    nothing offline / a folder that isn't there; a shared name given to neither; a file of another (online) item; another
    media type by the probe; every candidate's check equal to a single `CheckAsync`; a partial batch (found, warned, too
    short, absent) with the summary, one step, clips untouched; undo / redo of the whole batch; not confirmed / cancelled;
    a second search after a partial one; Apply races — file gone, file changed, path taken, the rest applied; one file
    never for two items, one item never twice; an item whose old file came back; the folder listed off a UI-thread
    stand-in (a single-thread synchronization context) while that thread stays responsive); `UI.Tests/MediaRelinkUiTests`
    (+1: a batch refreshes both thumbnails, one Undo drops both).
  - Mutations (each reverted): a shared name assigned → 1 failure; recursive listing → 1; case-sensitive names → 1; one
    file for two items → 1; one item twice → 1; one undo step per item → 2; matches not checked → 5; no size re-validation
    → 2; listing on the calling thread → 1 (survived the first test, which had no synchronization context — the test now
    runs the search on a UI-thread stand-in); ambiguity counting online items → 1.
  - Verification (artifacts folder, as in 11.3–11.4; the other instance PID 38056 left alone): `dotnet build
    AiVideoEditor.sln --no-incremental -warnaserror` 0 errors / 0 warnings; `dotnet test` (whole solution, once) 2079
    passed, 2 skipped (the 4K heavy scenes), 0 failed — Core 448, Timeline 361 (+15), Project 331, UI 402 (+1), Export 99,
    Rendering 58, Video 294, ExportEndToEnd 86 + 2; parity suites unchanged. A doc comment changed after that run; an
    incremental `-warnaserror` build afterwards: 0 / 0. Not run: `--blame-hang` repeats, the 4K scenes, CI, a real-app run
    (no relink UI before 11.6).
  - Manual plan: batch scenarios 18–21 name their coverage, status "auto (core, 11.5); manual with the UI (11.6)".
- Step 11.5 accepted in full by the product owner (2026-10-01), `4180b4a` its final commit.
- Step 11.6 implemented (2026-10-01) — relink UI (D026 §5; the audit and plan approved by the product owner, all four UI
  extensions, both batch entries, the Open hint; D026 "Refined in Step 11.6"). The manual acceptance of scenarios 7–21
  follows; 11.7 does not start before it.
  - UI flow: `UI/Services/MediaRelinkWorkflow` (singleton, DI) — Relink: picker (kind filter, start in the old folder when
    it exists — checked off the UI thread) → `CheckAsync` → rejection dialog / warning confirmation → `ApplyAsync` →
    refusal dialog or status; only after an applied relink and while others are offline: "Find other missing media?" →
    the batch in the chosen file's folder. Find Missing: folder picker → `SearchFolderAsync` → `Summary()` (Relink N
    Files / Cancel, or OK) → `ApplyAllAsync` → "Relinked X of Y" with reasons for refused items. The `EditingLock` is checked
    before starting, after every await and right before applying; `IsRunning` keeps it to one workflow. No relink rule
    in the UI; errors are the service's messages; the UI changes no asset itself.
  - Media Browser: an "OFFLINE" header row (only while media is offline) with Relink… (`RelinkCommand`, a selected offline
    item) and Find Missing… (`FindMissingCommand`), told on lock, selection, media and workflow changes; `HasOfflineMedia`.
  - The four extensions: `FilePickerRequest.StartFolder` → `SuggestedStartLocation` in `AvaloniaFilePickerService`; the
    dialog's message in a `ScrollViewer` (max 420 px) in `AvaloniaDialogService`; the Media Browser selection kept by asset
    id (was the path, which a relink changes); "Not analysed yet" for a `Pending` row. Open / Recover message: "… shown as
    offline — use Relink or Find Missing in the Media Browser." (two `ProjectOpenWorkflowTests` assertions follow the
    approved wording). `ScriptedPicker` answers file pickers from a queue and records the requests.
  - Tests (new): `UI.Tests/MediaRelinkWorkflowTests` (22: relink without dialogs, no offer when nothing else is offline;
    the picker's kind filter and start folder (and none when the folder is gone); a cancelled picker; a rejection
    explained, nothing applied, no offer; warnings confirmed / cancelled (no offer); without ffprobe → "Not analysed yet";
    races while the warning is open — file gone, file changed, asset online again, path taken, project replaced — each
    explained, nothing changed, no offer; the offer after an applied relink (Search → summary → one batch step; Not Now);
    Find Missing summary with every group and one step; a cancelled summary; nothing to apply; items refused at Apply
    listed; the commands with selection, offline media and the lock (and told about it); an export started during the
    check or while asked; one workflow at a time; the Media Browser through relink, batch, undo ×2, redo ×2 — rows,
    thumbnails, selection, the OFFLINE row).
  - Mutations (each reverted; 16): no lock check before Apply → 1 failure; none after the check → 1; none before the
    batch's Apply → 1; the offer with nothing else offline → 2; a cancelled warning applied → 1; no one-at-a-time guard →
    first a hang (the test awaited the second workflow, which waited for the open picker — found with `--blame-hang`; the
    test now asserts that the second call is refused at once) → 1; no start folder → 1; every kind in the filter → 1; a
    cancelled summary applied → 1; refused items not listed → 1; a rejection not shown → 1; Relink for online media → 1;
    the lock change not told to the buttons → 1; the offer after a refused Apply → 5; Pending without text → 1. Survived,
    equivalent: restoring the selection by path instead of id — the asset object's path is changed in place before the
    list is rebuilt, so the path read at rebuild time already is the new one; the old code never lost the selection on a
    relink (the 11.6 audit's reason for the change was wrong). Kept by id (approved, robust, no behaviour change).
  - Verification (artifacts folder; the other instance PID 38056 left alone): `dotnet build AiVideoEditor.sln
    --no-incremental -warnaserror` 0 errors / 0 warnings (a first run caught `.Result` in a test — xUnit1031 — fixed);
    `dotnet test` (whole solution) 2101 passed, 2 skipped (the 4K heavy scenes), 0 failed — Core 448, Timeline 361, Project
    331, UI 424 (+22), Export 99, Rendering 58, Video 294, ExportEndToEnd 86 + 2; parity suites unchanged. Not run:
    `--blame-hang` repeats of the full suite, the 4K scenes, CI, the manual scenarios (next).
  - Manual plan: scenarios 7–21 runnable, status "manual pending", the UI coverage named.
- Step 11.6 accepted on the code preliminarily (product owner, 2026-10-01); the manual run of scenarios 7–21 by Claude in
  the real app (results in `docs/PHASE11_MANUAL_TEST_PLAN.md`): all functional, defects D1–D5 found; fixing them ordered by
  the product owner (2026-10-02).
- Step 11.6 acceptance fixes (2026-10-02, D026 "Refined after the Step 11.6 manual run"):
  - D1 cause: `InspectorViewModel.ShowMedia` set "Analyzing…" for `Pending` and `Analyzing` and ignored `IsMissing`
    (Phase 3 logic; visible once a relink without ffprobe leaves an item `Pending`). Fix: `AnalysisStatusText` /
    `HasAnalysisStatusText` (the view binds them) — "Media offline", "Analyzing…" only while analysing, "Not analysed yet"
    for `Pending`; `IsAnalyzing` true only while an analysis runs; the error only for an online failed analysis.
  - D2 cause: the cache keeps one file per asset (`SourceFileCache.Write` deletes the older) and offline media takes the
    last one (D024); after a relink that is the relinked file's, so an Undo showed it on the offline item (thumbnails and
    waveforms alike — the waveform part reproduced in the new tests). Fix: `MediaRelinkedEventArgs.Replacements`
    (`MediaFileReplacement`: asset + previous path; `NotifyMediaRelinked` takes them; `RelinkMediaCommand` passes the
    before / after path) and `MediaCacheCoordinator.OnRelinked`: what was shown for the file an asset leaves (a result or
    none, if its handling had settled — `Generation.Settled`) is kept in `Generation.Shown` by (asset, path) and shown
    again when an Undo / Redo returns the asset to that path (handled at once, no cache read, `Ready` raised for a result);
    otherwise requested as before. Work for a replaced file still publishes nothing (the handling identity). D024 for
    media offline for other reasons unchanged. Limitation: memory only — after Undo, Save and a reopen an offline item
    gets the cache's last file again.
  - D3: "is an audio file" (`MediaRelinkService` names both kinds as files). D4: `MediaRelinkWorkflow` — a `NotChecked`
    warning gives "Relink without a compatibility check?" / "The technical compatibility of … was not checked:". D5:
    `MediaRelinkWorkflow` — only unusable matches → "Files with matching names were found in the folder, but none of them
    can be used."
  - Tests (new): `UI.Tests/InspectorMediaStatusTests` (9: every status online / offline, the same words as the Media
    Browser, clearing); `UI.Tests/RelinkUndoCacheTests` (6, a fake cache that behaves like the real one: none → relink →
    undo none / redo new, three rounds, no re-make; batch with an item that had its own thumbnail and one that had none;
    consecutive relinks and undos back to each file; a make still running at Undo never published; D024 for an item
    offline when the project opens; the waveform of an offline audio clip). Changed: `MediaRelinkUiTests` (2) and
    `MediaRelinkWorkflowTests` (1) expected "none" after Undo where the item had shown its own thumbnail before — now the
    same thumbnail as before; `MediaRelinkWorkflowTests` +2 (D3 text, D5 status) and the D4 / "no match" status asserts.
  - Mutations (each reverted; 9): nothing remembered → 7 failures; nothing restored → 7; settled never marked → 7; Pending
    says Analyzing → 1; offline ignored in the Inspector → 4; ffprobe-unavailable says "differs" → 1; unusable reported as
    nothing → 1; "is an audio." → 1. Survived, equivalent: the restored result not raised by `Ready` — the Media Browser
    and the timeline read it again on the `MediaAssetsChanged` that follows `MediaRelinked`.
  - Verification: `dotnet build AiVideoEditor.sln --no-incremental -warnaserror` 0 / 0; `dotnet test` (whole solution)
    2118 passed, 2 skipped (4K), 0 failed — Core 448, Timeline 361, Project 331, UI 441 (+17), Export 99, Rendering 58,
    Video 294, ExportEndToEnd 86 + 2. Re-check in the real app: D1, D2 (single and batch, thumbnail and waveform), D4, D5 —
    passed (the plan's results log). `TestResults` folders of the `--blame-hang` mutation runs remain under the git-ignored
    `tests/*/TestResults` (the sandbox refused removing them).
- Step 11.6 accepted by the product owner (2026-10-02): `5c4d2d9`, manual acceptance PASS.
- Step 11.7 implemented (2026-10-02, D026 "Refined in Step 11.7"; the audit and the decisions on the slow availability
  check, the silent write errors and the damaged file agreed with the product owner) — awaiting review.
  - Core `IRecentProjectsStore` + `RecentProject(FolderPath, Name, LastUsedAt)`; `RecentProjectsStore`
    (`src/Project/Persistence`): JSON `{ format "AiVideoEditor.RecentProjects", formatVersion 1, projects[] }` in
    `AppPaths.RecentProjectsFile` (`%LOCALAPPDATA%\AiVideoEditor\config\recent-projects.json`; new
    `AppPaths.ConfigFolderPath` / `RecentProjectsFile` that don't create the folder); key = full path without a trailing
    separator, ignoring case; 10 entries; re-read + atomic write (`ProjectFileStore.WriteAtomicAsync`) under
    `recent-projects.lock` (`FileShare.None`, retried for about 2 s) and a `SemaphoreSlim`; damaged → `*.<time>.damaged`;
    newer version / unreadable → not overwritten; bad entries dropped; errors logged, `false` returned. `IsAvailableAsync`
    off the calling thread, no time limit, no lock. Registered in `ServiceCollectionExtensions`.
  - `ProjectFileWorkflow` (new last optional parameter `recentProjects`): `RememberRecentAsync` after a successful
    `OpenAsync(folder)` (the opened project's folder and name), `SaveAsAsync` (the written folder, its name) and
    `OnRecoverAsync` (if the project has a folder); a store failure or exception is logged and changes no result or
    status message.
  - Tests (new): `Project.Tests/RecentProjectsStoreTests` (40 with theory cases: empty, order, update, four spellings of
    one folder — stored once, limit, remove / remove of an unlisted folder without a write, reload, eight damaged
    contents set aside, a change on a damaged file, bad entries, unnamed entry, duplicates + 13 entries, newer version
    untouched, unreadable file never overwritten, failed write keeps the file and no `*.tmp`, configuration folder that
    can't be created, invalid paths, two instances interleaved, eight in parallel, a held lock → false after the timeout
    and the file kept, availability true / five unavailable cases / an error, a hanging check holds up neither the caller
    nor a change, reads and changes off the calling thread); `UI.Tests/RecentProjectsWorkflowTests` (22: Open by its full
    path and name, the interactive Open, Open again moves first, three failed Opens, cancelled picker, Cancel at the
    unsaved-changes question, Save As (named after the folder), Save As into its own folder, the first Save, cancelled /
    refused Replace / failed Save As, Save + New + Close untouched, Recover with a folder, with its folder gone, never
    saved, failed; a throwing store and an unwritable list never fail Open / Save As / Recover; unavailable projects stay
    listed); `UI.Tests/RecentProjectsCompositionTests` (1: the app's composition gives the workflow the store at
    `AppPaths.RecentProjectsFile`).
  - Mutations (each reverted; 12): no Add after Open → 5 failures; after Save As → 4; after Recover → 3; no key
    normalisation when adding → 0 at first (every read normalised and de-duplicated again, so only the file kept a
    duplicate) — the spelling test now also checks the file: → 3; no normalisation anywhere → 6; no limit → 2; no
    re-read before a write (a cached list) → 5 + 2; a non-atomic write → 1; an unreadable / newer file overwritten → 1;
    a damaged file not set aside → 9; the availability check under the list lock → 1; the store not registered → 1.
  - Verification: `dotnet build AiVideoEditor.sln --no-incremental -warnaserror` 0 / 0; `dotnet test` (whole solution)
    2181 passed, 2 skipped (4K), 0 failed — Core 448, Timeline 361, Project 371 (+40), UI 464 (+23), Export 99, Rendering
    58, Video 294, ExportEndToEnd 86 + 2. No real-app run: 11.7 has no UI (the plan's scenarios 22–29 are run at 11.8).
- Step 11.7 accepted by the product owner (2026-10-02): `55606fd`.
- Step 11.8 implemented (2026-10-02, D026 "Refined in Step 11.8"); accepted by the product owner on 2026-10-04 (`7bf4ed8`).
  - "Clear list": not added (minimal safe option, reasons in D026) — one ✕ per entry.
  - `ProjectFileWorkflow.OpenFolderAsync(folder)`: the part of Open after the picker (unsaved-changes question, `OpenAsync`,
    discarding the recovery file after Don't Save), shared by `OpenProjectAsync` and the list.
  - `RecentProjectsViewModel` + `RecentProjectItemViewModel` + `RecentProjectAvailability` (`src/UI/ViewModels/Panels`);
    `ToolbarViewModel.Recent` (new last optional parameter); `ToolbarView`: `DropDownButton` "Recent" after Open with a
    400-wide flyout (header, empty state, rows: name / folder trimmed at the start / state, ✕); the code-behind forwards
    the flyout's `Opened` / `Closed` and hides it on `CloseRequested`. DI: `RecentProjectsViewModel` transient.
  - Tests (new): `UI.Tests/RecentProjectsUiTests` (29, on a UI-thread stand-in with the real ProjectService, workflow and
    store; the store wrapped to hold / fail checks and removals and to answer a reading late: empty state, order, names /
    folders, every opening reads again, Open / Save As at the next opening, overtaken readings, Checking → Available /
    Unavailable, failing check, slow check vs the UI and the list, state changes on the UI thread only, closing during a
    check, one shared check for repeated openings, replaced items, removed entry not brought back by a late check or
    reading, open through the workflow, Checking / Unavailable never open, no second open, open failure keeps project and
    entry, Cancel / Don't Save, an open ending while the drop-down is open again, remove, remove the last → empty state,
    failed / throwing removal ×2, editing lock); `UI.Tests/RecentProjectsViewBindingTests` (3: the button after Open and
    the lock, hidden without a view model, the row template — trimming, commands, state, tooltip, fixed width).
  - Mutations (each reverted; 16): list read once → 8 failures; Checking / Unavailable openable → 3; a new check at every
    opening → 1; late reading not dropped → 2; removal not dropping older readings → 1; replaced items still able to act → 0
    at first (no test used a replaced item) — test added → 1; no busy guard → 1; lock ignored → 2; failed removal shown as
    removed → 2; open without the unsaved-changes question → 1; check started on the UI thread → 1; failing check
    available → 1; no reading after an open while open again → 1; `OpenFolderAsync` opening another folder → 5; folder not
    trimmed in the view → 1; button not bound to the lock in the view → 1. An `IsDetached` early return in the
    availability tracking survived as equivalent (a replaced item is not shown and can't act) and was removed.
  - Real-app run (Claude, Debug build of the final code, UI Automation, the real `%LOCALAPPDATA%` list — the config folder
    didn't exist before; the test entries were removed through the UI at the end, leaving an empty `recent-projects.json`
    and `recent-projects.lock`): scenarios 22, 25, 26, 29, 30–38 passed, 23 only from the list (scenario 35), 24, 27, 28
    not run (automated only), 39 n/a; a defect found and fixed during the run: the 460-wide content was wider than the
    Fluent flyout's maximum, cutting the ✕ column off — now 400 (and the ✕ centred). Details in the plan's results log.
  - Verification: `dotnet build AiVideoEditor.sln --no-incremental -warnaserror` 0 / 0; `dotnet test` (whole solution)
    2213 passed, 2 skipped (4K), 0 failed — Core 448, Timeline 361, Project 371, UI 496 (+32), Export 99, Rendering 58,
    Video 294, ExportEndToEnd 86 + 2.
- Step 11.9 audit (2026-10-04, no change): 11.1–11.8 present (`55606fd`, `7bf4ed8` in the branch), the code matches the
  11.8 report; documentation inaccuracies listed (11.8 "awaiting acceptance", "skeleton", the plan's status legend). The
  product owner decided: no push / PR, CI after the local closeout; manual run variant (b).
- Step 11.9 local verification (2026-10-05, D026 "Refined in Step 11.9"; HEAD `7bf4ed8`, no code change) — awaiting the
  product owner's acceptance; CI pending (the branch is not published).
  - Automated (artifacts in a fresh scratch folder, nothing reused):
    `dotnet build AiVideoEditor.sln --no-incremental -warnaserror` → exit 0, 0 warnings, 0 errors, 19 projects;
    `dotnet test AiVideoEditor.sln --no-build` → exit 0, 2213 passed, 2 skipped (4K), 0 failed (Core 448, Timeline 361,
    Project 371, UI 496, Export 99, Rendering 58, Video 294, ExportEndToEnd 86 + 2 skipped), 64 s;
    the same three times with `--blame-hang --blame-hang-timeout 5m` → each exit 0, 2213 / 2 / 0, 63–64 s, no hang;
    `AIVE_HEAVY_TESTS=1 dotnet test tests/ExportEndToEnd.Tests --no-build` → exit 0, 88 passed, 0 skipped (the two 4K
    scenes included), 63 s.
  - Manual (Debug build of `7bf4ed8`, UI Automation, an isolated profile: `USERPROFILE` / `LOCALAPPDATA` of the test
    process pointed to a scratch folder; fixtures under `%TEMP%\aive119`; details in the plan's results log):
    23 through Open (a folder without `project.json`, a damaged project) PASS; 24 PASS (12 projects opened → 10
    entries; the second part — a differently cased path — through the Debug `--open-project` argument, because the folder
    picker returns the canonical spelling); 27 PASS (two instances on one profile: both instances' entries kept, a
    removal in one not undone by an add in the other); 28 PASS (a truncated list → the app starts, the list is empty,
    the file kept as `recent-projects.<time>.damaged` byte for byte, the next Open starts a new list); R1 PASS (a project
    saved by the Phase 10 build of `2e758f1` opens clean in the current build; Save writes `formatVersion` 3, byte-identical
    to the Phase 10 file); R2 PASS — `docs/EXPORT_MANUAL_TEST_PLAN.md` 1–8 and 10–14 (9, optional, not hit; 14 checked by
    full decoding and stream timing, not watched in a player; "without ffmpeg" not run); regression of relink (single with
    Undo / Redo — the D2 thumbnail fix holds —, batch with one Undo, gone / back during the session) and recent projects
    (open an available entry, remove an unavailable one, Cancel / Don't Save at the unsaved-changes question, disabled
    during an export) PASS.
  - Findings: no Phase 11 defect. Test-environment notes (not product issues): with an isolated profile the shell
    dialogs need `Desktop` / `Documents` folders in it; UI Automation in one PowerShell call doesn't see a dialog that
    appeared during that call (the next call does); the sandbox refused `Remove-Item` while a source was to be removed
    during an export, so that file was moved away instead (the same "file gone" for the app).
  - The user's profile (`%LOCALAPPDATA%\AiVideoEditor` config, recovery, cache) compared with a snapshot taken before the
    run: unchanged; no log written there.
- Phase 11 accepted by the product owner (2026-10-05) on the Step 11.9 local verification (closeout `ca20352`): build
  0 / 0, the full suite 2213 passed / 2 skipped / 0 failed once and three times with `--blame-hang`, heavy scenes
  88 / 88, the manual scenarios 23, 24, 27, 28, R1, R2 and the relink / recent projects / editing-lock regression passed,
  no Phase 11 defect, the user's profile unchanged. Still open, not hidden by the acceptance: CI (not run, the branch is
  not published — publication and CI are the product owner's next decision); export scenario 9 (optional) and the
  "without ffmpeg" check NOT RUN; export scenario 14 checked by decoding all 8 outputs, not watched in a player; L1-c
  open, outside Phase 11.

## Phase 10 (complete)

Phase 10 — Transitions & basic effects: **complete** (accepted by the product owner on 2026-10-01, last verified commit
`ddf45df`, closeout `ee0527d`; PR #10 merged into `main` as `2e758f1` on 2026-10-01), branch
`feat/phase-10-transitions-effects` (from `409240b`, `main` after the merge of PR #8; the docs commit of PR #9 merged
in). Scope, steps and acceptance criteria: `docs/DEVELOPMENT_PLAN.md` "Phase 10 — Transitions & basic effects: steps";
decision D025.

### Phase 10 — Transitions & basic effects (complete)

- Step 10.1 done and accepted (2026-09-29) — audit, no change. Findings: `Clip.Effects` (generic, untyped parameters)
  and `Track.Transitions` (`Id`, `TransitionTypeId`, `Duration` — no anchor) only persisted, never rendered; format v2
  ignores unknown properties (an older build would silently drop new typed fields — hence v3); the Preview and the
  export share `PlaybackSnapshot.LayersAt` → `CompositionDrawPlan` → `CompositionPainter` and the audio
  `AudioPlacement` / `AudioMix` rule; `LayersAt` returns one clip per track and `NextPictureChange` knows only clip
  edges; `VideoPipeline` keys readers by clip (two clips of one track can decode at once); `SourceFrameSelector` is
  exact for frames outside a clip; the mix gain is one constant per span; the trim limits (`MaxWholeFrames`,
  `SpeedTiming.FramesFor`, `CeilingFrame`) are exactly the handle rules; `EditPlan` carries clip changes only.
- Step 10.2 done (2026-09-29) — product owner decisions PO-1…PO-7 formalized (documentation only): D025 (model, format
  v3, fade ramps in frames and samples, dissolve zone `[c − ⌊F/2⌋, c + ⌈F/2⌉)`, handles, the edit coupling), the Phase 10
  steps in `DEVELOPMENT_PLAN.md`, ROADMAP, `docs/PHASE10_MANUAL_TEST_PLAN.md` (skeleton). Open for the product owner
  (before 10.6, not blocking 10.3–10.5): a fade on an edge that has a dissolve — proposed: not applied while the
  dissolve exists.
- Step 10.3 done (2026-09-29) — model and `project.json` v3.
  - Model: `Clip.FadeIn` / `FadeOut` (`MediaTime`, every clip kind); `Transition.LeftClipId` / `RightClipId`;
    `Core/Entities/TransitionRules` — `CrossDissolve`, `MinFrames` 2, `Frames` (`ToNearestFrame`), `Zone`
    (`⌊F/2⌋` before / `⌈F/2⌉` after the cut), `ClipFrames`, `ValidateTrack` (type, `F ≥ 2`, two different clips of
    the track that touch exactly, one transition per cut, zone parts fit each clip incl. both edges, video tracks only).
  - Format: `CurrentFormatVersion` 3; clips write `fadeInTicks` / `fadeOutTicks`, transitions `leftClipId` /
    `rightClipId`. v1 / v2: fades read as 0, transitions dropped after their old checks (id, type, duration ≥ 0 — a v2
    file rejected before is still rejected). v3: negative fades and invalid transitions are damaged; duplicate
    transition ids too; transitions are validated after every track is read (a clip problem is reported first).
  - Tests: `Project.Tests/FadeTransitionPersistenceTests` (round trip byte-identical, the v3 fields, v2 read without
    fades / transitions and saved as v3, an unanchored v2 transition dropped, v4 refused, 20 damaged cases, zones that
    exactly fill a clip); `Core.Tests/TransitionRulesTests`. Existing tests: `ProjectTestData`'s unanchored "fade"
    transition became an anchored dissolve (A|image, adjacent) plus fades on the video clip, the round-trip test asserts
    them; five assertions of the version a save writes changed 2 → 3. Mutations: transition validation off → 14
    failures; fades read for v1 / v2 too → 1 failure.
  - Verification: `dotnet build` 0 errors / 0 warnings; `dotnet test` (whole solution) 1827 passed, 2 skipped (4K
    heavy) — Core 415, Timeline 261, Project 319, UI 334, Export 82, Rendering 58, Video 291, ExportEndToEnd 67 (+2).
  - Interim (until the steps named): nothing renders or edits fades / dissolves yet. Timeline edits do not know
    transitions (10.6): moving, trimming, splitting or deleting a clip that a transition (only possible in a hand-made
    v3 file) is anchored to can leave a transition that makes the saved file fail to load. A split copies no fade to
    the right part yet (10.4 sets the rule).
- PO-8 decided (product owner, 2026-09-29): a fade on an edge that has a dissolve is not applied (picture and sound)
  while the dissolve exists; stored values kept, shown as inactive; applies again once the dissolve is gone; fades and
  the dissolve's opacity never multiply. Recorded in D025.
- Step 10.4 done (2026-09-29) — fades in Core, edits, Preview / export composition and mix.
  - Core: `Playback/FadeRule` (`Ramp`, `EffectiveFrames` with the PO-8 switches, `PictureFactor`, `RampEdges`) and
    `AudioFadeEnvelope` (`FirstSample`, `FadeInEnd`, `FadeOutStart`, `EndSample` by the `AudioPlacement` ceiling rule,
    `Gain`, `Affects`); `AudioMix.Add(samples, mix, gain, envelope, firstSample)` — `(float)(gain · g(k))`, the plain mix
    outside the ramps (bit for bit as before). Spans carry `FadeInFrames` / `FadeOutFrames` (picture, text, audio);
    `DiffersOnlyInPresentation` ignores them. `PictureLayer` / `TextLayer` take a `FadeFactor` (opacity = the clip's ×
    the factor; exactly the clip's without a fade), so `OccludesBelow` is false during a ramp. `NextPictureChange`
    includes `s + Fin` and `e − Fout`. The builder suppresses the fade on an edge with a dissolve (PO-8).
  - Mix paths: `MixEntry.Fade`, `AudioSpanReader.MixInto(…, fade)` with the timeline sample of each ring piece;
    `ExportAudioReader.MixIntoAsync(…, fade, ct)`; `ExportAudioSource` and `AudioPipeline` build the envelope from the
    snapshot's frame rate.
  - Edits: `FadeProperties` group (`ClipPropertyChange.Fade`, `ClipPropertyValues.Fade`, fields `FadeIn` / `FadeOut`,
    descriptions "Change Fade In" / "Change Fade Out" / "Change Fades"); the service stores whole frames
    (`FromFrame(ToNearestFrame)`), rejects negative and longer than the clip, keeps an unchanged fade as stored. Split:
    the right part keeps the fade out, the left the fade in — the left's fade out set to 0 in the same command
    (`EditPlan.SetProperties` → `SetClipPropertiesCommand` inside the split's composite). `CloneClip` copies fades.
  - Tests: `Core.Tests/FadeRuleTests` (19: ramps, product, clamp, PO-8, ramp edges, envelope boundaries at 25 / 30 /
    29.97 / 23.976, mix bit-identity and gains, layer opacity, occlusion, text, prefetch edges, presentation-only,
    audio clips, PO-8 in the snapshot and after the dissolve's removal); `Timeline.Tests/FadeEditTests` (10: whole frames,
    limits, merge / undo / redo, every clip kind, locked track, split inside a ramp with undo / redo, trim / move / speed
    / re-grid keep the stored fades); `Timeline.Tests/Playback/FadePlaybackTests` (3: prefetch before a fade out, both
    layers in the ramp with the fade opacity, a fade change keeps the decoders); `Export.Tests` — frame contract with
    fades at 29.97 / 23.976 / 25 and speeds 1× / 2× / 0.25× (the frame description now carries the layer opacity, so
    every existing frame contract also compares opacities), audio contract (fades at 1× / 0.25× / 2×, 200 % volume, a
    split inside the ramp, overlapping ramps, a muted clip) and a constant tone following the envelope sample by sample.
    `TimelineFixture.Snapshot` includes the fades, so every existing undo / redo exactness test covers them.
  - Mutations (each caught): no ramp edges in `NextPictureChange` → 1 (prefetch); the Preview's mixer ignoring the fade
    → 4 (audio contracts); split keeping the left fade out → 1; no PO-8 suppression → 1.
  - Verification: `dotnet build` 0 errors / 0 warnings; `dotnet test` 1866 passed, 2 skipped (4K heavy) — Core 434,
    Timeline 274, Project 319, UI 334, Export 89, Rendering 58, Video 291, ExportEndToEnd 67 (+2). The parity suite is
    unchanged and green: a project without fades renders exactly as before.
- Step 10.5 done (2026-09-29) — fades: UI and end-to-end parity. Accepted together with 10.4 (see below) after the
  product owner's real-app run of the fade scenarios 4–12b of `docs/PHASE10_MANUAL_TEST_PLAN.md`.
  - Inspector: a FADES section for every clip kind — `FadeInFrames` / `FadeOutFrames` (whole frames of the project
    rate; fractions and more than the clip rejected with a status message, the field shows the model again), the length
    as timecode, `MaxFadeInFrames` / `MaxFadeOutFrames` = max(clip frames, stored frames) so a stored fade longer than a
    trimmed clip is shown and never coerced into an edit; each field one `SetClipProperties` edit (merged per field,
    "Change Fade In" / "Change Fade Out"); inside the section the `EditingLock` disables them like the other fields.
    PO-8: `TimelineClipSelection` carries `DissolveAtStart` / `DissolveAtEnd` (from the track's transitions), the
    Inspector shows "Not applied: a dissolve is on this edge." under that field, the value stays.
  - Timeline: `TimelineClipViewModel.FadeInWidth` / `FadeOutWidth` (the effective ramp in pixels, clamped, 0 on an edge
    with a dissolve), refreshed with every relayout (zoom, edits, undo); the clip template draws them as black-to-clear
    gradient bands at the clip's edges.
  - Tests: `UI.Tests/InspectorFadeTests` (7: shown for every kind with the time, typing edits and merges, undo updates
    the fields, rejections, a stored fade longer than the trimmed clip shown without an edit, the editing lock, PO-8
    inactive notes and ramps in the timeline — gone with the dissolve —, ramp widths following fades and trim);
    `UI.Tests/FadeViewBindingTests` (the real `InspectorView` XAML: both NumericUpDowns show the frames, the PO-8 note
    visible only on the edge with the dissolve, a value typed in the control edits the clip); `ExportEndToEnd.Tests/
    ExportFadeEndToEndTests` (11, real ffmpeg: byte-equal Preview = export canvas on ramp frames for one layer, a video
    fading over another, 8 layers, 0.25× and 2×, image and text, a clip shorter than its fades, 23.976 and 29.97 fps;
    independently of the app a faded frame over black is ffmpeg's source frame × the ramp factor — max |Δ| 1; the PCM is
    the decoded tone × g(k) sample by sample and the AAC rises / holds / falls; cancelling inside a ramp leaves no file
    and no ffmpeg).
  - Mutations (caught): the picture fade off on both sides (Preview and export equal, so only the independent check can
    see it) → 2 failures.
  - Not checked in the real app in this step: the `TimelineView` ramp bands (a headless `TimelineView` needs Avalonia's
    platform — cursors — which the UI tests don't initialise; the widths are covered at the view-model level) and the
    fade scenarios as a whole — opening a generated project needs the native folder picker (unreliable through UI
    Automation in Phase 9) or a recovery file in the user's app-data folder; left to the manual run ("manual pending").
  - Verification: `dotnet build` 0 errors / 0 warnings; `dotnet test` 1885 passed, 2 skipped (4K heavy) — Core 434,
    Timeline 274, Project 319, UI 342, Export 89, Rendering 58, Video 291, ExportEndToEnd 78 (+2). Existing parity scenes
    unchanged and green.
  - Product owner (2026-09-29): the automated part of 10.4–10.5 accepted; the final acceptance waits for the real-app
    fade scenarios. For them (no production logic changed): `src/App/DevStartup.cs` — Debug builds only (`#if DEBUG`,
    absent from Release): `--open-project <folder>` opens that project when the main window is shown through the same
    `ProjectFileWorkflow.OpenAsync` the Open command uses after its picker; `tools/manual/New-Phase10FadeFixture.ps1` —
    ffmpeg media and a v3 `project.json` in `%TEMP%\aive-phase10-fades` (outside the repository; `-Force` replaces only
    a folder carrying its `.aive-fixture` marker). Checked: Debug and Release build 0 / 0; the app started with the
    option opened the fixture ("Opened project 'Phase 10 fades' … (4 media, 0 missing, 12 clips)", title "Phase 10
    fades — AI Video Editor"), analysed the media, closed clean without a save prompt.
- Steps 10.4 and 10.5 accepted by the product owner (2026-09-29). Real-app run of the fade scenarios 4–12b and the PO-8
  check (12c) with the fixture: all passed, no remarks on the fade implementation. Expected results corrected (no
  behaviour change, product owner): 12 — the export window is modal, so nothing in the main window can be changed
  during an export (the `EditingLock` on the FADES fields is a second line); 12a — a fraction (`2,5` / `2.5`), text or
  more frames than the clip has is not applied and the field shows the previous value when it loses focus, without a
  status message, like every numeric field (the control rejects such input before it reaches the view model).
- Step 10.6 done (2026-09-29) — dissolve: edits and validation. Awaiting the product owner's acceptance.
  - Core: `TransitionRules.Validate` over `TransitionSpec`s and clip edges (the planned state; `ValidateTrack` uses it),
    `TransitionRules.MaxFrames` (the longest F for given room and handles).
  - Timeline: `DissolveHandles` (`After`: `MaxWholeFrames` / `SpeedTiming.FramesFor` of the source after SourceIn minus
    the clip's frames; `Before`: the 1× trim-start limit / `FramesFor(SourceIn)`; images and text unlimited, unknown
    media duration none); `EditPlan` transition adds / removes / updates, `StateOf`, `EffectiveTransitions`,
    `IsTouched`, `ReconcileTransitions`, `TransitionTracks`, `BuildTransitionCommands`; commands
    `AddTransitionCommand`, `RemoveTransitionCommand`, `UpdateTransitionCommand` (track move, re-anchor, length; merges
    length-only changes); `TimelineEditService`: `AddTransition` (touching clips of one unlocked video track, one per
    cut, ≥ 2 frames, whole frames stored, longest-that-fits message), `RemoveTransition`, `SetTransitionDuration`
    (merged), `MaxTransitionFrames`; `Validate` reconciles then checks zones and the handles of touched dissolves;
    Move / Trim / Split / Delete / Speed / Add (re-grid) return the removal note; Split rejects inside a zone and
    re-anchors a dissolve at the clip's end to the right part; a far-edge trim is clamped so the other edge's zone part
    stays; a speed change removing a dissolve is one composite step; `TimelineValidator.ValidateSequence` also checks
    the transitions. `TimelineEditResult.TransitionId`. Inspector: a successful speed change reports its note.
  - Tests: `Timeline.Tests/DissolveEditTests` (21: add with exact undo / redo, every rejection, no handles, the longest
    that fits at 1× and 2× and at 29.97 with an odd F, images / text unlimited, remove, resize merged and limited, locked
    track, dissolves on both edges, move one / both / to another track, cut-edge trim, far-edge clamp, split inside /
    outside the zone with re-anchoring and undo, delete, speed of A (removed) and of B (rejected / allowed), re-grid
    keeps, an unrelated edit not rejected by a dissolve that lost its handles); `Core.Tests/TransitionRulesTests`
    (`MaxFrames`, 5 cases incl. maximality); `UI.Tests/InspectorFadeTests` (the speed change's note in the status bar).
    `TimelineFixture.Snapshot` includes the transitions, so every existing undo / redo exactness test covers them.
  - Mutations (each caught): reconciliation keeping a broken dissolve → 4; no re-anchoring on split → 1; no far-edge
    clamp → 1; no handle check → 1; handles checked for untouched dissolves → 1; split inside a zone allowed → 1.
  - Verification: `dotnet build` 0 errors / 0 warnings; `dotnet test` 1912 passed, 2 skipped (4K heavy) — Core 439,
    Timeline 295, Project 319, UI 343, Export 89, Rendering 58, Video 291, ExportEndToEnd 78 (+2).
  - The interim limitation of 10.3 (edits not knowing transitions) is resolved. Still open by plan: dissolves are not
    rendered (10.7) and have no UI (10.8).
- Step 10.6 accepted by the product owner (2026-09-29) on the automated checks; its real-app scenarios (14, 16, 17)
  follow 10.8.
- Step 10.7 done (2026-09-29) — dissolve composition in the Preview and the export. Awaiting acceptance (automated; the
  real-app dissolve scenarios after 10.8).
  - Core: `DissolveZone` (start, cut, end, F) on `VideoLayer.Dissolves`; `PictureSpan.ExtendedStart` / `ExtendedEnd` /
    `ShownStart` / `ShownEnd` (timing anchor unchanged); the builder derives both from the track's transitions (hidden
    tracks none; a transition not on a cut skipped). `LayersAt`: in a zone A (at the tick before the cut) below B (at
    the cut), B × `Ramp(j, F)` × its own fade, A with its own fade (PO-8 already off at the cut); A may occlude the
    tracks below, B never. `NextPictureChange` adds the zone edges; `DiffersOnlyInPresentation` compares the zones.
  - Export: `ExportPictureReader` serves the shown range. The Preview's `SpanReader` needed nothing (it never limited
    frames to the clip); readers are keyed by clip, so A and B of one track decode at once.
  - Sound: unchanged (PO-5) — a dissolve changes no audio span.
  - Tests: `Core.Tests/DissolveCompositionTests` (9: zone on the grid with odd F and the shown ranges, A below B with
    B's ramp per frame and B's opacity, occlusion by an opaque / transparent A, a zone under a partly covering upper
    clip, text as B, PO-8 with free-edge fades, zone edges as picture changes and a dissolve change not presentation-only,
    the audio spans unchanged, hidden tracks); `Export.Tests` — frame contract (23.976 / 29.97 × 0.25× / 1× / 4×: every
    output frame = the Preview playing and seeking, opacities included, and in the zone A and B of one split source
    show the same source frame — the handles; dissolves on both edges of a clip and on two tracks at once: 4 layers),
    audio contract (the export's samples with a dissolve = without, = the Preview's); `Timeline.Tests/Playback/
    DissolvePlaybackTests` (B's reader opened ahead of a zone longer than the prefetch window; in the zone A past its
    end and B before its start show the same source frame, B at its ramp); `ExportEndToEnd.Tests/
    ExportDissolveEndToEndTests` (8, real ffmpeg: byte-equal Preview = export canvas in every zone for video → video,
    2×, image and text neighbours, odd F at 29.97 with both edges, two tracks with a partly covering upper clip and an
    alpha image; independently a zone frame = ffmpeg's A frame (from the handle, 2n at 2×) and B frame blended B over A
    at p — max |Δ| 2; handles missing at render: the first frame held in both, the blend confirmed; PCM identical with
    and without the dissolve; cancel inside a zone).
  - Mutations (caught): the export reader not extended → 7 contract + 8 E2E failures; B without its ramp → 3 Core + 3
    E2E; the zone start not a picture change → the prefetch test (after the zone was made longer than the prefetch
    window — with a short zone the cut itself triggered the prefetch, so the first version didn't see it).
  - Verification: `dotnet build --no-incremental` 0 errors / 0 warnings; `dotnet test` 1939 passed, 2 skipped (4K
    heavy) — Core 448, Timeline 297, Project 319, UI 343, Export 97, Rendering 58, Video 291, ExportEndToEnd 86 (+2).
    The existing parity suite unchanged and green.
  - Limitations: no UI to create or edit dissolves yet (10.8) — until then they come only from a project file; the
    real-app dissolve scenarios 13–20 wait for 10.8.
- Step 10.7 accepted by the product owner (2026-09-29) on the automated checks.
- Step 10.8 done (2026-09-29) — dissolve UI. Awaiting the product owner's acceptance with the real-app scenarios
  13–20 (fixture `tools/manual/New-Phase10DissolveFixture.ps1`).
  - Timeline: `AddDissolveCommand` ("Dissolve" in the header; enabled for exactly two selected clips and no export;
    orders them by start, asks `MaxTransitionFrames` — null: "Select two clips that meet on a video track …" —, adds
    1 s or the longest that fits when shorter, selects the new dissolve, reports "Dissolve added: N frames[, the
    longest that fits here]." or the service's refusal); `TimelineTrackViewModel.Transitions` of
    `TimelineTransitionViewModel` (zone `[c − ⌊F/2⌋, c + ⌈F/2⌉)` in pixels, relaid out on every zoom / edit / undo);
    a dissolve selection exclusive with the clip selection (`OnTransitionPressed`, `HasTransitionSelection`,
    `TransitionSelectionChanged` with the longest that fits from the service); a selection whose dissolve is gone
    (undo, an edit that removed it) is dropped; `DeleteSelected` removes a selected dissolve ("Dissolve removed").
    View: the zones as an overlay of the track row (class `dissolve`, gold when selected), hit-tested before the clips.
  - Inspector: selection kind `Transition`; DISSOLVE section (the clips "A → B (V1)", Duration in whole frames with
    the timecode, range 2 … the longest that fits — never below the current length —, "Longest that fits here: N
    frames", Remove Dissolve); fractions reported, the service's refusals (locked track, too long) reported and the
    field shows the length again; disabled by the `EditingLock`. Shell: `TransitionSelectionChanged` → Inspector.
  - Tests: `UI.Tests/TimelineDissolveUiTests` (11: the command's availability with 0 / 1 / 2 / 3 clips and during an
    export; add selects and shows it, undo / redo without a stale selection; the longest that fits; no handles, no cut,
    locked track messages; the zone follows the cut, the zoom and the length; zone vs clip selection; Delete in one
    undo step; the Inspector's length merged, fractions, undo, Remove; its range and a locked refusal; the export lock;
    an edit removing the selected dissolve drops the selection); `UI.Tests/FadeViewBindingTests` (the real
    `InspectorView` XAML binds the DISSOLVE section). Mutations (caught): no re-raise of the dissolve selection on
    refresh → 4; Delete ignoring a selected dissolve → 1; no clamp to the longest → 1.
  - Checked: the dissolve fixture opens with `--open-project` ("Opened project 'Phase 10 dissolves' … (4 media, 0
    missing, 7 clips)"), closes clean. The timeline overlay itself is not checked headlessly (a `TimelineView` needs
    Avalonia's platform); it is part of the manual scenarios.
  - Verification: `dotnet build --no-incremental` 0 errors / 0 warnings; `dotnet test` 1951 passed, 2 skipped (4K
    heavy) — Core 448, Timeline 297, Project 319, UI 355, Export 97, Rendering 58, Video 291, ExportEndToEnd 86 (+2).
  - For the product owner: the Dissolve command's length when 1 s doesn't fit (the longest that fits is added and said)
    — confirm or choose "refuse" at the acceptance.
  - Fix after the product owner's manual run (scenario 13 stopped): with two clips selected the Dissolve button stayed
    disabled. Cause: the command's availability was announced only when `HasSelection` changed, and 1 → 2 selected clips
    keeps it true, so the button never re-queried `CanExecute`; the tests queried `CanExecute` directly and missed it.
    Fix: `UpdateSelectionVisuals` announces `AddDissolveCommand.NotifyCanExecuteChanged()` on every selection change.
    New test `The_button_is_told_whenever_the_command_becomes_available_or_not` follows `CanExecuteChanged` like a
    button (0 → 1 → 2 → 1 clips, export lock, clear); it fails on the old code. UI tests 356 passed.
  - Second manual round (product owner, 2026-09-29): 13 (A–F), 14 (A1–A3), 15, 16.1, 16.5–16.7, 17a, 18, 19, 20 passed.
    Five defects found and fixed (Core rules of 10.6 and the rendering of 10.7 unchanged):
    1. 16.2 — dragging both clips: the zone stayed at its place until the release. Cause: the move preview laid out
       only the clips. Fix: `UpdateMove` lays out every zone whose two clips are dragged with the drag's frame delta, and
       hides one whose cut the drag would open (`TimelineTransitionViewModel.IsVisible`, `Layout(…, frameDelta)`); a
       trim preview of a cut edge hides the zone (a far edge keeps it); the gesture's end or cancel shows them again.
    2. 16.3 / 16.4 — the clip's handle under a zone (A's end at the cut; A's start after it was trimmed to the zone's
       start) could not be dragged: the zones were an overlay that took the press. Fix: the zone overlay is not
       hit-testable; the view first hit-tests the clip and its trim handles, and only a press on a clip body (no handle,
       no Ctrl) inside a zone selects the dissolve (`TimelineViewModel.TransitionAt`).
    3. 17 — 4× on "bars" looked applied. The edit service refused it (checked on the saved fixture: "Can't change the
       speed: There is not enough media beyond the clips for the dissolve.", the clip unchanged), but the field kept
       showing 4: the Inspector reset the value while the control was still sending it, so the control ignored it, and
       losing the focus didn't help either — a binding doesn't pass on a value equal to the one it last sent. Fix: after a
       rejection the Inspector makes the fields show the model again right after the control's update
       (`Dispatcher.UIThread.Post`) and on every focus loss, by taking each numeric field through "no value" and back
       (`AnnounceFields`, under the sync guard). This applies to every numeric field of the Inspector.
    4. 17 — 2× on "pattern", then Undo: the dissolve didn't come back. Cause: the speed change that removed it was a
       separate, non-merging composite step; the next speed changes of the clip (the arrows, or retyping) were new steps,
       so one Undo went back only to the intermediate speed. Fix: `SetClipSpeedCommand` carries the removed dissolves
       (executed after the clip changes, undone before it goes back) and still merges with the next speed changes of the
       clip, keeping all of them; a chain that returns to the starting speed but removed a dissolve stays a step. (Ctrl+Z
       pressed while the Speed field has the focus is the field's own text undo — the 9.6 rule that no shortcut fires
       while typing —, not the app's Undo.)
    Tests: `TimelineDissolveUiTests` (+5: the zone follows a drag of both clips and hides for one, a trim preview hides it
    only when it opens the cut, the zone found by position, a refused speed reported with the field back at the clip's
    speed, one Undo after three Inspector speed changes brings the dissolve back), `FadeViewBindingTests` (+1: the real
    `InspectorView` Speed field — reproduced the stuck 4 before the fix — shows 1 again), `DissolveEditTests` (+2: a chain
    of speed changes is one undo step; back to the first speed keeps the step). Mutations (caught): the merged step
    dropped when back at 1× → 1; the removal not in the speed step → 3 + 2; the zone not moved in the drag preview → 1.
    Not testable headlessly: the handle-before-zone order of the press (view code-behind) — manual 16.3 / 16.4.
    Verification: `dotnet build --no-incremental` 0 / 0; `dotnet test` 1960 passed, 2 skipped (4K heavy) — Core 448,
    Timeline 299, Project 319, UI 362, Export 97, Rendering 58, Video 291, ExportEndToEnd 86 (+2).
  - Third round (product owner): fixes 1–4 confirmed. 5 worked with the app's Undo (after leaving the Speed field), but
    Ctrl+Z right after the speed change, with the focus still in the field, restored the speed without the dissolve.
    Cause: inside a text field Ctrl+Z is the field's own text undo (the 9.6 rule: no app shortcut while typing); it
    puts 1.00 back, i.e. a new speed change, and the step that removed the dissolve was kept. Fix (the 9.6 rule
    unchanged): a speed change that returns the clip to the speed its current speed step started from, when that step
    removed dissolves, undoes the step (`IUndoRedoService.NextUndo`, new, names the step the next Undo would undo) — the
    timing and the dissolves come back, status "The dissolve is back: its clips meet again."; any other speed keeps
    the dissolve removed. Tests: `DissolveEditTests` (the previous "back to the first speed keeps the step" became
    "… undoes the step and brings the dissolve back"; + another speed keeps it removed), `TimelineDissolveUiTests`
    (+1: 2× then 1.00 put back in the field). Mutation (the path off) → 1 + 1 failures. `dotnet test` 1962 passed,
    2 skipped (UI 363, Timeline 300).
- Step 10.8 accepted by the product owner (2026-09-29): the real-app dissolve scenarios 13–20 all passed, the fixes of
  16.2–16.4 and 17 re-checked. The Dissolve command's length confirmed: 1 s, or the longest that fits when 1 s doesn't
  (at least 2 frames; below that nothing is created). With it Steps 10.6 and 10.7 (their real-app scenarios are part
  of 13–20) are accepted too. Last 10.8 commit `f27c5c4`.
- Step 10.9 — final verification & closeout (2026-09-29), in progress.
  - Quality gates (local, at `10ba46b` + the 10.9 documentation): `dotnet build --no-incremental` (also with
    `-warnaserror`, as CI) 0 errors / 0 warnings; the full suite once and three times with `--blame-hang`: 1962 passed,
    2 skipped (4K), 0 failed every time (Core 448, Timeline 300, Project 319, UI 363, Export 97, Rendering 58, Video 291,
    ExportEndToEnd 86 + 2); the 4K scenes with `AIVE_HEAVY_TESTS=1`: ExportEndToEnd 88 / 88. No hang.
  - CI: not run — the branch is local (pushing waits for the product owner's command; PR #9 untouched).
  - Manual: the reduced formal run R1–R7 in `docs/PHASE10_MANUAL_TEST_PLAN.md` "Formal run (Step 10.9)" (the format
    scenarios 1 and 3, a fade re-check where 10.6–10.8 changed code — 4, 5, 9, 10, 11, 12a, 12c —, the export
    regression 1–8, 10–14); 13–20 not repeated (run by the product owner on the final code at 10.8). Pending.
  - Documentation: ARCHITECTURE (Phase 10 no longer "in progress"; the Effects project stays empty — fades and the
    dissolve live in Core / Timeline / UI; the zone hit-testing and the speed step of 10.8), D025 (the 10.6 speed-step
    bullet marked superseded by 10.8; the 10.8 acceptance), ROADMAP, this file. The Phase 10 checkbox of
    `docs/DEVELOPMENT_PLAN.md` waits for the product owner's acceptance.
  - Product owner's manual run (2026-09-30), a project made with the Phase 9 build and saved again in this build: R1,
    R2 passed; speed, split, fades (a typed value jumped back to 0) and the dissolve looked broken. Cause: the project
    had been opened a second time in the session (the log: opened 10:27:56 and again 10:28:42); `TimelineViewModel`
    kept its clip view models by clip id (since Phase 4) and reused those of the first load for the new clip objects
    with the same ids, so the timeline drew and handed the Inspector the old clips while the edits changed the new ones.
    Not the migration or format v3, not Phase 10 code: any project opened twice (or Save As → Open) had it. Fix:
    `GetClipViewModel` reuses a view model only for the same clip object; `OnProjectReplaced` drops the clip and dissolve
    view models and the dissolve selection. Test `UI.Tests/ReopenedProjectTimelineTests` (5: the timeline's clips are the
    open project's; speed resizes with undo / redo; split side by side with undo; a typed fade stays and is drawn; a
    dissolve added on the cut) — 4 fail without the fix (the dissolve one passes either way: the service works by id).
    Checked alongside: the fades that reached the model are in the product owner's MP4 (brightness follows both ramps);
    the project's only meeting clips use their whole media, so its dissolve refusal is the intended "not enough media".
    Verification: `dotnet build --no-incremental -warnaserror` 0 / 0; `dotnet test` 1967 passed, 2 skipped (UI 368);
    4K with `AIVE_HEAVY_TESTS=1` 88 / 88. The second manual run (S1–S6 in the manual plan) is pending.
  - Second manual run (product owner, 2026-09-30): S1 passed; S2 / S3 — after a split or a faster speed a fade longer
    than the clip stayed stored (500 frames on a shorter part) and the arrows could not lower it (one frame less was
    still longer than the clip, so the edit was refused). That was the accepted D025 §2 rule (scenario 8); the product
    owner changed it: an edit that leaves a clip shorter than a fade cuts the fade to the clip in the same step
    (`EditPlan.ClampFades` from `Validate` — trim, split, re-grid through `BuildCommand`; `SetClipSpeedCommand` carries
    the cuts with its dissolve removals as `Changes`, merged with the next speed changes; typing the first speed back
    restores them, "The dissolve is back" only when a dissolve came back). Files keep loading tick for tick (the
    round-trip gate): a longer fade saved before renders clamped and is cut by the clip's next length edit. Tests:
    `FadeEditTests` (split parts cut, trim cut + undo, move / slower speed unchanged, faster speed cut in one merged step
    with undo / redo, back to the first speed, lowering a cut fade by one frame), `InspectorFadeTests` (the trimmed clip
    shows the cut fade and the arrow lowers it; a longer fade from a file shown without an edit). Mutation: no
    `ClampFades` → 5 failures. The product owner stopped the manual run and asked for the testing to be done by Claude.
  - Real-app run by Claude (2026-10-01, Debug build, both fixtures; driven with UI Automation, real mouse / keys, the
    Windows file dialogs, screenshots, the app log; every input guarded to go only to the editor's window — a first
    attempt sent a few clicks and keys to the browser in front before the guard existed, reported to the product owner).
    Each fixture opened twice through Open (the product owner's situation). Passed: speed 2× / back / Undo / Redo
    (length on the timeline); Fade In typed and kept after reselecting, the band drawn; split inside a ramp (scenario 9:
    left 10 / 0, right 0 / 40, parts side by side, Undo → 40 / 40); speed 4× cuts 40 / 40 to 25 / 25, the down arrow
    24, 23, Undo steps back; 13 (25 frames, zone 3.52–4.52, "Longest that fits here: 51 frames"); 14; 14a; 15; 16 (bars
    moved alone removes, Undo; both moved together carry the zone; far-edge trim stops at 3.52; split inside rejected,
    outside kept; Delete of a clip and of the selected dissolve, Undo); 17 (4× refused with the field back at 1, 2×
    kept; 2× on A removes, Undo brings it back); 20 (Save, reopen: three dissolves of 25, Fade In 12, speed 2×, v3);
    18 export checked independently with ffmpeg — the fade in follows `(k+1)/(F+1)` (luma 24.2 / 66.2 / 117.0 / 125.4
    for frames 0 / 5 / 11 / 12, expected 24.4 / 66.3 / 116.6 / full), the zone blends bars over pattern with pattern
    continuing from its handle, the sound cuts 440 → 880 Hz exactly at 4 s; the Preview's frame at 4.0 s matches the
    MP4's frame 100; playback through the zones without warnings.
    Found and fixed: 13a — typing "99" in Duration (longest 51) left the dissolve at 9 frames, "2,5" at 2: Avalonia's
    NumericUpDown parses the text after every key, so the first digit was already an edit. `Controls/
    CommitNumericUpDown` (every Inspector field) parses only when the input is committed (Enter, leaving the field);
    the arrows still apply at once. Test `FadeViewBindingTests.Text_typed_in_a_field_is_applied_only_when_committed`
    (the real XAML; fails with the old control: 9 frames). In the app afterwards: 99, 2,5 and "ab" leave 30, the
    arrows give 32, Undo 25. Not defects: a click 5 px from a clip's end inside a zone takes the clip's trim handle
    (6 px, by the 10.8 rule); Ctrl+S right after typing in a field is the field's (9.6 rule) — Save works.
    Verification after all fixes: `dotnet build --no-incremental -warnaserror` 0 / 0; `dotnet test --blame-hang` 1973
    passed, 2 skipped (UI 370, Timeline 304); 4K 88 / 88.
  - Product owner (2026-10-01): scenario 8 (changed rule) and the Preview's sound by ear passed.
  - R7 — `docs/EXPORT_MANUAL_TEST_PLAN.md` 1–8, 10–14 run by Claude in the real app (2026-10-01): 13 pass, 0 fail, 9
    not run (optional); results per scenario in that plan's log. Scenario projects written as files (scratch script;
    the hidden track of 4 and the muted track of 5 are model-only, no UI control), everything else through the UI. The
    product owner's own app instance was open meanwhile; the automation was pinned to its own process id. No defect.
    Observed, as before: Cancel in "Replace file?" sets the status "Export cancelled."; "+ Text" on a project whose only
    video track is occupied at the playhead is refused (it needs a free spot on the top track).
  - Minimum clip length (product owner's question: an edge dragged down to "about one pixel"). Defined since Phase 4
    (D008: trims clamp to neighbours, the source and a one-frame minimum): `PlanTrim` clamps to `max(1, the dissolve
    zone part on the other edge)` frames, the target rounded to the nearest frame; `TimelineValidator` rejects a clip
    under one frame or off the grid; the view draws a clip at least `MinWidthPixels` = 2 px wide (one frame at 25 fps and
    50 px/s is 2 px, hence "about a pixel"). Not zoom dependent (the trim works in frames). Checked, no change needed:
    `Timeline.Tests/OneFrameClipTests` (10: both edges at 25 / 23.976 / 29.97 and 2× / 0.25× → exactly one frame on the
    grid, exact undo / redo; fades cut to 1 / 1 — factor 0.25 on that frame; a far-edge trim stops at the dissolve's zone
    part, the cut edge removes it; split refused; save / read back identical; the snapshot shows it on exactly its
    frame), `Export.Tests` (one-frame video at 1× and 2× and a one-frame text with cut fades: every export frame = the
    Preview's), `UI.Tests/TimelineTrimLayoutTests` (dragging past the other edge at 2, 50 and the maximum px/s → one
    frame, width max(2 px, one frame), undo). In the real app: Inspector Duration 00:00:00:01, undo / redo, the MP4 shows
    the clip on frame 0 only.
  - Verification at `ddf45df` (a clean worktree): `dotnet build --no-incremental -warnaserror` 0 / 0; `dotnet test
    --blame-hang` 1988 passed, 2 skipped (Core 448, Timeline 314, Project 319, UI 373, Export 99, Rendering 58, Video 291,
    ExportEndToEnd 86 + 2); 4K with `AIVE_HEAVY_TESTS=1` 88 / 88.
- Step 10.9 and Phase 10 accepted by the product owner (2026-10-01): R7 13 / 13, the one-frame minimum by D008, the
  results above. The temporary Phase 9 build (a worktree of `main` used for R1 / scenario 2) removed. The branch is
  pushed for CI; PR #9 is left as it is (not changed, not closed) and no new pull request is opened without the product
  owner's permission.
  (Historical record of 2026-10-01, no longer a current rule: later the same day the product owner merged PR #9 and
  then PR #10 into `main` — `2e758f1`; see Phase 11.)

## Phase 9 (complete)

Phase 9 — Quality: **complete** (accepted by the product owner on 2026-09-29; closeout `dcb86cb`, last Step 9.10 commit
`f27a4ab`; PRs #7 and #8, merged as `409240b`), branch `feat/phase-9-quality` (from `ab248e5`, `main` after the merge of PR #6).
Scope, steps and acceptance criteria: `docs/DEVELOPMENT_PLAN.md` "Phase 9 — Quality: steps"; decision D024.

### Phase 9 — Quality (complete)

Steps (D024; each accepted by the product owner before the next): 9.1 audit · 9.2 scope formalization ·
9.3 stability & error handling · 9.4 thumbnails + cache · 9.5 waveform · 9.6 hotkeys · 9.7 performance baseline &
optimization · 9.8 polish & cleanup · 9.9 CI / quality gates · 9.10 final verification & closeout.
Constraints: D023 unchanged; L1-c stays open (no MP4 → export canvas tolerance, Step 8.6 unchanged); out of scope
HDR / 10-bit, colour management, export quality presets, bitrate policy, hardware encoding, hardware decoding as a
required optimization, a full audio editor, configurable hotkeys, a large UI redesign.

- Step 9.1 done (2026-09-25) — audit, no change. Baseline on `ab248e5`: `dotnet build --no-incremental` 0 errors /
  0 warnings; `dotnet test` 1494 passed, 2 skipped (4K heavy), 0 failed (Core 380, Timeline 257, Project 259, UI 216,
  Export 78, Rendering 52, Video 185, ExportEndToEnd 67 + 2 skipped); ffmpeg 9.0.1, .NET SDK 8.0.424. Findings:
  - Thumbnails / waveform / cache: not implemented — `IThumbnailService` (DI registration commented out) and
    `IVideoEngine` (thumbnail / audio extraction) declared only; `AppPaths.ProjectCacheFolder` /
    `ProjectThumbnailsFolder` and `MediaAsset.ThumbnailPath` (serialized) exist; the Media Browser shows a colour swatch.
  - Error handling: `ErrorTranslator`; `LoggingBootstrapper` has `Area=Ffmpeg` → `ffmpeg-.log` and `Area=Export`
    sinks, nothing tags events with either; the damaged-project message mentions a backup in the cache folder, but
    `ProjectFileStore` calls `File.Replace` without a backup file.
  - Hotkeys: Ctrl+N/O/S/Shift+S, Ctrl+Z/Y/Shift+Z, Delete/Backspace, S, N, ←/→, Shift+←/→, Space, Home/End,
    Ctrl+= / Ctrl+− (`MainWindow.ShortcutFor`); the playback model plays forward at 1× only (D010/D011).
  - `PlaybackFrame.Picture` / `IsPictureCurrent`: filled by `PlaybackService`, read by no product code; 48 uses in
    8 test files.
  - Tests / CI: 8 xUnit test projects; no coverage tool, no CI, no `Directory.Build.props` / `.editorconfig`;
    ffmpeg tests skip silently without ffmpeg. Gates so far by practice: 0 warnings, full suite, `--blame-hang`,
    mutations, manual plans.
  - Carried from Phase 8: L1-c open; export throughput / memory / handles / Cancel latency not measured; the close
    hang; the single `Project.Tests` hang; the deferred `PlaybackFrame.Picture` cleanup.
- Step 9.2 done (2026-09-25) — scope formalized (documentation only): `DEVELOPMENT_PLAN.md` Phase 9 steps with
  scope, acceptance criteria (PR / QG / M / Impl), out of scope and dependencies; D024; ROADMAP. Awaiting the product
  owner's review.
- Step 9.2 accepted (2026-09-25).
- Step 9.3 — stability & error handling. Audit accepted (2026-09-25); product owner decisions: audio device B (check
  the default device's id at every Play and at the audio restart after a seek, recreate the output when it changed;
  no switch during playback), device failure during playback stays D013 (Stopwatch, sound may stop, the new device
  at the next Play/restart; no automatic recovery); backup A (correct the unused `ErrorTranslator` text, no backup,
  `ErrorTranslator` / `CorruptProjectFileException` kept — possible 9.8 cleanup); New during `ImportManyAsync` out of
  scope (known issue); analysis concurrency limit an implementation detail. Sub-steps, each accepted separately:
  9.3a close hang · 9.3b analysis cancellation + ffprobe termination + same-project reopen · 9.3c analysis concurrency ·
  9.3d FFmpeg diagnostics · 9.3e audio device · 9.3f backup message + final verification.
  - 9.3a done — close hang. Root cause (reproduced with a scratch copy of `Program.Main` and in the real app): the
    host was disposed synchronously (`using var host`) after the Avalonia lifetime had ended; `Host.Dispose` blocks on
    the services' async disposal, and `PlaybackService.DisposeAsync` posted its continuations (pipelines → readers →
    ffmpeg processes) to the `AvaloniaSynchronizationContext` of the stopped dispatcher — a deadlock whenever
    decoders were open. Fix: `MainWindowViewModel.PrepareToCloseAsync`, once closing is agreed, awaits
    `PreviewViewModel.ReleasePlaybackAsync` (stops polling, `IPlaybackService.DisposeAsync`) on the UI thread before
    the window closes; `PlaybackService` releases once (later calls return the same task) and is inert from the first
    line of the release (snapshots, Play, Pause, Seek ignored — no decoder or ffmpeg process can open again, also while
    the release is in progress); `Program.Main` clears the dead synchronization context before the host's disposal
    (defensive only). Tests: `Timeline.Tests/Playback/PlaybackReleaseTests` (3), `UI.Tests/CloseReleaseTests` (2).
    Mutations: no guard in `UpdateSnapshot` → 2 failures, in `SeekAsync` → 2, release not once → 1, shell not
    releasing → 2, preview polling after release → 1; the `Pause` guard is redundant (the release sets Paused first),
    not caught. Real app (UI Automation, a saved project with one video with sound): closing idle, playing, paused,
    stopped and after an export exits in 0.1 s, "Shutting down." logged, no ffmpeg left; with the fix alone (no
    safeguard) the same; with neither change the app hangs (control). Full suite with `--blame-hang`: 1499 passed,
    2 skipped (4K), 0 failed.
  - 9.3a accepted (2026-09-25).
  - 9.3b done — analysis generations, ffprobe termination, same-project reopen. `MediaAnalysisCoordinator`: a
    cancellation generation per project, replaced on `IProjectService.ProjectChanged` (New / Open / Recover all go
    through `Replace`, on the UI thread, before the new project's media are queued); the generation's token goes to
    `IMediaAnalysisService.AnalyzeAsync`; after the probe a cancelled generation's result is dropped whatever it is —
    no asset change, no `MediaAssetsChanged` (results are applied on the UI thread, so a result either belongs to the
    current project or is dropped). `RefreshDisplaySize` the same. The in-flight guard is per asset object
    (reference equality) instead of per id: the reopened project's assets (same ids, new objects) are analysed again
    — before, they were skipped as duplicates and stayed Pending for good (reproduced with a scratch program: now the
    reopened asset completes, the old result is dropped). `FfprobeMediaAnalysisService`: on cancellation, timeout or any
    other exit before ffprobe ended, the process tree is killed and awaited (up to 5 s) — before, only the `Process`
    object was disposed and ffprobe kept running; the timeout is an internal property (tests). Normal results and the
    JSON parsing are unchanged; no concurrency limit (9.3c). Tests: `UI.Tests/AnalysisGenerationTests` (11: New / Open /
    Recover / same-project reopen / orientation refresh of a replaced project — each with a probe that honours the
    cancellation and one whose result arrives after the switch — plus a refresh of the current project), 
    `Video.Tests/FfprobeTerminationTests` (2: cancellation and timeout end a hanging fake ffprobe and its child, in the
    media collection like the other ping-counting tests). Mutations (all caught): guard by id → 2 failures, no
    generation check on apply → 6, generation never cancelled → 10, refresh without the check → 1, token not passed to
    the probe → 6, ffprobe not ended → 2. `UI.csproj` gained `InternalsVisibleTo UI.Tests` (the coordinator's
    `IdleAsync` test hook). Full suite with `--blame-hang`: 1512 passed, 2 skipped (4K), 0 failed; build 0 warnings.
    Real app: open, play, close as in 9.3a — clean exit, nothing left running.
  - 9.3b accepted (2026-09-25).
  - 9.3c done — bounded analysis concurrency. `MediaAnalysisCoordinator.MaxConcurrentAnalyses = 4` (implementation
    detail, not configurable): a `SemaphoreSlim` slot is taken before the probe and held for the whole analysis, whose
    ffprobe runs (stream probe, then the orientation probe) are sequential — so at most 4 ffprobe processes run;
    orientation refreshes after Open share the slots. Waiting assets stay `Analyzing` (no new status), in queue order.
    The wait takes the generation token, so a replaced project's queued analyses end at once; after getting a slot an
    analysis checks its generation again before probing (found by a test: a slot freed by a cancelled analysis could
    reach a still-registered old waiter during `Cancel()` and start a probe for the replaced project). The slot is
    released in `finally`, only if taken. ffprobe's timeout starts inside the probe, i.e. after the slot. Choice of 4
    (scratch measurement, 24 generated files in the OS cache, 16 cores): 1 → 788 ms, 2 → 463, 4 → 312, 8 → 232, 24 →
    187 ms — beyond 4 the gain is small, while more processes compete with playback decoding and, on slow disks or
    shares, with each other for the 20 s timeout. Tests: `UI.Tests/AnalysisConcurrencyTests` (5: 25 queued → at most 4
    at once, all Completed with their own result; slots refilled over three rounds; cancel with 16 waiting — both
    probe behaviours — the waits end at once, no old probe starts, the next project completes, no slot lost;
    orientation refreshes share the limit), `Video.Tests/AnalysisConcurrencyIntegrationTests` (1, real
    `FfprobeMediaAnalysisService` with a scripted ffprobe whose orientation probe hangs: 6 analyses → exactly 4
    hanging ffprobe at once, the first 4 end after one timeout, the last 2 after two — the timeout counts from the
    slot —, all Completed with unchanged metadata, nothing left running; `Video.Tests` now references UI). Mutations
    (all caught): no limit → 5 UI failures and the real-ffprobe test (6 at once), wait not cancellable → 1, no check
    after the slot → 1, slot not released on a cancelled analysis → 2. Full suite with `--blame-hang`: 1518 passed,
    2 skipped (4K), 0 failed; build 0 warnings; analysis tests 10 × and the ffprobe tests 3 × in a row green.
  - 9.3c accepted (2026-09-25).
  - 9.3d done — FFmpeg / ffprobe diagnostics. Routing: one rule, `LogArea.ForSource` (Infrastructure), applied by an
    `AreaEnricher` that replaced the fixed `Area=App` property: sources `AiVideoEditor.Video.*` and the ffmpeg / ffprobe
    locators are `Area=Ffmpeg`, everything else `App`; an explicit `Area` (e.g. a scope) is kept. `ffmpeg-*.log` takes
    `Area=Ffmpeg`, the application log now excludes it (no duplicates; format unchanged); `errors-*.log` still collects
    errors of any area; `export-*.log` untouched (nothing writes to it). `LoggingBootstrapper.CreateLogger(folder)`
    overload for tests. `FfmpegProcess` (decoders and the export encoder): the command line at Debug when it starts (a
    start failure as a Warning), and one entry when stderr closes — Debug for a normal exit or when the app ended it
    (flag set before the kill in `DisposeAsync`: seek, end of playback, cancelled export, closing), Warning with the
    command line, exit code and the unconsumed stderr lines when it failed on its own. The decoder's and encoder's own
    Debug lines no longer repeat the command line. `FfprobeMediaAnalysisService`: `-v quiet` → `-v error` (stdout stays
    the JSON; stderr collected as it arrives, bounded to 4000 chars); Debug command line; a non-zero exit is a Warning
    with command line, exit code and stderr (then an internal `FfprobeFailedException`, so `AnalyzeAsync` doesn't log
    it twice); the timeout is its own Warning (with stderr so far); cancellation only Debug. Analysis outcomes and
    messages unchanged. `ExecutableLocator` messages unchanged, routed by their category. Tests:
    `Video.Tests/FfmpegDiagnosticsTests` (12: routing into the real sinks of a temporary folder — Video, locator and
    explicitly tagged events only in `ffmpeg-*.log`, others only in `app-*.log`, errors log unchanged, no export log;
    locator found / not found; a real failed ffmpeg in the ffmpeg log file with quoted command line, exit code and
    stderr; `FfmpegProcess` normal run → Debug only, own failure → one Warning with the data, ended by the app → Debug
    only; ffprobe failure (exit 3 + stderr), timeout, cancellation told apart; the real ffprobe's reason for a damaged
    file reaches the log; the real ffprobe with `-v error` gives the generated file's exact metadata). Mutations (all
    caught): no source routing → 4, ffmpeg events also in the app log → 4, app kill not recognised → 1, `-v quiet`
    again → 3, cancellation as a Warning → 1, timeout not a Warning → 1, failed exit not reported → 2. Real app
    (open → export → close): `ffmpeg-20260925.log` got the locator line, 6 ffmpeg command lines (decoders, both
    encoder passes), 4 normal exits, 2 "ended by the app", no warning; none of these in the application log. Full
    suite: 1 plain run with 1 failure in `Project.Tests` (not captured; the project references only Core and Project,
    which Step 9.3 doesn't touch), then 40 isolated `Project.Tests` runs and 8 full runs (1532 tests each) all green —
    recorded under the watched `Project.Tests` concern; build 0 warnings.
  - 9.3d accepted (2026-09-25).
  - 9.3e done — audio device (option B). `IAudioEndpoints` (Audio, internal; only `DefaultRenderDeviceId()` and
    `Open(deviceId, latency)` → an `IWavePlayer` that is also an `IWavePosition`), production `WasapiEndpoints`
    (`MMDeviceEnumerator` default render / multimedia endpoint id, `WasapiOut` on `GetDevice(id)`). `WasapiAudioOutput`
    asks for the default device at every `TryStart` — Play and the audio restart after a seek (the service's existing
    paths, `PlaybackService` unchanged) — and compares endpoint ids (ordinal, case-insensitive; names never used): the
    same id keeps the open output, another id (default changed, or the old device removed) closes the old output and
    opens one on the new default; no default device or one that can't be opened fails the start as before (the service
    plays on the Stopwatch). No switch during playback, no device notifications; a device lost while playing keeps D013
    (`HasFailed` → Stopwatch without a jump, silent until the next Play, which opens the default of that moment). The
    clock stays cumulative across a change of device. Logging names the device by id (the name is no longer looked up).
    Tests: `Video.Tests/AudioDeviceChangeTests` (12, fake endpoints and outputs — no real device is added, removed or
    switched: reuse on the same default; recreate after a change, old output closed once and never replayed; id
    compared by id (other letter case = same, another id = different); clock across a change; no default / unopenable
    default → start fails, nothing leaked; each output disposed exactly once; with `PlaybackService`: seek while playing
    after a change → new device, position from the seek; seek without a change → same output; device removed while
    playing → Stopwatch without a jump, nothing switches; next Play after a loss opens the current default (another or
    the same device), the failed output closed and never reused; unopenable new default → Stopwatch as before).
    `WasapiAudioOutputDeviceTests` (real device, production endpoints) and `AudioPlaybackServiceTests.
    DeviceFailure_FallsBackToTheStopwatch_WithoutAJump` still green. Mutations (all caught): default not compared → 4,
    always recreate → 3, old output not closed → 5, case-sensitive id → 1. Full suite with `--blame-hang`: 1542 passed,
    2 skipped (4K), 0 failed; build 0 warnings. Real app (real device): Play → Pause → Play opened the device once, by
    its endpoint id. Not verified on hardware: an actual default-device change or unplugging during playback (would need
    changing the system's devices) — covered only by the fake-device tests; a manual check belongs to the Phase 9
    manual test plan.
  - 9.3e accepted (2026-09-25).
  - 9.3f done — damaged-project message and closeout of 9.3. `ErrorTranslator`'s text for `CorruptProjectFileException`
    was "This project file appears to be damaged and couldn't be opened. A backup may be available in the project's
    cache folder." — a backup the app never makes (the translator is unused; what users see on Open is the
    `ProjectFileException` of `ProjectSerializer`, "The project file is damaged and can't be opened (reason).", which
    never promised one). Now: "This project file is damaged or can't be read, so the project couldn't be opened." No
    backup mechanism; `ErrorTranslator` / `CorruptProjectFileException` kept (possible 9.8 cleanup). Tests:
    `Video.Tests/ErrorTranslatorTests` (1: exact text, no "backup / cache / recover / restore / copy", the detail kept
    for the log; restoring the old text fails it), `Project.Tests/DamagedProjectMessageTests` (2: opening an unreadable
    and an incomplete `project.json` gives the damaged message without any backup promise). Documentation: D024
    "Refined in Step 9.3" (the decisions of 9.3a–f); `docs/PHASE9_MANUAL_TEST_PLAN.md` created with the 9.3 scenarios
    (close cases, analysis during New / Open / reopen, many imports, diagnostics, damaged project, audio device change
    and removal — the last four hardware ones manual-only, not executed); `docs/EXPORT_MANUAL_TEST_PLAN.md` no longer
    calls the close hang a known issue; DEVELOPMENT_PLAN / ROADMAP step status. Verification: see "Step 9.3 closeout".
  - Step 9.3 closeout (2026-09-25): 9.3a–f done, each sub-step accepted except 9.3f (awaiting, with the whole step).
    Residual, not fixed by 9.3: New while `ImportManyAsync` checks the picked files adds them to the new project (known
    issue, out of scope); the `Project.Tests` hang (Phase 8) / single unidentified failure (9.3d) — watched, no
    workaround; a real default-device change and a real device removal were not tried on hardware (manual-only
    scenarios 14–17 of the Phase 9 manual plan); `MediaAnalysisCoordinator` still relies on the captured UI
    synchronization context (its results are applied there — also what makes the 9.3b generation check race-free).
- Step 9.3 accepted and closed (2026-09-25), committed as `3006785`.
- Step 9.4 — thumbnails + cache. Audit accepted (2026-09-25); product owner decisions: PO-1 saved project cache
  `<project>/cache/thumbnails/`; PO-2 unsaved project `%LOCALAPPDATA%\AiVideoEditor\cache\unsaved\<projectId>\thumbnails\`;
  PO-3 source time `T = min(⌊Duration / 10⌋, 5 s)` in ticks, D009 decides the frame; PO-4 at most 2 thumbnail
  generations at once (fixed); PO-5 `MediaAsset.ThumbnailPath` kept for compatibility, never used or filled
  (`project.json` unchanged); PO-6 `<project>/cache/thumbnails` is the one cache path — the competing
  `AppPaths.ProjectThumbnailsFolder` (`<project>/thumbnails`) is fixed or removed within 9.4. Constraints: D009 selects
  the frame (no `-ss` / `select` / `thumbnail` filters), `IVideoDecoder` + `SourceFrameSelector` reused, playback and
  export never read the cache, cache hits take no slot and start no ffmpeg, a damaged cache file is a silent miss,
  internal binary format (magic / version / size + BGRA, no PNG), 160 × 90 bound. Sub-steps, each accepted separately:
  9.4a service and cache core · 9.4b cache location · 9.4c thumbnail queue · 9.4d Media Browser UI · 9.4e closeout.
  - 9.4a done — thumbnail service and cache core (no UI, no cache location, no queue). Core `IThumbnailService`
    replaced (the unused `GetOrCreateThumbnailAsync → path` contract): `TryGetCached(asset, cacheFolder)` (no decoding;
    online media only a thumbnail matching the file as it is now, offline media — marked missing or file gone — the
    last one cached without looking at the source) and `GetOrCreateAsync(asset, cacheFolder, ct)` (hit, or decode +
    atomic write; null for audio, unanalysed or failed analysis, offline, or an undecodable source; cancellation
    throws); `Thumbnail` (width, height, packed BGRA). Media `ThumbnailService`: `SourceTime(metadata)` =
    `min(⌊Duration.Ticks / 10⌋, 5 s)`; decode request = the sample point T (ticks from `StartTime`), nominal rate,
    160 × 90, software, `StrictEnd`; the first frame, then forward while the next frame `IsAtOrBefore` T — D009's
    last-at-or-before with hold-first / hold-last; frames packed. Cache file `{assetId:N}-{size:x}-{lastWriteUtcTicks:x}
    -v{rule version}.thumb` = `AIVT` + format version + width + height (little-endian) + BGRA; `TryRead` rejects
    anything else (miss); write to a temporary name + move, older files of the asset removed afterwards; a failed
    write only costs the cache. No ffmpeg specifics in the service. `Video.Tests` references Media (and Media gives it
    `InternalsVisibleTo`). Tests: `Video.Tests/ThumbnailServiceTests` (35 with theory rows, fake decoder: miss →
    decode + cache with the request checked, later hits and `TryGetCached` never decode; size, last-write time and rule
    version changes are misses that replace the old file; nine kinds of damaged cache files are misses and are
    repaired; atomic write, unwritable cache; offline with a cache → the cached one, never decoded, also for a file
    gone during the session; offline without a cache, audio, pending and failed analysis → none, not decoded;
    undecodable source; cancellation; the T rule incl. floor and cap; frame choice at exact boundaries, one tick
    before, a 3-frame clip, T after the last frame, a start time of 1.4 s; an image), `Video.Tests/
    ThumbnailIntegrationTests` (10, real ffmpeg, the expected frame from the generation recipe + D009: CFR 25 and
    29.97, VFR, jittered timestamps, MPEG-TS with a container start time, H.265 — all 160 × 90; a hit starts no ffmpeg;
    a 3-frame clip → frame 0, video ending at 0.2 s in a 10 s file → its last frame; a 320 × 240 image → 120 × 90; a
    video with a −90° display matrix comes out portrait with its left half on top). Mutations (all caught): no D009
    advance → 6, T = Duration/5 → 21, start time ignored → 2, size or time missing from the key → 1 each, missing flag
    ignored → 1, audio decoded → 1, older files kept → 3, hardware decoding → 1, no length check → 3. Full suite with
    `--blame-hang`: 1590 passed, 2 skipped (4K), 0 failed; build 0 warnings. `AppPaths` untouched (9.4b).
  - 9.4a accepted (2026-09-25), committed as `119adcd`.
  - 9.4b done — cache location in the project's life. Core `IThumbnailCacheLocation` (`CurrentFolder`, `Changed`,
    `CleanUpUnsavedAsync`); Project `ThumbnailCacheLocation`: saved → `<project>/cache/thumbnails` (`SavedFolder`),
    unsaved → `<unsaved root>/<projectId:N>/thumbnails`; the folder follows `IProjectService.Current` at every read.
    Hooks into the existing flow only: `ProjectChanged` (New / Open / Recover — a recovered project keeps its id, so an
    unsaved one finds its thumbnails, a saved one uses its folder) and `ProjectSaved` (first Save / Save As to another
    folder: the `*.thumb` files are carried over on the thread pool — moved out of the unsaved folder, which is then
    removed if empty; copied from another project folder, which keeps its cache; any failure is logged and only means
    regeneration — never affects the save). Carry-over into a folder that already has thumbnails (product owner option
    C, after a review of Save As over an earlier copy of the same project — same asset ids, so an offline asset could
    have shown an older variant), refined after a second review (several source variants of one asset used to be
    carried in file-name order, the last one winning — an outdated one when the current name sorts first, e.g. a size
    of 9 → 16 bytes, `-9-` / `-10-` — and a move then deleted both sources): the source files are grouped by asset
    (file name prefix before the first '-'); per group one current variant is chosen — the latest `LastWriteTimeUtc`
    (the order the service's offline lookup uses; format validity isn't checked here, Project doesn't reference
    Media), on a tie the ordinally last name; if any variant's time can't be read the group is skipped and logged. The
    chosen file is copied with overwrite; only after that copy succeeded are the asset's other thumbnails in the
    target removed (prefix `<assetId>-`) and, for a move, all of the asset's source variants deleted; a failed copy
    removes nothing of that asset anywhere; files of other assets and foreign files stay; the target folder is never
    cleared. Startup cleanup: `ProjectFileWorkflow.
    StartSessionAsync` (optional constructor dependency) runs `CleanUpUnsavedAsync` before the recovery offer: removes
    unsaved folders named by a project id without a recovery file (`RecoveryStore.PathFor`), keeps the current
    project's and anything not named by an id; best effort. `AppPaths`: `ProjectThumbnailsFolder` (`<project>/thumbnails`)
    removed, `UnsavedThumbnailCacheRoot` (`%LOCALAPPDATA%\AiVideoEditor\cache\unsaved`, not created) added;
    `ProjectCacheFolder` documented as the parent of the thumbnails folder. DI (App): `IThumbnailService` →
    `ThumbnailService`, `IThumbnailCacheLocation` → `ThumbnailCacheLocation(projects, RecoveryStore,
    AppPaths.UnsavedThumbnailCacheRoot)`. Comments of `Project.ProjectFolderPath` and `MediaAsset.ThumbnailPath` (unused,
    PO-5) corrected; no model or format change. A Save As over a folder that held an unrelated project leaves that
    project's thumbnail files there; they are never read (named by other asset ids). Tests:
    `Project.Tests/ThumbnailCacheLocationTests` (19: unsaved folder, nothing created by asking; unsaved projects never
    share; Open → `cache/thumbnails`, no `<project>/thumbnails`; Recover unsaved / saved; first save switches and moves,
    nothing of it in `project.json`; saving again changes nothing; Save As copies and the old project keeps its cache;
    a failing carry-over doesn't break the save and loses nothing; a carried file replaces a same-name target file;
    after the carry-over each asset has only its current thumbnail, other assets and foreign files untouched; a file
    that can't be carried (locked target) stays in the source and the target isn't cleaned for it; two source variants
    of one asset with different times — the current one sorting first and last by name — : a move carries only the
    latest and removes both sources, a copy from a saved cache carries only the latest and leaves the source as it was;
    a failed copy keeps every source variant and doesn't clean the target for that asset; an unreadable variant time
    keeps the whole asset where it is while other assets are carried; cleanup keeps
    recoverable, open and foreign folders and removes orphans; cleanup without a cache),
    `UI.Tests/StartupThumbnailCleanupTests` (1: startup removes the
    orphan, the recovered project uses and keeps its folder), `UI.Tests/ThumbnailCompositionTests` (2: the app's
    `AddAiVideoEditor` resolves both services, one singleton, the unsaved folder under `AppPaths`; `AppPaths` has no
    `ProjectThumbnailsFolder`). `UI.Tests` references App for the DI test (`Video.Tests` can't: App brings the Project
    namespace, which clashes with its `Project` type names). Mutations (all caught): saved cache at `<project>/thumbnails`
    → 5, one unsaved folder for all → 3, no carry-over → 2, cleanup ignoring recovery files → 1, Save As moving the old
    cache → 1, cleanup removing the open project's cache → 1, no cleanup at startup → 1; carry-over (option C): same
    name skipped → 1, older variants kept → 1, other assets removed too → 2, source removed before the copy → 3, target
    cleaned after a failed copy → 1; per-asset choice: oldest variant → 3, first by name → 1, last by name (the former
    order) → 3, a variant picked despite an unreadable time → 1, a move deleting only the carried variant → 1, sources
    removed before the copy → 6. Full suite with `--blame-hang`: 1612 passed, 2 skipped (4K), 0 failed; build 0 warnings. Real app: start, open, close clean, no
    warnings; nothing created in the project folder (no thumbnails are made yet — 9.4c/d).
  - 9.4b accepted (2026-09-28), committed as `79e6359`.
  - 9.4c done — `ThumbnailCoordinator` (UI/Services): makes and keeps the current project's thumbnails between the
    media, `IThumbnailService` and the UI (no bitmaps — 9.4d). Requests on `MediaAssetsChanged` (and at start) for
    video / images with completed analysis (made) and for offline media (a cached one only, never decoded); audio,
    pending and failed analysis get nothing — analysis stays `MediaAnalysisCoordinator`'s. Generations: one per project,
    replaced on `ProjectChanged` (New / Open / Recover), the old one cancelled; a cancelled generation's result is never
    stored and raises no event, also when its work ended after the switch (applied on the caller's context — the UI
    thread — like the analysis). Once per asset id and generation (in work, done or without a thumbnail — a failure
    isn't retried until the next project). Cache read (`TryGetCached`) first, on the thread pool, without a slot; a
    miss takes one of `MaxConcurrentGenerations = 2` slots (PO-4) — the wait ends with the generation — and runs
    `GetOrCreateAsync` on the thread pool. The cache folder is read from `IThumbnailCacheLocation` per request: Save /
    Save As change it for later requests and start no new generation. `ThumbnailReady` (asset id) + `Get(assetId)`
    for 9.4d. `ShutdownAsync` cancels everything and waits (≤ 5 s); `MainWindowViewModel.PrepareToCloseAsync` calls it
    after releasing playback (optional constructor dependency). DI: singleton. Tests: `UI.Tests/ThumbnailCoordinatorTests`
    (13, fake service counting concurrent makes, real project service: at most 2 at once and every asset its own
    thumbnail with one event each; one asset handled once over repeated media changes, also after it is ready; a cache
    hit takes no slot and is never made; eligibility incl. offline with / without a cache and an analysis completing
    later; a failing and an undecodable asset don't stop the others and aren't retried; a new project cancels the old
    work — service noticing the cancellation or finishing anyway — and publishes nothing of it; waits of the old project
    end at once, the new project is handled, no slot lost; a slot freed while the old project is cancelled starts no
    work for it; reopening a project handles its assets again (cache hit); shutdown cancels, waits and publishes
    nothing, nothing starts afterwards; closing the main window shuts the work down; a new cache folder is used for
    later requests without starting over); 10 × in a row green. Mutations: no limit → 6, no dedup → 3, cache hit
    taking a slot → 1, stale result published → 2, old generation not cancelled → 3, slot wait not cancellable → 1,
    shutdown not cancelling → 2, folder not read per request → 1, offline media decoded → 1, window close not shutting
    down → 1; the generation check after getting a slot is not caught (0 of 5): unlike 9.3c the work runs behind
    `Task.Run` and SemaphoreSlim hands a freed slot over asynchronously, so the waits are always cancelled before a slot
    of the cancelled project reaches them — a defensive check. Full suite with `--blame-hang`: 1625 passed, 2 skipped
    (4K), 0 failed; build 0 warnings. Real app (a saved project with one video): first open made one thumbnail
    (`cache/thumbnails/<id>-…-v1.thumb`, 57 616 B = 16 + 160 × 90 × 4; one 160-bound decode in `ffmpeg-*.log`), the
    reopen decoded nothing (cache hit); close clean, no ffmpeg left.
  - 9.4c accepted (2026-09-28), committed as `b6ca02a`.
  - 9.4d done — Media Browser shows thumbnails. `MediaBrowserItemViewModel.Thumbnail` (Core `Thumbnail`, null = the
    kind's colour tile) + `HasThumbnail`; `MediaBrowserViewModel` (optional `ThumbnailCoordinator`, injected by DI) gives
    rebuilt rows `coordinator.Get(asset.Id)` and updates a row on `ThumbnailReady` (the coordinator only reports the
    current project). View: the 56 × 32 colour tile stays as background/placeholder, an `Image` (`Stretch=Uniform`) over it
    bound through `UI/Rendering/ThumbnailBitmapConverter` — BGRA → `WriteableBitmap` with the Preview's `FrameBitmap`,
    one bitmap per `Thumbnail` instance (`ConditionalWeakTable`), so the rows rebuilt on every media change reuse it. No
    layout redesign. Tests: `UI.Tests/MediaBrowserThumbnailTests` (3: a row gets its thumbnail when ready and keeps the
    same instance after a rebuild; audio and offline without a cache keep the tile, offline with a cache shows it;
    another project starts without the previous thumbnails), `Rendering.Tests/ThumbnailBitmapConverterTests` (2: size
    and exact BGRA pixels incl. alpha; same thumbnail → same bitmap, null → none). Mutations (all caught): ready events
    ignored → 3, rebuilt rows losing the thumbnail → 1, a new bitmap per rebuild → 1. Full suite with `--blame-hang`:
    1630 passed, 2 skipped (4K), 0 failed; build 0 warnings. Real app: the opened project's video shows its thumbnail in
    the Media Browser (screenshot checked).
  - 9.4d accepted (2026-09-28), committed as `197e99e`.
  - 9.4e done — closeout of 9.4 (documentation only, plus one comment). D024 "Refined in Step 9.4": PO-1–PO-6 and
    option C of the carry-over, the interface (Core `IThumbnailService`, Media implementation over `IVideoDecoder` +
    `SourceFrameSelector`, `IVideoEngine` not used), cache key and format, location, queue, Media Browser, and what is
    left as it is. `docs/PHASE9_MANUAL_TEST_PLAN.md`: section "Step 9.4" (scenarios 18–30: thumbnails appear,
    deterministic frame, reopen from the cache, changed source, damaged cache, offline with / without a cache, unsaved
    project and first Save, Save As, recovery and startup cleanup, New / Open and close while thumbnails are made, a
    portrait video, playback / export untouched) and the status "app 9.4". `docs/DEVELOPMENT_PLAN.md`: 9.3 marked
    accepted, 9.4 done with the chosen rule, key, location and interface noted per item (offline media refined: its
    cached thumbnail, if any). `ROADMAP.md` "Current". `ARCHITECTURE.md`: media pipeline no longer calls `IVideoEngine`
    the thumbnail interface; new section "Thumbnails (Phase 9 Step 9.4)"; verification note. `README.md`: the lines
    that called thumbnails future work (`Video/`, `Media/`, "FFmpeg behind Core interfaces"). `IVideoEngine`'s comment no
    longer reserves it for thumbnails. Not touched: other stale README lines (Export "Empty" / "not implemented yet") —
    not 9.4's; a 9.8 / 9.10 item.
  - Step 9.4 closeout (2026-09-28): 9.4a–e done, 9.4a–d accepted, 9.4e awaiting with the whole step. Verification:
    `dotnet build --no-incremental` 0 errors / 0 warnings; full suite with `--blame-hang`: 1630 passed, 2 skipped (4K),
    0 failed (Core 380, Timeline 260, Project 280, UI 253, Export 78, Rendering 54, Video 258, ExportEndToEnd 67 + 2);
    the 85 thumbnail tests (`~Thumbnail` in UI 19, Video 45 incl. 10 with real ffmpeg 9.0.1, Project 19, Rendering 2)
    11 × in a row green; parity suite unchanged. Real app: start → close window clean (67 ms, no ffmpeg left, no
    errors); with media, the 9.4c / 9.4d checks (one decode on first open, none on reopen, thumbnail shown). The formal
    manual run of scenarios 18–30 is Step 9.10's. Residual (D024 "Left as they are"): no cache limit / eviction; a
    failed thumbnail retried only with the next project; media coming back online not re-checked; an unrelated
    project's thumbnail files left in a Save As target; the defensive post-slot generation check unreachable by
    mutation.
- Step 9.4 accepted and closed (2026-09-28): 9.4d committed as `197e99e`, 9.4e as `e666b48`.
- Step 9.5 — waveform. Audit (2026-09-28): no waveform code (only a mention in `Audio/ModuleInfo.cs`). Building
  blocks: Core `IAudioDecoder` / `FfmpegAudioDecoder` (48 kHz stereo float, exact `FirstSampleIndex`; from source
  position 0 one ffmpeg run from the file's start), `AudioPlacement` / `AudioTiming` (the exact timeline ↔ source
  sample mapping at any speed, D022), `PlaybackSnapshotBuilder`'s audible sources (`AudioClip`; `VideoClip` whose media
  has an `AudioCodec`; clips on muted tracks left out, muted clips kept at zero gain), clip volume 0–200 % linear and
  mute (Inspector), track mute (model only, no UI); timeline clips are 36 px `Border`s with a label, zoom 2 px/s –
  40 px/frame (2400 px/s at 60 fps) — a long clip is millions of pixels wide at the top zoom, so the display must draw
  only what is visible; the 9.4 cache location (`ThumbnailCacheLocation`) handles `*.thumb` in `cache/thumbnails` only.
  Product owner decisions (2026-09-28, all as proposed): PO-W1 video clips with sound show a waveform too, in the lower
  part of the clip; PO-W2 height linear in the clip's volume (200 % reaches the clip's edge), a muted clip or track
  dimmed with the same shape, envelope `max(|L|, |R|)` on a linear scale; PO-W3 waveforms are made only for media used
  by a clip on the timeline (not at import); PO-W4 `<project>/cache/waveforms` and
  `%LOCALAPPDATA%\AiVideoEditor\cache\unsaved\<projectId>\waveforms`, the thumbnails' life cycle (first Save moves,
  Save As copies, startup cleanup) and key, at most 2 made at once, separate from thumbnails; PO-W5 (2026-09-28, after
  9.5a) offline media: the timeline may show a waveform cached earlier in `cache/waveforms`, never decoding or making
  one; without a cached one it shows none (refines the plan's "offline shows no waveform"). Sub-steps, each accepted separately: 9.5a peak service and
  cache core · 9.5b cache location · 9.5c waveform queue · 9.5d timeline display · 9.5e closeout.
  - 9.5a done — waveform service and cache core (no UI, no cache location, no queue, no DI registration yet — as
    9.4a). Core `IWaveformService` (`TryGetCached(asset, cacheFolder)` never decodes; `GetOrCreateAsync(asset,
    cacheFolder, ct)`) and `Waveform` (samples per peak, sample count, one byte peak per started group of source
    samples; `ToPeak` = `⌈|a|·255⌉` capped at 255 — rounded up so any sound is visible; `MaxPeak(from, to)` over the
    groups a source range touches, 0 outside `[0, SampleCount)` — for the display). Media `WaveformService`: the file's
    audio decoded once by `IAudioDecoder` from source position 0, 1×, `StrictEnd`, the file's start time as origin;
    samples placed by the stream's `FirstSampleIndex` (before 0 dropped, a later start leaves silent groups); peak =
    `max(|L|, |R|)` per 256 samples (187.5 per second); the waveform ends where the audio ends. Media: audio files and
    video with an `AudioCodec`, analysis completed; images, silent video, pending / failed analysis → none, not
    decoded; offline (marked missing or file gone) → the last cached one, never decoded. A decode failure (also midway)
    → none, nothing cached; cancellation throws. Cache file `{assetId:N}-{size:x}-{lastWriteUtcTicks:x}-v1.peaks`:
    `AIVW` + format version + samples per peak + sample count (little-endian) + peaks; anything else is a miss
    (repaired). The cache key, the atomic write and the offline lookup moved from `ThumbnailService` into
    `Media/Caching/SourceFileCache` and are used by both services (thumbnail behaviour unchanged — its 45 tests green).
    Test fake: `FakeAudioSource` got an optional `Shape` (sample index → L, R). Tests: `Core.Tests/WaveformTests` (15:
    peak count, validation, the peak scale incl. rounding up, capping and NaN, `MaxPeak` over groups / edges / empty
    ranges), `Video.Tests/WaveformServiceTests` (29 with theory rows, fake decoder: peaks of both channels per group
    incl. a partial last group; the decode request; samples before the start dropped; a later stream start; empty
    audio; which media; hit / miss / size / time / rule version; thumbnails and other assets left alone; nine kinds of
    damaged files repaired; offline with / without a cache, a file gone during the session; open and midway failures;
    cancellation; an unwritable cache), `Video.Tests/WaveformIntegrationTests` (4, real ffmpeg 9.0.1: PCM tones —
    silence, 0.5 left / 0.2 right, 0.8 right only — exact per group; AAC in MPEG-TS starting at 10 s — the onset
    within 8 groups of 1 s; a video with sound; a silent video never decoded; a hit starts no ffmpeg). Mutations (all
    caught): no start time → 2, stream start ignored → 2, left channel only → 4, peak rounded down → 7, not strict → 1,
    no cache read → 2, offline decoded → 3, silent video decoded → 2, older files kept → 4, no length check → 2,
    `MaxPeak` missing the last group → 1. `dotnet build --no-incremental` 0 errors / 0 warnings; full suite with
    `--blame-hang`: 1678 passed, 2 skipped (4K), 0 failed (Core 395, Timeline 260, Project 280, UI 253, Export 78,
    Rendering 54, Video 291, ExportEndToEnd 67 + 2). No real-app check: nothing user-visible yet (9.5d).
  - 9.5a accepted (2026-09-28), committed as `732f0a7`.
  - 9.5b done — waveform cache location and life cycle (PO-W4). Core: `IMediaCacheLocation` (`CurrentFolder`,
    `Changed`, `CleanUpUnsavedAsync` — the former members of `IThumbnailCacheLocation`), `IThumbnailCacheLocation` and
    the new `IWaveformCacheLocation` derive from it (consumers and fakes unchanged). Project: the logic of 9.4b's
    `ThumbnailCacheLocation` moved unchanged into the abstract `MediaCacheLocation` (kind folder, file pattern, log
    name); `ThumbnailCacheLocation` (`thumbnails`, `*.thumb`) and `WaveformCacheLocation` (`waveforms`, `*.peaks`) are
    its two kinds — saved `<project>/cache/<kind>`, unsaved `<unsaved root>/<id>/<kind>`, carry-over on the first Save
    (move) / Save As (copy, one current variant per asset), each kind touching only its own folder and files. Two
    changes of the shared code, so the kinds don't disturb each other: a move removes the unsaved `<id>` folder only
    once nothing else is left in it (was: once the thumbnails folder was empty — same result with one kind), and the
    startup cleanup removes an orphan's kind folder and then the `<id>` folder if empty (was: the whole `<id>` folder).
    `ProjectFileWorkflow.StartSessionAsync` also cleans up the waveform cache (optional constructor dependency, after
    the thumbnails', before the recovery offer). DI (App): `IWaveformService` → `WaveformService`,
    `IWaveformCacheLocation` → `WaveformCacheLocation(projects, RecoveryStore, AppPaths.UnsavedThumbnailCacheRoot)`
    (the unsaved root of both kinds; name kept, comments of `AppPaths` updated). Tests: `Project.Tests/
    WaveformCacheLocationTests` (12, both locations side by side: unsaved folder next to the thumbnails', nothing created;
    Open; Recover unsaved / saved; the first save moves each kind into its own folder and removes the `<id>` folder;
    each kind carries only its own files; the `<id>` folder stays while the other kind still has something; Save As
    copies and the old project keeps its own; Save As over an earlier copy leaves one current waveform per asset and
    no thumbnail touched; a failing carry-over doesn't break the save; cleanup removes an orphan's waveforms, keeps its
    thumbnails until their own cleanup, keeps recoverable / open / foreign folders; cleanup without a cache),
    `UI.Tests/WaveformCompositionTests` (1: the app's composition resolves the service and the location, singletons, the
    unsaved folder next to the thumbnails'), `UI.Tests/StartupThumbnailCleanupTests` (+1: startup removes both caches of
    an orphan, the recovered project keeps its waveforms). The 19 `ThumbnailCacheLocationTests` and the other thumbnail
    tests unchanged and green. Mutations (all caught): waveforms in the thumbnails folder → 13, every file carried → 2,
    cleanup removing the whole `<id>` folder → 1, a move removing the whole `<id>` folder → 1 (the first version of that
    test used a locked file, which also stopped the mutated delete — replaced by a file the other kind doesn't carry),
    first save copying instead of moving → 7, no waveform cleanup at startup → 1, location not registered → 1.
    `dotnet build --no-incremental` 0 errors / 0 warnings; full suite with `--blame-hang`: 1692 passed, 2 skipped (4K),
    0 failed (Core 395, Timeline 260, Project 292, UI 255, Export 78, Rendering 54, Video 291, ExportEndToEnd 67 + 2).
    Real app: start (startup cleanup of both kinds) → close window clean (75 ms, no ffmpeg left, no errors); nothing
    user-visible yet (9.5d).
  - 9.5b accepted (2026-09-28), committed as `babfbd5`; `AppPaths.UnsavedThumbnailCacheRoot` keeps its name
    (technical debt, 9.5e / 9.8).
  - 9.5c done — `WaveformCoordinator` (UI/Services), the waveform queue. The orchestration of 9.4c's
    `ThumbnailCoordinator` moved unchanged into the abstract `MediaCacheCoordinator<T>` (generations cancelled on
    `ProjectChanged` with their results dropped, once per asset id and generation, cache read on the thread pool without
    a slot, making on the thread pool with one of the coordinator's own slots — a `SemaphoreSlim` per instance, so the
    two kinds never share or hold up each other's limit —, results on the caller's context, `Ready` + `Get`,
    `ShutdownAsync` ≤ 5 s); `ThumbnailCoordinator` is its thumbnail kind (API unchanged: `ThumbnailReady`,
    `MaxConcurrentGenerations`; its 13 tests and the Media Browser's green). `WaveformCoordinator` (PO-W3 / W4 / W5):
    candidates are only the media a clip on the timeline uses (any track, also hidden or muted — a muted clip is still
    drawn, dimmed), requested on `TimelineChanged`, `MediaAssetsChanged` (an analysis completing) and at start; made for
    audio and for video with an `AudioCodec` whose analysis completed; offline media only reads the cache (never made) —
    unless its saved metadata says it has no sound; at most 2 made at once. A clip removed from the timeline keeps its
    asset's waveform and work (an undo may bring it back). `WaveformReady` (asset id) + `Get(assetId)` for 9.5d.
    `MainWindowViewModel.PrepareToCloseAsync` shuts it down after the thumbnails (optional constructor dependency). DI:
    singleton; resolved with the main window, so it runs from the start (nothing is drawn until 9.5d). Tests:
    `UI.Tests/WaveformCoordinatorTests` (15, fake service counting concurrent makes and holding them, real project
    service: only media on the timeline — nothing at import —, an opened project's timeline handled (cache hit), a
    removed clip keeps its waveform; at most 2 at once and one event per asset; busy thumbnail slots never hold up the
    waveforms and free none of theirs; once per asset over repeated timeline / media changes and a second clip; a cache
    hit takes no slot; silent video, images, pending and failed analysis get none, an analysis completing later is
    picked up; offline: cached shown, none without, never made, known-silent not even read; a failure isn't retried and
    doesn't stop the others; a new project cancels and publishes nothing of the old one (service noticing the
    cancellation or not) and the new one is handled; shutdown; closing the main window; a new cache folder for later
    requests), `UI.Tests/WaveformCompositionTests` (+1: one coordinator, a singleton). The limit in the tests is the
    product decision (2), not the constant. Mutations (all caught): every imported media → 1, timeline changes ignored →
    13, limit 1 → 7 (first survived: the tests read the constant — now the literal 2), one pool for both kinds → 8,
    offline decoded → 1, offline known-silent read → 1, silent video made → 1, no dedup → 3, cache hit taking a slot → 1,
    old generation not cancelled → 2, stale result published → 1, window close not shutting down → 1, coordinator not
    registered → 1. `dotnet build --no-incremental` 0 errors / 0 warnings; full suite with `--blame-hang`: 1708
    passed, 2 skipped (4K), 0 failed (Core 395, Timeline 260, Project 292, UI 271, Export 78, Rendering 54, Video 291,
    ExportEndToEnd 67 + 2). Real app: start (the coordinator now runs from the start) → close window clean (67 ms, no
    ffmpeg left, no errors). Not checked in the real app: a waveform actually made for a project's timeline — driving
    the native folder picker (Open) through UI Automation from this session failed (the modal dialog blocked it);
    nothing is drawn yet, so that check comes with 9.5d.
  - 9.5c accepted (2026-09-28), committed as `a67b900` (a removed clip keeping its waveform confirmed as intended).
  - 9.5d done — waveforms on the timeline (PO-W1–W5). `UI/Common/WaveformLayout` (the display rule, no drawing):
    `ClipWaveform` — an immutable value per clip: the asset's `Waveform`, the clip's timeline start / end, source in,
    speed, volume, muted (clip or track), lower half (video) and the zoom; `Fraction(peak, volume)` =
    `peak / 255 · volume / 2`, capped at 1 — linear in the volume, a full-scale peak takes the full height at 200 % and
    half of it at 100 %; `Column(clip, c)`: clip-local pixel column c covers timeline samples
    `[⌊c·48000/pps⌋, ⌊(c+1)·48000/pps⌋)` from the clip's first sample, mapped to the source by the clip's
    `AudioPlacement` (the rule of playback and export — trim, position, speed ≠ 1×), and shows the largest peak of
    that source range (`Waveform.MaxPeak`); 0 outside the clip or after the sound. `TimelineClipViewModel.Waveform`
    (`ClipWaveform?`) + `HasWaveform`. `TimelineViewModel` (optional `WaveformCoordinator`, injected by DI) gives every
    clip its value on each refresh / relayout (edits, undo, zoom) and on `WaveformReady`: audio clips over the whole
    clip, video clips in the lower half, from `coordinator.Get(assetId)` — none for text, images, silent video (never
    made), offline media without a cached waveform (PO-W5); dimmed when the clip or its track is muted (PO-W2); equal
    values are not raised again. `UI/Rendering/WaveformView` (Control, not hit-testable): a filled polygon symmetric
    around the centre line of its area, white at 50 % alpha, muted at 19 %; computes and draws only the columns inside
    the timeline `ScrollViewer`'s viewport (redrawn on `ScrollChanged`) — a clip is up to millions of pixels wide at the
    top zoom. `TimelineView.axaml`: the view inside each clip's grid, under the label, over all three columns (the trim
    handles stay on top). Its column 0 is the clip border's inner edge — 1–2 px (the border) right of the clip's
    timeline x. Tests: `UI.Tests/WaveformLayoutTests` (17: the volume rule incl. 100 % / 200 % / 0; 1× columns; a
    trimmed clip anywhere on the timeline; 2× and 0.5×; zoomed out; nothing outside the clip or after the sound; the
    volume scaling; only viewport columns, six positions), `UI.Tests/TimelineWaveformTests` (8, real project, edit
    service and coordinator, fake service: audio clip with timing and volume; video with sound lower half, silent
    video / image / text none and only one made; made later appears on both clips of the asset; clip and track mute
    dimmed with the same data; trim / move / speed / zoom followed; unchanged values not raised; offline cached shown,
    none without, nothing made; no coordinator, no waveform), `Rendering.Tests/WaveformViewTests` (4, rendered with
    Avalonia: audio whole height where there is sound and nothing where silent; video lower half only; half height at
    100 %; muted same shape, dimmer). Mutations (all caught): 100 % as the full height → 9, speed ignored → 1, source
    in ignored → 1, one peak per column → 2, track mute ignored → 1, video over the whole clip → 1, clip volume ignored
    → 1, ready ignored → 4, muted not dimmed → 1, lower half ignored in drawing → 1, viewport not clamped → 4.
    Real app (a generated project: V1 `tone.mp4` 10 s with AAC — 0–2 s silence, 2–6 s a tone at 0.25, 6–10 s at 0.9 —
    and `silent.mp4` without sound; A1 `tone.wav` (the same sound) at 2× and a muted `tone.wav` clip from source 2 s;
    no saved metadata, so Open analysed first; driven through UI Automation, window screenshots checked):
    1) first Open: `cache/waveforms` got one `.peaks` for `tone.wav` and one for `tone.mp4` (1 895 B = 20 + 1 875 peaks
    for 10 s), none for `silent.mp4`; `ffmpeg-*.log`: one 1× full-file audio decode per file with sound (the two other
    audio starts at the same moment are the Preview's — one with `atempo=2` for the 2× clip), no audio decode of
    `silent.mp4`; 2) shown: `tone.mp4` in the lower half — nothing to 2 s, thin to 6 s, thicker to 10 s; `silent.mp4`
    none; the 2× clip silent to 1 s, thin to 3 s, thick to 5 s; the muted clip dimmed, thick from 10 s (source 6 s);
    3) reopen: only the Preview's two audio starts, no waveform (or thumbnail) decode, the `.peaks` files unchanged
    (same last-write times), the same picture; 4) offline (media folder renamed): the cached waveforms shown, no ffmpeg
    at all; offline with the WAV's `.peaks` removed: its clips show none, the video its cached one; zoomed in 12 steps
    and scrolled to 5.5–8.4 s: the waveform drawn across the viewport, the loudness step exactly at 6.00 s. Every run
    closed cleanly, no ffmpeg left. Seen, as decided (PO-W2): at 100 % a loud tone (0.9) takes under half of the
    height and a quiet one (0.25) about an eighth — with the 19 % alpha a muted quiet clip is barely visible.
    `dotnet build --no-incremental` 0 errors / 0 warnings; full suite with `--blame-hang`: 1737 passed, 2 skipped (4K),
    0 failed (Core 395, Timeline 260, Project 292, UI 296, Export 78, Rendering 58, Video 291, ExportEndToEnd 67 + 2).
  - 9.5d accepted (2026-09-28), committed as `80d3748`; the height at 100 % (PO-W2), the 1–2 px border offset and the
    waveform during a start-trim drag stay as they are.
  - 9.5e done — closeout of 9.5. Documentation: D024 "Refined in Step 9.5" (PO-W1–W5, the data and service, the shared
    location and queue, the display rule, what is left as it is); `docs/PHASE9_MANUAL_TEST_PLAN.md` section "Step 9.5"
    (scenarios 31–43: only timeline media, audio clip and video with sound, silent video / images / text, volume, mute,
    trim / move / split / undo, speed, zoom and scroll, reopen from the cache, offline with and without a cache,
    unsaved project / Save / Save As / recovery, New / Open / close while waveforms are made, playback and export
    untouched) and the status "app 9.5"; `ARCHITECTURE.md` new section "Waveforms (Phase 9 Step 9.5)", the Thumbnails
    section points to the shared location / coordinator, verification note; `docs/DEVELOPMENT_PLAN.md` 9.5 done;
    `ROADMAP.md` "Current"; `README.md` (waveforms next to thumbnails); stale comments of `Audio/ModuleInfo`
    ("waveform generation" there) and `IVideoEngine` corrected. One code fix found by the final verification: the
    waveform and thumbnail tests repeated 10 × failed once (`ThumbnailCoordinatorTests.Shutdown_cancels_everything…`,
    `RunningCount` 1 after `ShutdownAsync`; reproduced once in 22 runs) — a race of `MediaCacheCoordinator` (from
    9.4c): a piece of work leaves the bookkeeping in a continuation that runs after the work has completed, possibly
    after `Task.WhenAll` noticed it, so `IdleAsync` (and with it `ShutdownAsync`'s wait) could end one step early.
    `IdleAsync` now waits until the bookkeeping is empty. After the fix: 60 runs in a row green. Not reachable by a
    deterministic test (a scheduling race); the shutdown tests of both coordinators cover it statistically.
  - Step 9.5 closeout (2026-09-28): 9.5a–e done, 9.5a–d accepted, 9.5e awaiting with the whole step. Verification:
    `dotnet build --no-incremental` 0 errors / 0 warnings; full suite with `--blame-hang` (after the fix): 1737 passed,
    2 skipped (4K), 0 failed (Core 395, Timeline 260, Project 292, UI 296, Export 78, Rendering 58, Video 291,
    ExportEndToEnd 67 + 2); the waveform, thumbnail and cache-location tests (UI 62, Video 78 incl. 14 with real ffmpeg
    9.0.1, Project 31, Rendering 6, Core 15) 10 × in a row — one failure, the race above — and the UI part 60 × green
    after the fix; parity suite unchanged. Real app (the 9.5d project, waveform cache removed first): first open made
    one `.peaks` per file with sound and none for the silent video, the same picture as in 9.5d; closed 1 s after
    opening, while waveforms were being made — clean (140 ms, no ffmpeg left); reopen: only the Preview's two audio
    starts, the `.peaks` unchanged; no process left. The formal manual run of scenarios 31–43 is Step 9.10's. Residual
    (D024 "Left as they are"): no cache limit / eviction; a failed waveform retried only with the next project; media
    coming back online not re-checked; the start-trim drag preview; the 1–2 px border offset; the faint muted quiet clip
    at 100 %; `AppPaths.UnsavedThumbnailCacheRoot` naming both caches (9.8).
- Step 9.5 accepted and closed (2026-09-28): 9.5d committed as `80d3748`, 9.5e as `568a47b`.
- Step 9.6 — hotkeys. Audit (2026-09-28): every shortcut lives in `MainWindow.ShortcutFor` (Ctrl+N / O / S /
  Shift+S, Ctrl+Z / Y / Shift+Z, Delete / Backspace, S, N, ← / →, Shift+← / →, Space, Home / End, Ctrl+= / −), handled
  on the window's bubbling KeyDown only when no focused control consumed the key; the text-input guard (`TextBox`,
  also inside `NumericUpDown`) was never exercised in the running app (known issue since Phase 4); a known shortcut
  whose command can't run (editing during an export, `EditingLock`) is consumed and does nothing; no routing tests at
  all. Playback: forward at 1× only; at the end Paused at Duration, Play there restarts from 0, Stop = Pause + Seek(0)
  (D011); no loop. Existing commands without a shortcut: Import Media, Export, Zoom to Fit, Stop, Add to Timeline,
  + Text, + Video / Audio Track. Product owner decisions (2026-09-28, all as proposed): PO-H1 J = back 1 s, the
  playback state kept (playing continues, paused stays paused); PO-H2 K = pause, L = play (nothing when already
  playing; at the end from 0), Space unchanged; PO-H3 loop: a toggle button in the Preview transport + Ctrl+L, session
  state only (not in `project.json`, not dirty, not undoable), while on the end of the sequence continues from 0;
  PO-H4 extra shortcuts Ctrl+I Import Media, Ctrl+E Export, \ Zoom to Fit; the optional shortcut list (F1) not chosen.
  Sub-steps, each accepted separately: 9.6a routing and its tests (no behaviour change) · 9.6b J / K / L and the extra
  shortcuts · 9.6c loop · 9.6d the text-input guard in the running app and closeout.
  - 9.6a done — routing and its tests, no behaviour change. The shortcut table and the key handling moved unchanged
    from `MainWindow` into `UI/Common/ShortcutRouter`: `CommandFor(vm, key, modifiers)` (exact modifiers),
    `IsTextInput(element)` (`TextBox`), `Handle(vm, key, modifiers, source, focused)` — nothing while the source or the
    focused element is a text input, a known shortcut is consumed and runs only if its command can execute.
    `MainWindow.OnKeyDown` only calls it (unused `System.Windows.Input` using removed). Tests:
    `UI.Tests/ShortcutRoutingTests` (14 with theory rows, real view models / project / edit service: every existing
    shortcut keeps its key and command (22 key + modifier pairs); nine other keys / modifier combinations are no
    shortcut and not consumed; a shortcut runs and is consumed; nothing fires while a `TextBox` sent the key or has
    focus, any other control doesn't block; only text inputs block; during an export split / New / Undo are consumed
    without running, viewing (→) still works, after it split works). Mutations (all caught): no guard → 1, focus not
    checked → 1, unavailable not consumed → 1, unavailable run anyway → 1, modifiers not exact → 3, Shift ignored → 2, a
    mapping swapped → 1, a key lost → 1. `dotnet build --no-incremental` 0 errors / 0 warnings; full suite with
    `--blame-hang`: 1751 passed, 2 skipped (4K), 0 failed (Core 395, Timeline 260, Project 292, UI 310, Export 78,
    Rendering 58, Video 291, ExportEndToEnd 67 + 2). Real app (the 9.5d project opened through UI Automation): N sent to
    the window (WM_KEYDOWN / WM_KEYUP posted to it — `SendKeys` from this session doesn't reach the app) toggled Snap
    On → Off through the router; closed clean.
  - 9.6a accepted (2026-09-28), committed as `b90247a`.
  - 9.6b done — J / K / L and the extra shortcuts (PO-H1 / PO-H2 / PO-H4). `PreviewViewModel`: `PlayCommand` (plays;
    nothing when already playing; at the end the service starts from 0, D011) and `PauseCommand` (pauses; nothing when
    paused), next to `PlayPauseCommand` (Space, unchanged). `ShortcutRouter`: J → the timeline's
    `StepBackwardSecondCommand` (the same as Shift+←: one second of nominal frames back; a seek never changes the
    playback state, so playing continues from there and paused stays paused; at the start it stops at 0), K → Pause,
    L → Play, Ctrl+I → Import Media, Ctrl+E → Export (both inert during an export, like the other editing shortcuts),
    `\` → Zoom to Fit (`OemPipe` on US layouts, `OemBackslash` — the key next to the left Shift — on ISO ones); all
    without other modifiers. No reverse playback or faster speeds (D010 / D011 unchanged). Tests:
    `UI.Tests/PlaybackShortcutTests` (6, the real shell and playback service with the fake decoder and a manual clock,
    keys through the router: L plays and pressed again keeps playing; K pauses and pressed again stays paused, the clock
    moving doesn't move the playhead; J while playing goes back 25 frames at 25 fps and plays on; J while paused goes
    back and stays paused, and stops at 0; L at the end starts from 0; both `\` keys fit the sequence),
    `UI.Tests/ShortcutRoutingTests` (+7 table rows, +5 non-shortcut rows: Shift+J, Ctrl+K, I and E without Ctrl,
    Ctrl+\; Ctrl+I / Ctrl+E consumed without running during an export); the shortcut tests 5 × in a row green.
    Mutations (all caught): L toggling → 2, K toggling → 2, J one frame → 3, J stopping playback → 3, Pause playing
    when paused → 1, the ISO backslash missing → 2, Import without Ctrl → 3, Export missing → 2 (a first "J pauses"
    mutation changed nothing — replaced by "J stopping playback"). `dotnet build --no-incremental` 0 errors /
    0 warnings; full suite with `--blame-hang`: 1762 passed, 2 skipped (4K), 0 failed (Core 395, Timeline 260,
    Project 292, UI 321, Export 78, Rendering 58, Video 291, ExportEndToEnd 67 + 2). Real app (the 9.5d project, keys
    posted to the window): L → the transport shows Pause (playing), L again → still Pause, K → Play (paused), K again
    → still Play; closed clean. Second round (keys posted as VK codes, the timecode read through UI Automation before
    and ~760 ms after each key; no test suite running): J while playing 04:17 → 04:09 and 06:10 → 06:02 — one second
    back plus the time until the second reading (expected ≈ 04:11 / 06:04; the 2-frame difference is the latency of the
    UI Automation readings), the transport kept showing Pause and the time kept running; J while paused 04:10 → 03:10,
    exactly 25 frames, still paused; `\` sent as VK 0xDC (`OemPipe`): a view zoomed in 8 steps showing 0–7.5 s changed
    to the whole sequence 0–15 s (screenshots compared; `OemBackslash` is covered by the tests only). Processes checked
    apart from the suite: before the runs no ffmpeg / ffprobe and no `testhost`; after each close none left (the
    `ffmpeg left: 2` of the first round was the test suite running in parallel).
  - 9.6b accepted (2026-09-28), committed as `990c33b` on top of `b90247a` (9.6a; history not rewritten).
  - 9.6c done — loop (PO-H3). `PreviewViewModel.IsLooping` (off by default) + `ToggleLoopCommand`; a `Loop` toggle
    button in the Preview transport after ⏭ (tooltip "Loop playback (Ctrl+L)"), Ctrl+L in `ShortcutRouter` (a viewing
    shortcut: also available during an export). Where: in the Preview's tick, not in Core — when an update of the
    playback service has just reached the end and paused there (playing before the update, paused after it, at
    `Duration`, D011) and loop is on, the tick calls `Play()`, which at the end starts again from 0 (the existing D011
    rule), and shows that update. So the D011 end rule itself, `IPlaybackService` and its fakes are unchanged, and with
    loop off nothing changes; a pause the user made (between ticks) is never undone, and turning loop on while paused
    at the end starts nothing. The whole sequence loops (no in / out range). Session state only: not in the project or
    `project.json` (format v2 unchanged), not dirty, not undoable, kept across New / Open. Tests:
    `UI.Tests/LoopPlaybackTests` (6, the real shell and playback service with the fake decoder and a manual clock: loop
    off by default and the end pauses there as before; loop on — past the end playback continues from the start,
    plays on and loops again; a pause before the end is not undone; turning loop on while paused at the end starts
    nothing; Ctrl+L toggles; session state — not dirty, nothing added to undo, nothing about it in the saved
    `project.json`, kept after New), `UI.Tests/ShortcutRoutingTests` (+1 row, Ctrl+L); the loop, shortcut and playback
    UI tests 5 × in a row green. Mutations: loop ignored → 1, loop always on → 4, looping without having been playing →
    1, no restart after the end → 1, loop reset by another project → 1, Ctrl+L missing → 2, toggle doing nothing → 3;
    not caught: the end check (`Position ≥ Duration`) — defensive: an update of the service only ever pauses at the end,
    so "playing before, paused after" already means the end; kept so that a future pause for another reason never
    loops. Real app (the 9.5d project, 15 s; the Loop button toggled through UI Automation, keys posted to the window,
    no test suite running): loop on — End, J (14:00), L, ~4.6 s later the timecode read 03:16 (14.00 + 4.64 − 15.00 =
    3.64 s): it went past the end and continued from 0 without stopping, K then paused; loop off — the same keys stop
    at 15:00, paused (D011); the button shows the on state highlighted (screenshot); no ffmpeg / `testhost` before, none
    left after each close. `dotnet build --no-incremental` 0 errors / 0 warnings (two xUnit1031 warnings of a first
    version of the session-state test — blocking waits — fixed by making it async); full suite with `--blame-hang`:
    1768 passed, 2 skipped (4K), 0 failed (Core 395, Timeline 260, Project 292, UI 327, Export 78, Rendering 58, Video
    291, ExportEndToEnd 67 + 2).
  - 9.6c accepted (2026-09-28; the defensive end check kept), committed as `8f46e25` on top of `990c33b`.
  - 9.6d done — the text-input guard in the running app, and closeout of 9.6. Real app (a copy of the 9.5d project
    with a text clip "Hello" on a second video track; the clip selected by a mouse click posted to the window, fields
    focused through UI Automation, keys as real keyboard input (`keybd_event`, so Ctrl is really held), state read
    through UI Automation; no test suite running): 1) the Inspector's text box: End, then J, K, L, Space, S, N typed
    "Hellojkl sn", Backspace removed the last character, Ctrl+L, Ctrl+E, Ctrl+I, Ctrl+N and \ changed nothing —
    snapping, loop, the transport (Play), the timecode (00:00:00:00), the clips, the windows (no picker, no New prompt,
    no export) and the zoom as before; Ctrl+A and typing replaced the text ("hi"); Ctrl+Z in the box undid the last
    character ("h" — the text box's own undo or the app's, UI Automation can't tell them apart; the app's Undo is
    blocked like every shortcut while the box has focus, as the tests show); the clip's label followed the text;
    2) the font size (a `NumericUpDown`'s inner text box): Ctrl+A, "60", J, K, L, S, N and Ctrl+L went into the field
    ("60jklsn"), no shortcut fired; "60" and Tab applied the size; 3) focus on the Snap button: N switched snapping
    off, Ctrl+L turned loop on, L played, K paused, \ changed the zoom — the same keys reach the app and work again
    once no text input has focus. Closed through Don't Save (the edits made it dirty); no ffmpeg / `testhost` before,
    none left after. No problem found — no code change. Tests: `UI.Tests/ShortcutRoutingTests` — the table of every
    shortcut moved into one method; a new test presses every row (also J / K / L, Ctrl+L, Ctrl+I / Ctrl+E, \) with a
    text box focused and as its source: nothing fires (the earlier guard test covers N and Ctrl+S only). Mutations
    (both caught): the guard only for keys without modifiers → 2 (the old and the new test), J / K / L let through → 1
    (only the new one). Documentation (closeout): D024 "Refined in Step 9.6" (PO-H1–H4, routing, J / K / L, loop, the
    guard, what is left as it is); `docs/PHASE9_MANUAL_TEST_PLAN.md` section "Step 9.6" (scenarios 44–52) and the status
    "app 9.6"; `ARCHITECTURE.md` (shortcut routing, loop); `docs/DEVELOPMENT_PLAN.md` 9.6 done; `ROADMAP.md` "Current";
    the Phase 4 known issue about the guard struck through. Verification: `dotnet build --no-incremental` 0 errors /
    0 warnings; full suite with `--blame-hang`: 1769 passed, 2 skipped (4K), 0 failed (Core 395, Timeline 260,
    Project 292, UI 328, Export 78, Rendering 58, Video 291, ExportEndToEnd 67 + 2); a final open / play (L) / pause
    (K) / close of the app apart from the suite: closed in 142 ms, no ffmpeg / ffprobe, app or host process left.
  - Step 9.6 closeout (2026-09-28): 9.6a–d done, 9.6a–c accepted (`b90247a`, `990c33b`, `8f46e25`), 9.6d awaiting with
    the whole step. Residual (D024 "Left as they are"): fixed shortcuts; J one second only; loop over the whole
    sequence; the defensive loop end check; `OemBackslash` (ISO \) and Ctrl+I / Ctrl+E checked by tests only, not
    pressed in the running app.
- Step 9.6 accepted and closed (2026-09-28): 9.6d committed as `e8c3c93`.
- Step 9.7 — performance baseline (2026-09-28), measurement only: no code of the repository changed, no optimization,
  no targets (D024: the product owner chooses what to optimize after reviewing the baseline).
  - Method. Tool: a scratch console program outside the repository (as Step 8.6's `CodecMeasure`; the plan's
    alternative, opt-in tests, would change the repository) — `Perf.csproj` referencing the app's projects (Core,
    Infrastructure, UI, Video, Timeline, Media, Export, Project), built Release; Avalonia initialised as the app does
    (`UsePlatformDetect().WithInterFont()`, own UI thread with a running dispatcher). It drives the shipped code as is:
    `PlaybackService` + `CompositionView`, `ExportService` with the app's decoders / encoder / rasterizer, the
    thumbnail and waveform services; the export breakdown wraps the service's own interfaces (`IVideoDecoder`,
    `ICompositionRasterizer`, `IExportEncoder`) in timing decorators. Scenarios generated with ffmpeg (as Step 8.1):
    `testsrc2` at 1280 × 720 / 1920 × 1080 / 3840 × 2160, 30 fps, H.264 veryfast CRF 18, no audio; a stereo tone (PCM
    WAV, AAC 60 / 600 s). A project of N video tracks, each a full-length clip of the same source, all above the bottom
    at opacity 0.8 (nothing culled: every layer decoded and composited) and, for the export, the tone on A1. Nothing
    else running (no test suite, no app; no ffmpeg before a run). Hardware / software: AMD Ryzen 7 7800X3D (8 cores /
    16 threads), 31 GB RAM, NVIDIA RTX 4070 SUPER, Samsung 990 PRO NVMe, Windows 11 IoT Enterprise LTSC 10.0.26100,
    power plan High Performance; .NET SDK 8.0.424; FFmpeg 9.0.1 essentials (gyan.dev); repository at `e8c3c93`.
  - Preview (1920 × 1080 canvas, 1080p sources decoded at ≤ 1280 × 720 as the app's playback settings, a 960 × 540
    view, ticks at 60 Hz for 10 s after the first pictures, Stopwatch clock, video only — no audio device, so nothing
    is played aloud; per tick: `Update()`, setting the view's layers = copying new frames into its bitmaps, rendering
    the view offscreen with `RenderTargetBitmap` — Skia on the CPU, an upper bound for the app's own compositor):
    | layers | update p50 / p95 ms | copy p50 / p95 ms | render p50 / p95 ms | ticks | frames shown / 300 | late ticks | peak WS MB | ffmpeg |
    |---|---|---|---|---|---|---|---|---|
    | 1 | 0.018 / – | 0.018 / 0.36 | 3.2 / 4.0 | 600 | 300 | 0 | 243 | 1 |
    | 2 | 0.021 / – | 0.009 / 0.68 | 6.4 / 7.6 | 600 | 300 | 0 | 437 | 2 |
    | 4 | 0.029 / – | 0.016 / 1.65 | 12.7 / 14.7 | 600 | 300 | 0 | 470 | 4 |
    | 8 | 0.053 / – | 7.2 / 8.6 | 25.4 / 31.0 | 301 | 293 (7 skipped) | 0 | 869 | 8 |
    Copy p50 is small at 60 Hz because every second tick has no new frame; at 8 layers a tick (copy + render ≈ 33 ms)
    no longer fits 16.7 ms, the loop runs at 30 Hz and 7 of 300 frames are skipped; the decoders are never late.
  - Export (10 s at 30 fps + the 10 s PCM tone, sources at the canvas size, D023 format; real-time factor = duration /
    wall time; peaks of this process; ffmpeg = the decoders + the encoder):
    | canvas × layers | wall s | RTF | fps | audio / video / finalize ms | peak WS / private MB | ffmpeg peak / after |
    |---|---|---|---|---|---|---|
    | 720p × 1 | 1.98 | 5.04 | 151 | 296 / 1579 / 100 | 162 / 136 | 2 / 0 |
    | 720p × 2 | 3.12 | 3.20 | 96 | 290 / 2729 / 98 | 189 / 164 | 3 / 0 |
    | 720p × 4 | 5.73 | 1.74 | 52 | 290 / 5336 / 104 | 284 / 259 | 5 / 0 |
    | 720p × 8 | 11.18 | 0.89 | 27 | 282 / 10774 / 122 | 389 / 365 | 9 / 0 |
    | 1080p × 1 | 4.31 | 2.32 | 70 | 284 / 3837 / 181 | 276 / 251 | 2 / 0 |
    | 1080p × 2 | 7.73 | 1.29 | 39 | 290 / 7250 / 180 | 295 / 269 | 3 / 0 |
    | 1080p × 4 | 14.99 | 0.67 | 20 | 283 / 14489 / 207 | 498 / 474 | 5 / 0 |
    | 1080p × 8 | 29.23 | 0.34 | 10 | 288 / 28720 / 212 | 626 / 602 | 9 / 0 |
    | 2160p × 1 (5 s, opt-in) | 16.79 | 0.30 | 9 | 160 / 16019 / 604 | 736 / 713 | 2 / 0 |
  - Export breakdown (the same scenarios, timing decorators; time of the export loop, which handles one frame at a
    time: get every layer's decoded frame → rasterize → hand the canvas to the encoder):
    | canvas × layers | wall ms | waiting for decoded frames | rasterize (per frame) | write frames | write audio | this process CPU (cores) |
    |---|---|---|---|---|---|---|
    | 1080p × 1 | 4631 | 1976 | 1868 (6.2 ms) | 184 | 247 | 1.20 |
    | 1080p × 2 | 8521 | 3744 | 3921 (13.1 ms) | 190 | 254 | 1.21 |
    | 1080p × 4 | 15694 | 7394 | 7292 (24.3 ms) | 206 | 243 | 1.28 |
    | 1080p × 8 | 29700 | 14829 | 13579 (45.3 ms) | 202 | 238 | 1.29 |
    | 720p × 8 | 11259 | 4399 | 5929 (19.8 ms) | 114 | 241 | 1.26 |
  - Cancel latency (1080p × 2 + tone; cancel requested from the progress callback inside each stage; 3 runs each;
    latency = request → `ExportAsync` returned): Preparing 13–25 ms, Audio 8–9 ms, Video at 5 % 50–54 ms, Video at 50 %
    71–79 ms, Finalizing 38–40 ms; every time: nothing in the output folder and no ffmpeg process at the return, none
    after 1 s.
  - Repeated runs (after each: full GC, then this process's handles / private memory / managed heap / threads and the
    ffmpeg processes): 10 exports (720p × 1, 5 s) — handles 620 → 626 (flat from run 4), private 91–106 MB without a
    trend, managed 1.6–2.6 MB, threads 45–46, ffmpeg 0 after every run; 10 playback sessions (1080p × 2: play 2 s, seek,
    play 1 s, dispose) — handles 633–641 (no growth), private 252–368 MB fluctuating without a trend, managed 58–59 MB
    constant from the first session (retained after every session is disposed — most likely pooled frame buffers;
    not growing), threads 45–48, ffmpeg 0.
  - Thumbnails / waveforms (cold = decoded and written to the cache, warm = cache hit): thumbnail 720p 79 ms, 1080p
    91 ms, 2160p 191 ms, warm ≤ 0.2 ms; waveform PCM 10 s 57 ms, AAC 60 s 108 ms, AAC 600 s 685 ms (≈ 1.1 ms per second
    of sound), warm ≤ 0.2 ms.
  - The app itself (the 9.5d project: 320 × 180 video with sound, a silent video, two WAV clips; opened, played
    10.8 s, closed; the process sampled every 100 ms): peak working set 239 MB, private 250 MB, peak handles 1 487,
    ffmpeg ≤ 3; closed clean, none left.
  - Bottlenecks (findings, not decisions): 1) export — one frame at a time on about one core (1.2–1.3 of 16): about
    half of the video stage waits for the layers' decoded frames and a little less rasterizes (≈ 6 ms per 1080p layer
    on the CPU); handing canvases to the encoder and the audio are 2–3 %; the time grows linearly with layers (1080p:
    RTF 2.32 → 0.34 from 1 to 8 layers); the decoders don't seem to run ahead of the loop (the wait grows with every
    layer although decoding a 1080p frame takes ffmpeg far less than the wait) — a hypothesis, not measured inside
    ffmpeg; 2) Preview — 1–4 layers fit a 60 Hz tick with a wide margin (render ≤ 14.7 ms p95 on the CPU); 8 layers
    don't (≈ 33 ms per tick in this measurement, 7 skipped frames; the app's own GPU compositor was not measured for
    8 layers); 3) memory grows with layers (8 × 1080p: Preview 869 MB, export 626 MB peak working set); 4) no leak
    found: no process left behind, handles and memory without a trend over 10 repetitions; cancel ≤ 80 ms and clean.
  - Proposed for the product owner (D024: decided at the start of 9.7): the tool — this scratch tool, outside the
    repository, re-run for every before / after; leak criteria — a leak is 1) any ffmpeg / ffprobe process still running
    1 s after the operation that started it ended (export done or cancelled, playback released, project replaced,
    window closed) or 2) handles or private memory (after a full GC) growing at every one of 10 repetitions of the same
    operation without levelling off; growth once (warm-up, pools) is not a defect. Candidates, all within D023 (same
    frames, same encoder, same canvas bytes — the parity suite unchanged): A) export: decode the layers ahead of the
    loop and in parallel (overlap decoding with rasterizing); B) export: overlap rasterizing frame n + 1 with encoding
    frame n; C) Preview with many layers: measure the app's own compositor at 8 layers first, then decide; D) none.
    The scratch tool: `…\scratchpad\perf` (this session), its raw results `perfwork\results-*.json`.
  - Baseline accepted (2026-09-28). Product owner decisions: the scratch tool and these scenarios stay for every
    before / after; the leak criteria as proposed; A not blindly; B not now (encoding is 2–3 %); first C — the Preview
    with 8 layers in the running app; D (no optimization) not chosen yet — decided after C whether A is worth it.
  - C — the Preview with 8 layers in the running app (2026-09-28), measurement only, no code changed. Method: the app
    started as the product owner runs it (`dotnet run`, Debug build of `e8c3c93`), window maximized on the 3440 × 1440
    monitor (59 Hz; the other one 1920 × 1080, 60 Hz), projects opened through the folder picker (UI Automation),
    L / K posted to the window; the Preview area 1531 × 862 on screen (a 1920 × 1080 canvas at 0.80). Scenario as the
    baseline's Preview: 8 video tracks of the same 1920 × 1080, 30 fps, 12 s H.264 source (decoded at ≤ 1280 × 720 by the
    app's playback), all above the bottom at opacity 0.8, no audio; a 1-layer project as the control. The source carries
    its frame number n in 9 white boxes in a black band at its top (bit k at x = 40 + 200 k, plus an always-white
    reference box). Frame delivery: while playing 10 s, ffmpeg `gdigrab` captured only that band of the screen at 60 fps
    (lossless), and a small reader decoded n from every capture — which timeline frames reached the screen, the gaps,
    the order, how long each stayed. Load: separate runs without the capture — the app process's CPU time
    (`TotalProcessorTime`), `GPU Engine(pid_<app>…)\Utilization Percentage` per engine type every second, peak working
    set / private bytes / handles every 200 ms, the ffmpeg decoders. No test suite, no other app; no ffmpeg before; none
    left after any run. The window's content is composited by Avalonia on the GPU (the baseline's CPU `RenderTargetBitmap`
    time does not apply here).
    | run | timeline frames shown / in range | skipped (numbers) | timeline frames / s | picture changes / s | backwards | longest hold (1/60 s) |
    |---|---|---|---|---|---|---|
    | 1 layer (control) | 294 / 297 | 3 (7, 186, 192) | 29.7 | 29.6 | 0 | 5 |
    | 8 layers, run 1 | 293 / 299 | 6 (2, 3, 8, 33, 35, 52) | 29.65 | 29.5 | 0 | 4 |
    | 8 layers, run 2 | 293 / 299 | 6 (49, 94, 123, 248, 263, 280) | 29.45 | 29.35 | 0 | 5 |
    | run (no capture) | app CPU, cores avg | GPU 3D engine of the app, % per second | peak working set / private MB | peak handles | decoders |
    |---|---|---|---|---|---|
    | 1 layer | 0.05 | 7.4–13.7 | 386 / 410 | 1 357 | 1 |
    | 8 layers | 0.63 | 6.7–10.1 | 1 101 / 1 143 | 1 610 | 8 |
    (With the capture running, 8 layers: CPU 0.75 / 0.89 cores, peak working set 1 607 / 1 610 MB.) The capture is not
    synchronised with the display (60 fps against 59 Hz), so a frame shown for one refresh can fall between two captures:
    the 1-layer control's 3 "skips" (1 %) are the method's noise, not the app's.
    Conclusion: the running app plays 8 layers of 1080p at 29.45–29.65 of the content's 30 frames per second, in order,
    no frame held longer than 5/60 s; about 2 % of the frames did not reach the screen against about 1 % noise at
    1 layer — about one extra missed frame in a hundred, spread over the run (run 1: in the first two seconds, while
    the eight decoders start). The display refresh (59–60 Hz) is not the limit: the content needs 30 new pictures per
    second and gets them; the UI thread's timer (10 ms) and the GPU compositor keep up — the app uses 0.6–0.9 of a core
    and the GPU's 3D engine at about 10 %. The baseline's "8 layers don't fit a 60 Hz tick" came from software rendering
    in the tool; it does not happen in the app. What does grow is memory: 8 layers need about 1.1 GB working set
    (1.6 GB peak in the capture runs) against 0.39 GB for one. Not measured: the GPU's own frame times (no PresentMon or
    similar tool installed, none downloaded), sound during playback, other monitors / refresh rates, other sources.
  - C accepted (2026-09-28): the Preview needs no optimization; the product owner chose A (the export), within D023;
    B and any other optimization not now.
  - A — the export decodes ahead and in parallel (2026-09-28; not committed, awaiting review). Architecture before:
    `ExportService.WriteVideoAsync` handled one output frame at a time — `ExportFrameSource.GetFrameAsync(n)` asked the
    picture layers' readers one after another, then the rasterizer drew the canvas, then `WriteFrameAsync` handed it to
    the encoder; each reader's `FfmpegVideoFrameStream` reads a frame's pixels from ffmpeg's stdout only when asked
    (`ReadExactlyAsync` into a new buffer), so ffmpeg could decode ahead only as far as the pipe's buffer — decoding,
    reading and rasterizing took turns on about one core. Change (two places, nothing else): 1) `ExportFrameSource.
    GetFrameAsync` starts every picture layer's `GetAsync` at once and awaits them together (`Task.WhenAll`): the layers'
    decoders work in parallel; each reader still gets its requests in ascending order and selects exactly as before
    (D009 / D022); the layers keep their order; the result is built only after every fetch ended — also when one
    failed (the first failure in layer order propagates), so no reader is still reading when the caller disposes the
    source; every layer's reader is created before any fetch starts (a clip that can't be exported fails before
    anything runs — the preflight blocks such clips anyway). 2) `ExportService.WriteVideoAsync` fetches frame n + 1 while frame n is rasterized and written — one frame
    ahead, never more (at most two output frames in flight); the requests stay ascending and one at a time; the
    frames drawn and written, their order, the encoder, the format and the progress are unchanged; on leaving early
    (cancelled, any failure) the fetch ahead is cancelled (a linked token) and awaited before the frame source disposes
    its readers. Tests: `Export.Tests/ExportServiceTests` (+2: while the encoder blocks at frame 3 exactly six source
    frames have been read — frame 4 fetched ahead, not further; a rasterizer failure while the fetch ahead is stuck in
    the decoder ends the export with that failure, every part released, and no stream disposed while a read on it was
    still running), `Export.Tests/ExportFrameSourceTests` (+2: two layers — the top layer's decoder opens while the
    bottom one's is held, the layers keep their order and frames; a failing layer waits for the other layer before the
    failure propagates, then everything is released); the 78 existing export tests unchanged and green (cancellation
    during audio / video / completion, a stuck encoder, decode / encoder / rasterizer failures); Export tests 5 × in a
    row green. Mutations (all caught): no fetch ahead → 1, the fetch ahead not cancelled on leaving → 1 (would hang),
    not awaited on leaving → 1 (after making the test decoder's cancelled read take 50 ms — a first version finished
    too fast to notice), layers one after another → 2, a failure leaving before the other layers end → 1.
    Verification: `dotnet build --no-incremental` 0 errors / 0 warnings; full suite with `--blame-hang`: 1773 passed,
    2 skipped (4K), 0 failed (Core 395, Timeline 260, Project 292, UI 328, Export 82, Rendering 58, Video 291,
    ExportEndToEnd 67 + 2); the parity suite with `AIVE_HEAVY_TESTS=1`: 69 of 69 (the 4K scenes too) — byte-equal
    canvases and every tolerance unchanged.
    Before / after (the baseline's scratch tool and scenarios; "before" measured again right before the change; RTF =
    duration / wall time):
    | canvas × layers | RTF before | RTF after (3 runs) | gain |
    |---|---|---|---|
    | 720p × 1 | 4.94 | 6.20 / 6.35 / 6.24 | +26 % |
    | 720p × 2 | 3.17 | 4.22 / 4.31 / 4.35 | +35 % |
    | 720p × 4 | 1.75 | 2.37 / 2.28 / 2.22 | +31 % |
    | 720p × 8 | 0.90 | 1.20 / 1.17 / 1.16 | +31 % |
    | 1080p × 1 | 2.23 | 3.16 / 3.17 / 3.11 | +41 % |
    | 1080p × 2 | 1.25 | 1.97 / 1.89 / 1.83 | +51 % |
    | 1080p × 4 | 0.66 | 1.08 / 1.03 / 1.03 | +58 % |
    | 1080p × 8 | 0.34 | 0.52 / 0.54 / 0.53 | +56 % |
    Breakdown after (1080p): the export process now uses 1.9–2.1 cores (1.2–1.3 before); the time waiting for decoded
    frames and rasterizing overlap (their sum exceeds the wall time); rasterizing per frame is a little slower
    (6.2 → 7.1 ms at 1 layer, 44 → 55 ms at 8 — the CPU is shared with the decoding now). Cancel (1080p × 2, 3 runs per
    stage): Preparing 13–23 ms, Audio 8 ms, Video 5 % 51–53 ms, Video 50 % 70–76 ms, Finalizing 39–43 ms — as before;
    nothing in the output folder and no ffmpeg at the return, none after 1 s. Repeated runs: 10 exports — handles
    626 → 632, private 83–89 MB, ffmpeg 0 after each; 10 playback sessions unchanged (the Preview isn't touched).
    Memory (a separate run with the heap after each GC — what survived — and the GC counts; before = the two files
    restored from HEAD for the measurement, then put back):
    | canvas × layers | post-GC heap MB before → after | peak working set MB before → after | gen2 GCs before → after |
    |---|---|---|---|
    | 1080p × 1 | 26 → 34 | 244 → 219–236 | 48 → 60 |
    | 1080p × 4 | 82–97 → 109–137 | 305–314 → 395–638 | 149 → 97–100 |
    | 1080p × 8 | 264–279 → 327 | 720–721 → 1133–1137 | 106 → 51–52 |
    | 720p × 8 | 217–232 → 371 | 615–616 → 1064–1068 | 70 → 50 |
    The live data grows by about one decoded frame per layer, as designed (1080p: 8.3 MB per layer; 720p × 8 more than
    that, +145 MB — not explained); the peak working set grows much more with many layers (+58 % at 1080p × 8, +73 % at
    720p × 8, ≈ +0.4 GB), mostly garbage not yet collected: every decoded frame is a new large array, they are made
    faster now and there are about half as many gen2 collections; at one layer there is no change.
    Conclusion: a measurable gain everywhere (+26–35 % at 720p, +41–58 % at 1080p; 720p × 8 now faster than real time,
    1080p × 4 too), with the same frames, order, encoder, format, cancellation and clean-up; but a memory regression
    with 4–8 layers — peak working set about +0.4 GB at 8 layers (1.1 GB for 8 × 1080p), no change at 1 layer. Not in
    this change (other optimizations, need their own decision): reusing the decoded frames' buffers (would remove most
    of the garbage — also the Preview's), a GC setting, a smaller look-ahead for many layers.
  - A review (2026-09-28): the speed-up accepted as effective, A not finally accepted because of the memory regression;
    not rolled back, no new optimization; next: diagnose the regression only.
  - A memory diagnosis (2026-09-28; no production code changed; the same scratch tool, scenarios and measurements).
    Method: the export's video loop rebuilt in the tool from the service's public parts (`ExportFrameSource`, the
    Avalonia rasterizer, the ffmpeg encoder; silent audio) in four variants — V0 sequential (the layers read one at a
    time — a wrapper around the app's decoder lets one frame read run at a time — and no fetch ahead: the code before
    A), V1 parallel layers only, V2 fetch ahead (n + 1) only, V3 both (= A, measured the same as the service's own
    export: RTF 0.55–0.56 at 1080p × 8). Measured, sampling every 20 ms: peak working set / private bytes; the managed
    heap including garbage (`GC.GetTotalMemory(false)`) and the GC's committed bytes; at every gen2 GC (background or
    blocking — `GetGCMemoryInfo(Background / FullBlocking)`) the heap that survived it (live data) and its LOH part;
    the decoded frames still alive then (weak references to every decoded frame's pixel array); the GC counts and the
    bytes allocated. Every run in a fresh process (the first comparison in one process mixed scenarios: a run after
    1080p × 8 kept its memory committed); a diagnostic floor with a forced full GC every 10 frames (in the tool only).
    Two earlier numbers were artifacts of the measurement, not of A: the "post-GC heap" of the previous entry was taken
    after the last GC of any kind — mostly gen0, which never looks at the large-object heap where every decoded frame
    lives (3.7 MB at 720p, 8.3 MB at 1080p), so it counted uncollected frames as live (hence 720p × 8 "+145 MB"); and
    the peaks of the scenarios run after 1080p × 8 in the same process included that scenario's committed memory
    (hence 720p × 8 "615 → 1066 MB").
    | canvas × layers | peak working set MB V0 → V3 | live after gen2 MB V0 → V3 | alive decoded frames at gen2 V0 → V3 | managed incl. garbage MB V0 → V3 | gen2 GCs V0 → V3 | allocated GB | RTF V0 → V3 |
    |---|---|---|---|---|---|---|---|
    | 1080p × 1 | 243 → 235 | 25 → 33 | 2 → 3 | 113 → 105 | 48 → 60 | 2.4 | 2.3 → 3.5 |
    | 1080p × 4 | 490 → 619 | 73 → 105 | 8 → 12 | 328 → 456–471 | 68 → 48 | 9.6 | 0.66 → 1.07 |
    | 1080p × 8 | 810 → 1130 | 113–120 → 200 | 15 → 24 | 606–614 → 901 | 121 → 53 | 19.1 | 0.34 → 0.56 |
    | 720p × 8 | 421 → 364 | 55 → 90 | 16 → 24 | 260 → 176–207 | 123 → 101 | 8.5 | 0.91 → 1.25 |
    (2 runs each, fresh processes; the repetitions agree within a few MB.) Single halves (one process, 1080p × 8): V1
    parallel layers only — peak 718 MB, 148 gen2, live 138 MB; V2 fetch ahead only — peak 1 100 MB, 65 gen2, live
    168 MB. Floor with a forced full GC every 10 frames: 1080p × 8 V0 809 MB (unchanged — it already runs a gen2 every
    2.5 frames), V3 715 MB (managed incl. garbage 391 MB instead of 902); 1080p × 4 V0 473, V3 523.
    Findings: 1) live data is bounded by design and exactly as expected — the decoded frames alive per picture layer
    are 2 before A (frame n; n + 1 being read / the reader's look-ahead) and 3 with A (frame n being rasterized, n + 1
    the reader's current frame, n + 2 being read), i.e. + one frame per layer: 1080p × 8 +66–87 MB, 720p × 8 +35 MB,
    1080p × 1 +8 MB; 2) the peak growth is garbage, not live frames: the same bytes are allocated (19.1 GB of frame
    arrays for 10 s at 1080p × 8 — every decoded frame is a new array on the large-object heap), but with the fetch
    ahead the GC runs about half as many gen2 collections, so about twice as much garbage lies between them; forcing
    collections removes ~415 MB of V3's peak (below the code before A); 3) the cause is the fetch ahead (n + 1), not
    the parallel layers (parallel layers alone lowered the peak at 1080p × 8); 4) why the GC schedules fewer gen2
    collections was not determined inside the GC — consistent with its large-object budget following the larger
    surviving set and the doubled allocation rate; 5) no growth over repetitions (the earlier 10-run check) — transient.
    A bound that holds without changing D023's behaviour: decoded frames alive ≤ 3 per picture layer of the frames n
    and n + 1 (readers ≤ one per such layer; a layer leaving the composition closes its reader), i.e. live frame bytes
    ≤ 3 × Σ width × height × 4 over those layers, plus the rasterizer's own bitmaps (one per layer, as before);
    garbage between GCs has no bound in the code — it is up to the GC.
  - A accepted (2026-09-28) after the memory diagnosis. Recorded: A keeps up to 3 decoded frames alive per picture
    layer (2 before A) — a bounded memory footprint by design, not a leak (no growth over 10 repeated exports); the
    peak working set can be higher than that because of transient large-object-heap garbage between gen2 collections
    (the fetch ahead doubles the allocation rate and halves the gen2 count), not live data; the earlier 720p × 8
    anomaly (+145 MB live, 615 → 1066 MB peak) was an artifact of the measurement method (a post-GC heap after gen0
    GCs; several scenarios in one process), not of A. D023 behaviour and parity unchanged. Not done, by decision: a
    frame buffer pool, GC tuning, a smaller look-ahead — possible separate optimizations, not needed now. Committed as
    `4bdf738`.
  - Step 9.7 closeout (2026-09-28): D024 "Refined in Step 9.7" (tool, leak criteria, baseline findings, A and its
    memory bound, what is not done); `ARCHITECTURE.md` Export section (parallel layer fetch, one frame ahead);
    `docs/PHASE9_MANUAL_TEST_PLAN.md` scenarios 53–56; `docs/DEVELOPMENT_PLAN.md` 9.7 done; `ROADMAP.md`. No code
    changed. Residual (not done, by decision): B, a frame buffer pool, GC tuning, a smaller look-ahead; the export
    with A was measured through the scratch tool (the service with the app's parts), not yet run in the app itself —
    scenarios 53–55 at 9.10.
    Verification: `dotnet build --no-incremental` 0 errors / 0 warnings; full suite with `--blame-hang`: 1773 passed,
    2 skipped (4K), 0 failed (Core 395, Timeline 260, Project 292, UI 328, Export 82, Rendering 58, Video 291,
    ExportEndToEnd 67 + 2).
- Step 9.7 accepted and closed (2026-09-28): A as `4bdf738`, the closeout as `1124138`.
- Step 9.8 — polish & cleanup (2026-09-28). Audit after 9.7 → one list of proposals by category; the product owner
  confirmed A1–A4, B1–B4, C1–C5, D1–D2, E1–E3 as the whole scope (not: export elapsed / remaining time, cache
  eviction / retry / online re-check, buffer pool / GC / look-ahead, a `Project.Tests` workaround, replacing timed
  waits). Details: D024 "Refined in Step 9.8".
  - A1 / D1, `PlaybackFrame.Picture`: the audit found no production reader (only `PlaybackService` filled it; the
    design-time stub in `MainWindow` built one) — but `PlaybackService.IsBuffering` used the compatibility picture
    internally (`_picture is null` until the topmost picture layer was certain after a restart). Removed `Picture` /
    `IsPictureCurrent` / `PreviewPicture` / `PictureKind` and `VideoPipeline.Compatibility`; the buffering state now
    follows `VideoFrameResult.IsTopSettled` (the same rule: the top picture layer's current frame or a placeholder,
    black when there is none; not pending or late) as a flag `_settled`, reset on every restart — same behaviour. The
    ≈ 45 test uses (Timeline 5 files, Video 3) read the layers through `PlaybackFrameView` (`TopPicture`,
    `IsTopCurrent`, `TopFrame`, in `PlaybackFakes.cs`); where a test only checked the compatibility view it checks the
    top layer's state / clip / frame instead. Not weakened — the same mutations on HEAD (a separate worktree) and
    after, failing Timeline.Tests: late frame counted as settled 2 → 0 (see below), pending counted as settled 7 → 1,
    offline placeholder not settled 4 → 4, black not settled 1 → 1, text taken as the top layer 1 → 1, no reset on a
    restart 0 → 1; the pipeline's own late handling (the same edits in both versions): late frame flagged current
    3 → 3, no late frame (pending instead) 1 → 2, last frame not kept 1 → 2, pending flagged current 0 → 0. The first
    "after" run had pending 0 and no-reset 0: the old tests caught these through the compatibility picture's content,
    which no longer exists, and nothing else checked buffering once a seek was ready — new test
    `AfterASeek_BufferingLastsUntilTheTopLayerHasItsCurrentFrame_EvenOnceTheSeekIsReady` (seek ready at frame 100,
    the clock at 110 not decoded yet: buffering, top pending; then frame 110, not buffering). "Late counted as
    settled" is equivalent through the public API now: a late frame needs an earlier current frame of the same layer
    in the same pipeline, which already settled it.
  - A2: `IVideoEngine` / `EngineProgress` removed (no implementation, no reference). A3: `ErrorTranslator`,
    `UserFacingError`, `FfmpegNotFoundException`, `UnsupportedMediaException`, `CorruptProjectFileException` and
    `Video.Tests/ErrorTranslatorTests` removed — checked first: the damaged-project message is `ProjectSerializer`'s
    `ProjectFileException` text shown by `ProjectFileWorkflow.OpenAsync` ("Couldn't open the project. …"), covered by
    `DamagedProjectMessageTests`. A4: every `ModuleInfo` summary describes the subsystem as it is.
  - B1 `AppPaths.UnsavedCacheRoot` (was `UnsavedThumbnailCacheRoot`, same folder); B2 `IMediaCacheLocation.cs` (was
    `IThumbnailCacheLocation.cs`, the three interfaces); B3 `StartupCacheCleanupTests`; B4 the
    `LayerPictureState.Unsupported` comment (the clip kind can't play the media kind — speed plays since D022).
  - E1 tooltips: Import Media (Ctrl+I), Export (Ctrl+E), Fit (\), ⏮ (←), ⏭ (→), Play (Space; L / K / J), + Video
    Track / + Audio Track. E2: `TimelineViewModel.IsEmpty` (no clip on any track, set in `Refresh`) shows "The timeline
    is empty" and how to add a clip at the bottom of the track area, not hit-testable (drops pass through) —
    `TimelineEmptyStateTests` (2). E3: `MediaImportWorkflow` reports "Importing N files…" before the picked files are
    checked and yields once to the dispatcher (Background priority) so the window renders it — the check runs on the
    UI thread (`MediaImportService.ImportManyAsync` is synchronous); import logic and threading unchanged; the result
    replaces it as before, "Import didn't finish." if the check throws (rethrown) — `ImportStatusTests` (4).
  - Found while verifying (not in the list, fixed): UI.Tests intermittently failed (`ShortcutRoutingTests`:
    NullReferenceException in `Dictionary.TryInsert` ← `AvaloniaProperty.GetMetadataWithOverrides` ← `new Button()`;
    once `MediaBrowserThumbnailTests` timed out in a full run) and once hung for 20 minutes (killed; no dump taken, so
    the hang's cause is inferred, not proven). Cause: three test classes (`ShortcutRoutingTests`,
    `PlaybackShortcutTests`, `LoopPlaybackTests`, since 9.6) create Avalonia controls in parallel xUnit collections, and
    Avalonia's property metadata caches are not thread-safe. Fix: one collection for them (`AvaloniaControlsCollection`).
    Before: 1 failure in 10 and 1 in 25 runs of UI.Tests, one hang; after: 30 of 30 green. HEAD had shown 15 of 15
    green — the race is older; the new test classes changed the scheduling.
  - C1–C5: README (state, layout, tests, docs, logs), ARCHITECTURE (module table, media pipeline, playback: the
    buffering rule instead of `Picture`; names), `progress.md` known issues (struck items removed, the underrun item on
    the layers' late flag), the Phase 9 manual test plan (legend incl. the 9.7 statuses, scenarios 57–59, removed test
    names).
  - Real app (`dotnet run`, Debug, UI Automation and real cursor moves, screenshots): the hint shows on a new project,
    disappears after + Text, returns after Undo, sits below the tracks; every tooltip of E1 appears with its shortcut;
    importing 600 `.wav` files selected in the Windows file dialog: the status bar showed "Importing 600 files…" from
    about 0.12 s to 0.5 s after Open, then "Imported 600 media files"; closed with Don't Save, no ffmpeg / ffprobe left.
    The first hint position (centred over the track area) crossed the A1 row — moved to the bottom.
    Verification: `dotnet build --no-incremental` 0 errors / 0 warnings; full suite with `--blame-hang`: 1779 passed,
    2 skipped (4K), 0 failed (Core 395, Timeline 261, Project 292, UI 334, Export 82, Rendering 58, Video 290,
    ExportEndToEnd 67 + 2); UI.Tests 30 × in a row green.
    Commits: `83cfa7f` (A1 / D1), `3867883` (A2–A4, B1–B3), `2872745` (Avalonia-control tests in one collection),
    `100fc69` (E1–E3), then the closeout (documentation, C1–C5, D024 "Refined in Step 9.8").
- Step 9.8 accepted and closed (2026-09-28): closeout `da4838c`.
- Step 9.9 — CI (2026-09-28). Check first: local ffmpeg / ffprobe 9.0.1-essentials_build-www.gyan.dev, installed by
  winget from `GyanD/codexffmpeg` 9.0.1 `ffmpeg-9.0.1-essentials_build.zip` (SHA256 from the winget manifest); .NET SDK
  8.0.424, no `global.json`, no `.github`; version-bound records: D009 (seek / `fps` behaviour), D022 (atempo latency,
  guarded by `FfmpegSpeedIntegrationTests`), D023 (colour, AAC priming), the Step 8.6 measurements; the tests use
  libx264, libx265, aac, lavfi sources, showinfo / ashowinfo / atempo / apad / scale / setparams — all in essentials.
  Proposed and confirmed: 9.0.1 essentials pinned by SHA256, `windows-2025`, SDK 8.0.424, Debug, `-warnaserror`,
  the full suite with TRX and a strict skip gate (D024 "Refined in Step 9.9").
  - `0b8da2b`: `.github/workflows/ci.yml` (actions: checkout v7, setup-dotnet v6, cache v6, upload-artifact v7 — the
    current majors) and `.github/scripts/Assert-TestResults.ps1`. Checked before publishing: the YAML parses; the
    version check's pattern matches the local ffmpeg / ffprobe; `dotnet build -warnaserror` 0 warnings; the gate on a
    full local TRX run passes (8 files, 1779 / 2 / 0) and fails on edited copies — a Video test skipped for missing
    ffmpeg, a 4K scene skipped with another reason, a failed test, a missing TRX file. Not run locally: the archive
    download and its SHA256 (the first CI run did both).
  - Published (authorised): `feat/phase-9-quality` pushed to `origin`, PR #7 to `main`
    (https://github.com/Proskagit/boulder-video-editor/pull/7).
  - First CI run (36462308940, `0b8da2b`): every step up to the tests green (FFmpeg downloaded, SHA256 and version
    right, build 0 warnings); 1 of 1781 tests failed — `AnalysisConcurrencyIntegrationTests`: the first four analyses
    ended at 4.78–4.86 s against the expected 1.8–3.5 s (2 s timeout); the gate reported it and the two allowed skips
    only. Cause: the absolute window included process start-up (the scripted ffprobe via `cmd`, the stream probe),
    far slower on the runner. `b96188c`: the test checks the property relatively (every first analysis ≥ 0.9 timeout;
    queued ones end ≥ 0.9 timeout after the last first one); a mutation without the slot limit (the max-processes
    assertion switched off) fails it (queued ended 0.0002 s after the first ones); 3 × green locally.
  - Second CI run (36463075887, `b96188c`): green — ffmpeg / ffprobe from the pinned copy, 9.0.1-essentials; build
    0 warnings / 0 errors; tests 1779 passed, 2 skipped (the two 4K scenes, "Heavy scenario"), 0 failed (Core 395,
    Timeline 261, Project 292, UI 334, Export 82, Rendering 58, Video 290, ExportEndToEnd 67 + 2); gate: 8 TRX files.
  - Limits (for 9.10 / the owner): `WasapiAudioOutputDeviceTests` pass on the runner without an audio device (nothing
    verified there — real devices stay manual); 4K scenes not in CI; making the check required (branch protection) is
    the owner's setting.
- Step 9.9 accepted and closed (2026-09-28): `0b8da2b`, `b96188c`, closeout `e8f2410` (CI run 36464019438 green: 1779 / 2 / 0).
- Step 9.10 — final verification & closeout (2026-09-28 / 29).
  - The Phase 9 manual test plan run as a whole in the real app (`dotnet run` at `e8f2410`), driven through its UI: the Windows
    file dialogs (file name box and buttons set through Win32 messages), UI Automation, real cursor moves and key presses
    (`keybd_event`, navigation keys as extended keys), screenshots; logs and processes read alongside; test media and
    projects generated with ffmpeg / as `project.json`. Results per scenario: `docs/PHASE9_MANUAL_TEST_PLAN.md` "Formal run
    (Step 9.10)". 58 pass, 0 fail, 9 without a manual form. Every export check went through the UI (5, 30, 43, 52–55).
  - Findings, classified with the product owner as plan clarifications (D024 "Refined in Step 9.10"): 55 — memory stays on a
    plateau after exports (401 MB idle → ~1.36 GB, flat over 10 exports, not returned after 30 s; before A: ~0.9 GB, the same
    pattern) — no growth, no leak; 53 — the Preview's ffmpeg of the open project stay after an export (only the export's must
    be gone); 52 — the progress window is modal: during an export the main window is disabled (IsWindowEnabled = false), real
    clicks / keys do nothing. The first 52 check had forced the disabled window to the foreground and injected keys; that
    is not what a user can do, so the plan was corrected and 52 re-checked with real input.
  - 14–17 with the owner: default device switched while paused (G6 → Mi TV) and while playing (sound stays until a seek), USB
    headphones unplugged while playing ("Playing without sound", no jump, next Play on the new default) and while paused
    (next Play at once on the new default); each checked by the app log and a loopback capture of the devices (the tone's
    frequency). A first 15 attempt with Loop on moved the sound at a loop wrap — a wrap is a new start (9.3e), repeated
    with a 1 h clip. Residual: the status bar keeps "Playing without sound…" after the sound is back.
  - `docs/EXPORT_MANUAL_TEST_PLAN.md` as a regression: 13 pass (9 optional, not hit); result log updated.
  - Quality gates: `dotnet build --no-incremental` 0 errors / 0 warnings; the full suite once and three times with
    `--blame-hang`: 1779 passed, 2 skipped (4K), 0 failed every time (Core 395, Timeline 261, Project 292, UI 334, Export 82,
    Rendering 58, Video 290, ExportEndToEnd 67 + 2); the 4K scenes with `AIVE_HEAVY_TESTS=1`: 2 / 2; CI green at `e8f2410`
    (run 36464019438) and on the closeout commit (see the PR).
  - Test-automation notes (not app defects): SendKeys' modifiers don't reach Avalonia (keybd_event does); non-extended
    arrow keys with Shift act as the numpad; the file dialogs' name box limits typed text, WM_SETTEXT does not; Serilog's
    file sinks flush with a delay, so log slices go by the lines' timestamps; a second app instance writes `app-*_001.log`.
  - After the closeout (2026-09-29): PR #7 had already been merged at `e8f2410` (merge `8210929`, CI green on `main`), so
    the closeout `dcb86cb` was only on the branch; a manual CI run on it (`workflow_dispatch`, 36537088545) failed twice on
    an unchanged tree: `AnalysisConcurrencyIntegrationTests` saw 2, then 3 hanging probes at once instead of 4 (sampled
    processes; the first analyses' 2 s windows no longer overlapped on a slow runner) and `WaveformIntegrationTests` got
    "FFprobe could not be found" (a new locator per analysis ran its PATH probe with a 5 s timeout, missed under load).
    Fixed in the tests only (product owner): the limit test holds the first analyses in their slots with a gate the test
    opens and checks by marker files that no queued analysis ran any ffprobe meanwhile; the timeout test measures from the
    first freed slot (a queued analysis ends ≥ one timeout after it) with a 10 s timeout that the stream probe must outlast;
    the waveform tests use the ffprobe found once. Mutations (all caught): no slot limit → both concurrency tests; timeout
    counted from queueing → both; waveform ignoring the container start time → the waveform test. Under a local load that
    saturates every core (three slow 4K encodes, the test run ~20× slower) the stream probe can outlast any fixed timeout —
    the one speed assumption left, stated in the test.
- Known issues mapped to Phase 9 steps: close hang, analysis cancellation / concurrency, audio device change,
  `ffmpeg-*.log`, backup message → 9.3 (done); Media Browser thumbnails / cache → 9.4 (done); timeline waveforms →
  9.5 (done); `AppPaths.UnsavedThumbnailCacheRoot` naming both caches → 9.8 (done, now `UnsavedCacheRoot`); hotkey
  guard not exercised in the running app → 9.6 (done, 9.6d); `PlaybackFrame.Picture` → 9.8 (done, removed);
  `Project.Tests` hang → watched (9.10);
  L1-c → stays open.

## Phase 8 (complete)

Phase 8 — Export: **complete** (accepted by the product owner on 2026-09-25; commit `8786491`, PR #6), branch `feat/phase-8-export` (from `2f0e26f`, the Phase 7 closeout).
Scope (DEVELOPMENT_PLAN): Timeline → MP4 (H.264/AAC) with everything Phase 7 added. Decisions: D023.

### Phase 8 — Export (complete)

Product decisions (product owner, 2026-09-24; recorded as D023):
- Architecture A: C# compositor + FFmpeg as the encoder only; the export is an offline rendering of the
  Preview from the same `PlaybackSnapshot` with the Core rules (D018/D009/D022/D013), no filtergraph.
  Core must not depend on Avalonia; the rasterizer is backend-specific and chosen by a spike in Step 3.
- Offline / unsupported / not analysed media block the export (preflight lists all of them); a decode
  error aborts it (no substitute frames/silence, partial output deleted); a missing font is a warning and
  falls back as in the Preview.
- Fixed format: CRF 18 + preset medium, no presets/bitrate; size = canvas, rate = exact project rate;
  always an AAC 48 kHz stereo track (silence if needed).
- Modal progress + Cancel, editing blocked; `LastExportSettings` is session state (not dirty, no undo);
  HDR/10-bit out of scope; performance secondary to correctness and parity.

Planned steps: 1 contract + D023 + preflight · 2 offline source-frame reading · 3 rasterizer spike +
compositor (shared draw plan in Core) · 4 offline audio mix (shared placement) · 5 FFmpeg encoder (Video) ·
6 `ExportService` orchestration · 7 export UI · 8 end-to-end Preview ↔ Export parity + measurement ·
9 closeout.

- Step 1 done (D023) — export contract, no rendering/encoding yet:
  - Core `Core/Export`: `ExportFormat` (MP4, H.264 CRF 18 / medium, AAC 48 kHz stereo 192 kbps, `.mp4`),
    `ExportOutput.For(snapshot)` (canvas, exact rate, whole frames covering the duration, matching
    48 kHz sample count), `ExportJob` (snapshot + full output path), `ExportProgress` / `ExportStage`,
    `ExportException` / `ExportFailure`, `ExportPreflight.Check(project, outputPath, environment)` →
    `ExportPreflightResult` (all issues, errors before warnings; job only without errors; issues grouped per
    media file / font with every affected clip in timeline order; only clips that reach the output).
  - `IExportService` now takes an `ExportJob` (was the mutable `Sequence` + media list + `ExportSettings`)
    and has `IsAvailableAsync` for the preflight.
  - `ExportSettings`: `Width`, `Height`, `FrameRate` (double), `VideoBitrateBps`, `AudioBitrateBps` removed
    (entity and DTO). Older `project.json` values are ignored on read (unknown properties, D014), never make
    a file damaged and are not written again; `formatVersion` stays 2; unknown format enums stay damaged.
  - Stale comments fixed (`SpanStatus.Unsupported`, `PlaybackSnapshotBuilder`, `IVideoEngine`, Export
    `ModuleInfo`, `ProjectSettings.AudioSampleRate` documented as unused); D010 marked partly superseded,
    D018/D021 point to D023; ARCHITECTURE (Export section), DEVELOPMENT_PLAN, ROADMAP updated.
  - Found while testing: `Path.GetFullPath` in .NET 8 accepts characters Windows can't store (`|`), so the
    preflight checks invalid file-name/path characters itself.
  - Tests: Core `ExportPreflightTests` (30 incl. theory rows), `ExportOutputTests` (10); Project
    `ExportSettingsPersistenceTests` (10: a Phase 7 `lastExportSettings` block loads, legacy values never
    damage, saving writes only path + format and stays v2, null/missing → defaults, unknown enums damaged);
    3 existing Project tests adjusted to the removed fields. Mutations (all caught): no relevance filter →
    1 failure, no "file gone now" check → 1, case-sensitive font grouping → 1, no invalid-character check → 1.
  - Full suite green: 1161 (Core 315, Timeline 257, Project 259, UI 193, Video 137); build 0 warnings.
  - Open before Steps 2–5: see the Step 1 report (rasterizer spike, move of `CompositionDrawPlan` to Core,
    extraction of the audio placement, `LastExportSettings` update API in Step 7).
- Step 1 accepted by the product owner (2026-09-24). Added before Step 2: `ExportOutputTests.Frame_count_boundary`
  (23.976 / 29.97 / 25: exactly N frames → N, last index N − 1; one tick more → N + 1; one tick less → N; less
  than one frame → 1) and, in Export.Tests, `FrameCount == FrameMath.CeilingFrame(Duration)` for 2 000 random
  durations per rate (playback's last frame is `CeilingFrame − 1`).
- Step 2 done (D023 refinement) — offline source-frame selection, no compositor/audio/encoder yet:
  - `src/Export`: `ExportFrameSource` (public; output frame n → `LayersAt(FromFrame(n))`, a decoded frame per
    picture layer, text layers without frame; ascending frames within `[0, FrameCount)`; readers only for the
    picture layers of the current frame) and `ExportPictureReader` (internal; per clip, sequential and
    blocking: opens at the layer's first visible frame with that frame's sample point, then advances while the
    next frame `IsAtOrBefore` the point — `SourceFrameSelector.Select` semantics incl. hold-first/hold-last;
    stills decoded once; full resolution (max 16384), software decoding; every failure → `ExportException`).
    `ExportDecodeSettings`. Export references Core only.
  - Reused Core: `PlaybackSnapshot` / `LayersAt` / `PictureLayer` / `TextLayer`, `SourceFrameSelector`
    (`SamplePoint` with `ClipSpeed`, `IsAtOrBefore`), `ExportOutput.FrameCount`, `IVideoDecoder` /
    `VideoDecodeRequest` / `DecodedFrame`, `MediaTime.FromFrame`. Nothing of D009/D018/D022 re-implemented.
  - New test project `tests/Export.Tests` (Core, Project, Timeline, Export; links `PlaybackFakes.cs` and
    `TimelineFixture.cs`; Timeline and Export grant it internals). `FakeVideoDecoder.FailAfter(…, software:)`
    added (a genuine failure also in software; default unchanged) and a stream of a source without frames
    now starts at 0 (was index −1, which produced a bogus frame).
  - Tests: Export `ExportFrameSelectionContractTests` (12 cases: every output frame vs the Preview's
    `VideoPipeline` playing from 0 and after seeks, same snapshot and fake sources — 23.976 / 29.97 × 1× /
    0.25× / 4× with trim start/end, split, a moved half (gap), a 25 fps 1.35× layer over both halves; hold-first
    (stream starting 3 frames late) at 23.976 / 29.97; hold-last (50-frame stream under a longer clip) at 1× and
    4×; culling under an opaque full-canvas video with an image and text — culled clip closed and reopened,
    still decoded once) and `ExportFrameSourceTests` (16: stalled decoder blocks instead of returning an
    earlier frame, mid-stream failure, open failures incl. ffmpeg missing, stream without frames, offline /
    unsupported span is an error, full resolution + software request, forward skipping in one stream and
    ascending order, cancellation and dispose, reader closed when the layer leaves, Export doesn't reference
    Timeline, FrameCount = CeilingFrame); Video `ExportFrameSourceIntegrationTests` (real ffmpeg, new
    1920 × 1080 test file: export frames 1920 × 1080 vs the Preview's ≤ 1280 × 720 — same frame numbers at 1×,
    0.25×, 4×, and equal to ⌊in + (n − start)·s + ½·min(s, 1)⌋; every stream closed); Core
    `ExportOutputTests.Frame_count_boundary` (3).
  - Mutations (all caught): speed ignored → 7 failures; next frame instead of the selected one → 15; no
    hold-last → 3; no culling → 1; no hold-first → 2; readers kept while culled → 2.
  - Found while testing: the new Video test first compared the process-wide `FfmpegProcess.LiveProcesses` and
    was flaky; replaced by counting its own streams. Its extra second then exposed a pre-existing race: the
    ffmpeg-decoding `DisplayOrientationIntegrationTests` ran outside the media collection, in parallel with the
    lifecycle tests that assert the global counter (`FfmpegAudioDecoderIntegrationTests.PlaybackLifecycle…`
    failed 1 in 3). Fixed by putting it in the media collection (Video.Tests 6 consecutive runs green; without
    the new test the race was not observed in 8 runs).
  - Full suite: 1193 (Core 318, Timeline 257, Project 259, UI 193, Export 28, Video 138), 3 consecutive runs
    green; `dotnet build --no-incremental` 0 warnings.
  - Open before Step 3: see the Step 2 report.
- Step 2 accepted by the product owner (2026-09-24).
- Step 3 done (D023 refinement) — shared composition plan + rasterizer; no audio/encoder/service/UI yet:
  - Refactor: `MediaTime.ToFrameCeiling` (Core); `FrameMath.CeilingFrame` delegates to it; Export's copies removed.
  - Spike (scratchpad, not in the repo), Avalonia 11.1.3 with the app's platform init: `RenderTargetBitmap` +
    `DrawingContext` off the UI thread work and match UI-thread bytes; text (3 families incl. a missing one × 3
    alignments) identical on both threads, a missing family falls back to the default (Segoe UI); 1 200 1080p renders
    on 4 threads deterministic; handles 586 → 586 and ~72–76 MB private over 3 × 400 renders; ~3.6 ms per 1080p
    frame. `SolidColorBrush` off the UI thread throws → immutable brushes only. First attempt hung: awaiting on the
    thread that ran `SetupWithoutStarting` posts continuations to a dispatcher nobody pumps (test harness now runs
    the dispatcher on its own thread). Decision: Avalonia offscreen, no SkiaSharp reference.
  - Core `Composition/CompositionDrawPlan.cs`: `ResolvedLayer`, `DrawOperation` → `FrameDraw` / `TextDraw` (text box
    rule documented), `CompositionDrawPlan` (`Build`, `Operation`, `Viewport`, `Bounds`, black `Background`),
    `ICompositionRasterizer`. UI: `PreviewDrawPlan` (Preview-only `PlaceholderDraw`, pending skipped) replaces the
    UI `CompositionDrawPlan`; `CompositionPainter` (the drawing routine formerly inside `CompositionView`, immutable
    brushes/pens, `Layout(text)`), `FrameBitmap` (straight-alpha bitmaps), `AvaloniaCompositionRasterizer`;
    `CompositionView` now = `PreviewDrawPlan` + `CompositionPainter`. Export: `ExportFrame` carries the canvas and
    `ResolvedLayer`s (was `ExportLayerPicture`) and builds its plan with `DrawPlan()`. UI.csproj allows unsafe code
    (pinning the caller's span for `CopyPixels`).
  - Found and fixed (Preview): layer bitmaps were `AlphaFormat.Opaque` → transparent image areas drawn opaque; now
    `Unpremul` (ffmpeg's straight alpha, verified). Video frames unchanged. Needs a manual look with a PNG with
    transparency in the running app.
  - Tests: Core `CompositionDrawPlanTests` (28: background/clip, vertical canvas, crop of each side at two decoded
    sizes, contain fit, scale/rotation 0/90/180/270/30/−90 and position = D018 transform, exact quarter turn,
    opacity + frame passed through, unknown source size, missing frame, order, culled/transparent/blank layers,
    text transform, viewport composition) and `MediaTimeTests` `ToFrameCeiling` (3); UI `CompositionDrawPlanTests`
    kept with unchanged expected values (API renamed) + "Preview plan without playback states = Core plan"; Export
    `ExportFrame.DrawPlan` test; new project `tests/Rendering.Tests` (50): `RasterGeometryTests` (black background,
    11 transform rows incl. sub-pixel position, 30°/45°, clipping, 5 crop rows with a quadrant pattern, opacity
    blend, straight alpha, order, vertical canvas, Preview letterbox clip, Preview == export bytes for pictures,
    rasterizer reuse over 300 frames with stable handles, contract errors) and `TextRenderingTests` (14 Preview ==
    export byte-equality cases: one/several lines, Left/Center/Right, 12/40/200 px, Segoe UI/Consolas/Times New
    Roman/missing family, rotation, scale, opacity, clipping at the canvas edge, trailing spaces; fallback = default
    family bytes; another family really used; box centred ±1 px; line alignment ±1 px; size and scale ×2 ±3 px;
    90° turn; colour and opacity; letterbox clip; preview at half size = export geometry / 2 ±2 px).
  - Mutations (all caught): old Opaque alpha → 1 failure (Rendering); viewport not applied → Core 1, UI 2; text box
    not centred → 6; crop not normalized → Core 5, UI 2; no clip → 2; no background → 17; alignment ignored → 1.
  - Full suite: 1276 (Core 349, Timeline 257, Project 259, UI 194, Export 29, Rendering 50, Video 138), 3
    consecutive runs green; build 0 warnings. App starts (shell initialized, no errors in the log).
  - Open before Steps 4/5: see the Step 3 report.
- Step 3 manually checked and accepted by the product owner (semi-transparent PNG in the running Preview; `Unpremul` stays).
- Step 4 done (D023 refinement) — offline audio PCM; no encoder/AAC/muxing/service/DI/UI:
  - Core `Playback/AudioPlacement.cs`: `AudioPlacement` (owned samples, source position for a timeline sample,
    placement of a decoded stream, decode request; 1× and other speeds) and `AudioMix` (gain, add, clamp).
    `AudioSpanReader` uses the placement instead of its inline formulas (ring buffer and underrun semantics unchanged;
    its mixing loop now `AudioMix.Add` over the ring's two contiguous pieces), `AudioMixer` uses `AudioMix.Clamp`,
    `AudioPipeline` `AudioMix.Gain`.
  - Export: `ExportAudioSource` (public, sequential `ReadAsync`, exactly `AudioSampleCount` frames of 48 kHz stereo
    float, silence where nothing plays) and `ExportAudioReader` (internal, per audible span, blocking, errors →
    `ExportException`). Muted clips / volume 0 are not decoded.
  - Test infrastructure: `FakeAudioDecoder.Fail(path, error)` and `FailAfter(path, samples)` (defaults unchanged);
    Export.Tests links `AudioFakes.cs`.
  - Tests: Core `AudioPlacementTests` (bounds, partition, span = timing, 1× exact ×4, speeds ×3, worked 0.25×/4× examples,
    resume/pause ×3, split ×3, trim ×3, SourceIn/SourceOut ×4, request) and `AudioMixTests` (6); Export
    `ExportAudioContractTests` (13: export == Preview pipeline + mixer, sample for sample — 1×/0.25×/4×/1.35× with trim,
    split, gap, hidden video track at 0.5, overlapping clip at 2, muted clip, muted track; exact 1× values; split without
    a seam; late-starting and short sources; decoder prerolls 20 000 / −3 000 / 0; clipping at +1 and −1 after the sum;
    silent project) and `ExportAudioSourceTests` (15: sequential exact count, whole frames, slow decoder waited for,
    open failures incl. ffmpeg missing, mid-stream failure, empty stream = silence, audible offline/unsupported → error,
    inaudible offline → silence without decoding, decoder only while the clip plays, cancellation, dispose); Video
    `ExportAudioIntegrationTests` (real ffmpeg, 0.25×/1×/4×: export == Preview exactly, bursts ±5.07 ms / ±0.05 ms at 1×,
    no drift, one stream opened and closed).
  - Mutations (all caught): speed placement with the 1× rule → Core 6, Timeline 1; pre-window samples not dropped → 1
    (needed the new preroll test — the fake's 100-sample preroll never produced a whole chunk before the window); export
    without clamp → 2; muted clips decoded → 6; Preview mixer without clamp → Timeline 1, Export 2; readers never
    released → 1.
  - Found: the ffmpeg decoder streams don't treat a non-zero exit after output as an error (audio: never; video: only
    before the first frame) — a mid-stream process failure would export as silence / a held frame. Not changed
    (touches Step 2 and realtime behaviour); proposal in the Step 4 report.
  - Full suite: 1338 (Core 380, Timeline 257, Project 259, UI 194, Export 57, Rendering 50, Video 141), 3 consecutive
    runs green; `--no-incremental` build of every project 0 warnings (App built to a scratch folder: the product owner's
    running app held its bin folder). No test leaves an ffmpeg process (the two running belonged to that app).
  - Open before Step 5: see the Step 4 report.
- Step 4 accepted (2026-09-24); follow-up before Step 5 — strict end of stream for the export:
  - Core: `VideoDecodeRequest.StrictEnd`, `AudioDecodeRequest.StrictEnd` (default false = the old behaviour).
  - Video: `FfmpegProcess.AbnormalExitAsync` (the one exit-code check); `FfmpegVideoFrameStream` throws `DecoderFailed` at the
    end when ffmpeg failed and nothing was delivered (unchanged) or the request is strict ("ended early after N frames");
    `FfmpegAudioStream` does the same when strict (before: never checked). `FfmpegVideoDecoder` / `FfmpegAudioDecoder` pass
    the flag through.
  - Export: `ExportPictureReader` and `ExportAudioReader` request `StrictEnd = true`. Preview readers don't set it.
  - Tests: Video `StrictEndOfStreamTests` (15; the "ffmpeg" is a script running the real ffmpeg with fixed arguments, then
    exiting with a chosen code): video and audio stream end × exit 3/0 × strict/not; cancellation while the end is pending
    (the script keeps stdout open 10 s) → `OperationCanceledException` within 8 s, no process left; `ExportFrameSource`
    with a crash after 10 frames → `DecodeFailed` at frame 9, normal exit → hold-last; `ExportAudioSource` crash after
    0.5 s → `DecodeFailed`, normal exit → silence; Preview `VideoPipeline` / `AudioPipeline` with the crashing decoder →
    last frame held (no DecodeError) / samples then silence. Every test checks `FfmpegProcess.LiveProcesses` and that no
    ffmpeg/ping it started is alive.
  - Mutations (all caught): video strict ignored → 2; audio strict ignored → 2; export video not strict → 1; export audio
    not strict → 1; strict everywhere (Preview changed) → 2.
  - Full suite: 1353 (Core 380, Timeline 257, Project 259, UI 194, Export 57, Rendering 50, Video 156), 3 consecutive runs
    green; every project built `--no-incremental` with 0 warnings (App to a scratch folder while the product owner's app
    was running). Afterwards the only ffmpeg alive belonged to that app.
- Step 5 done (D023 refinement) — ffmpeg encoder; no service/DI/UI/orchestration:
  - Experiments first (scratchpad, FFmpeg 9.0.1): colour (untagged = BT.601 matrix, red Y 81; `-colorspace` alone leaves
    primaries/transfer unknown; explicit scale + setparams = BT.709 limited ±1, all tags, RGB round trip ≤ 3), AAC priming
    (1024 samples, pts −1024, removed by the edit list; decoded = written samples; identical for single-pass and two-pass
    with stream copy), rational rates (exact pts and durations at 23.976/29.97/25/59.94/24/50, one frame included).
  - Core `Export/IExportEncoder.cs` (`IExportEncoder`, `IExportEncoding`). Video `FfmpegExportEncoder` +
    `FfmpegExportEncoding` (two passes, temp files next to the destination, move on success, cleanup otherwise);
    `FfmpegProcess`: optional stdin (`redirectStdin`, `Stdin`, `CloseStdin`), `Dispose` tolerates an unflushable stdin.
  - Tests (Video, real ffmpeg): `FfmpegExportEncoderTests` (17: command lines; 23.976/29.97/25/59.94 exact pts, duration,
    nb_frames, H.264 High yuv420p, BT.709 tags, every frame once in order; sub-frame project = 1 frame + 1 602 samples;
    colours ×2 (normal and padded stride): YUV vs BT.709 formula ±1, RGB round trip ≤ 3, byte order; AAC-LC 48 kHz
    stereo, 192 429 bit/s, peak unchanged; silent track; priming: pts −1024, start 0, duration_ts = samples, burst
    +0.5 sample; A/V sync 23.976/29.97/25, short project, audio starting later, several bursts: |Δ| ≤ 0.035 ms, audio end
    − video end ∈ [0, 1 sample]; audio up to the end / ending earlier) and `FfmpegExportEncoderFailureTests` (12: ffmpeg
    missing, folder missing, failing audio/video pass after reading and at once — existing destination untouched,
    success replaces the destination, cancelled write, write blocked by an encoder that never reads ended by
    cancellation < 5 s, cancelled completion, dispose of an unfinished encoding, order/count violations; every test:
    process counter at baseline, no ffmpeg/ping left, no temporary file).
  - Mutations: no BT.709 handling → 7 failures; rate as a rounded decimal → 6; output written straight to the
    destination → 5; exit code ignored → 2. An explicit kill-on-cancel for blocked writes survived its mutation (.NET
    already cancels the pending pipe write) and was removed again; the blocked-write test stays as the guard.
  - Full suite: 1382 (Core 380, Timeline 257, Project 259, UI 194, Export 57, Rendering 50, Video 185), 3 consecutive runs
    green; every project `--no-incremental` 0 warnings (App to a scratch folder, the product owner's app still running);
    only that app's ffmpeg alive afterwards.
  - Open before Step 6: see the Step 5 report.
- Step 5 accepted by the product owner (2026-09-24).
- Step 6 done (D023 refinement) — `ExportService` orchestration; no export UI / dialog / settings / lifecycle:
  - Export `ExportService : IExportService`: Preparing (one rasterizer from `Func<ICompositionRasterizer>`, encoder
    start) → Audio (`ExportAudioSource` → `WriteAudioAsync`, 0.5 s chunks, until the source ends) → Video (per frame
    `ExportFrameSource` → `ExportFrame.DrawPlan()` → rasterizer → one reused BGRA canvas, stride = width · 4 →
    `WriteFrameAsync`) → Finalizing (`CompleteAsync`). `Task.Run`; progress = existing `ExportProgress` (Preparing 0/1,
    Audio samples, Video frames, Finalizing 0/1 → 1/1 after success). No preflight re-checks, no composition/audio/output
    logic; failures and cancellation propagate unchanged; `await using` disposes sources, rasterizer and the unfinished
    encoding on every other exit. `IsAvailableAsync` = `IFfmpegLocator`. Export.csproj: Logging.Abstractions (as Video).
  - App DI: `IExportEncoder` → `FfmpegExportEncoder`, `Func<ICompositionRasterizer>` → `new AvaloniaCompositionRasterizer()`,
    `IExportService` → `ExportService` (resolved from `AddAiVideoEditor()` in a scratch console: ffmpeg found, available).
  - Tests: Export `ExportServiceTests` (21, fakes: stage order + exact audio = `ExportAudioSource`'s PCM + every frame's
    plan/canvas/stride; progress monotonic per stage, 1/1 only after completion; off the calling thread; one rasterizer
    per export; cancellation during audio / video / completion / blocked encoder writes (audio, frame) / before start;
    video + audio decode failure, ffmpeg missing in the decoder, encoder failures at start/audio/frame/complete incl.
    `OutputFailed` — same exception instance; rasterizer failure; every part disposed, encoding never completed).
    New project `tests/ExportEndToEnd.Tests` (26, real ffmpeg + Avalonia, links `RenderHarness.cs`, `FfmpegTools.cs`,
    `ExportEncoderHarness.cs`; Timeline/Video grant it internals): project → preflight → service → MP4, every export
    checked with ffprobe (H.264 yuv420p, size, exact `r_frame_rate`, `nb_frames`, AAC-LC 48 kHz stereo, decoded sample
    count = `AudioSampleCount`, duration ±1.1 ms), only the MP4 in its folder, `FfmpegProcess.LiveProcesses` = 0.
    Composition (9 scenes: solid, crop, scale, rotation, opacity, text, layers, vertical 180 × 320, hidden track):
    decoded MP4 vs encoded canvases mean |Δ| ≤ 3, Preview (its `VideoPipeline` + `CompositionView` at canvas size)
    byte-equal to the export canvas at frames 0/12/24, scene-specific pixels. Audio: one clip, overlap + muted clip +
    muted track, hidden video track keeps sound (black picture), 2× speed (bursts on the 0.25 s grid ±10 ms), no
    audio → silent AAC track. A/V sync at 23.976/29.97/25 (white frames vs burst onsets ±1 ms, no drift), 3-frame and
    1-frame projects. Failures: success replaces an existing file; cancellation in audio/video/finalizing; source
    deleted after preflight → `DecodeFailed`; folder deleted → `OutputFailed`; ffmpeg missing → `EncoderUnavailable` —
    destination byte-identical, no temporary file, no process.
  - Mutations (all caught): export on the caller's thread → 3 failures; Finalizing 1/1 before `CompleteAsync` → 4;
    encoding not disposed → 8; failures wrapped into `ExportException` → 8; cancellation turned into
    `ExportException` → 5; a rasterizer per frame → 3; frame source not disposed → 8; audio / frame write without the
    token → 1 each (needed the new blocked-encoder test). The first "caller's thread" mutation hung the off-thread test
    (its blocking factory waited forever); the wait is now bounded so the mutation fails instead.
  - Found: at 2× a burst starting exactly at the clip's `SourceOut` leaves ~10 ms of energy before the clip end
    (atempo window, Step 4 placement — Preview identical); not changed, the speed test ends the clip away from a burst.
- Step 6 accepted by the product owner (2026-09-25).
- Step 7 done (D023 refinement) — export UI; no pipeline change, no Step 8:
  - UI: `ExportWorkflow` (UI/Services, like `ProjectFileWorkflow`): `ExportPreflight` without the output file (its
    output-file issues wait for the second check) → errors listed apart from warnings, stop; warnings → Continue /
    Cancel → save-file picker (`IFilePickerService.PickSaveFileAsync`, new; `.mp4` filter, starts at
    `LastExportSettings.OutputPath` or the project folder + name; no overwrite prompt of its own) → `ExportPreflight`
    with the file (job + snapshot) → "Replace file?" for an existing file → `EditingLock` + modal progress window →
    `IExportService.ExportAsync` → close window, unlock → outcome: success (dialog + status with the path,
    `LastExportSettings.OutputPath` set, not dirty, no undo step), cancelled (status only), failure per `ExportFailure`
    (dialog + status, logged as warning), anything else = unexpected error (generic dialog, logged as error with the
    exception). Picker cancelled → silent.
  - `ExportProgressViewModel` (stage, done/total, percent = done/total, detail text, Cancel = `cts.Cancel()` once,
    "Cancelling…"); the service's reports only store the latest value, the window's `DispatcherTimer` pulls it
    (Preview tick pattern) — no marshalling, nothing after close. `IExportProgressDialog` /
    `AvaloniaExportProgressDialog` (modal, built in code like `AvaloniaDialogService`; title-bar close = Cancel; closes
    only via `Close()` after `ExportAsync` returned).
  - `EditingLock` (singleton, shared): Toolbar New/Open/Save/Save As/Undo/Redo/Import/Export, Timeline Split/Delete/
    +Video/+Audio/+Text and drag/trim/drop, Inspector clip fields (`IsEditingAllowed`, edits rejected and fields
    re-synced), Media Browser Import/Add to Timeline — all disabled while locked; playhead, zoom, snapping, selection,
    playback unchanged. Optional constructor parameters (old call sites unchanged); undo/redo semantics unchanged.
  - DI: `EditingLock`, `IExportProgressDialog` → `AvaloniaExportProgressDialog`, `ExportWorkflow`; the whole graph
    validated with `ValidateOnBuild` in a scratch console.
  - `LastExportSettings`: session state on the project, updated only after a successful export, never dirty/undoable.
    No new settings. (Serialization removed at the closeout, see below.)
  - Tests: UI `ExportWorkflowTests` (22: command availability/lock; empty project; errors vs warnings; warnings accept /
    stop; ffmpeg missing; picker cancelled silently; picker defaults; `.mov` reported not renamed; replace confirmation;
    success path / status / `LastExportSettings` / not dirty / no undo / nothing imported; progress values stage by stage
    and success only after the task; snapshot fixed at start; cancel = token only, window and lock kept while unwinding,
    no second export, not an error, destination unchanged; closing the window cancels; editing lock across panels incl.
    an Inspector edit and a drop while locked; 4 failure categories; unexpected error logged with the exception;
    distinct messages). Rendering `ExportProgressDialogTests` (2, real Avalonia window: timer shows progress, title-bar
    close only cancels, Cancel once, `Close` closes). UI internals visible to Rendering.Tests (window accessor).
  - Mutations (all caught): no editing lock → 2; no replace question → 1; cancellation as failure → 3;
    `LastExportSettings` on every outcome → 5; window closed on cancel → 1; first preflight ignored → 3; Inspector not
    guarded → 1; Timeline not locked → 1; unexpected error not logged → 1.
  - Manual test plan: `docs/EXPORT_MANUAL_TEST_PLAN.md` (14 scenarios) — run at the closeout, see below.
- Step 7 accepted by the product owner (2026-09-25) with one contract correction, done:
  - `LastExportSettings` is session-only (D023 corrected): `ProjectSerializer` no longer writes or reads it
    (`ProjectFileDto.LastExportSettings`, `ExportSettingsDto` and both mappings removed; recovery files use the same
    DTO). A `lastExportSettings` of an older file is ignored as an unknown property (D014) — any content, also formats
    that used to make the file damaged; an opened project starts empty. `ExportWorkflow` unchanged.
  - Tests: Project `ExportSettingsPersistenceTests` rewritten (10: project file and recovery file never contain it; an
    older file's value is not restored; 6 older values incl. unknown formats, null, number, string, array load; Save
    after an export through `ProjectService` writes no `lastExportSettings`, keeps the value for the session, Open
    starts empty); `ProjectSerializerRoundTripTests` expects it not restored; one validation test no longer removes it.
- Step 7 manual test (2026-09-25): `docs/EXPORT_MANUAL_TEST_PLAN.md` 14/14 PASS, 0 FAIL, 0 BLOCKED — the current build driven
  through its real UI (UI Automation; scenario projects written with `ProjectSerializer`, outputs mostly at the picker's
  suggested path). Successful MP4s checked with ffprobe (H.264 High yuv420p BT.709, exact rate/frames, AAC-LC 48 kHz
  stereo, full decode clean, flashes vs bursts ≤ 0.02 ms) and played with Windows Media Foundation; Preview == export on
  text / transforms / hidden track; cancel in Audio / Video / Finalizing and a source vanishing mid-export leave an
  existing output byte-identical and no temporary file; Replace only after confirmation; re-export byte-identical.
  Observed, not export defects: the Preview's idle decoders keep the sources under the playhead open (they can't be
  renamed while the project is open — Phase 5 behaviour); the known close hang after opening a project reproduced
  (not investigated, still open).
- Step 7 closed (2026-09-25).
- Step 8 — end-to-end Preview ↔ Export parity + measurement (D023 "Refined in Step 8"); tests only, no production change.
  Product owner decisions at the discovery (2026-09-25): A1 + A2 + A3 (1–2 cases) + A4; B software decoding in the tests
  (`Hardware = Auto` not a criterion); C measurement as a scratch tool, not in the suite, no `ExportService`
  instrumentation; D stop and report any production divergence (none was found); E sources PNG alpha, JPEG,
  display-matrix 90°, speed 0.25×/2×/4×, source rate ≠ project rate, 4K (no VFR/HEVC); F 4K/long/measurement scenarios
  out of the fast suite (`HeavyFfmpegFact` — only with `AIVE_HEAVY_TESTS=1`). Sub-steps, each accepted separately:
  - 8.1 generators (`E2EMedia`: `Pattern(rate, w, h, seconds, crf)`, `Pattern1080`, `Pattern4K`, `PngAlpha`, `Jpeg`,
    `Rotated90`; `ProjectBuilder.Image`) and `GeneratedMediaTests` — every generated file checked on itself with
    ffprobe/ffmpeg and as the app sees it (analysis, decoder, `PlaybackSnapshotBuilder`); 6 mutations caught.
  - 8.2 `ExportParityCanvasTests` (15, A1): the Preview draws the export canvas byte-equal for PNG alpha (plain and
    transformed), JPEG (plain and cropped), rotated video (landscape pillarbox, portrait), speed 0.25×/2×/4×, five
    source/project rate pairs and a mixed scene; independent oracle: the source frame chosen by an exact D009/D022
    computation, decoded by ffmpeg, against the canvas. 5 mutations caught (the ones in shared code only by the
    independent checks: oracle, alpha bands, pillarbox).
  - 8.3 `ExportParityScaledTests` (4 × 1080p + 2 heavy 4K, A2): decisions 1a (flat colour R ≤ 4, G ≤ 3, B ≤ 4) and 2a
    (geometry ±1 px on luma); bar edges by the mid-level crossing (the Preview's upscaled edges are soft). 5 mutations
    caught (shift 2 px, scale 1.01, B +5, G +4, next frame).
  - 8.4 `ExportParityViewportTests` (2, A3) and the shared `ParityMetrics`: 1920×1080 in 960×540 (scale ½) and
    1080×1920 pillarboxed in 960×540 (scale 0.28125, offset 328.125) against an exact area reduction of the canvas;
    4 mutations caught. One `Project.Tests` host hung once (1 of 23 runs, not reproducible, project unchanged) → final
    `--blame-hang` check at 8.7.
  - 8.5 `ExportParityEncodedTests` (5 picture + 4 sound, A4), decision 5c: MP4 → Preview = geometry (≤ 0.01 % of the
    pixels outside the ±1 px luma mask, decision 5a), bar edges ±1 px, same source frame (not in the static PNG scene);
    colour not a criterion there. Sound: AAC vs the Preview's `AudioPipeline` + `AudioMixer` — same length, lag and
    onsets ≤ 10 ms, SNR ≥ 20 dB sanity bound; 4/4 (SNR 28.4–39.5 dB, lag 0, onsets ≤ 0.48 ms). Mutations: P1 shift,
    P2 scale, P3 next frame, P5 BT.601 matrix tagged BT.709, S1 audio +15 ms, S2 volume ×0.5 caught; P4 (export colour
    B+6) intentionally not caught by this leg — the canvas-level parity (8.2, Step 6 composition) and `Rendering.Tests`
    catch it. The codec leg MP4 → export canvas: decision L1-c — no tolerance, measurement first.
  - 8.6 measurement only (scratch `CodecMeasure`, outside the repository; no thresholds, suite unchanged; two identical
    runs): MP4 → export canvas on the 30 existing scenes, every frame (820), 8-bit RGB, split into floor (same BT.709
    4:2:0 conversion, libx264 `-qp 0`, vs canvas) and quant (MP4 vs that lossless reference). Summary and limits in D023
    (2); per scene:

    | Scene | Size, frames | Total mean / p99 / max / PSNR | Floor mean / max / PSNR | Quant mean / p99 / max / PSNR |
    |---|---|---|---|---|
    | comp/solid | 320×180, 25 | 1.00 / 1 / 1 / 48.1 | 1.00 / 1 / 48.1 | 0.00 / 0 / 0 / lossless |
    | comp/opacity | 320×180, 25 | 1.33 / 2 / 2 / 45.1 | 1.33 / 2 / 45.1 | 0.00 / 0 / 0 / lossless |
    | comp/hidden | 320×180, 25 | 1.00 / 1 / 1 / 48.1 | 1.00 / 1 / 48.1 | 0.00 / 0 / 0 / lossless |
    | comp/text | 320×180, 25 | 0.14 / 3 / 62 / 50.5 | 0.01 / 1 / 67.7 | 0.14 / 3 / 62 / 50.6 |
    | canvas/png-alpha | 320×180, 25 | 2.60 / 52 / 197 / 26.7 | 2.55 / 193 / 26.7 | 0.21 / 4 / 19 / 50.4 |
    | canvas/jpeg | 320×180, 25 | 1.49 / 14 / 47 / 38.5 | 1.30 / 40 / 39.3 | 0.45 / 5 / 13 / 46.7 |
    | comp/crop | 320×180, 25 | 0.78 / 13 / 70 / 39.9 | 0.62 / 36 / 42.2 | 0.37 / 8 / 62 / 43.8 |
    | comp/scale | 320×180, 25 | 1.99 / 62 / 255 / 26.5 | 1.87 / 255 / 26.6 | 0.36 / 8 / 84 / 43.3 |
    | comp/rotation | 320×180, 25 | 1.11 / 17 / 75 / 37.3 | 0.86 / 43 / 38.8 | 0.51 / 9 / 67 / 42.5 |
    | comp/vertical | 180×320, 25 | 2.32 / 62 / 255 / 26.3 | 2.18 / 255 / 26.4 | 0.43 / 9 / 65 / 42.2 |
    | comp/layers | 320×180, 25 | 2.39 / 28 / 255 / 31.3 | 2.00 / 254 / 31.9 | 0.93 / 12 / 60 / 39.9 |
    | canvas/png-alpha-transformed | 320×180, 25 | 2.52 / 32 / 245 / 29.9 | 2.13 / 239 / 30.4 | 0.94 / 11 / 77 / 40.1 |
    | canvas/jpeg-crop | 320×180, 25 | 3.02 / 47 / 236 / 27.2 | 2.72 / 236 / 27.4 | 0.79 / 10 / 60 / 41.1 |
    | canvas/rotated-landscape | 320×180, 25 | 2.35 / 65 / 255 / 26.2 | 2.21 / 255 / 26.4 | 0.44 / 9 / 64 / 42.2 |
    | canvas/rotated-portrait | 180×320, 25 | 1.92 / 24 / 74 / 34.9 | 1.59 / 50 / 36.1 | 0.75 / 11 / 64 / 41.0 |
    | canvas/mixed | 320×180, 30 | 4.02 / 73 / 255 / 24.4 | 3.61 / 255 / 24.5 | 1.10 / 13 / 94 / 38.9 |
    | canvas/rate-24000_1001-30000_1001 | 320×180, 30 | 1.64 / 18 / 85 / 36.5 | 1.33 / 39 / 38.5 | 0.72 / 11 / 77 / 40.8 |
    | canvas/rate-25_1-30000_1001 | 320×180, 30 | 1.63 / 18 / 75 / 36.6 | 1.33 / 39 / 38.5 | 0.72 / 11 / 59 / 40.8 |
    | canvas/rate-60000_1001-25_1 | 320×180, 30 | 1.64 / 19 / 81 / 36.6 | 1.33 / 39 / 38.5 | 0.72 / 11 / 62 / 41.0 |
    | canvas/rate-50_1-24000_1001 | 320×180, 30 | 1.64 / 19 / 72 / 36.6 | 1.33 / 38 / 38.5 | 0.73 / 11 / 60 / 41.0 |
    | canvas/rate-30000_1001-25_1 | 320×180, 30 | 1.64 / 19 / 72 / 36.5 | 1.33 / 39 / 38.5 | 0.73 / 11 / 68 / 40.8 |
    | canvas/speed-5 | 320×180, 25 | 1.53 / 16 / 72 / 37.4 | 1.36 / 39 / 38.4 | 0.55 / 7 / 50 / 44.0 |
    | canvas/speed-40 | 320×180, 25 | 1.67 / 19 / 72 / 36.2 | 1.35 / 43 / 38.2 | 0.76 / 11 / 76 / 40.6 |
    | canvas/speed-80 | 320×180, 25 | 1.74 / 20 / 75 / 35.9 | 1.40 / 43 / 37.8 | 0.83 / 12 / 62 / 40.1 |
    | scaled/1080p-full | 1920×1080, 5 | 1.08 / 11 / 77 / 40.6 | 0.94 / 37 / 43.0 | 0.27 / 8 / 58 / 44.7 |
    | scaled/1080p-scaled | 1920×1080, 5 | 0.60 / 12 / 255 / 33.4 | 0.57 / 255 / 33.5 | 0.12 / 4 / 66 / 47.8 |
    | scaled/1080p-rotated | 1920×1080, 5 | 0.90 / 19 / 255 / 32.3 | 0.82 / 255 / 32.4 | 0.21 / 6 / 84 / 45.5 |
    | scaled/1080p-on-720p | 1280×720, 5 | 2.11 / 43 / 255 / 29.2 | 2.02 / 240 / 29.4 | 0.38 / 10 / 63 / 42.7 |
    | viewport/landscape | 1920×1080, 5 | 1.27 / 10 / 173 / 40.0 | 1.12 / 141 / 41.8 | 0.33 / 7 / 57 / 44.9 |
    | viewport/portrait | 1080×1920, 25 | 1.29 / 14 / 142 / 38.0 | 1.21 / 112 / 38.4 | 0.30 / 5 / 75 / 47.3 |

    Not measured in Step 8: export throughput, memory, handles, cancel latency (discovery C1) — 8.6 was scoped to the
    codec error by the product owner; throughput stays Phase 9.
  - 8.7 closeout (this entry): D023 "Refined in Step 8" separates the normative criteria, the 8.6 results and the
    measured H.264 characteristics; no codec tolerance added (open decision); ARCHITECTURE and ROADMAP updated,
    DEVELOPMENT_PLAN unchanged (Phase 8 stays unchecked until acceptance); verification below. The planned Step 9
    (closeout) is done as part of 8.7.
- Step 8 closed (2026-09-25); Phase 8 awaits the product owner's review of Step 8.7.
- Phase 8 accepted by the product owner (2026-09-25): Step 8.7 reviewed, work committed as `8786491`, PR #6 to
  `main`. The codec leg MP4 → export canvas stays an open product decision (L1-c, no numeric tolerance).

## Phase 7 (complete)

Phase 7 — Basic editing: **complete** — manually accepted by the product owner on 2026-09-24
(Steps 1–9, last checkpoint `48a3f54`; Step 10 closeout, see below), branch `feat/phase-7-basic-editing`
(from `main` `9fd38e7`, which contains Phases 5 and 6). Scope (DEVELOPMENT_PLAN): speed, volume, opacity,
transform, crop, text — static per-clip properties, no keyframes.

### Phase 7 — Basic editing (complete)

Product decisions (product owner, 2026-09-23):
- Compositing: the Preview draws layers on the GPU with Avalonia `DrawingContext`; D010's
  "topmost track wins" is dropped. Core owns the pure geometry (matrix, crop, opacity), the
  Preview only renders it. The rules must be reproducible by the Phase 8 export (→ D018).
- Canvas: `ProjectSettings.FrameWidth × FrameHeight` only (default 1920×1080), never taken from
  the first video; no resolution UI in Phase 7. The Preview must stop assuming a fixed 960×540.
- Speed: 0.25×–4×, UI step 0.05×, exact rational (not `double`), pitch preserved. Changing speed
  keeps Start, recomputes Duration / source range, is rejected on overlap (no ripple).
  `project.json` v2 that still reads v1 (→ D022; D021 is Step 8, text clips).
- Text: multiline; only the existing properties (text, font, size, color, alignment, position,
  scale, rotation, opacity). No outline/background/shadow/stroke.
- Transform UX: numeric Inspector fields only; no handles on the Preview.
- Volume: 0–200 % linear in the UI, linear gain internally; no dB.
- Mute: a separate state (never Volume = 0) for every clip that can carry audio, incl. VideoClip.
- Only the primary selected clip is edited; no multi-selection editing.
- Playhead / zoom / snapping are session state (D015, decided).

Steps: 1 D015 + zoom/snapping reload fix · 2 clip property editing foundation (edit service,
command, undo merging that respects the save point) · 3 load validation of property ranges ·
4 volume/mute end to end · 5 composition model in Core · 6 multi-layer playback with reader reuse
across property-only snapshot updates · 7 Preview rendering + Transform/Opacity/Crop in the
Inspector · 8 text clips · 9 speed · 10 closeout.

- Step 1 done — D015 decided (session state). Fixed: `TimelineViewModel` read zoom and snapping
  only in its constructor, so after New/Open/Recover it kept the previous project's values and
  the snapping toggle wrote them into the new sequence. On `ProjectChanged` it now cancels any
  gesture, clears the selection and reads zoom/snapping from the new sequence.
  Tests: `UI.Tests/TimelineSessionStateTests.cs` (3: New, Open restores saved values, playhead/
  zoom/snapping never dirty or undoable). Mutation: old handler → 2 failures.
- Step 2 done (D017) — clip property editing foundation, no UI/playback/persistence yet:
  `ITimelineEditService.SetClipProperties(clipId, ClipPropertyChange)` with typed
  `VisualProperties` / `AudioProperties` / `TextProperties` (Core/Entities/ClipProperties.cs) and
  `ClipPropertyLimits`; `ClipPropertyValidator` (kind, ranges, finite, crop, `#RRGGBB`; moved to
  Core in Step 3; locked track → reject without changes); `ClipPropertyValues` (capture/apply/diff) and
  `SetClipPropertiesCommand` (absolute before/after); `IMergeableCommand` + merging in
  `UndoRedoService` (not into the save point, not after Undo, new instance on merge, step removed
  when edits cancel out); `NotifyingCommand` forwards merging. Model: `VideoClip.IsMuted` added
  (split copies it). Tests: `Core.Tests/UndoRedoMergeTests.cs` (10),
  `Timeline.Tests/ClipPropertyEditTests.cs` (55 incl. theory cases; bit-exact undo/redo of all
  properties). Mutations: no save-point guard → 3 failures; merge after Undo → 2; no cancel-out → 1.
  Pending for later steps: persist `VideoClip.IsMuted` (Step 3), honour it in playback (Step 4).
- Step 3 done (D017) — load validation + `VideoClip.isMuted` in format v1 (optional, no version
  bump; older files load unmuted). `ClipPropertyValidator` moved to Core and gained
  `ValidateCurrent(clip)`; `ProjectSerializer` runs it on every clip read (project.json and
  recovery files share this path), so NaN/∞, out-of-range values, crop edges outside [0, 1) or
  opposite edges summing to ≥ 1, empty/missing font, bad color, over-long text → `ProjectFileException`
  before the current project is touched. Properties of another clip kind can't be represented
  (one DTO per clip type); stray JSON properties stay ignored (D014).
  Tests: `Project.Tests/ClipPropertyPersistenceTests.cs` (45 incl. theory cases: bit-exact round
  trip of every Phase 7 property, mute written/read, a literal Phase 6 v1 file without `isMuted`,
  30 damaged values, 8 non-finite literals, foreign properties ignored) and
  `ProjectServiceTests.Failed_open_of_a_project_with_an_invalid_clip_property_changes_nothing` (3:
  project, history, save point and events untouched). Finding: System.Text.Json reads `1e999` as
  ∞ — only the new validation rejects it; `NaN`/`"Infinity"` are already refused by the parser.
  Mutations: no validation on load → 36 failures; `isMuted` not read → 2, not written → 2; crop
  sum allowed to reach 1 → 2; NaN passing the range check → 4 (edit tests; on load the parser
  already blocks NaN).
- Step 4 done (D013 refinement, D017) — volume/mute end to end:
  - Inspector: AUDIO section (volume 0–200 %, step 1, linear; Mute checkbox, not focusable so
    Space stays Play/Pause) for AudioClips and VideoClips with an audio stream. Edits only via
    `SetClipProperties`; `ShowClip` fills the fields under a sync guard; rejected edit → status
    message + fields back to the model. `InspectorViewModel` now takes `ITimelineEditService` +
    `StatusService`.
  - Playback: `AudioSpan.IsMuted` / `EffectiveGain`; muted VideoClips and AudioClips stay in the
    snapshot (reader keeps running); `PlaybackSnapshot.DiffersOnlyInMix`; `PlaybackService` handles
    such updates without a resync (same VideoPipeline, readers, seek generation, picture;
    `AudioPipeline.UpdateMix`). Found by the existing `SupersededPipelines` test while
    implementing: the picture "current" version must be recorded where pipelines are created,
    otherwise a seek after a mix-only update never became current (fixed; regression test).
  - Tests: Core `PlaybackSnapshotMixTests` (6) + builder test updated; Timeline
    `MixUpdatePlaybackTests` (7: no pipeline/reader/generation change and no buffering over 9 edits
    incl. undo/redo and an opacity edit, paused, seek after mix-only update, mute silences only the
    clip's own audio and unmute restores its volume, volume 0 ≠ mute, clip starting muted, picture
    change reuses every audio reader); UI `InspectorAudioTests` (11: visibility, no echo edits incl.
    a 1/3 volume, one undo step / merged spins, undo/redo refresh, mute vs volume, rejection,
    selection follow, save → reopen, playing without decoder reopen); Video
    `MixUpdateIntegrationTests` (real ffmpeg: no ffmpeg process started, sine silent when muted,
    half amplitude at 50 %). `SupersededPipelines…` now makes a real timeline change (an identical
    snapshot is mix-only now). Mutations: no mix-only path → 4 failures (Timeline 2, UI 1, Video 1);
    mixer ignoring mute → 3; muted audio clips dropped from the snapshot → 4; no Inspector sync
    guard → 1; video mute not passed to the snapshot → 4.
- Step 5 done (D018) — composition model, pure Core (no playback/UI change):
  - `Core/Composition`: `Affine2D` (column vectors, Y down, exact quarter turns), `FrameSize`, `RectD`,
    `PointD`, `CompositionMath.Layout` / `TextTransform`, `LayerGeometry`, `CompositionLayer` →
    `PictureLayer` (`OccludesBelow`) / `TextLayer`, internal `ExactRational` (BigInteger) for the
    coverage proof. `ClipPropertyValidator.ValidateVisual` public; `VisualProperties.Default`.
  - Semantics fixed from the existing model: Position = centre offset from the canvas centre in canvas
    pixels (+Y down); rotation clockwise around the picture centre; fit = contain, before scale.
  - Snapshot: `PictureSpan.Visual` / `SourceSize` (from metadata), `TextSpan` + `VideoLayer.Texts`,
    `PlaybackSnapshot.Canvas`, `LayersAt(time)`. `DiffersOnlyInMix` → `DiffersOnlyInPresentation`
    (also ignores picture/text properties, source size, canvas) so a property edit still keeps every
    decoder (one-line call change in `PlaybackService`; Step 4 regression tests unchanged and green).
  - Tests: `Core.Tests/CompositionMathTests.cs` (40 incl. theory rows; exact matrices: landscape,
    portrait, letterbox, crop of each side, square crop, scale < 1 / > 1, 0/90/180/270/−90/±360 and
    30°, clockwise sign, position, opacity 0/0.5/1, all combined, five order-of-operation proofs,
    vertical and other canvases, exact-edge coverage incl. the double nearest 4/3, text transform,
    invalid input); `CompositionLayersTests.cs` (20: bottom-to-top by track order, time ranges,
    culling and its limits — transparency, 0.999 opacity, scale 0.99, crop, 0.5 px offset, rotation —,
    provable cover with crop/zoom and at 45°, images/offline/unknown size never cull, invisible
    clips, text layers, text and media on one track, vertical project, PictureAt unchanged);
    `PlaybackSnapshotMixTests` extended to presentation changes. Mutations (all caught): position
    before rotation → 2 failures, fit before crop → 2, rotation around the canvas origin → 11, scale
    not around the centre → 7, no culling → 3, occluder ignoring opacity → 2, image as occluder → 1,
    double-rounded coverage → 1, rotation sign flipped → 7, opacity-0 layers kept → 2. (Scale and
    rotation commute for uniform scale, so their mutual order is not observable.)
  - Coverage review (product owner): for arbitrary angles `CoversCanvas` never uses the bounding
    box — it inverts the layer matrix, maps all four canvas corners into the crop rectangle and
    requires them inside by a 10⁻⁶ margin (doubt → false). Added: 45° picture whose AABB covers the
    canvas but whose corners don't → false and the layer below stays in `LayersAt`; 30° × 2 with all
    corners inside → true and culls; conservative edge at 45°. Mutation "AABB instead of inverse
    containment" → 6 failures (incl. both new regression tests). Core tests: 243.
  - Flaky tests found before the checkpoint commit (full parallel runs, ~1 in 8): `MixUpdatePlayback
    Tests.VolumeAndMuteWhilePaused…` ("video reader reopened") and the Phase 5 `AudioPipelineTests.
    SnapshotUpdate_ReusesReaders…`. Cause: decoder-open counts depended on background timing — a
    reader of a pipeline retired right after creation still called `OpenAsync` from its task (with a
    cancelled token), and a new reader's open could land before or after the assertion.
    Product fix (pre-existing since Phase 5): `SpanReader` / `AudioSpanReader` check cancellation
    right before opening, so a reader retired before its task ran no longer starts an ffmpeg process
    only to kill it. Test fixes: `PlaybackService.RetiringSettledAsync()` (internal; Timeline internals
    now visible to UI.Tests) — count-based tests capture only after every retired pipeline is
    disposed; `AudioPipelineTests` waits for the opens it expects. Verified: 10 consecutive full-suite
    runs green (824 tests each).
  - Open for Step 6: rotation metadata of phone videos (ffprobe gives the coded size; D018
    consequences); how placeholders (offline/unsupported/decode error) are drawn in a composited
    preview.

- Step 6 (in progress) — product decisions (2026-09-23): orientation + per-layer playback state in
  Step 6, multi-layer rendering stays Step 7; `PlaybackFrame` keeps a compatibility picture for the
  current Preview and adds the full `LayerPicture` list; stale metadata is re-probed silently on Open
  (not dirty, missing files stay offline); Resolution shows the display size; placeholders take the
  clip's geometry (fallback: whole canvas) and never cull; a layer uncovered without a seek is
  Pending (no new seek generation, no Buffering); no reader reuse across structural changes; no
  decoder limit (measure); rotation 0/90/180/270 only, odd/mirrored → log + decoder-size fallback;
  SAR out of scope.
  - 6a done — orientation/display size: `MediaMetadata.DisplayRotation` (clockwise, null = not a
    right angle) + `DisplayWidth/DisplayHeight` (size of the frames the decoder delivers), `Width/Height`
    stay coded; `NeedsDisplaySizeProbe`. Probe (`Video/DisplayOrientation`): stream display matrix or
    legacy `rotate` tag → else first-frame display matrix (EXIF JPEGs) → else 0°, interpreted exactly
    like ffmpeg's autorotate (measured with ffmpeg 9: ±90 → transposed; 180 same size; odd angle →
    coded size; mirror detected by the matrix determinant, hflip alone reads −180). Decoder passes
    `-autorotate` explicitly. `project.json` v1: optional `displayRotation/displayWidth/displayHeight`;
    older metadata is kept (Duration etc. stay usable, missing files stay offline) and re-probed in the
    background by `MediaAnalysisCoordinator` (status stays Completed, not dirty, failure keeps the saved
    metadata); inconsistent values drop the metadata (D014). Builder: `SourceSize` = display size
    (null when unknown → no geometry, never culls); `AssetState` includes it. Inspector / Media Browser
    show the display size (+ "Rotated 90°"). Found + fixed: with an odd display angle ffmpeg prints a
    warning without a newline, gluing showinfo's time-base line onto it — `ShowInfoParser` no longer
    requires its prefix at the line start (such files decoded as DecodeError before).
    Tests: Video `DisplayOrientationTests` (rule: 26 cases; real ffmpeg: 9 files incl. EXIF JPEG —
    probed display size == decoded frame size), 2 `ShowInfoParserTests`; Project
    `MediaOrientationPersistenceTests` (10); Core 3 builder/asset-state tests (+ fixture display sizes);
    UI `MediaOrientationRefreshTests` (6). Full suite 876 green.
  - 6b/6c done (D019) — playback contract + multi-layer `VideoPipeline`: `LayerPicture` /
    `LayerPictureState` (Frame, Text, Pending, Offline, Unsupported, DecodeError; `IsCurrent` per layer;
    `PlaceholderArea(canvas)` = clip geometry or whole canvas), `PlaybackFrame.Layers` (bottom to top) +
    `Canvas`, compatibility `Picture` = topmost picture layer (the Preview is unchanged). Pipeline:
    readers for every decodable layer of `LayersAt` (+ prefetch at the next edge), keyed by clip,
    closed when no longer needed; per-layer late frames; runtime failures become placeholders and stop
    occluding (`LayersAt(time, mayOcclude)`); Ready = every layer at the start frame;
    `UpdatePresentation(snapshot)` from `PlaybackService` for presentation-only snapshots (same
    generation, no buffering, `_pictureSnapshotVersion` follows).
  - 6d done — tests: Timeline `MultiLayerPlaybackTests` (15: order, culling without reader, text,
    opacity 1 → 0.9 while playing with a gated decoder = Pending then Frame without new generation/
    buffering, back to 1 closes reader + stream, 20 toggles without leaks, per-layer late frame via
    the fake's new `HoldAfter`, seek ready for either slow layer, offline/unsupported placeholders
    with geometry that never cull, unknown size → whole canvas, failing occluder uncovers the layers
    below, vanished file → Offline, prefetch, dispose); Video `MultiLayerIntegrationTests` (real
    ffmpeg: one process per visible layer, opened/closed with opacity, none after Dispose). All
    Phase 5 and Step 4/5 tests unchanged and green. Mutations (9): UpdatePresentation ignored → 5
    failures, presentation change resyncing → 4, failed layer still occluding → 2, readers never
    closed → 1, no per-layer late frame → 1, Ready on the first layer only → 1 (after making the seek
    test a theory over both layers — the first version missed it), compatibility picture from the
    bottom → 5, placeholder always full canvas → 1, no prefetch → 2.
  - Load (temporary measurement, not in the repo): 1/2/4 layers of 1080p30 H.264, hardware and
    software decoding — 0 % late frames over 4 s, one ffmpeg process per layer; no decoder limit needed
    so far (rendering in Step 7 and 4K sources not measured).
  - Found: `SeekAsync` without `Update()` calls never completes when a source's preroll exceeds
    `BufferFrames` (e.g. MPEG-TS at frame 40) — unchanged since Phase 5, the Preview always ticks;
    documented in D019, not changed.
  - Full suite: 892 tests, 5 consecutive runs green. App starts (shell initialized, no errors).

- Step 6 checkpoint: commit `8592d10`.
- Step 7 (D020) — multi-layer Preview + visual Inspector:
  - 7a: `PreviewViewModel.Layers` / `Canvas` / `AreLayersCurrent`; keeps polling while a layer is
    pending or late (a layer uncovered while paused appears), keeps the previous layers while
    buffering, clears them on project change.
  - 7b/7c: `UI/Rendering`: `CompositionDrawPlan` (pure: viewport canvas → control, per-layer
    operations bottom to top, decoded-pixel source rect, geometry from the decoded size when unknown,
    placeholders in `PlaceholderArea`, text, pending skipped), `RenderConversions` (Affine2D → Avalonia
    Matrix), `CompositionView` (DrawingContext; clip to canvas; two WriteableBitmaps per layer).
    `PreviewView` hosts it (real canvas proportions, no fixed 960 × 540). Visually checked offscreen
    (scratch harness, not in the repo): transforms, opacity, crop, text, placeholder, clipping,
    vertical canvas.
  - 7d: Inspector Transform (Position X/Y, Scale %, Rotation, Opacity %) and Crop (L/T/R/B %, not for
    text), per-field edits with merge, sync guard, rejection.
  - UI compatibility path removed (view-model `CurrentFrame` / `PictureKind` / `PlaceholderText` /
    `IsPictureCurrent`, the view's bitmap copy); `PlaybackFrame.Picture` stays in Core (test oracle).
  - Tests: UI `PreviewLayersTests` (5), `CompositionDrawPlanTests` (21), `InspectorVisualTests` (7:
    kinds, exact values per field, merged steps + undo/redo refresh without edits, 1/3-precision
    no-echo, crop rejection, locked track, and opacity/scale/rotation edits while playing — same
    VideoPipeline and seek generation, no buffering, lower layer Pending → Frame, reader closed
    again); `PlaybackUiIntegrationTests` / `InspectorAudioTests` moved to the layers.
    Mutations: no polling while a layer is pending → 2 failures (the condition sits in two places;
    removing one alone is not observable — redundant by design); no visual sync guard → 1.
  - Performance (scratch measurement): copy/update 0.11–1.31 ms, offscreen render 0.8–13.9 ms per frame
    for 1–8 layers at 1280 × 720 — no optimization needed.
  - Full suite 925 green (3 consecutive runs); app starts without errors.
  - Open: manual visual check by the product owner. `PlaybackFrame.Picture` stays in Core — product
    owner decision 2026-09-24: deferred cleanup, not part of Phase 7 (≈ 47 assertions of the Phase 5–7
    playback tests use it as their oracle).
- Step 7 manual-check findings (2026-09-24; Step 7 checkpoint: commit `a1cf682`):
  - Numeric fields (all 10 Inspector fields) accepted spaces and foreign characters: NumericUpDown
    parses with `NumberStyles.Any` by default (ru-RU group separator is a space → "9 0" = 90; also
    "(5)", "5-", "1e2", currency). Fixed in one place: `UI/Common/NumericInput.ParsingStyle`
    (leading sign + decimal point only), applied to every NumericUpDown by a style in
    `InspectorView`. Invalid text keeps the last value (model untouched) and the field shows it
    again on blur. Found while checking: an emptied field made the value null, the `decimal`
    binding failed and the Inspector showed an InvalidCastException text (pre-existing since
    Step 4 for Volume). The 10 view-model fields are now `decimal?`: null is never an edit; on blur
    the view calls `InspectorViewModel.ShowModelValues()` (the existing `SyncFromModel`).
    Known, unchanged: fields commit per keystroke (existing behaviour), so a valid prefix typed
    before an invalid character ("9" of "9 0") is applied; the rest is rejected.
  - Clip edge resize not updating the timeline width: **closed as not reproduced** (product owner,
    2026-09-24): observed once during Step 7, not reproduced by the later checks below, no exact
    reproduction steps; no fix. VM geometry is correct
    (drag preview and committed Left/Width, start and end edge, after property edits, undo/redo),
    and in the running app nine scenarios resized correctly (end/start edge, after Inspector spinner
    and typed edits with focus kept, two tracks, zoom Fit, during playback, undo). No timeline code
    changed since Phase 7 Step 1.
  - Tests: UI `NumericInputTests` (25 incl. theory cases: plain numbers ru/en, 16 rejected inputs,
    the old default documented, emptied field → no edit + restore on blur), `TimelineTrimLayoutTests`
    (4). Mutations: `ParsingStyle = Any` → 11 failures; no relayout on TimelineChanged → 4.
  - Full suite 954 green (3 consecutive runs); app started, all 10 fields checked in the running
    app (UI Automation read-back): empty/"abc"/" 50" → model value, "9 0" → 9, "-4 5" → −4,
    "1e2" → 1, "5-" → 5, "1 000" → 1, "-12,5" and "150" accepted.

- Step 8 checkpoint: commit `5d81fe5`.
- Step 8 (D021) — text clips:
  - `ITimelineEditService.AddTextClip(start)`: topmost video track, frame-grid start, 5 s, defaults
    "Text" / Segoe UI / 48 / #FFFFFF / Center, one "Add Text" undo step; rejected without changes on
    overlap, locked track or no video track (no track is created). `EditPlan` passes its description
    to an insert-only command (the add used to be named "Add Clip").
  - "+ Text" in the timeline header (playhead, selects the new clip).
  - Inspector TEXT section: multiline text, font (installed fonts, `IFontCatalog` /
    `AvaloniaFontCatalog`; a missing font is listed first), size (`NumericInput`), `#RRGGBB` color +
    swatch (applied only when complete and valid per D017 — `ClipPropertyValidator.IsHexColor` made
    public), alignment; live, merged per field, sync guard, rejection → status + model value; the
    blur handler now restores any Inspector text field that holds a value it doesn't apply.
  - Timeline label: first line / `(empty text)`, recomputed on every refresh; `Name` is observable.
  - Tests: Timeline `TextClipEditTests` (10: defaults and placement, topmost track, 29.97 grid,
    negative start, one undo step + dirty, overlap/locked/no-track rejections, frame rate not locked,
    trim/move/split of text), UI `TextClipUiTests` (23: "+ Text" selection/Inspector/Preview layer/
    rejection/undo-redo; TEXT fields, per-field edits, merging, no echo edits, color while typing and on
    blur, rejected/empty values, whitespace text draws no layer, font list incl. a missing font, text
    edits while playing keep pipeline and seek generation; label rules and label through edit/undo/redo
    and split). Mutations: no label refresh → 2 failures; no text sync guard → 2; color applied
    unchecked → 1; not the topmost track → 6 (UI 4, Timeline 2).
  - Full suite 987 green (3 consecutive runs). Running app checked: "+ Text" on V2 at the playhead
    with the Inspector TEXT section and the Preview text; multiline text, size, color + swatch,
    alignment, font from the system list (MV Boli rendered); undo back to the added clip and redo
    through all five text edits, with fields, Preview and label following ("Text" ↔ "Hello"); incomplete color + Tab → model color; whitespace text →
    `(empty text)` and no Preview text.
  - Known risk (Phase 8, not solved here): a font missing on the machine silently falls back in the
    Preview, but ffmpeg `drawtext` in the export needs a font file.

- Step 9 checkpoint: commit `48a3f54` (together with the `ExecutableLocator` fix below).
- Step 9 (D022) — speed:
  - Product decisions (2026-09-24): 0.25×–4× in steps of 0.05×, exact fraction; a speed change keeps
    start, SourceIn and SourceOut, the duration is whole frames; one rounding rule for SetSpeed / trim
    / split / regrid / validation / loading; video and audio clips only; v1 files with speed ≠ 1 are
    damaged, saving writes v2; pitch kept via ffmpeg atempo; 1× keeps its exact path; a 1× clip may
    keep a source tail < 1 frame after a speed change back to 1× (owner's choice); no speed label, no
    high-speed decoding optimization.
  - Scratchpad measurement, FFmpeg 9.0.1 (MP4/AAC, 1 kHz bursts, energy centroids): PTS after atempo
    count output samples (source position must come from ashowinfo before atempo); pitch exact at
    0.25/0.5/2/4×; constant latency 449–483 source samples (one atempo), 542 (0.5·0.5 chain), 1573
    (2·2 chain → 4× uses one atempo=4); ≤ 3.4–5.5 ms residual after removing it, no drift; without apad
    the output ends 16–180 ms early, `apad=pad_dur=0.25` delivers the source to the end of the file.
  - Core: `ClipSpeed` (k/20, default = 1×), `SpeedTiming` (SourceLength/FramesFor/Fits); speed-aware
    `SourceFrameSelector.SamplePoint`, `AudioTiming.SourceTimeAt` / `TimelineSampleOfStreamStart`;
    `PictureSpan`/`AudioSpan.Speed`; the "only 1× can be played" status is gone.
  - Timeline: `SetClipSpeed` + `SetClipSpeedCommand` (mergeable); `ClipState.Speed`,
    `ClipState.Normalize`; speed paths in move/trim/split (`PlanTrimAtSpeed`) and `FrameRateRegrid`;
    validator uses the invariant for every speed; the D008 edit ban is lifted. Reader: tempo stream
    placement; `AudioDecodeRequest.Speed`.
  - Video: FFmpeg audio decoder `apad` + atempo chain, latency compensation in FirstSampleIndex
    (480 source samples, 540 below 0.5×).
  - Project: format v2 (`speedRatio`), v1 read with speed exactly 1.
  - UI: Inspector SPEED section (0.25–4.00×, step 0.05).
  - Tests (new): Core `ClipSpeedTests` (23) and `SpeedMappingTests` (6, BigInteger references);
    Timeline `SpeedEditTests` (27: worked examples, boundary speeds 0.25/0.5/0.95/1/1.05/2/4, round trips
    1→1.35→1 and 1→1.35→0.75→1, undo/redo with a non-multiple duration, merging, rejections, trim/move/
    split/regrid at speed, the two real one-tick normalization cases at 29.97 found by a search, 1× with
    a tail, randomized edits with speeds at 29.97/23.976/25) and `SpeedPlaybackTests` (12); Project
    `SpeedPersistenceTests` (22); Video `FfmpegSpeedIntegrationTests` (21, real ffmpeg); UI
    `SpeedInspectorTests` (8). Changed by decision: 4 tests that used speed 2 as "unsupported" (now a
    video clip on audio-only media), the D008 ban test (removed), 3 format-version expectations (v2),
    the v2 "+1 tick at 1×" corruption case (+1 frame now), the recovery "newer version" test's literal.
  - Mutations: speed change rewriting SourceOut → 10 failures; no normalization → 2; audio reader or
    frame selector ignoring the speed → 6 each; no latency compensation → 3 (the slow speeds; the 10 ms
    bound itself guards the fast ones); no apad → 10.
  - Full suite 1105 green. Running app: v1 with speed 2 refused as damaged; valid v1 opened; Speed
    field 2×/0.5×/0.25×/4× — clip lengths 5 / 20 / 40 / 2.48 s and the preview's burned-in source
    time 8.08 / 2.00 / 1.00 / 8.00 s at 4.04 / 4 / 4 / 2 s; playing at 2× ran ffmpeg with
    `…,ashowinfo,apad=pad_dur=0.25,atempo=2`; trim end, split, move of the 2× clip (source 6.000 s at
    5.00 s); undo ×3 / redo ×3; saved as v2 (`speedRatio` 2/1, no `speed`).
  - Found while testing: `ExecutableLocator` passed the first caller's token into the one-time ffmpeg
    probe; if that caller was cancelled (a reader retired right after opening a project) the probe
    failed and "ffmpeg not found" was cached for the whole run (on `5d81fe5` in 4 of 4 open + seek
    runs). Fixed in `48a3f54`: a caller-cancelled probe rethrows without caching; a genuine miss is
    still cached (`Video.Tests/ExecutableLocatorTests`, 5). Final Step 9 app check: 5 open + seek +
    play runs, ffmpeg found every time.

- Step 10 — closeout (2026-09-24, no product code changed):
  - Audit: the Phase 7 scope of `docs/DEVELOPMENT_PLAN.md` (speed, volume, opacity, transform, crop,
    text) and the product decisions above are implemented; D017–D022 match the code; ARCHITECTURE,
    ROADMAP and README brought up to date.

    | Property | Step | Automated tests | Manual check |
    |---|---|---|---|
    | Volume 0–200 %, mute (video + audio clips) | 2–4 | Timeline `ClipPropertyEditTests`, Core `PlaybackSnapshotMixTests`, Timeline `MixUpdatePlaybackTests`, UI `InspectorAudioTests`, Video `MixUpdateIntegrationTests`, Project `ClipPropertyPersistenceTests` | Step 4; Step 10 smoke (values; mute is not audible to automation) |
    | Opacity, transform (position, scale, rotation) | 2, 5–7 | Core `CompositionMathTests`, `CompositionLayersTests`, Timeline `MultiLayerPlaybackTests`, UI `CompositionDrawPlanTests`, `InspectorVisualTests`, `NumericInputTests`, Project `ClipPropertyPersistenceTests` | Step 7 (+ owner findings); Step 10 smoke |
    | Crop | 2, 5–7 | as transform, plus the crop cases of `ClipPropertyPersistenceTests` (load validation) | Step 7; Step 10 smoke |
    | Text clips | 8 | Timeline `TextClipEditTests`, UI `TextClipUiTests`, `CompositionDrawPlanTests` | Step 8 |
    | Speed 0.25–4× | 9 | Core `ClipSpeedTests`, `SpeedMappingTests`, Timeline `SpeedEditTests`, `SpeedPlaybackTests`, Project `SpeedPersistenceTests`, UI `SpeedInspectorTests`, Video `FfmpegSpeedIntegrationTests` | Step 9; Step 10 smoke |
    | Multi-layer playback / Preview | 6–7 | Timeline `MultiLayerPlaybackTests`, UI `PreviewLayersTests`, Video `MultiLayerIntegrationTests` | Steps 6–7 |
    | project.json v2, v1 read | 3, 9 | Project `ClipPropertyPersistenceTests`, `SpeedPersistenceTests`, `ProjectSerializer*Tests`, `RecoverySerializerTests` | Step 9; Step 10 smoke |

  - Coverage gap found by the audit: no automated test put speed ≠ 1 and the other properties on one
    clip (persistence maps them independently, split copies both through one `CloneClip`, speed
    commands touch only `ClipState`). Closed on the product owner's decision by one test:
    `SpeedPersistenceTests.A_clip_at_another_speed_keeps_every_phase7_property_in_v2` (speed 27/20,
    volume 1.5, mute, position, scale, rotation, opacity, crop → v2 with `speedRatio` 27/20 → load →
    every value exact → byte-identical re-serialization).
  - Automated: `dotnet build --no-incremental` 0 errors, 0 warnings; full suite 3 consecutive runs,
    1111 passed each (Core 275, Timeline 257, Project 249, UI 193, Video 137), 0 failed, 0 skipped.
  - Smoke (running app, scratch project, UI Automation): one video clip with speed 2×, volume 150 %,
    muted, position (200, −100), scale 60 %, rotation 15°, opacity 70 %, crop 10/5/10/5 %. Open → frame
    steps + seek → the decoder's source positions advance 0.08 s per 0.04 s timeline frame (2×); Play
    shows the rotated, scaled, offset, cropped, translucent picture; the Inspector shows every value;
    opacity edited to 80 % in the Inspector (title `*`) → Save → `project.json` v2 with `speedRatio`
    2/1, no `speed`, all values incl. the edit; reopen → same values, clean title, 2× mapping and
    playback again. Mute itself is not audible to automation (covered by
    `MixUpdateIntegrationTests`). Closing the app hung in this smoke even without playback — see the
    known issue below (not a Phase 7 regression).
  - Carried forward / deferred (not Phase 7):
    - Phase 8 constraints: the export must reproduce the composition rules of D018 exactly (crop → fit
      → scale → rotation → position → opacity; canvas = project frame size); a font missing on the
      machine silently falls back in the Preview, but ffmpeg `drawtext` needs a font file (D021); the
      speed rules of D022 (exact mapping, atempo with pitch kept) apply to the export as well.
    - `PlaybackFrame.Picture` cleanup (deferred, see Step 7).
    - The known issues below, in particular the close hang.

### Phase 6 — Project persistence (complete)

Branch `feat/phase-6-project-persistence` (from `acc1a49`), Phase 6 commit, merged into `main`.
Decisions: DECISIONS.md D014–D016.

Product decisions (2026-09-23): project = folder with `project.json` + `cache/` (no
`.aveproj`); autosave writes a separate recovery file every 2 min and never overwrites
`project.json`; save point is part of Phase 6; saved ffprobe metadata is reused on Open;
failed Open leaves the current project untouched; atomic save; missing media opens as
offline. Out of scope: relink, recent projects, copying media into the project.

- Step 1 done — format/serializer: `Project/Persistence/ProjectFileDto.cs` (format v1, DTOs
  separate from entities, `MediaTime` as long ticks, `FrameRate` as {num, den}, no runtime
  state), `ProjectSerializer` (validating load: ids, references, clip kind/track, frame grid,
  overlaps; absolute + relative media path), `ProjectFileStore` (atomic temp + `File.Replace`),
  `Core/Interfaces/ProjectFileException`. Tests: `tests/Project.Tests` (new project).
- Step 2 done — `ProjectService` Open/Save/SaveAs; save point in `UndoRedoService`
  (`CurrentPosition`, `MarkSavePoint`, `IsAtSavePoint`); dirty = history not at save point or
  a media import since the save; `SaveStateChanged` event. Open replaces the project only after
  full load + validation.
- Step 3 done — missing media: marked on the loaded project before it replaces the current one
  (first playback snapshot already Offline); not dirty, not saved. `ProjectFileWorkflow` (UI):
  open → analyse only present media without saved metadata → status message with the missing
  count. `MediaAnalysisCoordinator` never probes missing files. Media Browser row shows
  "Media offline".
- Step 4 done — autosave/recovery: `AutosaveService` (Project, implements the Core
  `IAutosaveService`, every 2 min, snapshot on the UI thread, atomic write) into
  `%LOCALAPPDATA%\AiVideoEditor\recovery\<projectId>.json` via `RecoveryStore` (one app-wide
  folder so startup can find recovery without recent projects; never `project.json`). Recovery
  file = project DTO + original folder, time, writer process. Obsolete (deleted) after a
  successful Save (`IProjectService.ProjectSaved`), when this session finds the project clean,
  on Discard, and at a clean shutdown; a per-project generation stops an autosave snapshotted
  before a Save from rewriting it. Startup (`ProjectFileWorkflow.StartSessionAsync`, on window
  Opened): scan → damaged files renamed `*.damaged`, files older than project.json removed,
  files of a running instance ignored → Recover / Discard / Not now dialog (`IDialogService`,
  `AvaloniaDialogService`) → `IProjectService.RestoreRecoveryAsync` (same validation as Open;
  project dirty, original folder) → autosave starts. Closing (`MainWindow.OnClosing` →
  `PrepareToCloseAsync`): a dirty project keeps a final recovery file, a clean one leaves none.
  (Step 5 then put the unsaved-changes prompt in front of this.) `AppPaths.AutosaveFile`
  (project cache) replaced by `AppPaths.RecoveryFolder`.
- Step 5 done — UI workflow: `ProjectFileWorkflow` New / Open (folder picker) / Save (Save As
  if never saved) / Save As (folder picker; confirms replacing another project's
  project.json) / Close, all behind one "save changes?" prompt (Save / Don't Save / Cancel via
  `IDialogService`; a Save that doesn't happen counts as Cancel; edits made during that save →
  asked again). "Don't Save" removes the discarded project's recovery file only after New/Open
  succeeded (a failed Open keeps project, changes and recovery); on Close it is
  `IAutosaveService.ShutdownAsync(keepUnsavedChanges: false)`. `IAutosaveService`:
  `DiscardCurrentRecoveryAsync()` → `DiscardRecoveryAsync(Guid)`. Toolbar commands are async
  (no re-entry), Save As button added; window title "Name[*] — AI Video Editor" follows
  `SaveStateChanged`; shortcuts Ctrl+N / Ctrl+O / Ctrl+S / Ctrl+Shift+S (like the other
  shortcuts, not while a text box has focus). `IFilePickerService.PickFolderAsync` added.
- Step 6 done — docs: DECISIONS D014 (format, Open/Save, missing media), D015 (save point,
  open question below), D016 (autosave, recovery, unsaved changes); ARCHITECTURE (projects
  table, "Project persistence" section, stale Phase 3–5 statements), ROADMAP,
  docs/DEVELOPMENT_PLAN.md (Phases 4–6 checked), README status.

Verification (closeout):
- Automated: 618 tests passed (Project 168, Core 162, Timeline 132, Video 76, UI 80);
  `dotnet build` 0 errors, 0 warnings.
- UI smoke test (UI Automation script, not in the repo): leftover recovery → dialog → Recover
  → title "Smoke Film* — …" → close → prompt → Cancel keeps the window → close → Don't Save →
  exit 0, recovery file removed.
- Manual UI check by the product owner (Step 5): passed — incl. the native folder pickers and
  the keyboard shortcuts.

Deferred / out of scope: relink of missing media, recent projects, copying media into the
project, re-checking missing media while the project is open, offering more than one
recovery file per start (older ones are offered at later starts).

Open questions carried forward from Phase 6:
- ~~Playhead position, zoom and snapping: project or session state?~~ Decided in Phase 7
  Step 1: session state (D015).
- Missing state is detected once on Open; a file that reappears later stays offline until the
  project is reopened (no relink in Phase 6).

### Phase 5 — Preview/playback (complete)

Branch `feat/phase-5-playback`. Decisions: DECISIONS.md D009–D013. Video playback (checkpoint
`85ca216`) and audio playback (Phase 5 closeout commit) are implemented, covered by automated
tests and manually validated by the product owner.

### Phase 5 checkpoint summary
- Implemented: exact source-frame selection (D009); ffmpeg discovery; ffmpeg CLI video
  decoder with PTS from `showinfo`, bounded time-based preroll and hardware → software
  fallback; anchor-based playback clock (Stopwatch now, audio-ready reference); immutable
  playback snapshot + builder; `PlaybackService` / `VideoPipeline` (seek generation and
  snapshot version guards, prefetch of the next clip, still images as one cached frame,
  Offline / Unsupported / DecodeError kept distinct, underrun rule D012); Preview UI
  (DispatcherTimer tick → `Update()`, WriteableBitmap), Play/Pause/Stop/Space, playhead ↔
  seek wiring without feedback, snapshot rebuild on timeline/media/project changes (skipped
  for media changes that don't affect the timeline).
- Tests: 335 passed (Core 130, Timeline 112, UI 30, Video 63 — the Video tests run real
  ffmpeg on generated media); build 0 errors, 0 warnings.
- Deferred (explicitly): volume/mute UI; audio device unplug / default-device change handling;
  limiter, crossfade/declick; J/K/L, loop, timeline autoscroll, scrub
  cache; compositing (opacity/transform/crop), text rendering, speed ≠ 1, transitions;
  HDR/10-bit tone mapping and color management; RequestAnimationFrame-synced ticking;
  dropped/late frame counter; export (Phase 8).

Step 1 (accepted) — source-frame selection foundation:
- `Core/Common/SourceTimestamp.cs` (`TimeBase`, `SourceTimestamp`),
  `Core/Playback/SourceFrameSelector.cs` (D009), `MediaMetadata.StartTime` /
  `AvgFrameRate`; unit + property tests.

Step 2 (accepted, closed) — FFmpeg video decoder:
- `Core/Playback/DecodedFrame.cs` (BGRA + `SourceTimestamp`), `Core/Playback/IVideoDecoder.cs`
  (`IVideoDecoder`, `VideoDecodeRequest`, `IVideoFrameStream`, `VideoDecodeException`).
- `IFfmpegLocator` (Core) / `FfmpegLocator` (Infrastructure): `Ffmpeg:FfmpegPath`, then PATH.
  Shared lookup logic in `Infrastructure/ExecutableLocator.cs` (FfprobeLocator uses it too).
- `Video/FfmpegVideoDecoder.cs`, `FfmpegVideoFrameStream.cs`, `ShowInfoParser.cs`:
  `-copyts`, bounded time-based preroll with validation/retry, `-fps_mode passthrough`,
  PTS from `showinfo` (internal), `-hwaccel auto` with software retry.
- DI: `IFfmpegLocator`, `IVideoDecoder` registered (not used by UI yet).
- `tests/Video.Tests` (new project): integration tests on generated media.
- Hardware fallback: an attempt with `-hwaccel` that fails, times out or yields no frames
  is relaunched without `-hwaccel` (tested with a rejected accelerator).

Step 3 (accepted) — playback core (D011, D012), no UI / NAudio:
- Mid-stream HW → software fallback keeps already decoded frames, drops duplicates by PTS,
  keeps the seek generation (fixed after review; deterministic test with a gated reopen).
- Review of PlaybackService/VideoPipeline (10 points): one defect fixed — `UpdateSnapshot`
  re-anchored the clock on every resync, dropping the real time between reading the position
  and the new anchor; it now re-anchors only when the position must be clamped.
  `PlaybackSnapshot.Version` renamed to `SnapshotVersion`. Regression tests added: resync
  keeps clock time, lower clip resumes after an overlapping top clip, superseded pipelines
  release decoder streams, no ffmpeg process left after seeks + dispose
  (`FfmpegVideoFrameStream.LiveProcesses`, internal diagnostic counter).

Step 4 (accepted, manually validated) — UI integration on the Stopwatch clock (no NAudio):
- `PreviewView` code-behind: a `DispatcherTimer` (10 ms, UI thread, only while attached) calls
  `PreviewViewModel.Tick()`; frames are copied into two alternating `WriteableBitmap`s.
- `PreviewViewModel`: Play/Pause/Stop over `IPlaybackService`; `Tick()` polls `Update()` only
  while playing, buffering, late, or right after a transport/seek/snapshot change; exposes
  `CurrentFrame`, `PictureKind`, `PlaceholderText`, `IsPlaying`, `IsBuffering`,
  `IsPictureCurrent`; rebuilds the `PlaybackSnapshot` on `TimelineChanged`,
  `MediaAssetsChanged` and `ProjectChanged` (the latter also pauses and seeks to the new
  project's playhead).
- `TimelineViewModel`: user playhead moves (`SetPlayhead` and everything built on it) raise
  `SeekRequested`; playback positions arrive through `ShowPlaybackPosition`, which never does —
  the only feedback guard. `MainWindowViewModel` wires SeekRequested → `Preview.Seek` and
  `PlaybackPositionChanged` → `ShowPlaybackPosition`. The Stop button now calls
  `IPlaybackService.Stop()` (the old `GoToStartRequested` event is gone). Space → Play/Pause.
- `MediaAssetsChanged` rebuilds the snapshot only if an asset referenced by a timeline clip
  (any track) changed in a playback-relevant way (`PlaybackSnapshotBuilder.CaptureAssetStates`);
  importing/analysing unrelated media no longer resyncs playback or reopens decoders.
- Tests: `UI.Tests/PlaybackUiIntegrationTests.cs` (12) — real shell wiring, project/timeline
  services and PlaybackService with the fake decoder/clock (shared from Timeline.Tests).
- Manual check in the running app done by the product owner: Play/Pause, Space, Stop,
  playhead click and drag while playing, consecutive clips, gap, upper/lower video tracks,
  image clip, missing file, timeline edits while playing and paused, long playback without
  drift.
- Core/Playback: `PlaybackClock` + `IReferenceClock`, `PlaybackSnapshot` (+ `PictureSpan`,
  `AudioSpan`, `PlaybackAsset`, `SpanStatus`), `PlaybackSnapshotBuilder`, new
  `IPlaybackService` (`PlaybackFrame`, `PreviewPicture`, `PictureKind`). The old unused
  `IPlaybackService` in `IProjectService.cs` was removed.
- Timeline/Playback: `PlaybackService`, `VideoPipeline`, `SpanReader`,
  `StopwatchReferenceClock`, `PlaybackSettings`. Registered in DI.
- Tests: `Core.Tests/PlaybackClockTests.cs`, `PlaybackSnapshotBuilderTests.cs`;
  `Timeline.Tests/Playback/*` (fake decoder + fake clock); `Video.Tests/PlaybackServiceIntegrationTests.cs`
  (real ffmpeg, two clips + gap, software and -hwaccel auto).

Audio (implemented, manually verified by listening, accepted) — architecture approved (audio device = master clock,
48 kHz stereo float32, AudioPipeline/AudioSpanReader/AudioMixer, silence on underrun and
errors, reader reuse across snapshot updates). D013 to be written once implementation/tests
confirm it.
- Step A1 done: WASAPI clock spike (scratch console app, not in the repo; NAudio.Wasapi 2.2.1 —
  3.x requires net9.0) on a Sound BlasterX G6, shared mode, mix format 48 kHz / 8 ch float:
  - `WasapiOut.GetPosition()` = bytes of `OutputWaveFormat` actually played (IAudioClock),
    not queued: written − position ≈ 130–140 ms with latency 100; rate ≈ 48 000 frames/s.
  - `OutputWaveFormat` equals the requested format (48k/2ch float; also 44.1k): WASAPI
    converts to the 8-ch mix itself; position units follow the requested format.
  - Monotonic while playing; **0 after Stop and restarts from 0** → the output must keep a
    cumulative base (read the position right before Stop). First non-zero position 30–65 ms
    after Play (start-up latency).
  - **`Pause()` only stops feeding**: the position keeps rising until the queued audio has
    played → never use Pause; pause = Stop (flush).
  - COM objects are apartment-bound: an `MMDevice` created on an MTA thread fails on an STA
    thread (E_NOINTERFACE). Creating device + WasapiOut on the STA (UI-like) thread works;
    `GetPosition()` then also works from MTA and thread-pool threads.
- Step A2 done: Core contracts `AudioFormat`, `IAudioSampleSource`, `IAudioOutput`,
  `IAudioDecoder`, `AudioDecodeRequest`, `IAudioSampleStream`, `AudioDecodeException`
  (Core/Playback/AudioContracts.cs) and exact sample math `AudioTiming`
  (clip samples `[ceil(S·fs), ceil(E·fs))`, per-clip source offset rounded once);
  `Core.Tests/AudioTimingTests.cs`.
- Step A3 done (awaiting review; D013): `AudioSpanReader`, `AudioMixer`, `AudioPipeline`
  (Timeline/Playback); `PlaybackService` drives the device (Play/Pause/Seek/UpdateSnapshot,
  device failure → Stopwatch, `IsAudioAvailable`); `FfmpegAudioDecoder` + shared
  `FfmpegProcess` (Video; the video stream now uses `FfmpegProcess` too, behaviour unchanged);
  `WasapiAudioOutput` (Audio, NAudio.Wasapi 2.2.1); DI registrations; one UI status message
  when playing without sound. Public `SetMasterClock` removed (the service owns the master).
- Findings: remuxing AAC from MP4 to MPEG-TS keeps the 1024-sample encoder priming at the
  container start (the MP4 edit list skipped it), so such a TS really plays 1024 samples later —
  our decoder matches ffmpeg's own plain decode there. A 1 ms preroll on AAC/MP4 needed 3 seek
  attempts; the default 200 ms needed 1.
- Tests: `Timeline.Tests/Playback/AudioPipelineTests.cs` (7), `AudioPlaybackServiceTests.cs` (8),
  fakes in `AudioFakes.cs`; `Video.Tests/FfmpegAudioDecoderIntegrationTests.cs` (10, incl. an
  A/V sync test: click at 2.02 s heard while video frame 50 is shown) and
  `WasapiAudioOutputDeviceTests.cs` (real device, STA thread; passes with a note if no device).
- Manual listening test in the real app by the product owner (2026-09-23): audio plays
  correctly. Not verified yet: device unplug during playback, default-device change while
  running (not handled: the output stays on the device it opened).
- Step A4 done (lifecycle hardening): superseded pipelines and readers retired by
  `VideoPipeline.Retain` / `AudioPipeline.Maintain` were disposed fire-and-forget; they are now
  tracked, and `PlaybackService.DisposeAsync` awaits all of them — after Dispose no reader,
  stream, background task or ffmpeg process is left (deterministic, not just eventual).
  New tests: Play→Pause→Play cycles (continuous audio, monotonic position, no reader pile-up),
  seeks backward/forward while playing, 20 snapshot updates while playing (continuity, reuse,
  no leaks), end of timeline releases readers, Dispose with pending opens and slow-closing
  streams; real device: clock monotonic over 6 Start/Stop sessions; real ffmpeg: full playback
  lifecycle leaves no ffmpeg process after Dispose.

Phase 4 — Timeline: implemented, accepted and merged into `main`.

## Last known state

2026-10-24: Phases 0–29 are complete and merged into `main` (PR #30 → `e28a9d3`). Phase 30 (stabilisation and the
portable build S1, D046) on `feat/phase-30-stabilization` is technically stabilised by the product owner's decision of
2026-10-24 (full S1 acceptance is not declared; Steps 30.0 and 30.1 done; Step 30.3 run on
2026-10-23 and the owner's manual checks of 2026-10-24 — B1–B9 PASS; Step 30.4 done — the flakes 2026-10-22, the defect
part closed 2026-10-24 with U1 not fixed by the product owner's decision; Step 30.2 done — a partial clean-environment check
on the development machine on 2026-10-24, A3–A6 / A8 / A10 PASS, A7 and A9 blocked by the environment, no defect found;
Step 30.5 measured on 2026-10-24 — C1–C6, the targets agreed by the product owner on 2026-10-24; one open observation from
C4 remains — Preview does not update live during a continuous scrub, no fix or optimisation authorised); Step 30.7
**technically complete 2026-10-24** (builds 0/0, full suite 0 failed, heavy tests 0 failed, three blame-hang runs 0
failed/hung, `git diff --check` clean, v9 byte-for-byte tests PASS, portable folder rebuilt, available 30.2 rows re-run).
**Phase 30 is technically stabilised by the product owner's decision of 2026-10-24; the full acceptance of S1 is not
declared.** The open items remain: formal S1 acceptance; the **FFmpeg distribution** and licence review; **notices review
(A2)**; **A7/A9** environment; the **C4 live-preview observation**; **CI green** (the Phase 30 branch has not been pushed/merged, so no CI run exists; the last green CI was PR #30 `e28a9d3`); the **product owner's final sign-off**; a full clean environment; M1 and B1's ambiguity. The next
planned phase is R1 → D (automatic hold proposals), not started.
Open items: see "Known issues" and D046 §0 (the two flakes of Phase 29's closeout — fixed in the tests at Step 30.4; R10 of
the Phase 17 manual plan and the HDR / PQ checks of Phase 18, not blocking S1); the open questions listed at the end of the
Phase 30 section above and the two open records of the inventory's §3 (M1 — the Phase 29 rows that waited for it; B1's
«3 / 4 files imported» — neither blocks the main path).

*Before (2026-10-12, kept as written):* Phases 0–16 complete and merged (PR #17 → `79e4e78`); Phase 17 complete on its
branch. Open items then: the real-device audio status check (R10), the watched `Project.Tests` hang, no timeline
virtualization, import not undoable.

### Phase 4 — Timeline (historical notes)

Phase 4 implemented (decisions: DECISIONS.md D006–D008):
- Exact time model: rational `FrameRate`, integer frame grid in `MediaTime`
  (double-based frame conversions removed; D001 unchanged).
- Project frame rate: provisional 30 FPS, fixed by the first video (from
  `r_frame_rate`, fallback 30 FPS stated explicitly), existing clips re-gridded in the
  same undo step, atomic rejection if impossible.
- `ITimelineEditService` / `TimelineEditService`: add (button → end of V1/A1,
  drag-and-drop → track + position), move (incl. between tracks), trim (clamped),
  split (selection or everything under the playhead), delete, add track, snapping.
  All undoable; validation before execution.
- Default tracks V1/A1; `TimelineChanged` + IsDirty on any timeline change.
- Timeline panel: real tracks/clips, ruler (visible range only), playhead
  (ruler click/drag, frame steps), zoom (Ctrl+wheel at pointer, buttons/hotkeys at
  playhead, fit), selection (click, Ctrl+click), drag move with red invalid preview,
  trim handles, snap indicator.
- Inspector shows the selected clip (non-drop-frame timecode); Transform hidden until Phase 7.
- Preview shows the real playhead and sequence duration; Play reports "Phase 5".
- Hotkeys: Ctrl+Z, Ctrl+Y / Ctrl+Shift+Z, Delete/Backspace, S, N, ←/→,
  Shift+←/→, Home/End, Ctrl+= / Ctrl+−; ignored while a TextBox has focus.

## Completed

- Phase 0
- Phase 1
- Phase 2
- Phase 3
- Phase 4
- Phase 5 (video checkpoint `85ca216`, audio in the closeout commit)
- Phase 6
- Phase 7 (accepted 2026-09-24)
- Phase 8 (accepted 2026-09-25)
- Phase 9 (accepted 2026-09-29)
- Phase 10 (accepted 2026-10-01; PR #10 merged as `2e758f1`)
- Phase 11 (accepted 2026-10-05; PR #11 merged as `47ed2fa`, CI green)
- Phase 12 (accepted; PR #12 merged as `c0cb600` on 2026-10-05, CI green)
- Phase 13 (accepted; PR #13 merged as `ed40b74` on 2026-10-06, CI green on the pull request)
- Phase 14 (accepted; PR #14 merged as `7200976` on 2026-10-07, CI green on the first attempt)
- Phase 15 (accepted; PR #15 merged as `a3793a4` on 2026-10-08, CI green on the first attempt; the follow-up Preview fix
  PR #16 merged as `1bdeb95`)
- Phase 16 (accepted; PR #17 merged as `79e4e78` on 2026-10-08, CI green on the pull request and on `main`)
- Phase 17 (PR #18 merged as `fa96468` on 2026-10-13)
- Phase 18 (PR #19 merged as `c29a767` on 2026-10-14; the product owner's visual check of the S1 HDR export and PQ on real
  PQ footage open, not blocking a release)
- Phase 19 (PR #20 merged as `2d0a10b` on 2026-10-15)
- Phase 20 (PR #21 merged as `a657bff` on 2026-10-15)
- Phase 21 (PR #22 merged as `7318ba8` on 2026-10-15)
- Phase 22 (PR #23 merged as `1aaedc8` on 2026-10-16)
- Phase 23 (PR #24 merged as `c652667` on 2026-10-19)
- Phase 24 (PR #25 merged as `d3df0ba` on 2026-10-19)
- Phase 25 (PR #26 merged as `58c48cb` on 2026-10-20)
- Phase 26 (PR #27 merged as `41dadf2` on 2026-10-20)
- Phase 27 (PR #28 merged as `36a1a58` on 2026-10-21)
- Phase 28 (PR #29 merged as `4f0e66a` on 2026-10-21)
- Phase 29 (PR #30 merged as `e28a9d3` on 2026-10-22)

## Known issues

- Test-host abort (watched, 2026-10-12): in one `--blame-hang` run of the Phase 17 gates the Video.Tests and
  ExportEndToEnd.Tests hosts stopped at the same instant inside ffmpeg integration tests (their blame `Sequence` files; no
  failed test, no hang dump; cause not determined); the next three full `--blame-hang` runs were clean. If it recurs,
  capture the full `dotnet test` output (the abort line) and the hosts' exit codes.

- Export codec leg (D023 Step 8, decision L1-c): decided in Phase 13 Step 13.8 — D028 "Refined in Step 13.8"
  (`ExportCodecLegTests`). Closed.
- Known flaky CI tests (seen on CI before Phase 12, no product cause found): the autosave timer (`Project.Tests`), an
  ffprobe timeout in a waveform test, the 5 s PATH probe of the locators in `Video.Tests` (below). Not fixed in Phase 13;
  fixed in Phase 14: the autosave timer by a production fix (a callback queued before `Stop` started a tick —
  Step 14.3), the locator / waveform tests by test-only limits with the app's limits unchanged (Step 14.4); stressed 50×
  per class and 10× per assembly under load. Closed: CI green on the first attempt on PR #14 (run 37590085671) and on
  `main` after its merge (run 37590661647); the D028 §8 rerun policy closed by the product owner (2026-10-07) — any CI
  failure is now a real failure.
  - 2026-10-06, CI run 37470605596 (push of `ed40b74` to `main`, attempt 1): failed —
    `ExecutableLocatorTests.RealLocator_FirstCallCancelledMidProbe_SecondCallStillFindsFfmpeg`, 7 s, `Assert.NotNull()
    Failure: Value is null` (the PATH probe, the known cause); every other test green. Not rerun (recorded at Step 14.2).
- `Project.Tests` hang seen once in Step 8.4 (1 of 23 runs, test not identified): not reproduced — the 8.4/8.5 runs
  and the three final `--blame-hang` runs of the closeout were clean. Watch for it; no fix. Phase 9 Step 9.3d: one
  unidentified `Project.Tests` failure (not a hang) in one full parallel run; not reproduced in 40 isolated and 8 full
  runs (with TRX results, so a recurrence names the test).

- Speed (D022): the atempo latency compensation is measured for FFmpeg 9.0.1; another ffmpeg version
  may shift it — `FfmpegSpeedIntegrationTests` (10 ms bound) catches that.
- New Project while `ImportManyAsync` is still checking the picked files adds them to the new project (the import
  adds to whatever project is current when it finishes). Out of scope of Step 9.3 (product owner, 2026-09-25).
  Fixed in Phase 12 Step 12.8 (D027 §7): `MediaImportWorkflow` keeps the import's project and adds nothing to another
  one (automated tests; the one-frame race not reproducible by hand).
- Tests: some Phase 12 test helpers (`TrackEditTests`, `RippleEditTests`, `TimelineRippleUiTests`) give text clips the
  length `F(end − start)` instead of `F(end) − F(start)` — a tick off the frame grid at 30 fps for some values; they
  pass because their clips happen to land on the grid. A separate cleanup (product owner, Step 12.6). Fixed in Phase 14 Step 14.5 (`F(end) − F(start)` and a guard
  per class).

- Text clips (D021): the Preview (Avalonia) silently substitutes a font that isn't installed. Phase 8
  (D023) renders text like the Preview (no `drawtext`), so the export falls back the same way; the
  preflight warns about it. Embedding fonts in a project is out of scope.

- Preview color: footage from the Vivo X300 Pro (HDR / 10-bit) may look overexposed /
  washed out in the Preview. This is not a Phase 5 playback-correctness issue: the preview
  pipeline does not yet have the final HDR/10-bit → SDR color / tone-mapping pipeline
  (ffmpeg converts straight to 8-bit BGRA). Proper HDR/10-bit/color-management handling is
  deferred to the later color/export pipeline phase. Do not add ad-hoc ffmpeg color filters
  or tone-mapping hacks to the preview decoder to compensate in the meantime.
  Measured at the Phase 18 pre-flight (2026-10-13): every Vivo / Huawei file is HLG / BT.2020; the export is washed out
  as well (the same decoder). Planned fix: Phase 18, DECISIONS.md D033 (one exact rule, not ad-hoc filters).

- MPEG-TS: ffmpeg `-ss` lands on the keyframe *after* the target, so TS seeks need
  preroll retries (3–4 decoder launches observed); correct but slower to open.
- `Video.Tests` needs ffmpeg/ffprobe on PATH; its tests are skipped otherwise.
- Playback underrun (D012): while decoding is slower than real time, a layer keeps its previous
  frame flagged late (`LayerPicture.IsCurrent = false`); late frames are flagged but not counted
  (no dropped-frame counter).
- Video decoder limitations (deliberately out of scope for now): HDR / 10-bit (no tone
  mapping), interlaced (no deinterlacing), SAR (non-square pixels ignored), rotation
  metadata (ffmpeg autorotate applies, not handled explicitly), resolution changes
  mid-stream (untested), phone-specific VFR quirks beyond the tested cases. A hardware
  failure after the first frame is not retried by the decoder (the caller must reopen).

- ffmpeg / ffprobe locators: a PATH probe slower than 5 s counts as "not found" for the app run (a heavily loaded machine
  could hit it; seen once on CI in a test). Known risk, unchanged (D024, Step 9.10).
- Audio device: after a device was lost during playback and the sound came back at the next Play, the status bar still said
  "Playing without sound…" (D024 "Left as they are", Step 9.10; deferred by D029 §3). Fixed in Phase 15 Step 15.7 (D030 §9,
  Q15): the message goes when sound is available again while playing, and a later loss is reported again (automated;
  the real-device check NOT RUN at the Phase 15 closeout — it needs a physical audio-output interruption; for the product
  owner; included in the Phase 17 manual plan as R10, D032 L7).
- Text clips: a new text clip took `FontSize` 48 on any canvas (an observation from Phase 13; D029 §3). Fixed in Phase 15
  Step 15.8: `48 × canvasHeight / 1080` (D030 §9).
- Preview (observed at Phase 15 Step 15.8, not changed): after adding a clip with the playhead beyond the sequence's
  previous end, the Preview stays black until the next seek (the same in the 15.7 build); inside the sequence it shows
  at once. Not investigated and not fixed in Phase 15 (out of scope; confirmed at the 15.9 closeout) — a separate task.
  Fixed by PR #16 (`a246f9f`, merged into `main` as `1bdeb95` on 2026-10-08): a seek past the end is clamped by `PlaybackService`
  to `Duration`, and when that frame was already reported (always in an empty project — frame 0; in a non-empty one from
  the second seek past the end) nothing goes back to the timeline — the playhead stays parked past the end while playback
  sits at the end; a later edit resynced there (D010), so the Preview showed the wrong frame or nothing.
  `PreviewViewModel.OnTimelineChanged` now seeks to the playhead when playback was paused at the end and the edit makes
  the sequence longer than playback's position: the Preview shows the playhead's frame when the new end reaches it, and
  the playhead is clamped to the new end when it does not. Playhead semantics after a duration change: kept inside
  [0, Duration] (at the old end included), clamped to the new `Duration` past it, never moved to the new end by an
  extension. `PlaybackService`, D010 / D011 / D012, the In / Out range and the project format unchanged. Tests:
  `UI.Tests/PreviewPlayheadPastEndTests` (11; the five with the playhead parked past the end fail without the fix, the six
  boundary cases — inside, at the old end, shortening below / exactly to the playhead, no duration change — guard the
  behaviour that was already right).
- Still images (found by the Phase 15 Step 15.9 regression, R2): entered far into a long image clip, a still was not
  decoded (range export failure, Preview placeholder after a seek; since Phase 5). Fixed in Step 15.9:
  `SourceFrameSelector.StillImage` (D030).
- `MediaAnalysisCoordinator` relies on the captured UI SynchronizationContext.
- Timecode is non-drop-frame only (29.97 timecode drifts from wall clock by design).
- Timeline canvas is a plain ItemsControl/Canvas; very long timelines at maximum
  zoom are not virtualized (ruler is).
- Media import is not undoable (unchanged from Phase 2).
- Tracks: `IsMuted` / `IsHidden` / `IsLocked` had no command or UI (found at the Phase 15 pre-analysis) — fixed in Phase 15
  Step 15.3 (D030 §4): mute / hide / lock in the track header.

## Verification

2026-09-25 (Phase 8 closeout, Step 8.7; docs only, no code change):
- Working tree before the closeout identical to the end of Step 8.5 (hashes of every changed file); leftover MSBuild
  nodes from the 8.5 mutation runs stopped with `dotnet build-server shutdown`.
- `dotnet build AiVideoEditor.sln --no-incremental`: 0 errors, 0 warnings.
- `dotnet test`: 1 plain run + 3 consecutive runs with `--blame-hang --blame-hang-timeout 5m`, each 1494 passed,
  2 skipped (the 4K scenes), 0 failed — Core 380, Timeline 257, Project 259, UI 216, Export 78, Rendering 52,
  Video 185, ExportEndToEnd 67 (+2 skipped); no hang, no dump. Heavy 4K scenes once with `AIVE_HEAVY_TESTS=1`: 2/2.

2026-09-24 (Phase 7 closeout, Step 10):
- `dotnet build --no-incremental`: 0 errors, 0 warnings. `dotnet test`: 3 consecutive runs, 1111
  passed each (Core 275, Timeline 257, Project 249, UI 193, Video 137), 0 skipped.
- Running app: Phase 7 integration smoke passed (details in Step 10 above); close hang observed
  (known issue, pre-Phase 7).

2026-09-23 (Phase 5 audio, lifecycle):
- `dotnet build`: 0 errors, 0 warnings. `dotnet test`: 391 passed (Core 153, Timeline 132,
  UI 30, Video 76); audio tests repeated (Timeline 3×, Video 2×) without failures.
- Real device: 6 Start/Stop sessions sampled every ~2 ms — never backwards, frozen after Stop.
  Real ffmpeg lifecycle: 2 live processes while playing, 0 right after Dispose.
- Mutation: Dispose not awaiting retiring pipelines → the Dispose test fails (1 stream left).

2026-09-23 (Phase 5 audio):
- `dotnet build`: 0 errors, 0 warnings. `dotnet test`: 384 passed (Core 153, Timeline 127,
  UI 30, Video 74); audio tests repeated (Timeline 4×, Video 2×) without failures.
- Mutations: reader trusting the request instead of the real first sample → 5 failures;
  device clock not cumulative → device test fails; no reader reuse → 2 failures.
- App started in Development (DI incl. audio validated). No listening test by automation.

2026-09-23 (Phase 5 checkpoint):
- `dotnet build`: 0 errors, 0 warnings. `dotnet test`: 335 passed (Core 130, Timeline 112,
  UI 30, Video 63).
- Manual validation of video playback in the running app by the product owner: no
  functional complaints or blocking issues.

2026-09-23 (Phase 5 UI integration):
- `dotnet build`: 0 errors, 0 warnings. `dotnet test`: 335 passed (Core 130, Timeline 112,
  UI 30, Video 63); UI tests repeated 3× without failures.
- Mutations: playback position through the user path (seek feedback) → 1 failure; playhead
  moves not wired to seek → 4 failures; no snapshot rebuild on TimelineChanged → 11 failures;
  unconditional rebuild on MediaAssetsChanged → the unused-asset test fails.
- App started in Development (DI validated): window responsive, low idle CPU with the tick
  timer. Interactive playback in the running app was not exercised by automation.

2026-09-23 (Phase 5 playback core):
- `dotnet build`: 0 errors, 0 warnings. `dotnet test`: 323 passed (Core 130, Timeline 112,
  UI 18, Video 63). Playback service tests repeated 6× without failures.
- Mutations: holding the clock while buffering → 2 failures; accepting an unconfirmed
  frame → 4 failures; re-anchoring on every resync → 1 failure; not disposing superseded
  pipelines → 1 failure; clearing the buffer on HW fallback → 1 failure. Removing the explicit (version, generation) check → no failure: the
  service only reads the current pipeline and superseded readers stop publishing under a
  lock, so the check is a second line of defence (its only effective window — a pipeline
  becoming ready just before being superseded — is not reproducible deterministically).
- App started in Development (DI validated on build): shell initialized, no errors.

2026-09-23 (Phase 5 decoder):
- `dotnet build`: 0 errors, 0 warnings.
- `dotnet test`: 286 passed (Core 116, Timeline 92, UI 18, Video 60) with ffmpeg 9.0.1.
- `-hwaccel auto` verified to use DXVA2 (RTX 4070 SUPER) with the decoder's exact
  arguments for H.264, H.265 and TS; software and hardware select identical frames/PTS.
- Mutations: accepting the first frame without preroll validation → 6 failures;
  pairing PTS with the next frame → 52 failures; disabling the software relaunch →
  the fallback test fails (ffmpeg exit −22).

2026-09-23 (Phase 5 foundation):
- `dotnet build`: 0 errors, 0 warnings.
- `dotnet test`: 226 passed (Core.Tests 116, Timeline.Tests 92, UI.Tests 18).
- Mutation check: replacing δ by "frame start" or "frame midpoint only" makes the new
  tests fail (7 and 20+ Core failures; 10/12 property tests).
- ffprobe JSON checked on generated .ts/.mkv/.mp4: `start_time` "1.400000" /
  "0.000000" and `avg_frame_rate` present. Parsing itself has no unit test (no Video
  test project).

2026-09-23 (Phase 4):
- `dotnet build`: 0 errors, 0 warnings.
- `dotnet test`: 160 passed (Core.Tests 62, Timeline.Tests 80, UI.Tests 18).
- Manual run (Windows, generated test media incl. 29.97 FPS video): import, add image/
  audio/video, FPS lock to 29.97 with status message and re-grid, Inspector timecode,
  drag move, trim, ruler playhead, split via S, undo ×3, drag-and-drop from the Media
  Browser, add track + Ctrl+Z, S/N hotkeys.

## Instructions for Claude

Update this file after substantial milestones.

Do not fabricate progress.

When uncertain, inspect the repository and Git history first.
