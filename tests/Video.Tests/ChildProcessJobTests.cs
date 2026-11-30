using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AiVideoEditor.Video.Tests;

/// <summary>D060 §5: every ffmpeg the app starts is in the app's job object, which ends it with the app's process however
/// that ends — no ffmpeg left behind.</summary>
public class ChildProcessJobTests
{
    [FfmpegFact]
    public async Task An_ffmpeg_the_app_starts_is_in_the_app_s_job()
    {
        if (!OperatingSystem.IsWindows()) return;
        Assert.True(ChildProcessJob.IsAvailable);

        var process = FfmpegProcess.Start(FfmpegTools.Ffmpeg!,
            new[] { "-hide_banner", "-f", "lavfi", "-i", "anullsrc=r=48000", "-t", "30", "-f", "null", "-" },
            _ => true, _ => { }, NullLogger.Instance);
        await using (process)
            Assert.True(ChildProcessJob.Contains(process.Process));
    }

    [FfmpegFact]
    public async Task A_background_job_s_ffmpeg_runs_below_normal_priority_the_Preview_s_as_the_app()   // D084 §2 (A′)
    {
        if (!OperatingSystem.IsWindows()) return;
        var arguments = new[] { "-hide_banner", "-f", "lavfi", "-i", "anullsrc=r=48000", "-t", "30", "-f", "null", "-" };

        var background = FfmpegProcess.Start(FfmpegTools.Ffmpeg!, arguments, _ => true, _ => { }, NullLogger.Instance, background: true);
        await using (background)
            Assert.Equal(System.Diagnostics.ProcessPriorityClass.BelowNormal, background.Process.PriorityClass);

        var preview = FfmpegProcess.Start(FfmpegTools.Ffmpeg!, arguments, _ => true, _ => { }, NullLogger.Instance);
        await using (preview)
            Assert.Equal(System.Diagnostics.Process.GetCurrentProcess().PriorityClass, preview.Process.PriorityClass);   // as the app's own
    }
}
