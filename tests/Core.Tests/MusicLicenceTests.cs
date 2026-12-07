using System.Collections.Immutable;
using AiVideoEditor.Core.Common;
using AiVideoEditor.Core.Interfaces;
using AiVideoEditor.Core.Music;
using Xunit;

namespace AiVideoEditor.Core.Tests;

public class MusicLicenceTests
{
    [Theory]
    [InlineData("by", MusicLicences.By)]
    [InlineData("BY-SA", MusicLicences.BySa)]
    [InlineData("by-nc", MusicLicences.ByNc)]
    [InlineData("by-nc-sa", MusicLicences.ByNcSa)]
    [InlineData("cc0", MusicLicences.Cc0)]
    [InlineData("pdm", MusicLicences.Cc0)]
    public void Codes_of_the_offered_licences_are_read(string code, MusicLicences expected) =>
        Assert.Equal(expected, MusicLicence.FromCode(code));

    [Theory]
    [InlineData("by-nd")]
    [InlineData("by-nc-nd")]
    [InlineData("sampling+")]
    [InlineData("")]
    [InlineData(null)]
    public void No_derivatives_and_unknown_codes_are_never_offered(string? code) => Assert.Null(MusicLicence.FromCode(code));

    [Fact]
    public void Links_give_the_licence_and_its_version()
    {
        Assert.Equal((MusicLicences.ByNcSa, "3.0"), MusicLicence.FromUrl("http://creativecommons.org/licenses/by-nc-sa/3.0/"));
        Assert.Equal((MusicLicences.By, "4.0"), MusicLicence.FromUrl("https://creativecommons.org/licenses/by/4.0/deed.ru"));
        Assert.Equal((MusicLicences.Cc0, "1.0"), MusicLicence.FromUrl("https://creativecommons.org/publicdomain/zero/1.0/"));
        Assert.Null(MusicLicence.FromUrl("http://creativecommons.org/licenses/by-nd/3.0/"));
        Assert.Null(MusicLicence.FromUrl("https://example.org/licence"));
    }

    [Fact]
    public void What_each_licence_asks_of_the_video()
    {
        Assert.False(MusicLicence.RequiresAttribution(MusicLicences.Cc0));
        Assert.True(MusicLicence.RequiresAttribution(MusicLicences.By));
        Assert.True(MusicLicence.NonCommercial(MusicLicences.ByNcSa));
        Assert.False(MusicLicence.NonCommercial(MusicLicences.BySa));
        Assert.True(MusicLicence.ShareAlike(MusicLicences.BySa));
        Assert.Equal("CC BY-NC-SA 3.0", MusicLicence.Name(MusicLicences.ByNcSa, "3.0"));
        Assert.Equal("https://creativecommons.org/licenses/by/4.0/", MusicLicence.Url(MusicLicences.By));
    }

    private static MusicTrack Track(string id, MusicLicences licence) => new("jamendo", id, "Title " + id, "Artist " + id,
        MediaTime.FromSeconds(180), licence, "3.0", $"https://www.jamendo.com/track/{id}", "https://stream/" + id, null,
        MusicSpeed.Low, ImmutableArray<string>.Empty);

    [Fact]
    public void Credits_name_each_track_needing_attribution_once()
    {
        var text = MusicCredits.Text([Track("1", MusicLicences.By), Track("2", MusicLicences.Cc0), Track("1", MusicLicences.By),
            Track("3", MusicLicences.ByNc)], "Музыка:");
        var lines = text.Split('\n');
        Assert.Equal(3, lines.Length);
        Assert.Equal("Музыка:", lines[0]);
        Assert.Equal("«Title 1» — Artist 1 (CC BY 3.0, https://creativecommons.org/licenses/by/3.0/) — Jamendo: https://www.jamendo.com/track/1",
            lines[1]);
        Assert.StartsWith("«Title 3»", lines[2]);
    }

    [Fact]
    public void No_credits_without_a_track_needing_them() =>
        Assert.Equal("", MusicCredits.Text([Track("2", MusicLicences.Cc0)], "Музыка:"));

    [Fact]
    public void Settings_default_to_every_offered_licence_and_the_month()
    {
        var s = new UserSettings();
        Assert.Equal(MusicLicences.All, s.MusicLicences);
        Assert.Equal(MusicPopularity.Month, s.MusicPopularity);
        var odd = (s with { MusicLicences = (MusicLicences)0xFF, MusicPopularity = (MusicPopularity)9 }).Normalized();
        Assert.Equal(MusicLicences.All, odd.MusicLicences);
        Assert.Equal(MusicPopularity.Month, odd.MusicPopularity);
    }
}
