using AiVideoEditor.Core.Telemetry;
using Xunit;

namespace AiVideoEditor.Telemetry.LocalTests;

/// <summary>D062 amendment 2 on the owner's COROS exports: the first climb's place (from the training's start) against
/// the altitude's rise read by an independent decoder (81–98, 122–144, 505–511 s)..</summary>
public class RealFirstClimbTests
{
    [Theory]
    [InlineData(@"D:\Времянка для монтажа\Боулдер 08.08.2026\Болдеринг20260808093423.fit", 83_050, 97)]
    [InlineData(@"D:\Времянка для монтажа\Боулдер 27.09.2026\Болдеринг20260927100239.fit", 122_830, 143)]
    [InlineData(@"%USERPROFILE%\Downloads\482006790616154112_884af2aaae.fit", 504_010, 510)]
    public void The_first_climb_lies_where_the_altitude_rises(string path, int startMs, int end)
    {
        path = Environment.ExpandEnvironmentVariables(path);
        Assert.True(File.Exists(path), $"The COROS export was not found at {path}.");
        var workout = FitWorkoutParser.Parse(File.ReadAllBytes(path));
        var first = workout.Climbs.First();
        Assert.Equal(workout.StartUtc, first.StatedStartUtc);
        Assert.Equal(workout.StartUtc.AddMilliseconds(startMs), first.StartUtc);
        Assert.Equal(workout.StartUtc.AddSeconds(end), first.End);
        Assert.All(workout.Segments.Skip(1), s => Assert.Null(s.Stated));
    }
}
