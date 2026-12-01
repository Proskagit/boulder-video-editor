using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Composition;
using AiVideoEditor.Core.Playback;
using AiVideoEditor.Video;

namespace AiVideoEditor.PreviewBench;

/// <summary>
/// Phase 65 / D085 §1 — the prototype of variant B (NOT product code): a decoder inside the process through the shim
/// <c>native/aivedec.c</c> over an FFmpeg shared (LGPL) build. The file and the decoder stay open; a seek is av_seek_frame +
/// decoding from the key frame (the frames before the target decoded, not filtered); the app's own filter graph is kept.
/// </summary>
internal sealed class InprocDecoder : IDisposable
{
    private IntPtr _h;
    public long StartPts { get; }
    public int TbNum { get; }
    public int TbDen { get; }
    public int Width { get; private set; }
    public int Height { get; private set; }
    public int LastSkipped { get; private set; }
    public long LastPts { get; private set; }

    public InprocDecoder(string path, string filters, int hw, int threads = 0, bool sliceOnly = false, int filterThreads = -1)
    {
        var err = new byte[512];
        _h = Native.aive_open(path, filters, hw, threads, sliceOnly ? 1 : 0, filterThreads, err, err.Length);
        if (_h == IntPtr.Zero)
            throw new InvalidOperationException("aive_open: " + System.Text.Encoding.UTF8.GetString(err).TrimEnd('\0'));
        Native.aive_info(_h, out var n, out var d, out var start, out _, out _);
        TbNum = n; TbDen = d; StartPts = start == long.MinValue ? 0 : start;
    }

    public long PtsOf(double fileSeconds) => StartPts + (long)Math.Round(fileSeconds * TbDen / TbNum);
    public double SecondsOf(long pts) => (pts - StartPts) * (double)TbNum / TbDen;

    public void Seek(long pts, bool keyframe = false)
    {
        var r = Native.aive_seek(_h, pts, keyframe ? 1 : 0);
        if (r < 0) throw new InvalidOperationException($"aive_seek {r}");
    }

    /// <summary>The next picture (BGRA); <paramref name="copy"/> receives its bytes when given. False at the end.</summary>
    public bool Read(byte[]? copy = null)
    {
        var r = Native.aive_read(_h, out var data, out var stride, out var pts, out var w, out var h, out var skipped);
        if (r < 0) throw new InvalidOperationException($"aive_read {r}");
        if (r == 0) return false;
        Width = w; Height = h; LastPts = pts; LastSkipped = skipped;
        if (copy is not null)
            for (var y = 0; y < h; y++) Marshal.Copy(data + y * stride, copy, y * w * 4, w * 4);
        return true;
    }

    public int FrameBytes => Width * Height * 4;

    public void Dispose()
    {
        if (_h != IntPtr.Zero) Native.aive_close(_h);
        _h = IntPtr.Zero;
    }

    public static void Load(string libavBin)
    {
        Native.SetDllDirectoryW(libavBin);
        var lib = NativeLibrary.Load(Path.Combine(libavBin, "aivedec.dll"));
        NativeLibrary.SetDllImportResolver(typeof(InprocDecoder).Assembly,
            (name, _, _) => name == "aivedec" ? lib : IntPtr.Zero);
        Console.WriteLine($"inproc: {Marshal.PtrToStringAnsi(Native.aive_versions())} from {libavBin}");
    }

    private static class Native
    {
        [DllImport("kernel32", CharSet = CharSet.Unicode)] public static extern bool SetDllDirectoryW(string path);
        [DllImport("aivedec")] public static extern IntPtr aive_open([MarshalAs(UnmanagedType.LPUTF8Str)] string path,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string filters, int hw, int threads, int sliceOnly, int filterThreads, byte[] err, int errlen);
        [DllImport("aivedec")] public static extern void aive_info(IntPtr d, out int tbNum, out int tbDen, out long startPts, out int w, out int h);
        [DllImport("aivedec")] public static extern int aive_seek(IntPtr d, long pts, int keyframe);
        [DllImport("aivedec")] public static extern int aive_read(IntPtr d, out IntPtr data, out int linesize, out long pts, out int w, out int h, out int skipped);
        [DllImport("aivedec")] public static extern void aive_close(IntPtr d);
        [DllImport("aivedec")] public static extern IntPtr aive_versions();
    }
}

