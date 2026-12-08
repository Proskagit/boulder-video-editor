using AiVideoEditor.Core.Audio;
using AiVideoEditor.Core.Subtitles;

namespace AiVideoEditor.Media.Audio;

/// <summary>D087 amendments 2–3 (the subtitles and the ducking): the detector's memory fades in a long noise (a river: after a minute loud speech scored 0.2, a newly
/// opened one gave 0.99). So two listen, each begun anew every 10 s, half of that apart: one always remembers the last 5 s.</summary>
internal sealed class FreshDetector(ISpeechModel detector) : IDisposable
{
    internal const int Life = 10 * SpeechRules.SampleRate;

    private readonly ISpeechModelStream[] _streams = [detector.Open(), detector.Open()];
    private readonly int _windows = Life / detector.WindowSamples / 2 * 2;
    private int _at;

    public float Process(ReadOnlySpan<float> window)
    {
        var best = 0f;
        for (var i = 0; i < _streams.Length; i++)
        {
            if (_at > 0 && (_at + i * _windows / 2) % _windows == 0)
            {
                _streams[i].Dispose();
                _streams[i] = detector.Open();
            }
            best = Math.Max(best, _streams[i].Process(window));
        }
        _at++;
        return best;
    }

    public void Dispose()
    {
        foreach (var stream in _streams) stream.Dispose();
    }
}
