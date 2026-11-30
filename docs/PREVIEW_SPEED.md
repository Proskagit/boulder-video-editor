# The Preview's speed — measurements and options (Phase 64, D084 §2, FU-PV.1)

Measured 2026-11-30 on the owner's PC (Ryzen 7 7800X3D, RTX 4070 SUPER; another program held the GPU at ≈ 37 % throughout) on a
**copy** of «25.11.26» (12 videos — 9 Vivo HEVC 4K60 HLG, 3 Sony H.264 4K50; 33 clips on the video tracks, 7 min, a 4K canvas,
60 fps; three followed clips) with the portable 1.16.2's ffmpeg. The Preview's area: the owner's 2 032 × 658 at 125 %. Tool:
`tools/preview-bench` (the app's own `PlaybackService` and `FfmpegVideoDecoder`); single ffmpeg runs by hand. Medians unless said.

## 1. What the user waits for

| Action | Wait until the picture is right | Why |
|---|---|---|
| Opening the project (`project.json` + the playback snapshot) | 0.16 + 0.03 s, then the first frame ≈ 0.7 s | the frame is a seek (below). The thumbnails, waveforms and the analyses' caches were not measured (the bench has no UI) |
| **Click / seek while paused** | **0.68 s** (0.53–0.97); 0.50 s if the followed clips were decoded at the window's size | one new ffmpeg process per visible video, see §2 |
| Seek while an analysis decodes in the background (2 ffmpeg processes) | **1.24 s** (0.81–1.64) | the decoders compete for the processor |
| **Start of playing** | **1.0 s** (0.9–1.6; 1.8 s with two videos side by side); the playhead runs on, the picture stays | D081 §5: the Preview rebuilds its snapshot for playing; the decode sizes of the followed clips change, and *any* changed size restarts *every* visible decoder (`PlaybackSnapshot.DiffersOnlyInPresentation` compares all the assets) — a seek's cost, and the clock does not wait for it |
| Start of playing without that rebuild | **0 s** (the decoders already stand at the frame) | — |
| Pause → the sharp frame | **0.64 s** (0.53–0.79) | the rebuild back to the paused sizes: again every visible decoder |
| A cut while playing (2 s before → 2 s after) | 0 s in 9 of 10 cuts, 0.4 s once | the next clip's decoder opens 1 s ahead (the prefetch) — works |
| **An edit anywhere** (a slip of the last clip, the playhead elsewhere) | the old picture stays, but every visible decoder restarts: **0.66 s** (0.53–1.07) of decoding; during playing — a stall | a timing change anywhere is not «presentation only» → `PlaybackService.Restart` of the whole pipeline |
| Following frames once a decoder runs | 6–8 ms per frame at the window's size, 11–20 ms at 4K | fine for 60 fps at the window's size |

## 2. Where a seek's 0.5–0.7 s go

One ffmpeg process per visible video, opened at the point (`-ss` before `-i`), to its first frame:

| Source | Bound | `-hwaccel auto` | software |
|---|---|---|---|
| Vivo HEVC HLG | 4K | 548 ms | 488 ms |
| Vivo HEVC HLG | 1920 × 1080 | 452 ms | 507 ms |
| Sony H.264 | 4K | 536 ms | 409 ms |
| Sony H.264 | 1920 × 1080 | 577 ms | 402 ms |

- Starting the process: **10 ms** — not the problem.
- Opening the file: Vivo ≈ 30 ms; **Sony ≈ 155 ms** (the large MP4 header is read again on every open).
- Starting a 4K HEVC decoder and reaching the first frame from a key frame: **≈ 230 ms** (ffmpeg's frame threads fill first).
- Decoding from the key frame to the point: the Vivo has a key frame every 1 s (60 frames), the Sony every 0.48 s — a point at the end
  of the Vivo's GOP adds ≈ 230 ms (`-ss` 20.02 → 270 ms, 20.45 → 366 ms, 20.95 → 490 ms).
- **`-hwaccel auto` makes a seek slower** (+50–180 ms: the CUDA / D3D11 context is created per process); it helps the processor only
  while playing.
- The size the frame is scaled to hardly matters for the first frame (the HDR graph at 1080p vs 4K: ≈ 50–100 ms).

So a seek is mostly *starting a decoder from nothing*, and the app starts decoders far more often than the user seeks: on Play, on
Pause, after every edit.

## 3. Options

| | What | Expected gain (from §1–§2) | Days | Size / licence | Preview = export | Risks |
|---|---|---|---|---|---|---|
| **A** | **Keep the decoders.** (1) a rebuilt snapshot restarts only the layers whose decoding changed (per clip: the same file, source range, speed and size → the reader stays); (2) Play keeps the running decoders and opens the playing-size decoder of a followed clip *beside* them, switching when it has caught up; (3) Pause shows the last frame at once and sharpens it in the background; (4) the first frame of a paused seek decoded in software (no `-hwaccel`) | Play **1.0–1.8 s → ≈ 0**; Pause **0.64 s → 0** (sharp ≈ 0.6 s later); an edit **0.66 s → 0** (only the edited clip's own decoder, if it is on screen); seek **0.68 → ≈ 0.55 s** | 4–6 | none | unchanged (the same ffmpeg, the same bytes) | the handover on Play (a short softer stretch of a followed clip); more tests of the pipeline |
| **A′** | The background analyses yield to the Preview: their ffmpeg at a lower priority, paused while the Preview plays or seeks | seek under an analysis **1.24 → ≈ 0.7 s**; smoother playing during an analysis | 1 | none | unchanged | the analyses take longer while you work |
| **B** | **A decoder inside the app** (FFmpeg's libraries, decoding only): the file stays open, the decoder stays started, a seek = `av_seek_frame` + decoding from the key frame; a small cache of the last frames (stepping back is instant); the same filters (`zscale`, `lut3d`) through libavfilter | seek **0.68 → ≈ 0.15–0.3 s** (no process, no 155 ms header, no 230 ms decoder start); scrubbing back and forth within the cache — instant | 8–12 (after A) | + ≈ 15–20 MB: an **LGPL decode-only** FFmpeg DLL build (the app may not link the GPL build with x264 / x265 — it stays an exe for the export); a binding — own P/Invoke (no package) or FFmpeg.AutoGen (licence to be checked) | the same libraries and filters → the same bytes testable (parity tests as D077) | native code in the process (a crash in a decoder takes the app down); a second FFmpeg build to maintain; memory of the cache |
| **C** | **The frame on the GPU** (FU-PV.1, D081 §1 (c)): B with D3D11VA decoding into Direct3D 11 textures, the HDR table, the colour and the crop in shaders, drawn through Avalonia's GPU interop | over B: playing smooth **and sharp with Follow's zoom** (D081 §5's soft playing goes), the processor mostly free; a seek ≈ B (still decoding from the key frame) | 15–25 (incl. B) | + 30–35 MB (D081 §5) | **no longer by construction**: the Preview drawn by shaders, the export by the CPU — parity only measured (VMAF / tolerances), D023 / D077's rule weakened | the largest: a second renderer, Avalonia 11.1's GPU interop, every effect twice, driver differences |

## 4. The honest answer

- **What gives the most, cheapest: A** (+ A′). Most of the waiting today is not decoding being slow — it is the app restarting
  decoders it already had: on Play (≈ 1 s), on Pause (≈ 0.6 s), after every edit (≈ 0.6 s). A removes those without a GPU, without a
  new dependency and without touching «Preview = export».
- **A seek stays ≈ 0.5 s after A.** Making it ≈ 0.2 s needs a decoder that lives in the app (B) — still without the GPU frame.
- **The GPU frame (C) is not what makes the Preview slow to respond.** It would make playing with Follow's zoom sharp and light on the
  processor, but it does not make a seek much faster than B, costs the most and weakens «Preview = export». It stays in the backlog
  unless the soft playing of a followed clip bothers you after A / B.

## 5. After A + A′ (the owner's choice, 2026-11-30) — the same copy, the same bench

| Action | Before | After |
|---|---|---|
| Start of playing | 1.0 s (0.9–1.8) | **0** — the decoders stay; a clip whose size changes plays on its old decoder until the new one (opened 1.5 s ahead) takes over; a followed 4K HLG clip plays jerkily for ≈ 1.5 s instead of freezing |
| Pause → the picture | 0.64 s | **0** — the frame shown at once, sharpened when the paused decoder has it |
| An edit elsewhere | 0.66 s of restarted decoders | **0.01 s** — nothing restarted |
| A paused seek | 0.68 s | **0.60 s** (software decoding of the first frame: no hardware context to create) |
| A seek while two analyses decode | 1.24 s (0.85 s on today's code) | **0.63 s** — the analyses wait while the Preview is busy (priority alone: 0.76 s) |
| A cut while playing | 0 (one of 12: 0.66 s) | unchanged |

What is left is the seek itself (≈ 0.6 s: a new ffmpeg, the Sony file's header, a 4K HEVC decoder's start, the key frame's GOP) —
option B.