/// <summary>A cache of the last pictures, by pts, bounded in bytes (least recently used out).</summary>
internal sealed class FrameCache(long capacityBytes)
{
    private readonly LinkedList<(long Pts, byte[] Bytes)> _lru = new();
    private readonly Dictionary<long, LinkedListNode<(long, byte[])>> _map = new();
    public long Bytes { get; private set; }

    public bool TryGet(long pts, out byte[] bytes)
    {
        if (_map.TryGetValue(pts, out var node)) { _lru.Remove(node); _lru.AddFirst(node); bytes = node.Value.Item2; return true; }
        bytes = [];
        return false;
    }

    public void Put(long pts, byte[] bytes)
    {
        if (_map.ContainsKey(pts)) return;
        _map[pts] = _lru.AddFirst((pts, bytes));
        Bytes += bytes.Length;
        while (Bytes > capacityBytes && _lru.Last is { } last)
        {
            _lru.RemoveLast();
            _map.Remove(last.Value.Pts);
            Bytes -= last.Value.Bytes.Length;
        }
    }
}

/// <summary>One video of the project as the bench decodes it: its file, the app's filter graph at a bound, its kind.</summary>
internal sealed record BenchSource(string Label, PlaybackAsset Asset, FrameSize Bound, string Filters, double DurationSeconds)
{
    public string File => Asset.FilePath;
}

internal static class InprocBench
{
    private static readonly MethodInfo BuildArgs = typeof(FfmpegVideoDecoder).GetMethod("BuildArguments",
        BindingFlags.NonPublic | BindingFlags.Static)!;

    /// <summary>The app's own ffmpeg arguments for a request (FfmpegVideoDecoder.BuildArguments, internal).</summary>
    public static List<string> AppArguments(VideoDecodeRequest request, long? seekTicks, string? hw, string? lut) =>
        (List<string>)BuildArgs.Invoke(null, [request, seekTicks, hw, lut, "pipe:1"])!;

    /// <summary>The app's -vf graph without its showinfo (the bench reads the pts itself).</summary>
    public static string AppFilters(VideoDecodeRequest request, string? lut)
    {
        var args = AppArguments(request, null, null, lut);
        return args[args.IndexOf("-vf") + 1].Replace(",showinfo=checksum=0", "");
    }

    public record Mode(string Name, int Hw, int Threads, bool SliceOnly);

    public static readonly Mode[] Modes =
    [
        new("sw frame-threads", 0, 0, false),
        new("sw slice-threads", 0, 0, true),
        new("d3d11va", 1, 1, false),
        new("cuda/nvdec", 2, 1, false),
    ];

    // --- seek: a click while paused — the decoder already open; random points ---------------------------------------------------
    public static void Seeks(BenchSource s, Mode m, int n, Random rng)
    {
        var w = Stopwatch.StartNew();
        using var d = new InprocDecoder(s.File, s.Filters, m.Hw, m.Threads, m.SliceOnly);
        var open = w.Elapsed.TotalMilliseconds;
        w.Restart();
        d.Read();
        var first = w.Elapsed.TotalMilliseconds;
        var times = new List<double>();
        var skipped = new List<double>();
        for (var i = 0; i < n; i++)
        {
            var at = d.PtsOf(rng.NextDouble() * (s.DurationSeconds - 2));
            w.Restart();
            d.Seek(at);
            d.Read();
            times.Add(w.Elapsed.TotalMilliseconds);
            skipped.Add(d.LastSkipped);
        }
        var key = new List<double>();
        for (var i = 0; i < n; i++)
        {
            var at = d.PtsOf(rng.NextDouble() * (s.DurationSeconds - 2));
            w.Restart();
            d.Seek(at, keyframe: true);
            d.Read();
            key.Add(w.Elapsed.TotalMilliseconds);
        }
        var next = Stopwatch.StartNew();
        for (var k = 0; k < 30; k++) d.Read();
        Console.WriteLine($"  {s.Label,-22} {m.Name,-17} open {open,4:0} + first frame {first,4:0} ms; seek→exact frame {Stats(times)} " +
                          $"(frames decoded past: median {Median(skipped):0}); seek→key frame {Median(key):0} ms; then {next.Elapsed.TotalMilliseconds / 30:0.0} ms/frame");
    }

