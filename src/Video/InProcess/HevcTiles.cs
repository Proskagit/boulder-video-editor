using System.Buffers.Binary;

namespace AiVideoEditor.Video.InProcess;

/// <summary>
/// D085 §8: whether an MP4 / MOV file's HEVC video is cut into tiles (some phones' encoders). FFmpeg's frame threads hardly help
/// such a stream (a row of the picture is finished only with its last tile: 34 fps on one thread, 52 on eight for 4K), so the
/// graphics card plays it. Read from the file's header: the picture parameter sets of the <c>hvcC</c> box.
/// </summary>
internal static class HevcTiles
{
    /// <summary>False too for anything that is not a readable MP4 / MOV with HEVC.</summary>
    public static bool InFile(string path)
    {
        try
        {
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return In(file);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    internal static bool In(Stream file)
    {
        if (Boxes(file, 0, file.Length).FirstOrDefault(b => b.Type == "moov") is not { Type: not null } moov) return false;
        foreach (var track in Boxes(file, moov.Start, moov.End).Where(b => b.Type == "trak").ToList())
        {
            var box = track;
            foreach (var name in new[] { "mdia", "minf", "stbl", "stsd" })
                box = box.Type is null ? default : Boxes(file, box.Start, box.End).FirstOrDefault(b => b.Type == name);
            if (box.Type is null) continue;
            // stsd: version + flags and a count (8 bytes), then the sample entries; a video entry's own fields take 78 bytes.
            var entry = Boxes(file, box.Start + 8, box.End).FirstOrDefault(b => b.Type is "hvc1" or "hev1");
            if (entry.Type is null) continue;
            var config = Boxes(file, entry.Start + 78, entry.End).FirstOrDefault(b => b.Type == "hvcC");
            if (config.Type is null || config.End - config.Start > 1 << 20) continue;
            var bytes = new byte[config.End - config.Start];
            file.Position = config.Start;
            file.ReadExactly(bytes);
            return InConfiguration(bytes);
        }
        return false;
    }

    internal static IEnumerable<(string? Type, long Start, long End)> Boxes(Stream file, long from, long to)
    {
        var header = new byte[16];
        while (from + 8 <= to)
        {
            file.Position = from;
            file.ReadExactly(header, 0, 8);
            long size = BinaryPrimitives.ReadUInt32BigEndian(header), head = 8;
            if (size == 1)
            {
                if (from + 16 > to) yield break;
                file.ReadExactly(header, 8, 8);
                size = BinaryPrimitives.ReadInt64BigEndian(header.AsSpan(8));
                head = 16;
            }
            else if (size == 0)
            {
                size = to - from;   // up to the end
            }
            if (size < head || size > to - from) yield break;
            yield return (System.Text.Encoding.Latin1.GetString(header, 4, 4), from + head, from + size);
            from += size;
        }
    }

    /// <summary>The <c>hvcC</c> record (ISO/IEC 14496-15): 22 bytes, then arrays of parameter sets.</summary>
    internal static bool InConfiguration(ReadOnlySpan<byte> record)
    {
        if (record.Length < 23) return false;
        int arrays = record[22], at = 23;
        for (var i = 0; i < arrays && at + 3 <= record.Length; i++)
        {
            var type = record[at] & 0x3F;
            var count = BinaryPrimitives.ReadUInt16BigEndian(record[(at + 1)..]);
            at += 3;
            for (var k = 0; k < count && at + 2 <= record.Length; k++)
            {
                var length = BinaryPrimitives.ReadUInt16BigEndian(record[at..]);
                at += 2;
                if (at + length > record.Length) return false;
                if (type == 34 && length > 2 && InPictureParameters(record.Slice(at + 2, length - 2))) return true;
                at += length;
            }
        }
        return false;
    }

    /// <summary><c>tiles_enabled_flag</c> of a picture parameter set (H.265 7.3.2.3.1), after its 2-byte NAL header.</summary>
    private static bool InPictureParameters(ReadOnlySpan<byte> escaped)
    {
        var bytes = new List<byte>(escaped.Length);
        for (int i = 0, zeros = 0; i < escaped.Length; i++)
        {
            if (zeros >= 2 && escaped[i] == 3) { zeros = 0; continue; }   // an emulation prevention byte
            zeros = escaped[i] == 0 ? zeros + 1 : 0;
            bytes.Add(escaped[i]);
        }
        var position = 0;
        int Bit()
        {
            var bit = position / 8 < bytes.Count ? bytes[position / 8] >> (7 - position % 8) & 1 : 0;
            position++;
            return bit;
        }
        void SkipGolomb()
        {
            var zeros = 0;
            while (zeros < 32 && Bit() == 0) zeros++;
            position += zeros;
        }
        SkipGolomb();                   // pps_pic_parameter_set_id
        SkipGolomb();                   // pps_seq_parameter_set_id
        position += 7;                  // dependent_slice_segments, output_flag_present, num_extra_slice_header_bits (3), sign_data_hiding, cabac_init_present
        SkipGolomb();                   // num_ref_idx_l0_default_active_minus1
        SkipGolomb();                   // num_ref_idx_l1_default_active_minus1
        SkipGolomb();                   // init_qp_minus26
        position += 2;                  // constrained_intra_pred, transform_skip_enabled
        if (Bit() == 1) SkipGolomb();   // cu_qp_delta_enabled: diff_cu_qp_delta_depth
        SkipGolomb();                   // pps_cb_qp_offset
        SkipGolomb();                   // pps_cr_qp_offset
        position += 4;                  // slice_chroma_qp_offsets_present, weighted_pred, weighted_bipred, transquant_bypass_enabled
        return Bit() == 1;
    }
}
