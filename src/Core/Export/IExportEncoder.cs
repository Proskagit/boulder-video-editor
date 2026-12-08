using AiVideoEditor.Core.Entities;

namespace AiVideoEditor.Core.Export;

/// <summary>
/// Encodes the finished pictures and sound of an export into the D023 format (<see cref="ExportFormat"/>): MP4, H.264
/// (8-bit 4:2:0, BT.709 limited range) at the quality and libx264 preset of the job's <see cref="ExportEncoding"/>,
/// AAC-LC 48 kHz stereo at its bitrate (D028 Step 13.7; the default is the Phase 8–12 output: CRF 18, medium,
/// 192 kbps), the size and exact frame rate of <see cref="ExportOutput"/>. It knows nothing about composition or audio placement:
/// it receives opaque BGRA canvases (<see cref="Composition.ICompositionRasterizer"/>) and the mixed 48 kHz stereo
/// float PCM (the export's audio source). The backend (ffmpeg) stays behind this interface.
/// </summary>
public interface IExportEncoder
{
    /// <summary>
    /// Starts encoding an export of <paramref name="output"/> with <paramref name="encoding"/> (the job's — the encoder
    /// reads no project) for <paramref name="destinationPath"/>. Nothing is written
    /// to that path until <see cref="IExportEncoding.CompleteAsync"/> succeeds: the encoding goes to temporary files
    /// next to it, which are moved into place (replacing an existing file) only then. ffmpeg missing →
    /// <see cref="ExportException"/> (<see cref="ExportFailure.EncoderUnavailable"/>).
    /// </summary>
    Task<IExportEncoding> StartAsync(ExportOutput output, ExportEncoding encoding, string destinationPath, CancellationToken ct = default);

    /// <summary>As <see cref="StartAsync(ExportOutput, ExportEncoding, string, CancellationToken)"/> with a cover inside the file
    /// (D088 §4); an encoder that writes none ignores it.</summary>
    Task<IExportEncoding> StartAsync(ExportOutput output, ExportEncoding encoding, string destinationPath, byte[]? coverJpeg, CancellationToken ct) =>
        StartAsync(output, encoding, destinationPath, ct);
}

/// <summary>
/// One running encoding. Order: the whole audio first — exactly <see cref="ExportOutput.AudioSampleCount"/> stereo
/// frames through <see cref="WriteAudioAsync"/> (silence included: the track always exists) — then exactly
/// <see cref="ExportOutput.FrameCount"/> canvases through <see cref="WriteFrameAsync"/>, then
/// <see cref="CompleteAsync"/>. Calls come from one thread at a time. A backend failure is an
/// <see cref="ExportException"/> (<see cref="ExportFailure.EncodeFailed"/>; moving the result into place:
/// <see cref="ExportFailure.OutputFailed"/>), cancellation an <see cref="OperationCanceledException"/>; a violated
/// order or count is an <see cref="InvalidOperationException"/>. Disposing without a successful
/// <see cref="CompleteAsync"/> aborts: the backend processes end, the temporary files are deleted and the destination
/// is untouched.
/// </summary>
public interface IExportEncoding : IAsyncDisposable
{
    /// <summary>The next stereo frames of the export's audio (48 kHz, interleaved float, already mixed and clamped —
    /// the encoder changes no gain).</summary>
    ValueTask WriteAudioAsync(ReadOnlyMemory<float> interleaved, CancellationToken ct = default);

    /// <summary>The next canvas: <c>Width × Height</c> BGRA pixels (byte order B, G, R, A; opaque), rows
    /// <paramref name="stride"/> bytes apart, top to bottom. The first frame ends the audio.</summary>
    ValueTask WriteFrameAsync(ReadOnlyMemory<byte> bgra, int stride, CancellationToken ct = default);

    /// <summary>Ends the input, waits for the encoder, checks that it succeeded and moves the result to the destination.</summary>
    Task CompleteAsync(CancellationToken ct = default);

    /// <summary>The video encoding actually used, e.g. "libx264 medium CRF 18", "NVENC p5 CQ 22" (D059 §3; the log, the
    /// progress window).</summary>
    string EncoderDescription => "libx264";

    /// <summary>Whether a hardware encoder (NVENC) encodes the video: its failure is retried with libx264 (D059 §3).</summary>
    bool IsHardware => false;

    /// <summary>Why libx264 encodes although NVENC was chosen (NVENC unavailable here, or the size too large); null otherwise.</summary>
    string? FallbackReason => null;
}