    // --- seek while playing: one decoder plays at the project's rate, a click elsewhere, then it plays on -------------------------
    public static void SeekWhilePlaying(BenchSource s, Mode m, int n, Random rng, double fps)
    {
        using var d = new InprocDecoder(s.File, s.Filters, m.Hw, m.Threads, m.SliceOnly);
        d.Read();
        var period = 1000 / fps;
        var firsts = new List<double>();
        var lates = new List<double>();
        for (var i = 0; i < n; i++)
        {
            // play 0.5 s
            var clock = Stopwatch.StartNew();
            for (var k = 0; k < fps / 2; k++) { d.Read(); Wait(clock, (k + 1) * period); }
            var w = Stopwatch.StartNew();
            d.Seek(d.PtsOf(rng.NextDouble() * (s.DurationSeconds - 3)));
            d.Read();
            firsts.Add(w.Elapsed.TotalMilliseconds);
            // play on 1 s: how many frames were late against the clock started at the new frame
            clock.Restart();
            var late = 0;
            for (var k = 0; k < fps; k++)
            {
                d.Read();
                if (clock.Elapsed.TotalMilliseconds > (k + 1) * period + period) late++;
                Wait(clock, (k + 1) * period);
            }
            lates.Add(late);
        }
        Console.WriteLine($"  {s.Label,-22} {m.Name,-17} click while playing → new frame {Stats(firsts)}; late frames in the next 1 s: median {Median(lates):0} of {fps:0}");
    }

    // --- scrub: the playhead dragged; the decoder serves the latest position --------------------------------------------------------
    /// <summary>A drag of <paramref name="dragSeconds"/> at <paramref name="speed"/> timeline seconds per second (the pointer's
    /// position continuous in time). The decoder takes the newest position as soon as it has shown the previous picture. strategy: exact — the exact frame each time; key — the key
    /// frame while dragging, the exact frame after the stop; small — the exact frame from a small decoder while dragging, the
    /// big one after. Reports pictures shown per second while dragging, their mean lag behind the pointer, and the wait for the
    /// exact final frame after the pointer stops.</summary>
    public static void Scrub(BenchSource s, BenchSource? small, Mode m, string strategy, double speed, double dragSeconds, double startSec)
    {
        using var d = new InprocDecoder(s.File, s.Filters, m.Hw, m.Threads, m.SliceOnly);
        using var sd = strategy == "small" && small is not null ? new InprocDecoder(small.File, small.Filters, m.Hw, m.Threads, m.SliceOnly) : null;
        d.Read();
        sd?.Read();
        var proc = Process.GetCurrentProcess();
        var cpu0 = proc.TotalProcessorTime;
        var clock = Stopwatch.StartNew();
        double Pointer() => startSec + Math.Min(clock.Elapsed.TotalSeconds, dragSeconds) * speed;
        var shown = 0;
        var distinct = new HashSet<long>();
        var lag = new List<double>();
        var lastShown = double.NaN;
        while (clock.Elapsed.TotalSeconds < dragSeconds)
        {
            var target = Pointer();
            if (Math.Abs(target - lastShown) < 1e-6) { Thread.Sleep(1); continue; }
            var dec = sd ?? d;
            dec.Seek(dec.PtsOf(target), keyframe: strategy == "key");
            dec.Read();
            shown++;
            distinct.Add(dec.LastPts);
            lastShown = target;
            lag.Add((Pointer() - dec.SecondsOf(dec.LastPts)) / speed * 1000);   // ms of pointer movement the picture is behind
        }
        var cpu = (proc.TotalProcessorTime - cpu0).TotalMilliseconds / clock.Elapsed.TotalMilliseconds / Environment.ProcessorCount * 100;
        var stop = Stopwatch.StartNew();
        d.Seek(d.PtsOf(Pointer()));
        d.Read();
        var final = stop.Elapsed.TotalMilliseconds;
        Console.WriteLine($"  {s.Label,-22} {m.Name,-17} {strategy,-5} {speed} s/s: {shown / dragSeconds,5:0.0} pictures/s ({distinct.Count / dragSeconds:0.0} different), behind the pointer {Median(lag),4:0} ms, " +
                          $"exact frame after the stop {final,4:0} ms, CPU {cpu:0} %");
    }

