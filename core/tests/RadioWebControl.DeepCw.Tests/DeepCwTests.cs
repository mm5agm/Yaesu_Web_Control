using System.Text;

namespace RadioWebControl.DeepCw.Tests
{
    public class DeepCwGuardTests
    {
        private static DeepCwCharacter[] Letters(string text, double probability, double from, double every = 0.5)
            => text.Select((c, i) => new DeepCwCharacter(c, false, from + i * every, from + i * every + 0.1, probability)).ToArray();

        private static string Show(DeepCwGuard guard, IEnumerable<DeepCwCharacter> letters)
            => string.Concat(letters.SelectMany(l => guard.Push(new[] { l })).Select(l => l.Character));

        [Fact]
        public void Unsure_letters_are_not_shown()
            => Assert.Equal("", Show(new DeepCwGuard(), Letters("F8B9SHLRITDE", 0.35, 0)));

        [Fact]
        public void Sure_letters_are_all_shown()
            => Assert.Equal("CQDEAA9ZZZ", Show(new DeepCwGuard(), Letters("CQDEAA9ZZZ", 0.99, 0)));

        [Fact]
        public void Weak_copy_about_as_likely_as_measured_at_minus_6_dB_is_shown()
            => Assert.Equal("CQDEAA9ZZZ", Show(new DeepCwGuard(), Letters("CQDEAA9ZZZ", 0.70, 0)));

        [Fact]
        public void A_shaky_first_letter_appears_once_the_rest_prove_it()
        {
            var guard = new DeepCwGuard();
            Assert.Equal("", Show(guard, Letters("C", 0.6, 0)));
            Assert.Equal("CQDE", Show(guard, Letters("QDE", 0.99, 0.5)));
        }

        [Fact]
        public void Noise_letters_long_before_a_station_are_not_shown_with_it()
        {
            var guard = new DeepCwGuard();
            Assert.Equal("", Show(guard, Letters("EE", 0.3, 0)));
            Assert.Equal("CQ", Show(guard, Letters("CQ", 0.99, 30)));
        }

        [Fact]
        public void It_closes_again_when_the_station_goes()
        {
            var guard = new DeepCwGuard();
            Show(guard, Letters("CQDE", 0.99, 0));
            Assert.Equal("", Show(guard, Letters("TE5H", 0.3, 20)));
        }
    }

    public class AudioTo3200Tests
    {
        private static float[] Tone(double hz, int rate, double seconds = 2)
            => Enumerable.Range(0, (int)(rate * seconds)).Select(i => (float)Math.Sin(2 * Math.PI * hz * i / rate)).ToArray();

        // Strength of one tone in 3200 Hz audio, 1.0 for a full-scale sine.
        private static double Level(List<float> audio, double hz)
        {
            double re = 0, im = 0;
            var part = audio.Skip(800).Take(3200).ToArray();
            for (int i = 0; i < part.Length; i++)
            {
                re += part[i] * Math.Cos(2 * Math.PI * hz * i / 3200);
                im += part[i] * Math.Sin(2 * Math.PI * hz * i / 3200);
            }
            return 2 * Math.Sqrt(re * re + im * im) / part.Length;
        }

        private static List<float> Run(double hz, int rate, double pitch)
        {
            var output = new List<float>();
            var r = new AudioTo3200(rate, pitch);
            var tone = Tone(hz, rate);
            for (int i = 0; i < tone.Length; i += rate / 100) r.Process(tone.AsSpan(i, rate / 100), output);
            return output;
        }

        [Theory]
        [InlineData(48000)]
        [InlineData(16000)]
        [InlineData(8000)]
        public void A_tone_comes_through_at_the_same_pitch_and_level(int rate)
        {
            var output = Run(700, rate, 700);
            Assert.InRange(output.Count, 6395, 6405);
            Assert.InRange(Level(output, 700), 0.97, 1.03);
        }

        [Theory]
        [InlineData(48000)]
        [InlineData(8000)]
        public void A_tone_too_high_for_3200_Hz_does_not_fold_back_onto_the_cw(int rate)
            => Assert.True(Level(Run(2500, rate, 700), 700) < 0.003);

        [Theory]
        [InlineData(350)]
        [InlineData(1300)]
        public void A_pitch_the_model_cannot_hear_is_moved_to_800_Hz(double pitch)
            => Assert.InRange(Level(Run(pitch, 48000, pitch), 800), 0.95, 1.05);
    }

    /// <summary>With the real model, which the build puts beside the tests.</summary>
    public class DeepCwModelTests
    {
        private static string Model => DeepCwReader.DefaultModelPath;
        internal const string Sent = "CQ CQ DE AA9ZZZ AA9ZZZ K";

