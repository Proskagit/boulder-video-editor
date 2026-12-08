using System.Buffers.Binary;
using System.Collections.Immutable;

namespace AiVideoEditor.Video.InProcess;

/// <summary>
/// D089: where the key frames of an MP4 / MOV file's video are — their presentation times in 100 ns, as FFmpeg reports them (the
/// edit list applied). Read from the file's header (<c>stss</c>, <c>stts</c>, <c>ctts</c>, <c>elst</c>), nothing is decoded. A
/// sped-up clip in the Preview jumps to them when it cannot decode everything between.
/// </summary>
internal static class Mp4KeyFrames
{
    private const long MaxTable = 64 << 20;

    /// <summary>Ascending; empty for anything that is not a readable MP4 / MOV, a fragmented one and for a video of key frames only.</summary>
    public static ImmutableArray<long> InFile(string path)
    {
        try
        {
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return In(file);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return ImmutableArray<long>.Empty;
        }
    }

    internal static ImmutableArray<long> In(Stream file)
    {
        if (Find(file, (null, 0, file.Length), "moov") is not { Type: not null } moov) return ImmutableArray<long>.Empty;
        if (Find(file, moov, "mvex").Type is not null) return ImmutableArray<long>.Empty;   // fragmented: the header does not list them all
        var movieScale = TimeScale(Table(file, Find(file, moov, "mvhd")));
        foreach (var track in HevcTiles.Boxes(file, moov.Start, moov.End).Where(b => b.Type == "trak").ToList())
        {
            var media = Find(file, track!, "mdia");
            var handler = Table(file, Find(file, media, "hdlr"));
            if (handler.Length < 12 || !handler.AsSpan(8, 4).SequenceEqual("vide"u8)) continue;
            var scale = TimeScale(Table(file, Find(file, media, "mdhd")));
            var samples = Find(file, Find(file, media, "minf"), "stbl");
            var keys = Table(file, Find(file, samples, "stss"));
            var lengths = Table(file, Find(file, samples, "stts"));
            if (scale <= 0 || keys.Length < 8 || lengths.Length < 8) return ImmutableArray<long>.Empty;
            return Times(keys, lengths, Table(file, Find(file, samples, "ctts")), scale,
                Shift(Table(file, Find(file, Find(file, track!, "edts"), "elst")), scale, movieScale));
        }
        return ImmutableArray<long>.Empty;
    }

    private static ImmutableArray<long> Times(byte[] keys, byte[] lengths, byte[] offsets, long scale, long shift)
    {
        var result = ImmutableArray.CreateBuilder<long>();
        long decode = 0, lengthFirst = 1, offsetFirst = 1;   // the runs' first sample (counted from 1)
        int lengthRun = 0, offsetRun = 0;
        var keyCount = Entries(keys, 4);
        var lengthRuns = Entries(lengths, 8);
        var offsetRuns = Entries(offsets, 8);
        for (var i = 0; i < keyCount; i++)
        {
            long sample = UInt(keys, 8 + 4 * i);
            for (; lengthRun < lengthRuns && sample >= lengthFirst + UInt(lengths, 8 + 8 * lengthRun); lengthRun++)
            {
                decode += (long)UInt(lengths, 8 + 8 * lengthRun) * UInt(lengths, 12 + 8 * lengthRun);
                lengthFirst += UInt(lengths, 8 + 8 * lengthRun);
            }
            if (lengthRun >= lengthRuns || sample < lengthFirst) break;
            for (; offsetRun < offsetRuns && sample >= offsetFirst + UInt(offsets, 8 + 8 * offsetRun); offsetRun++)
                offsetFirst += UInt(offsets, 8 + 8 * offsetRun);
            long offset = offsetRun < offsetRuns ? (int)UInt(offsets, 12 + 8 * offsetRun) : 0;
            var time = (Int128)(decode + (sample - lengthFirst) * UInt(lengths, 12 + 8 * lengthRun) + offset + shift) * TimeSpan.TicksPerSecond / scale;
            if (time >= 0 && time < long.MaxValue && (result.Count == 0 || (long)time > result[^1])) result.Add((long)time);
        }
        return result.ToImmutable();
    }

    /// <summary>The edit list's shift in the media's units: empty edits delay the video, the first real one cuts its start off.</summary>
    private static long Shift(byte[] edits, long scale, long movieScale)
    {
        if (edits.Length < 8) return 0;
        var wide = edits[0] == 1;
        var size = wide ? 20 : 12;
        long empty = 0;
        for (var i = 0; i < Entries(edits, size); i++)
        {
            var at = edits.AsSpan(8 + size * i);
            var length = wide ? BinaryPrimitives.ReadInt64BigEndian(at) : BinaryPrimitives.ReadUInt32BigEndian(at);
            var start = wide ? BinaryPrimitives.ReadInt64BigEndian(at[8..]) : BinaryPrimitives.ReadInt32BigEndian(at[4..]);
            if (start >= 0) return (movieScale > 0 ? (long)((Int128)empty * scale / movieScale) : 0) - start;
            empty += length;
        }
        return 0;
    }

    private static long TimeScale(byte[] header) =>
        header.Length < 1 || header.Length < (header[0] == 1 ? 24 : 16) ? 0 : UInt(header, header[0] == 1 ? 20 : 12);

    /// <summary>The entries of a table box (version and flags, a count, the entries) that are really there.</summary>
    private static int Entries(byte[] table, int size) => table.Length < 8 ? 0 : (int)Math.Min(UInt(table, 4), (table.Length - 8) / size);

    private static uint UInt(byte[] bytes, int at) => BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(at));

    private static (string? Type, long Start, long End) Find(Stream file, (string? Type, long Start, long End) parent, string name) =>
        parent.End <= parent.Start ? default : HevcTiles.Boxes(file, parent.Start, parent.End).FirstOrDefault(b => b.Type == name);

    private static byte[] Table(Stream file, (string? Type, long Start, long End) box)
    {
        if (box.Type is null || box.End - box.Start > MaxTable) return [];
        var bytes = new byte[box.End - box.Start];
        file.Position = box.Start;
        file.ReadExactly(bytes);
        return bytes;
    }
}
