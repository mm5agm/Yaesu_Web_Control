using System.Text.Json;

namespace RadioWebControl.DeepCw
{
    /// <summary>The settings file that comes with the model.</summary>
    internal sealed class DeepCwMetadata
    {
        public required string Chars { get; init; }
        public int BlankIndex { get; init; }
        public int ClassCount { get; init; }
        public int SampleRate { get; init; }
        public int FftLength { get; init; }
        public int HopLength { get; init; }
        public int OutputTimeStride { get; init; }
        public int FirstBin { get; init; }
        public int Bins { get; init; }
        public double NoiseQuantile { get; init; }
        public required string InputName { get; init; }
        public required string OutputName { get; init; }

        public static DeepCwMetadata Load(string path)
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            var r = doc.RootElement;
            int Int(string n) => r.GetProperty(n).GetInt32();
            string Str(string n) => r.GetProperty(n).GetString()!;

            if (Str("normalization") != "noise_q90_log1p")
                throw new NotSupportedException("This DeepCW model scales its input in a way this decoder does not know.");

            int rate = Int("sample_rate"), fft = Int("fft_length");
            double binHz = (double)rate / fft;
            int first = (int)Math.Ceiling(r.GetProperty("spectrogram_min_freq_hz").GetDouble() / binHz);
            int last  = (int)Math.Floor(r.GetProperty("spectrogram_max_freq_hz").GetDouble() / binHz);
            if (rate != AudioTo3200.OutputRate || last - first + 1 != Int("spectrogram_frequency_bins"))
                throw new NotSupportedException("This DeepCW model's settings do not match this decoder.");

            return new DeepCwMetadata
            {
                Chars            = string.Concat(r.GetProperty("chars").EnumerateArray().Select(c => c.GetString())),
                BlankIndex       = Int("blank_index"),
                ClassCount       = Int("num_classes"),
                SampleRate       = rate,
                FftLength        = fft,
                HopLength        = Int("hop_length"),
                OutputTimeStride = Int("output_time_stride"),
                FirstBin         = first,
                Bins             = last - first + 1,
                NoiseQuantile    = r.GetProperty("noise_level_quantile").GetDouble(),
                InputName        = Str("onnx_input_name"),
                OutputName       = Str("onnx_output_name"),
            };
        }
    }
}
