using System.Diagnostics;
using System.Globalization;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Composition;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Playback;
using AiVideoEditor.Infrastructure;
using AiVideoEditor.Infrastructure.Configuration;
using AiVideoEditor.Media.Caching;
using AiVideoEditor.Project.Persistence;
using AiVideoEditor.Timeline.Playback;
using AiVideoEditor.Video;
using AiVideoEditor.PreviewBench;
using Microsoft.Extensions.Logging.Abstractions;

// The Preview's waits (D084 §2). Usage:
//   PreviewBench <project folder (a COPY)> [--ffmpeg PATH] [--area 2032x658@1.25] [--seeks 12] [--only open,decoder,seek,play,cuts,edit,load]
// Every time is wall-clock milliseconds on this machine, through the app's own PlaybackService and FfmpegVideoDecoder.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var folder = args[0];
string? Opt(string name) { var i = Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
var only = Opt("--only")?.Split(',').ToHashSet();
bool Run(string s) => only is null || only.Contains(s);
var seeks = int.Parse(Opt("--seeks") ?? "12");
var areaText = Opt("--area") ?? "2032x658@1.25";
var aw = double.Parse(areaText.Split('x')[0]);
var ah = double.Parse(areaText.Split('x')[1].Split('@')[0]);
var scaling = double.Parse(areaText.Split('@')[1]);
var rng = new Random(64);

var locator = new FfmpegLocator(Microsoft.Extensions.Options.Options.Create(new FfmpegOptions { FfmpegPath = Opt("--ffmpeg") }),
    NullLogger<FfmpegLocator>.Instance);
var ffmpeg = await locator.GetFfmpegPathAsync() ?? throw new InvalidOperationException("ffmpeg not found");
Console.WriteLine($"ffmpeg: {ffmpeg}");
var luts = new HdrLutStore(Path.Combine(Path.GetTempPath(), "aive-preview-bench-luts"), NullLogger<HdrLutStore>.Instance);
var opens = new List<double>();
var inner = new FfmpegVideoDecoder(locator, NullLogger<FfmpegVideoDecoder>.Instance, luts: luts);
// D085 §3: --decoder <folder of aivedecode.dll> measures the app's decoder inside the process (paused pictures on the GPU, as the app sets it).
var inProcessFolder = Opt("--decoder");
using var inProcess = inProcessFolder is null ? null : new AiVideoEditor.Video.InProcess.InProcessVideoDecoder(inner, locator,
    Opt("--verbose") is not null ? new ConsoleLogger<AiVideoEditor.Video.InProcess.InProcessVideoDecoder>() : NullLogger<AiVideoEditor.Video.InProcess.InProcessVideoDecoder>.Instance, new AiVideoEditor.Video.InProcess.InProcessDecoderSettings { Folder = inProcessFolder, MaxIdleDecoders = int.Parse(Opt("--pool") ?? new AiVideoEditor.Video.InProcess.InProcessDecoderSettings().MaxIdleDecoders.ToString()) }, luts);
if (inProcess is not null) Console.WriteLine($"decoder inside the process: {(await inProcess.EnsureLoadedAsync() ? "loaded" : "NOT loaded")}");
var decoder = new TimedDecoder(inProcess is null ? inner : inProcess, opens);

// --- open: the project file and the snapshot (what the app does before the first decode) -----------------------------------
var sw = Stopwatch.StartNew();
var json = await File.ReadAllTextAsync(Path.Combine(folder, "project.json"));
var project = ProjectSerializer.Deserialize(json, folder, File.Exists);
var tLoad = sw.Elapsed.TotalMilliseconds;
sw.Restart();
var baseSnapshot = PlaybackSnapshotBuilder.Build(project, 1);
var tSnap = sw.Elapsed.TotalMilliseconds;
var view = PreviewDecodeSizes.ViewScale(aw, ah, scaling, baseSnapshot.Canvas) ?? 1;
var followed = project.Timeline.VideoTracks.SelectMany(t => t.Clips).OfType<VideoClip>().Where(c => c.Follow is not null)
    .Select(c => c.MediaAssetId).ToHashSet();
Console.WriteLine($"project: {project.MediaAssets.Count} media, {project.Timeline.VideoTracks.Sum(t => t.Clips.Count)} video-track clips, " +
                  $"duration {baseSnapshot.Duration.ToTimeSpan():mm\\:ss}, canvas {baseSnapshot.Canvas.Width}x{baseSnapshot.Canvas.Height}, " +
                  $"{baseSnapshot.FrameRate} fps, view {view:0.###} device px per canvas px, followed assets {followed.Count}");
if (Run("open")) Console.WriteLine($"open: read+deserialize {tLoad:0} ms, snapshot {tSnap:0} ms");

long version = 1;
// The Preview's bounds (PreviewViewModel.WithPreviewDecoding at «Оригинал», D081 §3 / §5). The Follow camera's crop zoom needs the
// app's camera-motion tracks: paused, a followed clip is decoded at its source size (as measured in D081 §5).
PlaybackSnapshot Snapshot(bool playing)
{
    var s = PlaybackSnapshotBuilder.Build(project, ++version);
    var screen = PreviewDecodeSizes.For(s, view, playing);
    var assets = project.MediaAssets.ToDictionary(a => a.Id);
    return s.WithAssets(a =>
    {
        if (a.Kind != MediaKind.Video || !assets.TryGetValue(a.Id, out var media) || media.Metadata is not { } m) return a;
        var source = new FrameSize(m.DisplayWidth ?? m.Width ?? 0, m.DisplayHeight ?? m.Height ?? 0);
        var bound = source;
        if (screen.TryGetValue(a.Id, out var needed))
            bound = new FrameSize(Math.Min(source.Width, needed.Width), Math.Min(source.Height, needed.Height));
        if (!playing && followed.Contains(a.Id)) bound = source;
        return a with { DecodeBound = bound };
    });
}
var paused = Snapshot(false);
var playingSnap = Snapshot(true);
foreach (var a in paused.Assets.Values.Where(a => a.Kind == MediaKind.Video))
    Console.WriteLine($"  {Path.GetFileName(a.FilePath),-28} {(a.Hdr is null ? "SDR" : "HLG")} paused {a.DecodeBound?.Width}x{a.DecodeBound?.Height}" +
                      $" playing {playingSnap.Assets[a.Id].DecodeBound?.Width}x{playingSnap.Assets[a.Id].DecodeBound?.Height}" +
                      (followed.Contains(a.Id) ? " (followed)" : ""));

var mainClips = project.Timeline.VideoTracks[0].Clips.OrderBy(c => c.TimelineStart).ToList();
var cuts = mainClips.Skip(1).Select(c => c.TimelineStart).ToList();
var duration = baseSnapshot.Duration;
// On the project's frame grid, as the timeline's playhead always is (a click snaps to a frame).
// D085 §6: --range FROM-TO (seconds) keeps the random points inside one stretch of the timeline (one clip).
var rangeFrom = Opt("--range") is { } rg ? double.Parse(rg.Split('-')[0]) : 0.0;
var rangeTo = Opt("--range") is { } rg2 ? double.Parse(rg2.Split('-')[1]) : duration.ToTimeSpan().TotalSeconds - 1;
MediaTime RandomTime() => MediaTime.FromFrame(MediaTime.FromSeconds(rangeFrom + rng.NextDouble() * (rangeTo - rangeFrom)).ToFrameFloor(project.Settings.FrameRate),
    project.Settings.FrameRate);

// --- decoder: one ffmpeg process opened at a random point to its first frame ------------------------------------------------
if (Run("decoder"))
{
    sw.Restart();
    using (var p = Process.Start(new ProcessStartInfo(ffmpeg, "-hide_banner -version") { RedirectStandardOutput = true, UseShellExecute = false })!)
    {
        await p.StandardOutput.ReadToEndAsync();
        await p.WaitForExitAsync();
    }
    Console.WriteLine($"decoder: ffmpeg -version (process start + exit) {sw.Elapsed.TotalMilliseconds:0} ms");
    var hlg = paused.Assets.Values.FirstOrDefault(a => a.Hdr is not null && a.Kind == MediaKind.Video);
    var sdr = paused.Assets.Values.FirstOrDefault(a => a.Hdr is null && a.Kind == MediaKind.Video);
    foreach (var asset in new[] { hlg, sdr }.OfType<PlaybackAsset>())
    {
        var media = project.MediaAssets.First(m => m.Id == asset.Id);
        var dur = media.Metadata!.Duration;
        var window = playingSnap.Assets[asset.Id].DecodeBound ?? new FrameSize(3840, 2160);
        foreach (var (label, bound) in new[] { ("4K", new FrameSize(3840, 2160)), ("window", window) })
        foreach (var hw in new[] { HardwareDecoding.Auto, HardwareDecoding.Disabled })
        {
            var times = new List<double>();
            var next = new List<double>();
            for (var i = 0; i < Math.Max(4, seeks / 2); i++)
            {
                var at = new MediaTime((long)(rng.NextDouble() * (dur.Ticks - 2 * TimeSpan.TicksPerSecond)));
                var rate = asset.NominalFrameRate ?? FrameRate.Fps30;
                var request = new VideoDecodeRequest
                {
                    FilePath = asset.FilePath, StartTime = asset.StartTime, NominalFrameRate = asset.NominalFrameRate,
                    FirstSamplePoint = SourceFrameSelector.SamplePoint(MediaTime.Zero, at, ClipSpeed.Normal, 0, rate, asset.NominalFrameRate),
                    MaxWidth = bound.Width, MaxHeight = bound.Height, Hardware = hw, Hdr = asset.Hdr,
                    Transport = (long)bound.Width * bound.Height > 1920L * 1080 ? DecodeTransport.HighThroughput : DecodeTransport.Standard
                };
                sw.Restart();
                await using var stream = await inner.OpenAsync(request);
                times.Add(sw.Elapsed.TotalMilliseconds);
                sw.Restart();
                for (var k = 0; k < 10; k++) await stream.ReadFrameAsync();
                next.Add(sw.Elapsed.TotalMilliseconds / 10);
            }
            Console.WriteLine($"  {(asset.Hdr is null ? "Sony H.264" : "Vivo HEVC HLG"),-14} {label,-6} ({bound.Width}x{bound.Height}) hw={hw,-8}: " +
                              $"open→1st frame {Stats(times)}; then {Median(next):0.0} ms/frame");
        }
    }
}

IReferenceClock clock = new StopwatchReferenceClock();
var playbackSettings = new PlaybackSettings { Hardware = Opt("--playing-hw") == "faster" ? HardwareDecoding.WhereFaster : Opt("--hw") == "off" || Opt("--playing-hw") == "off" ? HardwareDecoding.Disabled : HardwareDecoding.Auto,
    HandoverLead = inProcess is not null ? TimeSpan.FromMilliseconds(int.Parse(Opt("--lead") ?? "400")) : TimeSpan.FromSeconds(1.5),
    PausedHardware = inProcess is not null && Opt("--hw") != "off" ? HardwareDecoding.Auto : HardwareDecoding.Disabled,
    KeepDecodersOnPlay = inProcess is not null && Opt("--keep") != "off", PausedAudioDelay = TimeSpan.FromMilliseconds(300) };
PlaybackService NewService() => new(decoder, clock, NullLogger<PlaybackService>.Instance, playbackSettings);

// --- fast (D089): one sped-up clip of each --files a;b at each of --speeds, played in real time ---------------------------------
if (only is not null && only.Contains("fast"))
{
    await FastBench.RunAsync((Opt("--files") ?? throw new ArgumentException("--files a;b")).Split(';'),
        (Opt("--speeds") ?? "4,8,16,32").Split(',').Select(int.Parse).ToList(), new FrameRate(int.Parse(Opt("--fps") ?? "60"), 1),
        new FfprobeMediaAnalysisService(new FfprobeLocator(Microsoft.Extensions.Options.Options.Create(new FfmpegOptions { FfprobePath = Path.Combine(Path.GetDirectoryName(ffmpeg)!, "ffprobe.exe") }),
            NullLogger<FfprobeLocator>.Instance), NullLogger<FfprobeMediaAnalysisService>.Instance), NewService, aw, ah, scaling, decoder);
    return 0;
}

// --- seek: a click on the timeline while paused --------------------------------------------------------------------------------
if (Run("seek"))
{
    foreach (var (label, playing) in new[] { ("paused bounds", false), ("window bounds", true) })
    {
        await using var s = NewService();
        var cold = Stopwatch.StartNew();
        s.UpdateSnapshot(Snapshot(playing));
        await s.SeekAsync(Opt("--first") is { } firstAt ? MediaTime.FromSeconds(double.Parse(firstAt)) : MediaTime.Zero);
        Console.WriteLine($"seek ({label}): the first picture after the start {await UntilSettled(s) + cold.Elapsed.TotalMilliseconds * 0:0} ms (cold {cold.Elapsed.TotalMilliseconds:0} ms)");
        var times = new List<double>();
        var counts = new List<double>();
        for (var i = 0; i < seeks; i++)
        {
            var at = RandomTime();
            lock (opens) opens.Clear();
            var w = Stopwatch.StartNew();
            await s.SeekAsync(at);
            await UntilSettled(s);
            times.Add(w.Elapsed.TotalMilliseconds);
            lock (opens) counts.Add(opens.Count);
        }
        Console.WriteLine($"seek ({label}): {Stats(times)}; decoders opened per seek: median {Median(counts):0}");
    }
}

// --- play / pause: Play at a paused position; the Preview then rebuilds for playing (D081 §5) and back on pause ----------------
if (Run("play"))
{
    var playWait = new List<double>();
    var playKept = new List<double>();
    var pauseWait = new List<double>();
    for (var i = 0; i < Math.Max(4, seeks / 2); i++)
    {
        var at = RandomTime();
        await using (var s = NewService())
        {
            s.UpdateSnapshot(Snapshot(false));
            await s.SeekAsync(at);
            await UntilSettled(s);
            s.Play();
            s.UpdateSnapshot(Snapshot(true));            // PreviewViewModel: the transport changed → the playing bounds
            playWait.Add(await UntilSettled(s));
            var played = Stopwatch.StartNew();
            while (played.Elapsed.TotalMilliseconds < 1500) { s.Update(); await Task.Delay(16); }   // the Preview's ticks
            s.Pause();
            lock (opens) opens.Clear();
            var pw = Stopwatch.StartNew();
            s.UpdateSnapshot(Snapshot(false));           // the pause sharpens: the paused bounds
            var first = s.Update();
            pauseWait.Add(await UntilSettled(s));
            var pipe = typeof(PlaybackService).GetProperty("VideoPipelineInstance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(s)!;
            var standIns = (System.Collections.ICollection)pipe.GetType().GetProperty("StandInClipIds", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(pipe)!;
            await Task.Delay(1200);
            lock (opens) Console.WriteLine($"  pause {i}: settled {pauseWait[^1]:0} ms; first tick layers {string.Join(",", first.Layers.Select(l => $"{l.State}/{(l.IsCurrent ? "cur" : "late")}"))} buffering {first.IsBuffering}; stand-ins {standIns.Count}; opened {opens.Count} ({string.Join(", ", opens.Select(x => $"{x:0}"))} ms)");
        }
        await using (var s = NewService())
        {
            s.UpdateSnapshot(Snapshot(true));            // the same bounds both ways: nothing rebuilt on Play
            await s.SeekAsync(at);
            await UntilSettled(s);
            s.Play();
            playKept.Add(await UntilSettled(s));
            s.Pause();
        }
    }
    Console.WriteLine($"play (with the D081 §5 rebuild): {Stats(playWait)}");
    Console.WriteLine($"play (no rebuild, decoders kept): {Stats(playKept)}");
    Console.WriteLine($"pause → sharp frame (rebuild): {Stats(pauseWait)}");
}

// --- trace: what the first 3 s of playing look like (each tick: buffering / stale layers / the shown timeline frame) ---------
if (Run("trace"))
{
    for (var rep = 0; rep < 3; rep++)
    foreach (var rebuild in new[] { true, false })
    {
        var at = RandomTime();
        await using var s = NewService();
        s.UpdateSnapshot(Snapshot(!rebuild ? true : false));
        await s.SeekAsync(at);
        await UntilSettled(s);
        lock (opens) opens.Clear();
        var w = Stopwatch.StartNew();
        s.Play();
        if (rebuild) s.UpdateSnapshot(Snapshot(true));
        var staleBy = new Dictionary<string, int>();
        // D085 §9: what the eye sees — the different pictures of the first video layer and the longest one stands still.
        object? picture = null; var pictures = 0; double changed = 0, still = 0;
        double? firstMove = null, firstCurrent = null;
        long startFrame = -1; int stale1 = 0, n1 = 0, stale2 = 0, n2 = 0, buffering = 0;
        while (w.Elapsed.TotalSeconds < 3)
        {
            var f = s.Update();
            var ms = w.Elapsed.TotalMilliseconds;
            var isStale = f.IsBuffering || f.Layers.Any(l => !l.IsCurrent || l.State == LayerPictureState.Pending);
            if (f.IsBuffering) buffering++;
            if (f.Layers.FirstOrDefault(l => l.Layer is PictureLayer).Frame is { } shownFrame && !ReferenceEquals(shownFrame, picture)) { picture = shownFrame; pictures++; still = Math.Max(still, ms - changed); changed = ms; }
            foreach (var l in f.Layers.Where(l => !l.IsCurrent || l.State == LayerPictureState.Pending))
            {
                var key = l.Layer is PictureLayer pl ? Path.GetFileName(project.MediaAssets.First(m => m.Id == pl.Span.AssetId).FilePath) + "/" + l.State : l.State.ToString();
                staleBy[key] = staleBy.GetValueOrDefault(key) + 1;
            }
            if (startFrame < 0) startFrame = f.TimelineFrame;
            if (firstMove is null && f.TimelineFrame != startFrame) firstMove = ms;
            if (firstCurrent is null && !isStale && f.TimelineFrame != startFrame) firstCurrent = ms;
            if (ms < 1000) { n1++; if (isStale) stale1++; } else { n2++; if (isStale) stale2++; }
            await Task.Delay(Opt("--tick") is { } tick ? int.Parse(tick) : 16);
        }
        s.Pause();
        Console.WriteLine($"trace play ({(rebuild ? "with" : "without")} rebuild): playhead moves after {firstMove:0} ms, first current new frame {firstCurrent:0} ms; " +
                          $"stale ticks 0–1 s {100.0 * stale1 / Math.Max(1, n1):0} %, 1–3 s {100.0 * stale2 / Math.Max(1, n2):0} %, buffering ticks {buffering}, {pictures / 3.0:0} pictures/s, longest still {Math.Max(still, 3000 - changed):0} ms; " +
                          $"at {at.ToTimeSpan().TotalSeconds:0.0}s, decoders opened {opens.Count} ({string.Join(", ", opens.Select(x => $"{x:0}"))} ms); stale layers: {string.Join("; ", staleBy.Select(kv => $"{kv.Key} {kv.Value}"))}");
    }
}

// --- cuts: playing across the main track's cuts in real time — the stale pictures around each cut ----------------------------
if (Run("cuts"))
{
    var stalls = new List<double>();
    var stale = new List<double>();
    foreach (var cut in cuts.Where(c => c.Ticks > 3 * TimeSpan.TicksPerSecond && c.Ticks < duration.Ticks - 3 * TimeSpan.TicksPerSecond).Take(seeks))
    {
        await using var s = NewService();
        s.UpdateSnapshot(Snapshot(true));
        await s.SeekAsync(cut - MediaTime.FromSeconds(2));
        await UntilSettled(s);
        s.Play();
        var w = Stopwatch.StartNew();
        int ticks = 0, late = 0;
        double? lateFrom = null;
        double longest = 0;
        while (w.Elapsed.TotalSeconds < 4)
        {
            var f = s.Update();
            ticks++;
            var isLate = f.IsBuffering || f.Layers.Any(l => !l.IsCurrent || l.State == LayerPictureState.Pending);
            if (isLate) { late++; lateFrom ??= w.Elapsed.TotalMilliseconds; }
            else if (lateFrom is { } from) { longest = Math.Max(longest, w.Elapsed.TotalMilliseconds - from); lateFrom = null; }
            await Task.Delay(16);
        }
        if (lateFrom is { } open) longest = Math.Max(longest, w.Elapsed.TotalMilliseconds - open);
        s.Pause();
        stalls.Add(longest);
        stale.Add(100.0 * late / ticks);
    }
    Console.WriteLine($"cuts (±2 s, playing bounds): longest stale stretch {Stats(stalls)}; stale ticks median {Median(stale):0} %");
}

// --- edit: a snapshot rebuild after an edit (not presentation only) restarts every decoder ------------------------------------
if (Run("edit"))
{
    var times = new List<double>();
    await using var s = NewService();
    s.UpdateSnapshot(Snapshot(false));
    var last = (MediaBackedClip)mainClips[^1];
    var frame = MediaTime.FromFrame(1, project.Settings.FrameRate);
    for (var i = 0; i < Math.Max(4, seeks / 2); i++)
    {
        await s.SeekAsync(RandomTime());
        await UntilSettled(s);
        // An edit far from the playhead: the last main clip slipped by one frame (a slip the user makes elsewhere).
        last.SourceIn += frame;     // the last clip's content one frame later: its decoding changes, its timing doesn't
        last.SourceOut += frame;
        lock (opens) opens.Clear();
        var w = Stopwatch.StartNew();
        s.UpdateSnapshot(Snapshot(false));
        await UntilSettled(s);
        times.Add(w.Elapsed.TotalMilliseconds);
        await Task.Delay(1500);                                   // the restarted decoders open in the background
        lock (opens) Console.WriteLine($"  edit {i}: {times[^1]:0} ms, decoders reopened within 1.5 s {opens.Count} ({string.Join(", ", opens.Select(x => $"{x:0}"))} ms), readers {s.VideoReaderCountPublic()}");
        last.SourceIn -= frame;
        last.SourceOut -= frame;
        s.UpdateSnapshot(Snapshot(false));                        // back to the original (the next edit differs again)
    }
    Console.WriteLine($"edit elsewhere → picture again: {Stats(times)}");
}

// --- load: seeks while two background decodes run (as the moments' / people's analyses do) -----------------------------------
if (Run("load"))
{
    var files = project.MediaAssets.Where(a => a.Kind == MediaKind.Video).Select(a => a.FilePath).Take(2).ToList();
    using var cts = new CancellationTokenSource();
    var background = files.Select(f => Task.Run(async () =>
    {
        while (!cts.IsCancellationRequested)
        {
            using var p = Process.Start(new ProcessStartInfo(ffmpeg,
                $"-hide_banner -nostdin -loglevel error -hwaccel auto -i \"{f}\" -vf scale=640:-2,format=bgra -f rawvideo -y NUL")
                { UseShellExecute = false })!;
            if (Opt("--bg-priority") == "below") try { p.PriorityClass = ProcessPriorityClass.BelowNormal; } catch (InvalidOperationException) { }
            using var reg = cts.Token.Register(() => { try { p.Kill(); } catch (InvalidOperationException) { } });
            await p.WaitForExitAsync();
        }
    })).ToList();
    await Task.Delay(1000);
    await using (var s = NewService())
    {
        s.UpdateSnapshot(Snapshot(false));
        var times = new List<double>();
        for (var i = 0; i < seeks; i++)
        {
            var w = Stopwatch.StartNew();
            await s.SeekAsync(RandomTime());
            await UntilSettled(s);
            times.Add(w.Elapsed.TotalMilliseconds);
        }
        Console.WriteLine($"seek (paused bounds) under 2 background decodes: {Stats(times)}");
    }
    cts.Cancel();
    await Task.WhenAll(background.Select(t => t.ContinueWith(_ => { })));
}
// --- yield: the same load as the app's analyses now run it (D084 §2 A′): Background decodings through YieldingVideoDecoder ------
if (Run("yield"))
{
    var activity = new PreviewActivity();
    var yielding = new YieldingVideoDecoder(inner, activity);
    var assets = paused.Assets.Values.Where(a => a.Kind == MediaKind.Video).Take(2).ToList();
    using var cts = new CancellationTokenSource();
    var background = assets.Select(a => Task.Run(async () =>
    {
        while (!cts.IsCancellationRequested)
        {
            try
            {
                await using var stream = await yielding.OpenAsync(new VideoDecodeRequest
                {
                    FilePath = a.FilePath, StartTime = a.StartTime, NominalFrameRate = a.NominalFrameRate, Hdr = a.Hdr,
                    FirstSamplePoint = new SourceSamplePoint(0, 1), MaxWidth = 640, MaxHeight = 360, Background = true
                }, cts.Token);
                while (await stream.ReadFrameAsync(cts.Token) is not null) { }
            }
            catch (OperationCanceledException) { return; }
        }
    })).ToList();
    await Task.Delay(1500);
    await using (var s = new PlaybackService(decoder, clock, NullLogger<PlaybackService>.Instance, playbackSettings, activity: activity))
    {
        s.UpdateSnapshot(Snapshot(false));
        var times = new List<double>();
        for (var i = 0; i < seeks; i++)
        {
            await Task.Delay(1200);                              // idle between clicks: the analyses run again
            var w = Stopwatch.StartNew();
            await s.SeekAsync(RandomTime());
            await UntilSettled(s);
            times.Add(w.Elapsed.TotalMilliseconds);
        }
        Console.WriteLine($"seek (paused bounds) under 2 yielding background decodes: {Stats(times)}");
    }
    cts.Cancel();
    await Task.WhenAll(background.Select(t => t.ContinueWith(_ => { })));
}

// --- Phase 65 / D085 §1: scrubbing on today's path — the playhead dragged, each new position a seek (one ffmpeg per video) --------
if (only is not null && only.Contains("scrub-app"))
{
    foreach (var speed in new[] { 1.0, 1.0, 1.0, 4.0, 4.0, 4.0 })
    {
        await using var s = NewService();
        s.UpdateSnapshot(Snapshot(false));
        const double dragSpan = 3;
        var start = MediaTime.FromFrame(new MediaTime((long)(rng.NextDouble() * (duration.Ticks - (dragSpan * speed + 2) * TimeSpan.TicksPerSecond))).ToFrameFloor(project.Settings.FrameRate), project.Settings.FrameRate);
        await s.SeekAsync(start);
        await UntilSettled(s);
        var dragClock = Stopwatch.StartNew();
        const double drag = 3;
        MediaTime Pointer() => MediaTime.FromFrame(
            (start + MediaTime.FromSeconds(Math.Min(dragClock.Elapsed.TotalSeconds, drag) * speed)).ToFrameFloor(project.Settings.FrameRate), project.Settings.FrameRate);
        var shown = 0;
        var lags = new List<double>();
        var previous = start;
        var created0 = inProcess?.DecoderCounts.Created ?? 0;
        while (dragClock.Elapsed.TotalSeconds < drag)
        {
            var target = Pointer();
            if (target == previous) { await Task.Delay(1); continue; }
            previous = target;
            await s.SeekAsync(target);
            await UntilSettled(s);
            shown++;
            lags.Add((Pointer() - target).ToTimeSpan().TotalMilliseconds / speed);
        }
        var stop = Stopwatch.StartNew();
        await s.SeekAsync(Pointer());
        await UntilSettled(s);
        Console.WriteLine($"scrub-app (paused bounds, the whole timeline) {speed} s/s: {shown / drag:0.0} pictures/s, behind the pointer {Median(lags):0} ms, " +
                          $"exact frame after the stop {stop.Elapsed.TotalMilliseconds:0} ms; native decoders opened {(inProcess?.DecoderCounts.Created ?? 0) - created0}");
    }
}

// --- Phase 65 / D085 §1: variant B's prototype — a decoder inside the process (--libav <FFmpeg shared bin with aivedec.dll>) -------
if (Opt("--libav") is { } libav && only is not null && only.Any(o => o.StartsWith("inproc")))
{
    InprocDecoder.Load(libav);
    var sources = new List<(BenchSource Source, VideoDecodeRequest Request, string? Lut)>();
    foreach (var asset in new[]
             {
                 paused.Assets.Values.FirstOrDefault(a => a.Hdr is not null && a.Kind == MediaKind.Video),
                 paused.Assets.Values.FirstOrDefault(a => a.Hdr is null && a.Kind == MediaKind.Video)
             }.OfType<PlaybackAsset>())
    {
        var media = project.MediaAssets.First(m => m.Id == asset.Id);
        var window = playingSnap.Assets[asset.Id].DecodeBound ?? new FrameSize(3840, 2160);
        var lut = asset.Hdr is { } hdr ? await luts.GetLutPathAsync(hdr) : null;
        foreach (var (label, bound) in new[] { ("window", window), ("4K", new FrameSize(3840, 2160)), ("small", new FrameSize(640, 360)) })
        {
            var request = new VideoDecodeRequest
            {
                FilePath = asset.FilePath, StartTime = asset.StartTime, NominalFrameRate = asset.NominalFrameRate,
                FirstSamplePoint = new SourceSamplePoint(0, 1), MaxWidth = bound.Width, MaxHeight = bound.Height, Hdr = asset.Hdr
            };
            var name = $"{(asset.Hdr is null ? "Sony H.264" : "Vivo HEVC HLG")} {label}";
            sources.Add((new BenchSource(name, asset, bound, InprocBench.AppFilters(request, lut), media.Metadata!.Duration.ToTimeSpan().TotalSeconds), request, lut));
            Console.WriteLine($"  {name}: {bound.Width}x{bound.Height}, -vf {sources[^1].Source.Filters}");
        }
    }
    var big = sources.Where(x => !x.Source.Label.EndsWith("small")).ToList();
    BenchSource SmallOf(BenchSource b) => sources.First(x => x.Source.File == b.File && x.Source.Label.EndsWith("small")).Source;
    var modes = (Opt("--modes")?.Split(',').Select(int.Parse).Select(i => InprocBench.Modes[i]) ?? InprocBench.Modes).ToList();

    if (only.Contains("inproc-seek"))
        foreach (var (src, _, _) in big) foreach (var m in modes) InprocBench.Seeks(src, m, seeks, rng);
    if (only.Contains("inproc-play"))
        foreach (var (src, _, _) in big.Where(b => b.Source.Label.EndsWith("window"))) foreach (var m in modes)
            InprocBench.SeekWhilePlaying(src, m, Math.Max(4, seeks / 2), rng, src.Asset.NominalFrameRate?.ToDouble() ?? 60);
    if (only.Contains("inproc-scrub"))
        foreach (var (src, _, _) in big) foreach (var m in modes) foreach (var strategy in new[] { "exact", "key", "small" })
        foreach (var speed in new[] { 1.0, 4.0 })
            InprocBench.Scrub(src, SmallOf(src), m, strategy, speed, 3, rng.NextDouble() * (src.DurationSeconds - 15));
    if (only.Contains("inproc-step"))
        foreach (var (src, _, _) in big) foreach (var m in modes)
            InprocBench.Steps(src, m, 5 + rng.NextDouble() * (src.DurationSeconds - 10), 4L << 30);
    if (only.Contains("inproc-parity"))
    {
        var exes = new List<(string Label, string Exe)> { ("same libraries' ffmpeg.exe", Path.Combine(libav, "ffmpeg.exe")), ("the app's ffmpeg", ffmpeg) };
        foreach (var (src, request, lut) in big) foreach (var (label, exe) in exes) foreach (var m in modes)
            await InprocBench.Parity(src, request, lut, exe, $"{src.Label} vs {label}", m, 3 + rng.NextDouble() * (src.DurationSeconds - 6), 5);
    }
    if (only.Contains("inproc-memory"))
    {
        var p = Process.GetCurrentProcess();
        foreach (var (src, _, _) in big) foreach (var m in modes)
        {
            GC.Collect();
            p.Refresh();
            var before = p.PrivateMemorySize64;
            using var d = new InprocDecoder(src.File, src.Filters, m.Hw, m.Threads, m.SliceOnly);
            d.Read();
            for (var k = 0; k < 30; k++) d.Read();
            p.Refresh();
            Console.WriteLine($"  memory {src.Label,-22} {m.Name,-17} one open decoder + graph: +{(p.PrivateMemorySize64 - before) / 1048576.0:0} MB private; a picture {d.FrameBytes / 1048576.0:0.0} MB");
        }
    }
}
// --- D085 §5: decoding throughput of one file while playing (frames per second, sustained) ---------------------------------------
if (only is not null && only.Contains("throughput"))
{
    var pattern = Opt("--file") ?? "163018";
    var a = paused.Assets.Values.First(x => x.FilePath.Contains(pattern));
    var bound = Opt("--bound") is { } bopt ? (bopt == "4k" ? new FrameSize(3840, 2160) : new FrameSize(int.Parse(bopt.Split('x')[0]), int.Parse(bopt.Split('x')[1]))) : playingSnap.Assets[a.Id].DecodeBound ?? new FrameSize(1920, 1080);
    var media = project.MediaAssets.First(m => m.Id == a.Id);
    var at = new MediaTime(media.Metadata!.Duration.Ticks / 3);
    foreach (var (label, dec, hw) in new (string, IVideoDecoder?, HardwareDecoding)[] { ("in-process faster", inProcess, HardwareDecoding.WhereFaster), ("in-process gpu", inProcess, HardwareDecoding.Auto), ("in-process sw", inProcess, HardwareDecoding.Disabled), ("ffmpeg.exe -hwaccel", inner, HardwareDecoding.Auto), ("ffmpeg.exe sw", inner, HardwareDecoding.Disabled) })
    {
        if (dec is null) continue;
        await using var st = await dec.OpenAsync(new VideoDecodeRequest
        {
            FilePath = a.FilePath, StartTime = a.StartTime, NominalFrameRate = a.NominalFrameRate, Hdr = a.Hdr, Hardware = hw,
            FirstSamplePoint = SourceFrameSelector.SamplePoint(MediaTime.Zero, at, ClipSpeed.Normal, 0, a.NominalFrameRate ?? FrameRate.Fps30, a.NominalFrameRate),
            MaxWidth = bound.Width, MaxHeight = bound.Height
        });
        var cpu0 = Process.GetCurrentProcess().TotalProcessorTime;
        var w = Stopwatch.StartNew();
        var n = 0;
        while (n < 180 && await st.ReadFrameAsync() is not null) n++;
        var ms = w.Elapsed.TotalMilliseconds;
        var cpu = (Process.GetCurrentProcess().TotalProcessorTime - cpu0).TotalMilliseconds / ms;
        Console.WriteLine($"throughput {Path.GetFileName(a.FilePath)} at {bound.Width}x{bound.Height}, {label,-20}: {n * 1000 / ms:0} fps ({ms / n:0.0} ms/frame), this process's CPU {cpu:0.0} cores");
    }
}
// --- D085 §5: a jump while playing (the owner: 1.5 s before both halves of a split screen move) ---------------------------------
if (only is not null && only.Contains("playseek"))
{
    await using var s = NewService();
    s.UpdateSnapshot(Snapshot(true));
    await s.SeekAsync(RandomTime());
    await UntilSettled(s);
    s.Play();
    var waits = new List<double>();
    for (var i = 0; i < seeks; i++)
    {
        var played = Stopwatch.StartNew();
        while (played.ElapsedMilliseconds < 1500) { s.Update(); await Task.Delay(16); }
        var target = RandomTime();
        var w = Stopwatch.StartNew();
        var created0 = inProcess?.DecoderCounts.Created ?? 0;
        lock (opens) opens.Clear();
        _ = s.SeekAsync(target);
        var firstCurrent = new Dictionary<string, double>();
        double? all = null;
        var buffering = 0;
        while (w.ElapsedMilliseconds < 5000)
        {
            var f = s.Update();
            if (f.IsBuffering) buffering++;
            foreach (var l in f.Layers)
            {
                var key = l.Layer is PictureLayer pl ? Path.GetFileName(project.MediaAssets.First(m => m.Id == pl.Span.AssetId).FilePath) : "other";
                if (l.IsCurrent && l.State != LayerPictureState.Pending && !firstCurrent.ContainsKey(key)) firstCurrent[key] = w.Elapsed.TotalMilliseconds;
            }
            if (all is null && !f.IsBuffering && f.Layers.All(l => l.IsCurrent && l.State != LayerPictureState.Pending)) all = w.Elapsed.TotalMilliseconds;
            if (all is not null && w.ElapsedMilliseconds > all + 300) break;
            await Task.Delay(16);
        }
        waits.Add(all ?? double.NaN);
        Console.WriteLine($"  playseek to {target.ToTimeSpan():mm\\:ss\\.f}: all layers {all:0} ms, buffering ticks {buffering}, decoders opened {(inProcess?.DecoderCounts.Created ?? 0) - created0}, opens [{string.Join(" ", opens.Select(x => x.ToString("0")))}] ms; " +
                          string.Join(", ", firstCurrent.Select(kv => $"{kv.Key} {kv.Value:0}")));
    }
    s.Pause();
    Console.WriteLine($"playseek: {Stats(waits)}");
}
// --- D085 §3: the GPU under the app's concurrency — several streams at once, random clicks, playing on; every in-process warning --
if (only is not null && only.Contains("stress") && inProcessFolder is not null)
{
    using var stressed = new AiVideoEditor.Video.InProcess.InProcessVideoDecoder(inner, locator, new ConsoleLogger<AiVideoEditor.Video.InProcess.InProcessVideoDecoder>(),
        new AiVideoEditor.Video.InProcess.InProcessDecoderSettings { Folder = inProcessFolder }, luts);
    var videos = paused.Assets.Values.Where(a => a.Kind == MediaKind.Video).ToList();
    var workers = Enumerable.Range(0, int.Parse(Opt("--streams") ?? "4")).Select(w => Task.Run(async () =>
    {
        var r = new Random(100 + w);
        for (var i = 0; i < 12; i++)
        {
            var a = videos[r.Next(videos.Count)];
            var media = project.MediaAssets.First(m => m.Id == a.Id);
            var at = new MediaTime((long)(r.NextDouble() * (media.Metadata!.Duration.Ticks - 4 * TimeSpan.TicksPerSecond)));
            var bound = r.Next(2) == 0 ? new FrameSize(1920, 1080) : new FrameSize(3840, 2160);
            await using var s = await stressed.OpenAsync(new VideoDecodeRequest
            {
                FilePath = a.FilePath, StartTime = a.StartTime, NominalFrameRate = a.NominalFrameRate, Hdr = a.Hdr, Hardware = HardwareDecoding.Auto,
                FirstSamplePoint = SourceFrameSelector.SamplePoint(MediaTime.Zero, at, ClipSpeed.Normal, 0, a.NominalFrameRate ?? FrameRate.Fps30, a.NominalFrameRate),
                MaxWidth = bound.Width, MaxHeight = bound.Height
            });
            for (var k = 0; k < 90; k++) if (await s.ReadFrameAsync() is null) break;   // 1.5 s of playing
        }
    })).ToList();
    await Task.WhenAll(workers);
    Console.WriteLine($"stress: done; decoders {stressed.DecoderCounts}");
}
// --- D085 §3: a leak check — open / one frame / dispose, on one file and across the files (the pool's eviction) ----------------
if (only is not null && only.Contains("leak") && inProcess is not null)
{
    var me = Process.GetCurrentProcess();
    var videos = paused.Assets.Values.Where(a => a.Kind == MediaKind.Video).ToList();
    foreach (var (label, files) in new[] { ("one file", videos.Take(1).ToList()), ("all files", videos) })
    for (var round = 0; round < 3; round++)
    {
        for (var i = 0; i < 30; i++)
        {
            var a = files[i % files.Count];
            var media = project.MediaAssets.First(m => m.Id == a.Id);
            var at = new MediaTime((long)(rng.NextDouble() * (media.Metadata!.Duration.Ticks - 3 * TimeSpan.TicksPerSecond)));
            await using var s = await inProcess.OpenAsync(new VideoDecodeRequest
            {
                FilePath = a.FilePath, StartTime = a.StartTime, NominalFrameRate = a.NominalFrameRate, Hdr = a.Hdr, Hardware = HardwareDecoding.Auto,
                FirstSamplePoint = SourceFrameSelector.SamplePoint(MediaTime.Zero, at, ClipSpeed.Normal, 0, a.NominalFrameRate ?? FrameRate.Fps30, a.NominalFrameRate),
                MaxWidth = 1920, MaxHeight = 1080
            });
            await s.ReadFrameAsync();
        }
        GC.Collect(); GC.WaitForPendingFinalizers(); me.Refresh();
        Console.WriteLine($"leak {label} after {(round + 1) * 30} opens: private {me.PrivateMemorySize64 / 1048576} MB, managed {GC.GetTotalMemory(false) / 1048576} MB");
    }
}
// --- D085 §5: one file (--path) inside the process against ffmpeg.exe of the same build, frame by frame ------------------------------
if (only is not null && only.Contains("parity-path") && inProcess is not null && Opt("--path") is { } onePath)
{
    foreach (var (label, bound) in new[] { ("window", new FrameSize(1920, 1080)), ("full", new FrameSize(16_384, 16_384)) })
    foreach (var hw in new[] { HardwareDecoding.Auto, HardwareDecoding.Disabled })
    {
        var request = new VideoDecodeRequest
        {
            FilePath = onePath, FirstSamplePoint = new SourceSamplePoint((long)(double.Parse(Opt("--at") ?? "3") * TimeSpan.TicksPerSecond), 1), NominalFrameRate = FrameRate.Fps30,
            MaxWidth = bound.Width, MaxHeight = bound.Height, Hardware = hw
        };
        async Task<List<DecodedFrame>> ReadSome(IVideoDecoder d, VideoDecodeRequest r)
        {
            await using var st = await d.OpenAsync(r);
            var list = new List<DecodedFrame>();
            while (list.Count < 20 && await st.ReadFrameAsync() is { } f) list.Add(f);
            return list;
        }
        var mine = await ReadSome(inProcess, request);
        var exe = await ReadSome(inner, request with { Hardware = HardwareDecoding.Disabled });
        var byPts = exe.ToDictionary(f => f.Timestamp.Pts);
        var common = mine.Where(f => byPts.ContainsKey(f.Timestamp.Pts)).ToList();
        var same = common.Count(f => f.Pixels.Span.SequenceEqual(byPts[f.Timestamp.Pts].Pixels.Span));
        var maxDiff = 0; var diffCount = 0L;
        if (common.Count > 0)
        {
            var a0 = common[0].Pixels.ToArray(); var b0 = byPts[common[0].Timestamp.Pts].Pixels.ToArray();
            for (var i = 0; i < Math.Min(a0.Length, b0.Length); i++) { var dd = Math.Abs(a0[i] - b0[i]); if (dd > 0) diffCount++; if (dd > maxDiff) maxDiff = dd; }
        }
        Console.WriteLine($"parity-path {Path.GetFileName(onePath)} {label} {hw}: {mine[0].Width}x{mine[0].Height} (exe {exe[0].Width}x{exe[0].Height}), {same}/{common.Count} frames byte-identical; first frame: {diffCount} bytes differ, max {maxDiff}; pts {mine[0].Timestamp.Pts} vs {exe[0].Timestamp.Pts}");
    }
}
// --- D085 §3: the app's decoder inside the process against ffmpeg.exe of the same build, frame by frame (--decoder needed) -------
if (only is not null && only.Contains("parity-app") && inProcess is not null)
{
    foreach (var asset in paused.Assets.Values.Where(a => a.Kind == MediaKind.Video).GroupBy(a => a.Hdr is null).Select(g => g.First()))
    foreach (var (label, bound) in new[] { ("window", playingSnap.Assets[asset.Id].DecodeBound ?? new FrameSize(1920, 1080)), ("4K", new FrameSize(3840, 2160)) })
    foreach (var (mode, hw, strict) in new[] { ("preview sw", HardwareDecoding.Disabled, false), ("preview gpu", HardwareDecoding.Auto, false), ("export", HardwareDecoding.Disabled, true) })
    {
        var media = project.MediaAssets.First(m => m.Id == asset.Id);
        var at = new MediaTime((long)(rng.NextDouble() * (media.Metadata!.Duration.Ticks - 3 * TimeSpan.TicksPerSecond)));
        var request = new VideoDecodeRequest
        {
            FilePath = asset.FilePath, StartTime = asset.StartTime, NominalFrameRate = asset.NominalFrameRate, Hdr = asset.Hdr,
            FirstSamplePoint = SourceFrameSelector.SamplePoint(MediaTime.Zero, at, ClipSpeed.Normal, 0, asset.NominalFrameRate ?? FrameRate.Fps30, asset.NominalFrameRate),
            MaxWidth = bound.Width, MaxHeight = bound.Height, Hardware = hw, StrictEnd = strict
        };
        async Task<List<DecodedFrame>> Read(IVideoDecoder d, VideoDecodeRequest r)
        {
            await using var s = await d.OpenAsync(r);
            var list = new List<DecodedFrame>();
            while (list.Count < 40 && await s.ReadFrameAsync() is { } f) list.Add(f);
            return list;
        }
        var mine = await Read(inProcess, request);
        var exe = await Read(inner, request with { Hardware = HardwareDecoding.Disabled });   // ffmpeg.exe in software: the reference
        var byPts = exe.ToDictionary(f => f.Timestamp.Pts);
        var common = mine.Where(f => byPts.ContainsKey(f.Timestamp.Pts)).ToList();
        var same = common.Count(f => f.Pixels.Span.SequenceEqual(byPts[f.Timestamp.Pts].Pixels.Span));
        Console.WriteLine($"parity-app {(asset.Hdr is null ? "Sony H.264" : "Vivo HEVC HLG"),-14} {label,-6} {mode,-11}: {same}/{common.Count} frames byte-identical to ffmpeg.exe (software)");
    }
}
{ if (inProcess is not null) { await Task.Delay(5000); Console.WriteLine($"after 5 s idle: decoders {inProcess.DecoderCounts}, asleep {inProcess.SleepingCount}; GPU in use {Ext.RunNvidiaSmiImpl()} MiB"); }
  { var gi = GC.GetGCMemoryInfo(); Console.WriteLine($"GC: heap {gi.HeapSizeBytes / 1048576} MB, committed {gi.TotalCommittedBytes / 1048576} MB, fragmented {gi.FragmentedBytes / 1048576} MB, LOH gen {gi.GenerationInfo[3].SizeAfterBytes / 1048576} MB"); }
  var me = Process.GetCurrentProcess(); me.Refresh(); Console.WriteLine($"process before a full GC: private memory {me.PrivateMemorySize64 / 1048576} MB"); GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); me.Refresh(); { var gj = GC.GetGCMemoryInfo(); Console.WriteLine($"GC after collect: heap {gj.HeapSizeBytes / 1048576} MB, committed {gj.TotalCommittedBytes / 1048576} MB, fragmented {gj.FragmentedBytes / 1048576} MB"); }
Console.WriteLine($"managed heap {GC.GetTotalMemory(false) / 1048576} MB; in-process cache {inProcess?.CacheBytesPublic() / 1048576} MB; native decoders (open, idle) {inProcess?.DecoderCounts}"); Console.WriteLine($"process: private memory {me.PrivateMemorySize64 / 1048576} MB, peak working set {me.PeakWorkingSet64 / 1048576} MB"); }
return 0;

// Pumps Update every few ms (the Preview's tick asks once per frame) until every layer is current; the wait in ms.
static async Task<double> UntilSettled(PlaybackService s, double timeoutMs = 15000)
{
    var w = Stopwatch.StartNew();
    while (w.Elapsed.TotalMilliseconds < timeoutMs)
    {
        var f = s.Update();
        if (!f.IsBuffering && f.Layers.All(l => l.IsCurrent && l.State != LayerPictureState.Pending)) return w.Elapsed.TotalMilliseconds;
        await Task.Delay(4);
    }
    return double.NaN;
}

static string Stats(IReadOnlyList<double> v) =>
    v.Count == 0 ? "-" : $"median {Median(v):0} ms, min {v.Min():0}, max {v.Max():0} (n={v.Count})";

static double Median(IReadOnlyList<double> v)
{
    var s = v.Where(x => !double.IsNaN(x)).OrderBy(x => x).ToList();
    if (s.Count == 0) return double.NaN;
    return s.Count % 2 == 1 ? s[s.Count / 2] : (s[s.Count / 2 - 1] + s[s.Count / 2]) / 2;
}

/// <summary>Counts and times every decoder open (to its first frame, which OpenAsync reads).</summary>
static class Ext
{
    public static string RunNvidiaSmiImpl()
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo("nvidia-smi", "--query-gpu=memory.used --format=csv,noheader,nounits") { RedirectStandardOutput = true, UseShellExecute = false })!;
            var s = p.StandardOutput.ReadToEnd().Trim(); p.WaitForExit(); return s;
        }
        catch { return "?"; }
    }
    public static long CacheBytesPublic(this AiVideoEditor.Video.InProcess.InProcessVideoDecoder d) =>
        (long)typeof(AiVideoEditor.Video.InProcess.InProcessVideoDecoder).GetProperty("Cache", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(d)!.GetType().GetProperty("Bytes")!.GetValue(typeof(AiVideoEditor.Video.InProcess.InProcessVideoDecoder).GetProperty("Cache", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(d))!;
    public static int VideoReaderCountPublic(this PlaybackService s) =>
        (int)(typeof(PlaybackService).GetProperty("VideoReaderCount", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(s)!);
}

sealed class TimedDecoder(IVideoDecoder inner, List<double> log) : IVideoDecoder
{
    public async Task<IVideoFrameStream> OpenAsync(VideoDecodeRequest request, CancellationToken ct = default)
    {
        var w = Stopwatch.StartNew();
        var stream = await inner.OpenAsync(request, ct);
        lock (log) log.Add(w.Elapsed.TotalMilliseconds);
        return stream;
    }
}

sealed class ConsoleLogger<T> : Microsoft.Extensions.Logging.ILogger<T>
{
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public bool IsEnabled(Microsoft.Extensions.Logging.LogLevel logLevel) => logLevel >= Microsoft.Extensions.Logging.LogLevel.Information;
    public void Log<TState>(Microsoft.Extensions.Logging.LogLevel logLevel, Microsoft.Extensions.Logging.EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        var text = formatter(state, exception);
        if (logLevel >= Microsoft.Extensions.Logging.LogLevel.Warning || !text.Contains("opened")) Console.WriteLine($"  [{logLevel}] {text}");
    }
}

static partial class BenchGpu
{
}