    // --- frame steps: 10 forward, 10 back; back with and without the cache of the decoded GOP ---------------------------------------
    public static void Steps(BenchSource s, Mode m, double atSec, long cacheBytes)
    {
        using var d = new InprocDecoder(s.File, s.Filters, m.Hw, m.Threads, m.SliceOnly);
        d.Seek(d.PtsOf(atSec));
        d.Read();
        var frame = new byte[d.FrameBytes];
        var pts = new List<long> { d.LastPts };
        var w = Stopwatch.StartNew();
        var fwd = new List<double>();
        for (var i = 0; i < 10; i++) { w.Restart(); d.Read(); fwd.Add(w.Elapsed.TotalMilliseconds); pts.Add(d.LastPts); }
        // back without a cache: every step seeks to the key frame and decodes up to the frame before
        var back = new List<double>();
        for (var i = pts.Count - 2; i >= 0; i--) { w.Restart(); d.Seek(pts[i]); d.Read(); back.Add(w.Elapsed.TotalMilliseconds); }
        // back with a cache: the first step back decodes the GOP up to the frame and keeps every picture on the way
        var cache = new FrameCache(cacheBytes);
        var backCached = new List<double>();
        d.Seek(pts[^1]);
        d.Read();
        for (var i = pts.Count - 2; i >= 0; i--)
        {
            w.Restart();
            if (!cache.TryGet(pts[i], out _))
            {
                // decode from the key frame before pts[i] to pts[i], keeping each picture
                d.Seek(pts[i], keyframe: true);
                while (d.Read(frame))
                {
                    cache.Put(d.LastPts, (byte[])frame.Clone());
                    if (d.LastPts >= pts[i]) break;
                }
            }
            backCached.Add(w.Elapsed.TotalMilliseconds);
        }
        // a second pass over the same place, forward and back, from the cache
        var again = new List<double>();
        foreach (var p in pts) { w.Restart(); var hit = cache.TryGet(p, out _); again.Add(hit ? w.Elapsed.TotalMilliseconds : double.NaN); }
        Console.WriteLine($"  {s.Label,-22} {m.Name,-17} step → {Median(fwd):0.0} ms; step ← (no cache) {Stats(back)}; " +
                          $"step ← (GOP cached) first {backCached[0]:0} ms, then {Median(backCached.Skip(1).ToList()):0.0} ms; " +
                          $"the same place again {again.Count(x => !double.IsNaN(x))}/{again.Count} from the cache; cache {cache.Bytes / 1048576.0:0} MB for {d.Width}x{d.Height}");
    }

