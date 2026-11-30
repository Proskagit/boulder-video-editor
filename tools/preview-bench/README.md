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

`--area WxH@scaling` is the Preview's composition area in DIPs and the monitor's scaling (default: the owner's 2032 × 658 at
125 %). The Follow camera's crop zoom needs the app's camera-motion tracks, which the bench does not load: paused, a followed
clip is decoded at its source size, as measured in the app in D081 §5.
