namespace AiVideoEditor.Core.Music;

/// <summary>
/// D086: listening to a suggested track — played straight from the catalogue's stream link, never stored (Jamendo's terms: no offline
/// copy of what is only listened to). One track at a time: playing another stops the first.
/// </summary>
public interface IMusicPreviewPlayer : IDisposable
{
    /// <summary>The stream link playing now, or null.</summary>
    string? Playing { get; }

    /// <summary>The listening's volume 0 … 1 (applies at once, also to what plays).</summary>
    double Volume { get; set; }

    /// <summary>Starts <paramref name="streamUrl"/> (stopping what plays). Throws <see cref="MusicCatalogException"/> when the stream
    /// can't be opened (<see cref="MusicCatalogFailure.Offline"/>) or no sound device starts (<see cref="MusicCatalogFailure.Refused"/>).
    /// </summary>
    Task PlayAsync(string streamUrl, CancellationToken cancellationToken);

    /// <summary>Stops playing (nothing when nothing plays).</summary>
    void Stop();

    /// <summary>Playing stopped — by <see cref="Stop"/>, at the track's end or by a failure. Raised on any thread.</summary>
    event EventHandler? Stopped;
}
