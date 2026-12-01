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

## 6. Variant B tried: a decoder inside the app (Phase 65, D085 §1)

The owner on 1.17.0 (after A + A′): Play, Pause and edits are instant; **a click to another place takes 0.5–1 s (worse while
playing), and dragging the playhead does not keep up** — the picture changes only when the pointer stops for half a second.

**The prototype** (not product code): `tools/preview-bench/native/aivedec.c` — a 250-line C shim over FFmpeg's libraries (an LGPL
shared build, dynamically linked), called from the bench through P/Invoke (`tools/preview-bench/Inproc.cs`). The file and the
decoder stay open; a seek is `av_seek_frame` (the key frame at or before the point) + decoding to the frame — the frames before it
decoded, **not filtered**; the app's own `-vf` graph (`FfmpegVideoDecoder.BuildArguments`, so the same `scale` → `zscale` → `lut3d`
→ `format=bgra`) runs through libavfilter and is **kept across seeks**. Hardware decoding: D3D11VA or CUDA (NVDEC), the frame
downloaded to memory before the graph (as `ffmpeg -hwaccel` does). Libraries: BtbN's `ffmpeg-n9.1-latest-win64-lgpl-shared`
(downloaded on the owner's word into the lab `C:\BoulderPreviewLab`); no Docker / WSL here to build 9.0.2 by our recipe.
Measured 2026-11-30 on the same PC and the same **copy** of «25.11.26» (`C:\BoulderPreviewLab\project-25.11.26-copy`; the videos
only read): a Vivo HEVC HLG 4K60 (key frame every 1 s) and a Sony H.264 4K50 (every 0.48 s, the large MP4 header), at the
Preview's window bound (1920 × 1080 here) and at 4K. Medians; raw runs in `C:\BoulderPreviewLab\run-*.txt`.

### 6.1 A click (a seek) — the decoder already open

| | Today (`ffmpeg.exe`, `PlaybackService`) | B, software (frame threads) | B, D3D11VA | B, CUDA |
|---|---|---|---|---|
| Paused, the whole timeline (paused bounds; a followed clip at 4K) | **0.62 s** (0.49–0.97) | — | — | — |
| Paused, window bounds | 0.47 s | — | — | — |
| Vivo HLG, window | ≈ 0.45–0.5 s (§2) | 151 ms | **73 ms** (17–133) | 82 ms |
| Vivo HLG, 4K | ≈ 0.5 s (§2) | 261 ms | **105 ms** | 75 ms |
| Sony H.264, window | ≈ 0.4–0.58 s (§2) | 181 ms (slice threads 110) | **127 ms** | 186 ms |
| Sony H.264, 4K | ≈ 0.4–0.54 s (§2) | 178 ms (slice threads 132) | **164 ms** | 142 ms |
| **While playing** (a click elsewhere, then playing on) | 0.5–1 s (the owner) | Vivo 154, Sony 201 ms | **Vivo 60, Sony 81 ms**; no late frame in the next second | Vivo 17, Sony 129 ms |
| Just the key frame (no decoding to the point) | — | 111–142 ms | **11–24 ms** | 10–18 ms |

- What is left of a seek is decoding from the key frame to the point (Vivo: up to 60 frames, Sony: up to 24): the Sony's H.264 is
  the slower one (≈ 6 ms a frame on the GPU). No process, no header read again (Sony's 130 ms are paid once, at the open), no
  decoder start.
- Opening a decoder in the process: Vivo 3–4 ms in software, 45–160 ms with a hardware context; Sony ≈ 130 ms (its header) + the
  same. Done once per clip (ahead of time, as the prefetch does today).
- HEVC has no slice threads in FFmpeg: «slice only» is ≈ 1 s per seek — HEVC needs frame threads or the GPU.

### 6.2 Dragging the playhead (scrubbing)

A 3-s drag at 1 or 4 timeline seconds per second of the pointer (its position continuous in time), the decoder taking the newest
position as soon as it has shown the previous picture. «Different» counts distinct frames (a key frame shown again does not count).

| | Different pictures a second | Behind the pointer | The exact frame after the stop | CPU |
|---|---|---|---|---|
| **Today**, the whole timeline, 4 s/s (or a drag backwards / across clips) | **2.3–3.3** | 0.37–0.51 s | **0.41–0.57 s** | — |
| Today, 1 s/s forward within one clip (2 of the 6 random scrub-app drags) | ≈ 60 (the open decoder reads on — it is playing) | 0 | 0 | — |
| B software, exact frames | 3.3–5 | 0.2–0.3 s | 0.13–0.38 s | 43–51 % |
| **B D3D11VA, exact frames — Vivo HLG** (window / 4K) | **18–20 / 14–16** | 40–70 ms | **27–117 ms** | 10–23 % |
| **B D3D11VA, exact frames — Sony H.264** (window / 4K) | **7.7–8.3** | 100–140 ms | 46–245 ms | 7–8 % |
| B D3D11VA, the key frame while dragging, exact after the stop | 1.3 (1 s/s), 4.3–4.7 (4 s/s) — one per GOP | 0.5 s at 1 s/s | 14–235 ms | 10–49 % |
| B D3D11VA, a 640 × 360 picture while dragging, full after | Vivo 16–23, Sony 7–8 | 30–135 ms | 58–262 ms | 6–9 % |

- **B with the GPU makes scrubbing 3–8 times smoother with exact frames**, and the picture is right 30–120 ms (Vivo) / 50–250 ms
  (Sony) after the pointer stops instead of ≈ 0.5 s. A Sony H.264 4K50 stays at ≈ 8 pictures a second (its decoding, not the app).
- **Key frames while dragging do not help here**: they come fast (50–90 a second) but the picture changes only once per GOP (every
  1 s of Vivo, 0.48 s of Sony) — at a slow drag it stands still longer than exact frames do. They only help a very fast drag.
- **A small picture while dragging** gains little: the cost is decoding (and for the Sony, almost only decoding), not the size.

### 6.3 Frame steps and a second pass

| | Step → | Step ← (no cache) | Step ← with the GOP kept | The same place again |
|---|---|---|---|---|
| B D3D11VA, Vivo HLG window / 4K | 9 / 21 ms | 56 / 50 ms | the first 300–510 ms, then 0 | from the cache (0 ms; 10 of the 11 frames — the step's start is not kept) |
| B D3D11VA, Sony window / 4K | 7 / 9 ms | 162 / 46 ms | the first 150–380 ms, then 0 | from the cache |
| B software | 1–15 ms | 154–256 ms | the first 320–440 ms, then 0 | from the cache |

Keeping the decoded GOP (every picture from the key frame to the point) makes the following steps back instant, but costs
250–350 MB at 1080p and 350 MB–1 GB at 4K for one GOP. Without it a step back with the GPU is ≈ 50 ms (today: a seek, ≈ 0.6 s).

### 6.4 Memory, the processor, the graphics card

| One open decoder + its graph (the process's private memory; the graphics card's own memory not measured) | Window | 4K |
|---|---|---|
| D3D11VA | 84–117 MB | 96–127 MB |
| Software, frame threads (16 threads) | 375–767 MB | 396–833 MB |
| Software, slice threads | 77–134 MB | 101–247 MB |
| CUDA | 285–556 MB | 331–720 MB |

A 4K BGRA picture is 31.6 MB, a 1080p one 7.9 MB. The project shows up to 3–4 videos at once (+ the prefetched next): with D3D11VA
≈ 0.5 GB; with software frame threads 2–3 GB — the software path must use fewer threads. The processor while scrubbing: 7–23 % with
D3D11VA, ≈ 45–50 % in software. The graphics card's load was not sampled separately (another program held ≈ 10 %).

### 6.5 Preview = export

| Compared (5 frames from a random point; the app's own arguments) | Vivo HLG window / 4K | Sony window / 4K |
|---|---|---|
| B vs `ffmpeg.exe` **of the same libraries** — software and D3D11VA | **identical** / **identical** | **identical** / **identical** |
| B (FFmpeg 9.1) vs the portable's `ffmpeg.exe` 9.0.2 | differ by ≤ 15 levels (sw and D3D11VA) / identical (both) | differ by ≤ 12 levels (both) / identical (sw), ≤ 15 levels (D3D11VA) |

B gives the same bytes as `ffmpeg.exe` when both are built from the same FFmpeg: the differences are between FFmpeg 9.1 and 9.0.2
(the scaler, the hardware frame's download), not between the process and the library. **The product's DLLs must come from the same
sources and build as its `ffmpeg.exe`** (the export) — then «Preview = export» holds by construction and is checked by parity tests
(as D077).

### 6.6 What the others do; scrubbing without B

- **DaVinci Resolve, Premiere Pro, CapCut, Shotcut / Kdenlive** all decode inside their process (Shotcut / Kdenlive through MLT on
  FFmpeg's libraries), keep the decoders open and use the GPU decoder; for long-GOP H.264 / HEVC they all still recommend
  intra-frame intermediates (Resolve's optimized media, Premiere's proxies, Shotcut's «Convert to edit-friendly» — every frame a key
  frame), because reconstructing a frame from its key frame is what makes scrubbing slow there too
  ([Shotcut forum](https://forum.shotcut.org/t/performance-issues-when-navigating-around-large-video/50736),
  [Adobe community](https://community.adobe.com/t5/premiere-pro-discussions/issues-getting-ripped-hevc-10-bit-4-2-0-footage-to-scrub-well/m-p/13782417)).
  Premiere's lower playback / paused resolution is the «small picture» idea (6.2: little gain when decoding is the cost).
- **Without a decoder in the app**, each new picture costs a new `ffmpeg.exe` (≥ 0.4 s: process, header, decoder start, GOP), so
  scrubbing cannot exceed ≈ 2–3 pictures a second whatever is shown. The only cheap substitute is pictures made in advance: a strip
  of key frames at ≈ 480p decoded in the background (`-skip_frame nokey`, as D082's moments: ≈ 1 min per hour of 4K) and shown while
  dragging, the exact frame after the stop — instant but coarse (one picture per 0.5–1 s of video, soft), a cache on disk
  (≈ 30–90 MB per hour compressed), nothing for clicks and steps. Proxies were tried and withdrawn (D071 amendment 3: too slow to make).

### 6.7 Licences and the build

- **The app may not link the GPL build** (x264 / x265 inside). B needs a second, **LGPL decode-only** build: `--disable-gpl`
  (the default), `--enable-shared --disable-static --disable-programs`, the decoders, demuxers, parsers and filters the Preview uses
  (no encoders), `libzimg` (WTFPL), `libdav1d` (BSD-2), D3D11VA / DXVA2 (Windows' own API; CUDA would add nv-codec-headers, MIT,
  only if chosen). Built **in the same workflow** (`tools/ffmpeg-minimal`, «Minimal FFmpeg») from the same FFmpeg tarball as
  `ffmpeg.exe`, twice, compared byte for byte, like today's. Size: the 31 MB `ffmpeg.exe` carries x264, x265 and SVT-AV1; the
  decode-only DLLs are estimated at **≈ 12–18 MB** (+ ≈ 6–8 MB in the zip) over today's 181.5 MB — to be confirmed by the first CI
  build (BtbN's full LGPL set, 160 MB, has dozens of libraries we do not need and says nothing about it).
- **The LGPL's conditions** for dynamically linked DLLs: the notices and the LGPL text shipped (as the GPL texts now), the exact
  sources offered (the same sources tar as the GPL build), the DLLs replaceable by the user (separate files — met), no GPL code in
  them (checked by `build.sh` as today's external-library check).
- **The binding:** (1) **our own small C shim** (the prototype, ≈ 250 lines; built with mingw in the same container) + a few
  P/Invoke calls without FFmpeg's structures in C# — recommended: no package, no structure layouts to follow between FFmpeg
  versions; (2) **FFmpeg.AutoGen** — MIT since its 8.x packages (it was LGPL-3.0), its versions follow FFmpeg's (9.0.1 for 9.0.x);
  a dependency of ≈ 1 MB of generated code that must match the build's ABI.

### 6.8 Options

| | What | Gain (measured, D3D11VA) | Days | Risks / costs |
|---|---|---|---|---|
| **Б-full** | the Preview's decoders inside the app (paused and playing), the GPU decoder, the graph kept, the next clip opened ahead as now; `ffmpeg.exe` stays the fallback (an error → today's path) and the export | a click paused **0.62 → ≈ 0.1–0.16 s**, while playing **0.5–1 → ≈ 0.06–0.13 s**; scrubbing **2–3 → 8–20 exact pictures/s**, the picture right **30–250 ms** after the stop; a step back ≈ 50 ms | 11–15 | native code in the process (a crash in a decoder takes the app down; today only ffmpeg.exe dies); memory (≈ 100 MB per GPU decoder, a cap on open decoders, the software fallback with fewer threads); a second FFmpeg build; + ≈ 12–18 MB |
| **Б-paused** | the same decoder only for paused clicks, scrubbing and steps; playing stays on `ffmpeg.exe` | the same for paused clicks and scrubbing; **a click while playing unchanged** (0.5–1 s) | 7–9 | the same, less code; two decode paths side by side; Play hands over to `ffmpeg.exe` (A's stand-ins) |
| + **the GOP cache** (with either) | keeps the decoded GOP around the playhead | steps back and a second pass instant | +1–2 | 0.3–1 GB of memory (a bound in the settings) |
| **Strip of key frames** (no B) | background key frames at ≈ 480p shown while dragging | scrubbing «instant» but coarse (one picture per 0.5–1 s, soft); clicks and steps unchanged | 3–4 | a cache on disk, a background job per file |

**The honest answer.** The click and the scrubbing are one cost — starting a decoder from nothing for every picture — and only a
decoder that stays open (B) removes it; without B scrubbing stays at 2–3 pictures a second whatever is shown, and a key-frame strip
is a coarse stand-in. B with the GPU decoder measured 4–8 times faster clicks and 3–8 times smoother scrubbing with exact frames,
the same bytes as `ffmpeg.exe` of the same build, ≈ 100 MB of the process's memory per decoder. Its price is native code in the process and a second
FFmpeg build. If the clicks *while playing* matter (the owner's first remark), it must be Б-full; Б-paused leaves them as they are.

## 7. B in the app (D085 §3–§4) — measured on the app's own path

The same PC and copy of «25.11.26»; `tools/preview-bench` with `--decoder` (the app's `PlaybackService` over `InProcessVideoDecoder`,
paused pictures on the GPU as the app sets it, the pool of 6 idle decoders) against `ffmpeg.exe`; the release's libraries — FFmpeg
9.0.2 built by «Minimal FFmpeg» (`aivedecode` API 1 for the click and memory rows; API 2's forward continuation measured with the
lab's 9.1 build). Raw runs: `C:\BoulderPreviewLab\run-app-*.txt`.

| The whole timeline | Today (`ffmpeg.exe`) | B in the app |
|---|---|---|
| A paused click (paused bounds: a followed clip at 4K) | median **566 ms** (412–962) | median **163–236 ms** (33–382) — ≈ 35–45 ms into a file whose decoder is open, ≈ 0.2–0.4 s where it must open first |
| A paused click at the window's bounds | 478 ms (415–733) | **113–189 ms** (27–326) |
| Play / Pause / an edit / a cut while playing | 0 (A, Phase 64) | 0 |
| Scrubbing forward at 1 s/s | ≈ 60 pictures/s (the open decoder reads on); 2.3 when it seeks | **≈ 60** (API 2: a seek within the GOP decodes on, no going back to the key frame) |
| Scrubbing at 4 s/s (each step past a key frame) | 1.7–3.3 pictures/s, the exact frame 0.42–0.81 s after the stop | **4–7 pictures/s, 0.05–0.25 s** |
| The process's memory | 0.7 GB | **≈ 4.9–5.6 GB** with 6 idle decoders (≈ 0.2–0.35 GB each for 4K HEVC: the GPU's surfaces and the graph's buffers) + the 1 GB frame cache |

- **Preview = export, on the release build** (`parity-app`): the Vivo HLG and the Sony H.264, at the window's size and at 4K, decoded
  inside the app in software, on the GPU and as the export — 39 / 39 frames byte-identical to `ffmpeg.exe` (software) of the same
  build, every case.
- No leak: the open native decoders are the pool's (6) plus the readers'; the memory grows with the clicks only until the pool and
  the cache are full (`leak`: one file — only the cache grows; ten files — flat at the pool's size).
- Scrubbing through the pipeline stays below the prototype's single decoder (14–20 / s at 4 s/s): each step re-anchors every visible
  layer (two at most places of this project, one a followed clip decoded at 4K while paused).