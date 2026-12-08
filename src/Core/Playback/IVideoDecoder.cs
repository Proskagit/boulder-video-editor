using AiVideoEditor.Core.Common;

namespace AiVideoEditor.Core.Playback;

/// <summary>Whether a decoder may use hardware decoding. Hardware is never assumed:
/// <see cref="Auto"/> falls back to software when it is unavailable or fails.</summary>
public enum HardwareDecoding
{
    Auto,
    Disabled,

    /// <summary>D085 §8: software, except a file the decoder inside the app knows the graphics card to decode faster (HEVC in
    /// tiles); then as <see cref="Auto"/>. <c>ffmpeg.exe</c> takes it as <see cref="Disabled"/>.</summary>
    WhereFaster
}

/// <summary>What to decode: one source file's first video stream, starting so that the
/// frame <see cref="SourceFrameSelector"/> picks for <see cref="FirstSamplePoint"/> is
/// included.</summary>
public sealed record VideoDecodeRequest
{
    public required string FilePath { get; init; }

    /// <summary>The file's start time (<c>MediaMetadata.StartTime</c>): origin of source time.</summary>
    public MediaTime StartTime { get; init; }

    /// <summary>Sample point of the first timeline frame that will be shown.</summary>
    public required SourceSamplePoint FirstSamplePoint { get; init; }

    /// <summary>Nominal source rate (<see cref="SourceFrameSelector.NominalRate"/>); sizes the
    /// initial preroll only. Null when unknown.</summary>
    public FrameRate? NominalFrameRate { get; init; }

    /// <summary>Frames larger than this are scaled down, keeping the aspect ratio.</summary>
    public int MaxWidth { get; init; } = 1280;
    public int MaxHeight { get; init; } = 720;

    public HardwareDecoding Hardware { get; init; } = HardwareDecoding.Auto;

    /// <summary>D084 §2 (A′): a background job's decoding (an analysis, a thumbnail, a waveform, a clean-up): its ffmpeg runs below
    /// normal priority, and through <see cref="YieldingDecoders"/> it waits while the Preview plays or seeks. The Preview and the
    /// export never set it.</summary>
    public bool Background { get; init; }

    /// <summary>
    /// The HDR → SDR conversion of D033 §3 for an HDR asset (<see cref="Color.HdrColor.Classify"/>); null decodes by the
    /// SDR path, exactly as before Phase 18. A conversion that can't be set up fails the open (a
    /// <see cref="VideoDecodeException"/>): the picture is never decoded by another path instead.
    /// </summary>
    public Color.HdrConversion? Hdr { get; init; }

    /// <summary>
    /// How the end of the stream is judged (D023). False (playback): the stream simply ends when the decoder's
    /// output ends — a decoder that fails after it delivered frames leaves the last frame held. True (export): the
    /// end is only a normal end if the decoder finished successfully; a decoder process that failed after
    /// delivering frames makes <see cref="IVideoFrameStream.ReadFrameAsync"/> throw
    /// <see cref="VideoDecodeError.DecoderFailed"/> instead of returning the end.
    /// </summary>
    public bool StrictEnd { get; init; }

    /// <summary>How the frames travel from the decoder (D059 E1): the export asks for
    /// <see cref="DecodeTransport.HighThroughput"/>, the Preview keeps <see cref="DecodeTransport.Standard"/>.</summary>
    public DecodeTransport Transport { get; init; } = DecodeTransport.Standard;

    /// <summary>D082 §3: only the key frames are decoded (ffmpeg's <c>-skip_frame nokey</c>) — a sparse, cheap look at a whole file
    /// (a phone writes about one a second). Their timestamps are exact as always; for analyses only, never for showing a picture.</summary>
    public bool KeyframesOnly { get; init; }

    /// <summary>D089: a sped-up clip — only some of its frames are prepared, so decoding is nearly all the work. In the Preview the
    /// graphics card decodes it wherever hardware is allowed at all (turned videos too, as D085 §8's tiles); in the export
    /// (<see cref="StrictEnd"/>) only HEVC in tiles, which the processor decodes many times slower.</summary>
    public bool Skips { get; init; }
}

/// <summary>How a decoder hands its frames to the app (D059 E1). The frames, their order and their timestamps are the same
/// either way; only the throughput differs.</summary>
public enum DecodeTransport
{
    /// <summary>The decoder's standard output (the Preview: reduced frames, low latency).</summary>
    Standard,

    /// <summary>A transport sized for full-resolution frames — ffmpeg on Windows: a named pipe with a large buffer (the
    /// standard output carries about 410 MB/s; a 4K BGRA stream needs 2 GB/s at 60 fps, D059 E1). Where it is unavailable
    /// the decoder uses <see cref="Standard"/>.</summary>
    HighThroughput
}

/// <summary>
/// Decodes source video into <see cref="DecodedFrame"/>s with exact PTS. Which frame a
/// timeline frame shows is decided by <see cref="SourceFrameSelector"/>, never by the decoder.
/// </summary>
public interface IVideoDecoder
{
    /// <summary>
    /// Starts decoding. The returned stream yields frames in presentation order; its first
    /// frame is at or before <see cref="VideoDecodeRequest.FirstSamplePoint"/>, or is the
    /// stream's very first frame (hold-first). Throws <see cref="VideoDecodeException"/>
    /// when that cannot be achieved within the decoder's limits.
    /// </summary>
    Task<IVideoFrameStream> OpenAsync(VideoDecodeRequest request, CancellationToken ct = default);
}

/// <summary>A running decode. Dispose to stop it.</summary>
public interface IVideoFrameStream : IAsyncDisposable
{
    /// <summary>The next frame in presentation order, or null at the end of the stream.</summary>
    ValueTask<DecodedFrame?> ReadFrameAsync(CancellationToken ct = default);
}

/// <summary>D085 §9: a stream that can go forward without preparing the frames between (a sped-up clip shows one of several).</summary>
public interface ISkippingFrameStream : IVideoFrameStream
{
    /// <summary>The frame <see cref="SourceFrameSelector"/> picks for <paramref name="point"/> (null: none). With
    /// <paramref name="keyFrame"/> only the key frame before it — nothing between is decoded. <see cref="IVideoFrameStream.ReadFrameAsync"/>
    /// goes on with the frame after it (D089).</summary>
    ValueTask<DecodedFrame?> ReadAtAsync(SourceSamplePoint point, MediaTime startTime, bool keyFrame, CancellationToken ct = default);

    /// <summary>D089: whether going straight to a frame costs less than reading every frame up to it (the export asks; not for HEVC
    /// in tiles on the processor, where every jump starts its decoding threads anew).</summary>
    bool SkippingPays => true;

    /// <summary>D089: the times of the file's key frames (its own timestamps in 100 ns, ascending); empty — not known.</summary>
    System.Collections.Immutable.ImmutableArray<long> KeyFrames => [];
}

public enum VideoDecodeError
{
    /// <summary>No decoder backend is available (e.g. ffmpeg not found).</summary>
    DecoderUnavailable,
    FileNotFound,
    /// <summary>The frame for the requested position could not be reached within the preroll limit.</summary>
    FrameNotReached,
    /// <summary>The file has no decodable video frames.</summary>
    NoVideo,
    DecoderFailed,
    Timeout
}

/// <summary>A controlled decoder failure for one source; playback treats the segment as offline.</summary>
public sealed class VideoDecodeException : Exception
{
    public VideoDecodeException(VideoDecodeError error, string message, Exception? inner = null)
        : base(message, inner) => Error = error;

    public VideoDecodeError Error { get; }
}
