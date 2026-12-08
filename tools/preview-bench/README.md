# Preview benchmark (D084 §2)

Times what the user waits for in the Preview: a console program outside the solution (like `tools/export-bench`), built and
run by hand on the target machine — never in CI. It drives the app's own `PlaybackService` and `FfmpegVideoDecoder` on a
**copy** of a real project (the videos are only read).

```powershell
dotnet build tools/preview-bench -c Release
$bench = "tools/preview-bench/bin/Release/net8.0/PreviewBench.exe"
& $bench C:\path\to\project-copy --ffmpeg C:\path\to\portable\ffmpeg\bin\ffmpeg.exe --area 2032x658@1.25 --seeks 12
& $bench C:\path\to\project-copy --only seek,play
```

Sections (`--only`):

- `open` — reading and deserializing `project.json`, building the playback snapshot.
- `decoder` — one ffmpeg process opened at a random point to its first frame (process start, seek, the HDR graph), then the
  next frames; per source kind (HLG / SDR), at 4K and at the Preview's window size, with and without `-hwaccel auto`.
- `seek` — a paused click on the timeline: `SeekAsync` until every layer is current; with the paused bounds (D081 §5: a
  followed clip at its source size) and with the window bounds.
- `play` — Play at a paused position followed by the Preview's rebuild for playing (D081 §5), against Play with the same
  bounds (nothing rebuilt); the pause's rebuild to the sharp frame.
- `cuts` — playing in real time 2 s before to 2 s after each cut of the main track: the longest stretch of stale pictures.
- `edit` — the snapshot rebuilt after an edit elsewhere (the last clip one frame shorter): until the picture is current again.
- `load` — seeks while two background ffmpeg decodes run (as the analyses do).

- `fast` (only when named; D089) — clips of `--files a;b` at `--speeds 4,8,16,32` on a `--fps 60` timeline: pictures a second, the
  longest still, how far the picture is from its moment.

Phase 65 (D085 §1) — only when named in `--only`:

- `scrub-app` — dragging the playhead on today's path: a 3-s drag at 1 and 4 timeline s/s, each new position a `SeekAsync`
  (pictures a second, the lag, the exact frame after the stop).
- `inproc-seek`, `inproc-play`, `inproc-scrub`, `inproc-step`, `inproc-parity`, `inproc-memory` — variant B's prototype, a decoder
  inside the process (`native/aivedec.c`, `Inproc.cs`; NOT product code): clicks with the decoder open, a click while playing,
  scrubbing (exact frames / key frames / a small picture while dragging), frame steps with and without the GOP cache, the bytes
  against `ffmpeg.exe` with the app's own arguments, memory. Needs `--libav <bin of an FFmpeg shared build>` with `aivedec.dll`
  built into it by `native/build-native.ps1` (MSVC); `--modes 0,2` picks software frame threads (0), slice threads (1), D3D11VA (2),
  CUDA (3).

```powershell
pwsh tools/preview-bench/native/build-native.ps1 -FfmpegShared C:\BoulderPreviewLab\ffmpeg-lgpl\ffmpeg-n9.1-latest-win64-lgpl-shared-9.1
& $bench C:\path\to\project-copy --libav C:\BoulderPreviewLab\ffmpeg-lgpl\ffmpeg-n9.1-latest-win64-lgpl-shared-9.1\bin --only inproc-seek,inproc-scrub --modes 0,2
```

`--area WxH@scaling` is the Preview's composition area in DIPs and the monitor's scaling (default: the owner's 2032 × 658 at
125 %). The Follow camera's crop zoom needs the app's camera-motion tracks, which the bench does not load: paused, a followed
clip is decoded at its source size, as measured in the app in D081 §5.
