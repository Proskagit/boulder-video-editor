namespace AiVideoEditor.Core.Highlights;

/// <summary>
/// D082 §3: the sound of a file in windows of <see cref="WindowSeconds"/> — the level (RMS, dB) and the spectral flux (the sum of the
/// rises of the log-magnitude spectrum against the previous window, up to <see cref="FluxMaxHz"/>; the research measured both at
/// 16 kHz, so the bins above 8 kHz are left out at 48 kHz) — fed with the decoder's interleaved stereo samples in any chunks, then
/// reduced to one value per second. Pure, deterministic.
/// </summary>
public sealed class SoundActivity
{
    public const int SampleRate = 48_000;
    public const double WindowSeconds = 0.25;
    public const double FluxMaxHz = 8_000;
    public const int WindowSamples = 12_000;   // 0.25 s at 48 kHz
    public const int FftSize = 16_384;          // the window zero-padded to a power of two
    private const float Floor = 1e-12f;

    private readonly float[] _window = new float[WindowSamples];
    private readonly double[] _hann = new double[WindowSamples];
    private readonly double[] _re = new double[FftSize];
    private readonly double[] _im = new double[FftSize];
    private readonly int _bins = (int)Math.Floor(FluxMaxHz * FftSize / SampleRate) + 1;
    private double[]? _previousLog;
    private int _filled;
    private float _carry = float.NaN;   // a lone left sample whose right one comes in the next chunk

    public List<float> LevelsDb { get; } = new();
    public List<float> Fluxes { get; } = new();

    public SoundActivity()
    {
        for (var i = 0; i < WindowSamples; i++) _hann[i] = 0.5 - 0.5 * Math.Cos(2 * Math.PI * i / WindowSamples);
    }

    /// <summary>Adds <paramref name="count"/> interleaved stereo samples of <paramref name="buffer"/> from <paramref name="offset"/>.</summary>
    public void Add(float[] buffer, int offset, int count) => Add(buffer.AsSpan(offset, count));

    /// <summary>Adds interleaved stereo samples (mixed to mono).</summary>
    public void Add(ReadOnlySpan<float> interleaved)
    {
        var i = 0;
        if (!float.IsNaN(_carry) && interleaved.Length > 0)
        {
            Push((_carry + interleaved[0]) * 0.5f);
            _carry = float.NaN;
            i = 1;
        }
        for (; i + 1 < interleaved.Length; i += 2) Push((interleaved[i] + interleaved[i + 1]) * 0.5f);
        if (i < interleaved.Length) _carry = interleaved[i];
    }

    private void Push(float sample)
    {
        _window[_filled++] = sample;
        if (_filled < WindowSamples) return;
        _filled = 0;
        double energy = 0;
        for (var k = 0; k < WindowSamples; k++)
        {
            energy += (double)_window[k] * _window[k];
            _re[k] = _window[k] * _hann[k];
            _im[k] = 0;
        }
        Array.Clear(_re, WindowSamples, FftSize - WindowSamples);
        Array.Clear(_im, WindowSamples, FftSize - WindowSamples);
        LevelsDb.Add((float)(10 * Math.Log10(energy / WindowSamples + Floor)));
        Fft.Transform(_re, _im);
        var log = new double[_bins];
        for (var b = 0; b < _bins; b++) log[b] = Math.Log(1 + Math.Sqrt(_re[b] * _re[b] + _im[b] * _im[b]));
        double flux = 0;
        if (_previousLog is { } previous)
            for (var b = 0; b < _bins; b++) flux += Math.Max(0, log[b] - previous[b]);
        _previousLog = log;
        Fluxes.Add((float)flux);
    }

    /// <summary>Per second of a file of <paramref name="seconds"/>: the loudest window's level and the mean flux; a second without
    /// any window (no sound, a short tail) gets the quietest level and no flux.</summary>
    public (float[] LevelDb, float[] Flux) PerSecond(int seconds)
    {
        var level = new float[seconds];
        var flux = new float[seconds];
        var counts = new int[seconds];
        Array.Fill(level, float.NaN);
        var perSecond = (int)Math.Round(1 / WindowSeconds);
        for (var w = 0; w < LevelsDb.Count; w++)
        {
            var s = w / perSecond;
            if (s >= seconds) break;
            level[s] = float.IsNaN(level[s]) ? LevelsDb[w] : Math.Max(level[s], LevelsDb[w]);
            flux[s] += Fluxes[w];
            counts[s]++;
        }
        var quiet = LevelsDb.Count > 0 ? LevelsDb.Min() : (float)(10 * Math.Log10(Floor));
        for (var s = 0; s < seconds; s++)
        {
            if (float.IsNaN(level[s])) level[s] = quiet;
            if (counts[s] > 0) flux[s] /= counts[s];
        }
        return (level, flux);
    }
}

/// <summary>An in-place iterative radix-2 FFT (the length a power of two).</summary>
internal static class Fft
{
    public static void Transform(double[] re, double[] im)
    {
        var n = re.Length;
        for (int i = 1, j = 0; i < n; i++)
        {
            var bit = n >> 1;
            for (; (j & bit) != 0; bit >>= 1) j ^= bit;
            j ^= bit;
            if (i < j)
            {
                (re[i], re[j]) = (re[j], re[i]);
                (im[i], im[j]) = (im[j], im[i]);
            }
        }
        for (var len = 2; len <= n; len <<= 1)
        {
            var angle = -2 * Math.PI / len;
            double wr = Math.Cos(angle), wi = Math.Sin(angle);
            for (var i = 0; i < n; i += len)
            {
                double cr = 1, ci = 0;
                for (var k = 0; k < len / 2; k++)
                {
                    int a = i + k, b = i + k + len / 2;
                    var tr = re[b] * cr - im[b] * ci;
                    var ti = re[b] * ci + im[b] * cr;
                    re[b] = re[a] - tr;
                    im[b] = im[a] - ti;
                    re[a] += tr;
                    im[a] += ti;
                    var next = cr * wr - ci * wi;
                    ci = cr * wi + ci * wr;
                    cr = next;
                }
            }
        }
    }
}
