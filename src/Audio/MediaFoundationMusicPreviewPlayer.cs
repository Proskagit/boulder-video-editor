using AiVideoEditor.Core.Music;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace AiVideoEditor.Audio;

/// <summary>
/// D086: <see cref="IMusicPreviewPlayer"/> on Windows Media Foundation (NAudio's <see cref="MediaFoundationReader"/> reads the
/// catalogue's MP3 stream link over HTTP as it plays, nothing written to disk) and WASAPI shared mode on the default device — its own
/// output, apart from the timeline's player (the suggestions' window is modal: the timeline does not play meanwhile).
/// </summary>
public sealed class MediaFoundationMusicPreviewPlayer : IMusicPreviewPlayer
{
    private readonly object _gate = new();
    private readonly ILogger _logger;
    private MediaFoundationReader? _reader;
    private NAudio.Wave.SampleProviders.VolumeSampleProvider? _volume;
    private double _level = 0.7;
    private WasapiOut? _output;
    private int _generation;

    public MediaFoundationMusicPreviewPlayer(ILogger<MediaFoundationMusicPreviewPlayer>? logger = null) =>
        _logger = (ILogger?)logger ?? NullLogger.Instance;

    public string? Playing { get; private set; }

    public double Volume
    {
        get => _level;
        set
        {
            _level = Math.Clamp(double.IsFinite(value) ? value : 0.7, 0, 1);
            lock (_gate) if (_volume is not null) _volume.Volume = (float)_level;
        }
    }

    public event EventHandler? Stopped;

    public TimeSpan Position
    {
        get
        {
            lock (_gate)
            {
                try { return _reader?.CurrentTime ?? TimeSpan.Zero; }
                catch (Exception) { return TimeSpan.Zero; }
            }
        }
    }

    public TimeSpan Length
    {
        get
        {
            lock (_gate)
            {
                try { return _reader?.TotalTime ?? TimeSpan.Zero; }
                catch (Exception) { return TimeSpan.Zero; }
            }
        }
    }

    public void Seek(TimeSpan position)
    {
        lock (_gate)
        {
            if (_reader is null) return;
            try
            {
                var total = _reader.TotalTime;
                _reader.CurrentTime = position < TimeSpan.Zero ? TimeSpan.Zero : position > total ? total : position;
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Music: seeking the preview failed.");
            }
        }
    }

    public Task<float[]> PeaksAsync(string streamUrl, int count, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(streamUrl);
        if (count <= 0) throw new ArgumentOutOfRangeException(nameof(count));
        return Task.Run(() =>
        {
            try
            {
                using var reader = new MediaFoundationReader(streamUrl);
                var samples = reader.ToSampleProvider();
                var channels = reader.WaveFormat.Channels;
                var total = Math.Max(1, (long)(reader.TotalTime.TotalSeconds * reader.WaveFormat.SampleRate) * channels);
                var peaks = new float[count];
                var buffer = new float[reader.WaveFormat.SampleRate * channels];
                long at = 0;
                int read;
                while ((read = samples.Read(buffer, 0, buffer.Length)) > 0)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    for (var i = 0; i < read; i++)
                    {
                        var bucket = (int)Math.Min(count - 1, (at + i) * count / total);
                        var v = Math.Abs(buffer[i]);
                        if (v > peaks[bucket]) peaks[bucket] = v;
                    }
                    at += read;
                }
                return peaks;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Music: the outline of {Url} can't be read.", streamUrl);
                throw new MusicCatalogException(MusicCatalogFailure.Offline, "The track's outline can't be read.", ex);
            }
        }, cancellationToken);
    }

    public async Task PlayAsync(string streamUrl, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(streamUrl);
        Stop();
        int generation;
        lock (_gate) generation = ++_generation;

        MediaFoundationReader reader;
        try
        {
            // Opening reads the stream's head over the network — off the caller's thread.
            reader = await Task.Run(() => new MediaFoundationReader(streamUrl), cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Music: the stream {Url} can't be opened.", streamUrl);
            throw new MusicCatalogException(MusicCatalogFailure.Offline, "The track's stream can't be opened.", ex);
        }

        WasapiOut? output = null;
        lock (_gate)
        {
            if (generation != _generation || cancellationToken.IsCancellationRequested)
            {
                reader.Dispose();   // another track asked for meanwhile, or the window closed
                cancellationToken.ThrowIfCancellationRequested();
                return;
            }
            try
            {
                output = new WasapiOut(AudioClientShareMode.Shared, useEventSync: true, latency: 200);
                var volume = new NAudio.Wave.SampleProviders.VolumeSampleProvider(reader.ToSampleProvider()) { Volume = (float)_level };
                output.Init(volume);
                _volume = volume;
                output.PlaybackStopped += (_, e) => OnStopped(generation, e.Exception);
                output.Play();
            }
            catch (Exception ex)
            {
                _volume = null;
                output?.Dispose();
                reader.Dispose();
                _logger.LogWarning(ex, "Music: no sound device started.");
                throw new MusicCatalogException(MusicCatalogFailure.Refused, "No sound device started.", ex);
            }
            (_reader, _output, Playing) = (reader, output, streamUrl);
        }
    }

    public void Stop()
    {
        WasapiOut? output;
        MediaFoundationReader? reader;
        bool was;
        lock (_gate)
        {
            _generation++;
            (output, reader, was) = (_output, _reader, Playing is not null);
            (_output, _reader, Playing, _volume) = (null, null, null, null);
        }
        try
        {
            output?.Stop();
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Music: stopping the preview failed.");
        }
        output?.Dispose();
        reader?.Dispose();
        if (was) Stopped?.Invoke(this, EventArgs.Empty);
    }

    private void OnStopped(int generation, Exception? failure)
    {
        if (failure is not null) _logger.LogWarning(failure, "Music: the preview stopped with a failure.");
        WasapiOut? output;
        MediaFoundationReader? reader;
        lock (_gate)
        {
            if (generation != _generation) return;   // stopped by Stop() or replaced — handled there
            (output, reader) = (_output, _reader);
            (_output, _reader, Playing, _volume) = (null, null, null, null);
        }
        Stopped?.Invoke(this, EventArgs.Empty);
        // This is the output's own thread: disposing here would wait for itself when the device was lost while playing.
        _ = Task.Run(() =>
        {
            try
            {
                output?.Dispose();
                reader?.Dispose();
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Music: releasing the stopped preview failed.");
            }
        });
    }

    public void Dispose() => Stop();
}