    // --- parity: the same frame from ffmpeg.exe (the app's own arguments) and from the decoder inside the process -------------------
    public static async Task Parity(BenchSource s, VideoDecodeRequest request, string? lut, string ffmpegExe, string label, Mode m,
        double atSec, int frames)
    {
        var seekTicks = (long)(atSec * TimeSpan.TicksPerSecond);
        var args = AppArguments(request, seekTicks, m.Hw switch { 1 => "d3d11va", 2 => "cuda", _ => null }, lut);
        args.InsertRange(args.IndexOf("-vf"), ["-frames:v", frames.ToString()]);
        var psi = new ProcessStartInfo(ffmpegExe) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var a in args) psi.ArgumentList.Add(a);
        using var p = Process.Start(psi)!;
        var errTask = p.StandardError.ReadToEndAsync();
        using var ms = new MemoryStream();
        await p.StandardOutput.BaseStream.CopyToAsync(ms);
        await p.WaitForExitAsync();
        var log = await errTask;
        // showinfo's pts of each frame (in the stream's time base)
        var ptsList = System.Text.RegularExpressions.Regex.Matches(log, @"n:\s*\d+\s+pts:\s*(-?\d+)").Select(x => long.Parse(x.Groups[1].Value)).ToList();
        var exe = ms.ToArray();
        using var d = new InprocDecoder(s.File, s.Filters, m.Hw, m.Threads, m.SliceOnly);
        if (ptsList.Count == 0) { Console.WriteLine($"  parity {label}: no frames from ffmpeg.exe ({log.Split('\n').LastOrDefault(l => l.Length > 0)})"); return; }
        d.Seek(ptsList[0]);
        d.Read();                                   // the picture's size
        var frameBytes = d.FrameBytes;
        var same = 0;
        var maxDiff = 0;
        d.Seek(ptsList[0]);
        var buf = new byte[frameBytes];
        for (var i = 0; i < ptsList.Count && (i + 1) * frameBytes <= exe.Length; i++)
        {
            d.Read(buf);
            if (d.LastPts != ptsList[i]) Console.WriteLine($"    frame {i}: pts {d.LastPts} vs ffmpeg.exe {ptsList[i]}");
            var diff = Compare(exe, i * frameBytes, buf);
            if (diff == 0) same++;
            maxDiff = Math.Max(maxDiff, diff);
        }
        Console.WriteLine($"  parity {label,-38} {m.Name,-17} {d.Width}x{d.Height}: {same}/{ptsList.Count} frames byte-identical (of {Math.Min(ptsList.Count, exe.Length / frameBytes)} compared)" +
                          (same == ptsList.Count ? "" : $", max channel difference {maxDiff}") +
                          $"; sha256 of the first: exe {Convert.ToHexString(SHA256.HashData(exe[..frameBytes]))[..12]}");
    }

    /// <summary>The largest difference of one channel between ffmpeg.exe's frame at <paramref name="offset"/> and ours.</summary>
    private static int Compare(byte[] exe, int offset, byte[] mine)
    {
        if (exe.AsSpan(offset, mine.Length).SequenceEqual(mine)) return 0;
        var max = 0;
        for (var b = 0; b < mine.Length; b++) max = Math.Max(max, Math.Abs(mine[b] - exe[offset + b]));
        return max;
    }

    private static void Wait(Stopwatch clock, double untilMs)
    {
        while (clock.Elapsed.TotalMilliseconds < untilMs) Thread.Sleep(1);
    }

    public static string Stats(IReadOnlyList<double> v) =>
        v.Count == 0 ? "-" : $"median {Median(v):0} ms, min {v.Min():0}, max {v.Max():0} (n={v.Count})";

    public static double Median(IReadOnlyList<double> v)
    {
        var s = v.Where(x => !double.IsNaN(x)).OrderBy(x => x).ToList();
        if (s.Count == 0) return double.NaN;
        return s.Count % 2 == 1 ? s[s.Count / 2] : (s[s.Count / 2 - 1] + s[s.Count / 2]) / 2;
    }
}