        private static (string Raw, string Shown) Read(float[] audio, int rate, double pitch)
        {
            using var decoder = new DeepCwDecoder(Model, rate, pitch);
            return Read(decoder, audio, rate);
        }

        private static (string Raw, string Shown) Read(DeepCwDecoder decoder, float[] audio, int rate)
        {
            var guard = new DeepCwGuard();
            StringBuilder raw = new(), shown = new();
            void Add(IReadOnlyList<DeepCwCharacter> letters)
            {
                foreach (var l in letters) raw.Append(l.SpaceBefore ? " " : "").Append(l.Character);
                foreach (var l in guard.Push(letters)) shown.Append(l.SpaceBefore ? " " : "").Append(l.Character);
            }
            for (int i = 0; i < audio.Length; i += rate / 100)
                Add(decoder.Process(audio.AsSpan(i, Math.Min(rate / 100, audio.Length - i))));
            Add(decoder.Flush());
            return (raw.ToString().Trim(), shown.ToString().Trim());
        }

        internal static float[] Morse(string text, double hz, int rate, double noise = 0.02, int wpm = 20)
        {
            var codes = new Dictionary<char, string>
            {
                ['C'] = "-.-.", ['Q'] = "--.-", ['D'] = "-..", ['E'] = ".", ['A'] = ".-", ['9'] = "----.", ['Z'] = "--..", ['K'] = "-.-",
            };
            int dit = (int)(rate * 1.2 / wpm);
            var key = new List<bool>(new bool[rate]);
            foreach (char c in text)
            {
                if (c == ' ') { key.AddRange(new bool[4 * dit]); continue; }
                foreach (char e in codes[c]) { key.AddRange(Enumerable.Repeat(true, e == '-' ? 3 * dit : dit)); key.AddRange(new bool[dit]); }
                key.AddRange(new bool[2 * dit]);
            }
            key.AddRange(new bool[2 * rate]);
            var random = new Random(1);
            double level = 0;
            return key.Select((on, i) =>
            {
                level += ((on ? 1 : 0) - level) * (1.0 / (0.002 * rate));
                return (float)(0.3 * level * Math.Sin(2 * Math.PI * hz * i / rate) + noise * (random.NextDouble() - 0.5));
            }).ToArray();
        }

        [Fact]
        public void Clean_morse_is_read() => Assert.Equal(Sent, Read(Morse(Sent, 700, 48000), 48000, 700).Shown);

        // At this speed the model reads every letter but puts spaces inside the
        // words; SlowSpacing takes them out, once it has six letters to judge by.
        [Fact]
        public void Slow_morse_is_read()
        {
            string shown = Read(Morse(Sent, 700, 8000, wpm: 8), 8000, 700).Shown;
            Assert.Equal(Sent.Replace(" ", ""), shown.Replace(" ", ""));
            Assert.EndsWith("DE AA9ZZZ AA9ZZZ K", shown);
        }

        [Fact]
        public void Morse_at_a_pitch_outside_the_models_range_is_read()
            => Assert.Equal(Sent, Read(Morse(Sent, 350, 48000), 48000, 350).Shown);

        [Fact]
        public void It_starts_afresh_after_a_flush()
        {
            using var decoder = new DeepCwDecoder(Model, 8000, 700);
            var audio = Morse(Sent, 700, 8000);
            Assert.Equal(Sent, Read(decoder, audio, 8000).Shown);
            Assert.Equal(Sent, Read(decoder, audio, 8000).Shown);
        }

        [Fact]
        public void Stopping_at_once_is_harmless()
        {
            using var decoder = new DeepCwDecoder(Model, 48000, 700);
            Assert.Empty(decoder.Flush());
            decoder.Process(new float[480]);
            Assert.Empty(decoder.Flush());
        }

        [Fact]
        public void A_recording_of_an_empty_band_prints_nothing()
        {
            var bytes = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "empty-15m-8k.wav"));
            var audio = new float[(bytes.Length - 44) / 2];
            for (int i = 0; i < audio.Length; i++) audio[i] = BitConverter.ToInt16(bytes, 44 + i * 2) / 32768f;
            Assert.Equal("", Read(audio, 8000, 700).Shown);
        }

        [Fact]
        public void Hiss_prints_nothing()
        {
            var random = new Random(5);
            var audio = Enumerable.Range(0, 8000 * 90).Select(_ => (float)(0.1 * (random.NextDouble() + random.NextDouble() + random.NextDouble() - 1.5))).ToArray();
            Assert.Equal("", Read(audio, 8000, 700).Shown);
        }
    }
}
