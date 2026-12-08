using System.Buffers.Binary;
using System.Text;
using AiVideoEditor.Video.InProcess;
using Xunit;

namespace AiVideoEditor.Video.Tests;

/// <summary>D085 §8: HEVC in tiles is recognised from the file's header.</summary>
[Collection(MediaCollection.Name)]
public class HevcTilesTests(TestMedia media)
{
    // The hvcC record of a phone's 4K60 video whose pictures are cut into tiles (its parameter sets only, no picture).
    private const string Phone =
        "010160000000b0000000000099f000fcfdf8f800000303a00001001b40010c03ffff016000000300b0000003000003009900" +
        "00b56a0480a10001002e420103016000000300b000000300000300990000a001e02002207c4e5b56b726455525e552ea6a02" +
        "020205da1425a2000100104401c0e30f08443c78f1e3c78ff61080";

    [Fact]
    public void A_phone_s_tiles_are_found() => Assert.True(HevcTiles.InConfiguration(Convert.FromHexString(Phone)));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]   // a 64-bit box size, as a long recording's mdat
    public void They_are_found_in_a_file_after_its_pictures_and_its_sound(bool large)
    {
        var video = Track("hvc1", Box("hvcC", Convert.FromHexString(Phone)));
        var file = new[] { Box("ftyp", new byte[8]), Box("mdat", new byte[100], large), Box("moov", [.. Track("mp4a", []), .. video]) }.SelectMany(b => b).ToArray();
        Assert.True(HevcTiles.In(new MemoryStream(file)));
        // A file cut short is not an error.
        for (var length = 0; length < file.Length; length += 7) Assert.False(HevcTiles.In(new MemoryStream(file, 0, length)));
    }

    [FfmpegTheory]
    [InlineData("hevc2997.mp4")]
    [InlineData("cfr25.mp4")]
    [InlineData("vfr.mkv")]
    public void Other_videos_have_none(string name) => Assert.False(HevcTiles.InFile(media.Get(name).Path));

    [Fact]
    public void A_missing_file_has_none() => Assert.False(HevcTiles.InFile(Path.Combine(Path.GetTempPath(), "no-such-file.mp4")));

    private static byte[] Track(string codec, byte[] config) =>
        Box("trak", Box("mdia", Box("minf", Box("stbl", Box("stsd", [0, 0, 0, 0, 0, 0, 0, 1, .. Box(codec, [.. new byte[78], .. config])])))));

    private static byte[] Box(string type, byte[] content, bool large = false)
    {
        var box = new byte[(large ? 16 : 8) + content.Length];
        BinaryPrimitives.WriteUInt32BigEndian(box, large ? 1u : (uint)box.Length);
        Encoding.Latin1.GetBytes(type, box.AsSpan(4));
        if (large) BinaryPrimitives.WriteInt64BigEndian(box.AsSpan(8), box.Length);
        content.CopyTo(box, box.Length - content.Length);
        return box;
    }
}
