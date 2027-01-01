using NAudio.Dsp;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace CwCompare;

internal static class AudioFile
{
    public const int Rate = 48000;

    /// <summary>A recording as 48 kHz mono, which is what the apps give the decoders.</summary>
    public static float[] Read(string path, int maxSeconds = 1800)
    {
        using var reader = new WaveFileReader(path);
        ISampleProvider s = reader.ToSampleProvider();
        int channels = s.WaveFormat.Channels;
        if (s.WaveFormat.SampleRate != Rate) s = new WdlResamplingSampleProvider(s, Rate);
        var all = new List<float>();
        var buffer = new float[Rate * channels];
        for (int n; all.Count < maxSeconds * Rate && (n = s.Read(buffer, 0, buffer.Length)) > 0;)
            for (int i = 0; i + channels <= n; i += channels)
            {
                float sum = 0;
                for (int c = 0; c < channels; c++) sum += buffer[i + c];
                all.Add(sum / channels);
            }
        return all.ToArray();
    }

    /// <summary>The strongest tone between 350 and 1050 Hz.</summary>
    public static double FindPitch(float[] audio)
    {
        const int n = 4800, decimate = 8;           // 0.1 s blocks, 10 Hz steps
        double best = 0, pitch = 600;
        int stride = Math.Max(n, audio.Length / 600 / n * n);
        for (int hz = 350; hz <= 1050; hz += 10)
        {
            double power = 0;
            for (int start = 0; start + n <= audio.Length; start += stride)
            {
                double re = 0, im = 0;
                for (int i = 0; i < n; i += decimate)
                {
                    double a = 2 * Math.PI * hz * i / Rate;
                    re += audio[start + i] * Math.Cos(a);
                    im += audio[start + i] * Math.Sin(a);
                }
                power += re * re + im * im;
            }
            if (power > best) { best = power; pitch = hz; }
        }
        return pitch;
    }

    /// <summary>
    /// Bury a clean recording in hiss, through a filter about 500 Hz wide. The
    /// figure is the key-down level against the hiss in 500 Hz.
    /// </summary>
    public static void AddNoise(float[] audio, double db, double pitch)
    {
        var levels = new List<double>();
        for (int i = 0; i + 480 <= audio.Length; i += 480)
        {
            double sum = 0;
            for (int k = i; k < i + 480; k++) sum += audio[k] * (double)audio[k];
            levels.Add(Math.Sqrt(sum / 480));
        }
        levels.Sort();
        double mark = levels[(int)(0.9 * (levels.Count - 1))];
        double sigma = mark / Math.Pow(10, db / 20) * Math.Sqrt(Rate / 2.0 / 500.0);

        var random = new Random(20260827);          // the same hiss every time
        float lo = (float)Math.Max(100, pitch - 250), hi = (float)pitch + 250;
        var filters = new[] { 0.54f, 1.31f }.SelectMany(q => new[]
            { BiQuadFilter.HighPassFilter(Rate, lo, q), BiQuadFilter.LowPassFilter(Rate, hi, q) }).ToArray();
        float peak = 1e-9f;
        for (int i = 0; i < audio.Length; i++)
        {
            double g = Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble());
            float x = (float)(audio[i] + g * sigma);
            foreach (var f in filters) x = f.Transform(x);
            audio[i] = x;
            peak = Math.Max(peak, Math.Abs(x));
        }
        for (int i = 0; i < audio.Length; i++) audio[i] *= 0.7f / peak;
    }

    public static byte[] ToWav(float[] audio)
    {
        using var memory = new MemoryStream();
        using (var writer = new WaveFileWriter(memory, new WaveFormat(Rate, 16, 1)))
            writer.WriteSamples(audio, 0, audio.Length);
        return memory.ToArray();
    }
}
