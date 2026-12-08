using System.Diagnostics;
using AiVideoEditor.Core.Color;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Composition;
using AiVideoEditor.Core.Entities;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.Core.Playback;
using AiVideoEditor.Timeline.Playback;

namespace AiVideoEditor.PreviewBench;

/// <summary>D089: playing one sped-up clip of a file (no project): what the eye sees at each speed.</summary>
internal static class FastBench
{
    public static async Task RunAsync(IReadOnlyList<string> files, IReadOnlyList<int> speeds, FrameRate rate, IMediaAnalysisService probe,
        Func<PlaybackService> service, double viewWidth, double viewHeight, double scaling, IVideoDecoder decoder)
    {
        foreach (var file in files)
        {
            var metadata = (await probe.AnalyzeAsync(file)).Metadata ?? throw new InvalidOperationException($"ffprobe failed on '{file}'.");
            var asset = new MediaAsset { FilePath = file, Kind = MediaKind.Video, Metadata = metadata, AnalysisStatus = MediaAnalysisStatus.Completed };
            await CostsAsync(file, metadata, decoder);
            foreach (var x in speeds)
            {
                var speed = ClipSpeed.FromSteps(x * ClipSpeed.StepsPerUnit);
                var frames = SpeedTiming.FramesFor(metadata.Duration, speed, rate);
                var project = new Core.Entities.Project { Settings = { FrameRate = rate, IsFrameRateLocked = true, FrameWidth = 3840, FrameHeight = 2160 } };
                project.MediaAssets.Add(asset);
                var track = new Track { Type = TrackType.Video, Name = "V1" };
                track.Clips.Add(new VideoClip
                {
                    MediaAssetId = asset.Id, Duration = MediaTime.FromFrame(frames, rate), SourceOut = metadata.Duration, Speed = speed, IsMuted = true
                });
                project.Timeline.VideoTracks.Add(track);
                var snapshot = PlaybackSnapshotBuilder.Build(project, 1);
                var view = PreviewDecodeSizes.ViewScale(viewWidth, viewHeight, scaling, snapshot.Canvas) ?? 1;
                var bounds = PreviewDecodeSizes.For(snapshot, view, true);
                snapshot = snapshot.WithAssets(a => bounds.TryGetValue(a.Id, out var b) ? a with { DecodeBound = b } : a);

                await using var s = service();
                s.UpdateSnapshot(snapshot);
                await s.SeekAsync(MediaTime.Zero);
                for (var i = 0; i < 1000 && (s.Update() is var f0 && (f0.IsBuffering || f0.Layers.Any(l => !l.IsCurrent))); i++) await Task.Delay(5);
                var seconds = Math.Min(6, (double)frames * rate.Denominator / rate.Numerator - 0.3);
                var cpu = Process.GetCurrentProcess().TotalProcessorTime;
                var w = Stopwatch.StartNew();
                s.Play();
                DecodedFrame? picture = null;
                var pictures = 0;
                double changed = 0, still = 0, lag = 0;
                var lags = new List<double>();
                int late = 0, ticks = 0;
                while (w.Elapsed.TotalSeconds < seconds)
                {
                    var f = s.Update();
                    var ms = w.Elapsed.TotalMilliseconds;
                    ticks++;
                    if (f.IsBuffering || f.Layers.Any(l => !l.IsCurrent)) late++;
                    if (f.Layers.FirstOrDefault(l => l.Layer is PictureLayer).Frame is { } shown)
                    {
                        if (!ReferenceEquals(shown, picture)) { picture = shown; pictures++; still = Math.Max(still, ms - changed); changed = ms; }
                        // How far the picture is from the moment asked for, in timeline time.
                        var source = (double)shown.Timestamp.Pts * shown.Timestamp.TimeBase.Numerator / shown.Timestamp.TimeBase.Denominator - (metadata.StartTime ?? MediaTime.Zero).TotalSeconds;
                        lag = f.TimelineFrame * (double)rate.Denominator / rate.Numerator - source / x;
                        lags.Add(Math.Abs(lag) * 1000);
                    }
                    await Task.Delay(8);
                }
                cpu = Process.GetCurrentProcess().TotalProcessorTime - cpu;
                s.Pause();
                lags.Sort();
                Console.WriteLine($"fast {Path.GetFileName(file)} x{x} ({rate} fps, {seconds:0.0} s, {bounds.GetValueOrDefault(asset.Id)}): {pictures / seconds:0} pictures/s, longest still {Math.Max(still, seconds * 1000 - changed):0} ms, " +
                                  $"late ticks {100.0 * late / ticks:0} %, off the moment median {lags[lags.Count / 2]:0} / p95 {lags[(int)(lags.Count * 0.95)]:0} ms, CPU {cpu.TotalSeconds / seconds:0.0} cores");
            }
        }
    }

    /// <summary>What a read costs: a key frame alone, and N frames on from the last one.</summary>
    private static async Task CostsAsync(string file, MediaMetadata metadata, IVideoDecoder decoder)
    {
        SourceSamplePoint At(double seconds) => new((Int128)(seconds * TimeSpan.TicksPerSecond), 1);
        var start = metadata.StartTime ?? MediaTime.Zero;
        await using var opened = await decoder.OpenAsync(new VideoDecodeRequest
        {
            FilePath = file, StartTime = start, FirstSamplePoint = At(0), NominalFrameRate = metadata.FrameRate, MaxWidth = 1920, MaxHeight = 1080,
            Hardware = HardwareDecoding.WhereFaster, Hdr = HdrColor.Classify(MediaKind.Video, metadata).Conversion, Skips = true
        });
        if (opened is not ISkippingFrameStream stream) return;
        await stream.ReadFrameAsync();
        var line = $"fast {Path.GetFileName(file)} costs:";
        async Task Time(string label, int reads, Func<int, double> at, bool key)
        {
            await stream.ReadAtAsync(At(at(0)), start, key);
            var w = Stopwatch.StartNew();
            for (var i = 1; i <= reads; i++) await stream.ReadAtAsync(At(at(i)), start, key);
            line += $" {label} {w.Elapsed.TotalMilliseconds / reads:0.0} ms;";
        }
        await Time("key frame", 20, i => 1 + i * 2.6, true);
        foreach (var n in new[] { 2, 8, 16, 32 }) await Time($"{n} frames on", 12, i => 3.01 + i * n / 60.0, false);
        Console.WriteLine(line);
    }
}
