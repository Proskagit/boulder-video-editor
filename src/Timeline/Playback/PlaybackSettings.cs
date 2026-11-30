using AiVideoEditor.Core.Playback;

namespace AiVideoEditor.Timeline.Playback;

public sealed class PlaybackSettings
{
    /// <summary>Decoded frames kept ahead per clip.</summary>
    public int BufferFrames { get; init; } = 8;

    /// <summary>D084 §2 (A): while playing, how far ahead a clip's new decoder starts when its size changes (a followed clip at the
    /// start of playing): a decoder opens in ≈ 0.5–1 s (two at once, beside the old ones: up to 1.8 s measured), the old one shows the
    /// frames until then.</summary>
    public TimeSpan HandoverLead { get; init; } = TimeSpan.FromSeconds(1.5);

    /// <summary>How long before a picture change the next clip starts decoding.</summary>
    public TimeSpan PrefetchWindow { get; init; } = TimeSpan.FromSeconds(1);

    public int MaxWidth { get; init; } = 1280;
    public int MaxHeight { get; init; } = 720;
    public HardwareDecoding Hardware { get; init; } = HardwareDecoding.Auto;

    /// <summary>D084 §2 (A): the decoding of a picture opened while paused (a click, a seek, an edit's new clip): software by default —
    /// a hardware decoder's context costs 50–180 ms per open (measured: a paused seek 672 → 562 ms). Playing starts hardware
    /// decoders ahead (<see cref="HandoverLead"/>) while the paused ones stand in.</summary>
    public HardwareDecoding PausedHardware { get; init; } = HardwareDecoding.Disabled;

    /// <summary>D085 §5: Play keeps the decoders a pause opened, whatever their decoding (the decoder inside the app: a paused one
    /// on the graphics card plays on; a new one while playing decodes as <see cref="Hardware"/> says). False: Play hands them over
    /// (D084 §2, for ffmpeg.exe).</summary>
    public bool KeepDecodersOnPlay { get; init; }

    /// <summary>D085 §5: while paused, how long the position must rest before its audio is prepared (a drag seeks dozens of times
    /// a second; each audio pipeline starts decoders). Zero: at every seek, as before. Play prepares it at once.</summary>
    public TimeSpan PausedAudioDelay { get; init; }

    /// <summary>Decoded audio kept ahead per clip.</summary>
    public TimeSpan AudioBuffer { get; init; } = TimeSpan.FromSeconds(1);

    /// <summary>How far ahead of the mix position audio clips start decoding.</summary>
    public TimeSpan AudioLookahead { get; init; } = TimeSpan.FromSeconds(2);

    /// <summary>While scrubbing (D057 §7.4): how long a waiting seek leaves the previous seek's finished picture to be shown
    /// when no Update starts it first (normally the Preview's next Update does).</summary>
    public TimeSpan InterimPictureGrace { get; init; } = TimeSpan.FromMilliseconds(40);
}
