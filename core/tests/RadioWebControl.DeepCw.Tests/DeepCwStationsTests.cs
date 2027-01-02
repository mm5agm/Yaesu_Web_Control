namespace RadioWebControl.DeepCw.Tests
{
    /// <summary>One station, sending one sure letter for every second it is given.</summary>
    internal sealed class FakeStations : IDeepCwStations
    {
        public Action? OnProcess;
        public int Seconds, Restarts, Disposed;
        public int Count = 1;
        private int _first = 1;
        public int Max { get; set; } = 24;
        public IReadOnlyList<StationTone> Stations
            => Enumerable.Range(_first, Math.Min(Count, Max)).Select(i => new StationTone(i, 400 + 100 * (i - _first), 20)).ToArray();
        public IReadOnlyList<StationLetter> Process(ReadOnlySpan<float> samples)
        {
            OnProcess?.Invoke();
            int s = Interlocked.Increment(ref Seconds);
            return Stations.Select(t => new StationLetter(t.Station, new DeepCwCharacter("CQ"[s % 2], false, s, s + 0.1, 0.99))).ToArray();
        }
        public void Restart() { _first += 100; Interlocked.Increment(ref Restarts); }
        public void Dispose() => Interlocked.Increment(ref Disposed);
    }

    public class CwStationLinesTests
    {
        private readonly CwStationLines _lines = new();

        private static StationTone[] At(params (int Track, double Hz)[] t) => t.Select(x => new StationTone(x.Track, x.Hz, 12)).ToArray();

        // At 20 wpm: a dit is 60 ms. Returns the time of the last letter's end.
        private static List<StationLetter> Sent(int track, string text, double from = 1, double dit = 0.06)
        {
            var letters = new List<StationLetter>();
            bool space = false;
            foreach (char c in text)
            {
                if (c == ' ') { space = true; continue; }
                from += (SlowSpacing.Lengths[c] + (space ? 7 : 3)) * dit;
                letters.Add(new(track, new DeepCwCharacter(c, space, from, from + 0.03, 0.99)));
                space = false;
            }
            return letters;
        }

        [Fact]
        public void Each_station_has_a_line_lowest_tone_first()
        {
            _lines.Update([.. Sent(1, "CQ TEST"), .. Sent(2, "DE AA9ZZZ")], At((1, 900), (2, 500)), 0);
            Assert.Equal(new[] { "DE AA9ZZZ", "CQ TEST" }, _lines.List().Select(s => s.Text));
        }

        [Theory]
        [InlineData(0.06, 20)]
        [InlineData(0.04, 30)]
        public void The_speed_is_worked_out_from_the_letters(double dit, int wpm)
        {
            _lines.Update(Sent(1, "CQ CQ DE AA9ZZZ AA9ZZZ K", dit: dit), At((1, 700)), 0);
            Assert.Equal(wpm, _lines.List().Single().Wpm);
        }

        [Fact]
        public void A_line_is_kept_back_until_it_makes_sense_and_then_stays()
        {
            _lines.Update(Sent(1, "EE TSE I"), At((1, 700)), 0);
            Assert.Empty(_lines.List());
            _lines.Update(Sent(1, " AA9ZZZ", 20), At((1, 700)), 1000);
            Assert.Equal("EE TSE I AA9ZZZ", _lines.List().Single().Text);
            for (int i = 0; i < 80; i++) _lines.Update(Sent(1, "EEEE", 40 + i * 10), At((1, 700)), 2000);
            Assert.DoesNotContain("AA9ZZZ", _lines.List().Single().Text);
        }

        [Fact]
        public void Sending_is_from_the_last_letter_and_the_strength_is_held_after_it()
        {
            _lines.Update(Sent(1, "CQ"), [new(1, 700, 15)], 0);
            _lines.Update([], [new(1, 700, 16)], 3000);
            Assert.Equal((true, 16), (_lines.List().Single().Sending, _lines.List().Single().SnrDb));
            _lines.Update([], [new(1, 700, 4)], 5000);
            Assert.Equal((false, false, 16), (_lines.List().Single().Sending, _lines.List().Single().Quiet, _lines.List().Single().SnrDb));
        }

        [Fact]
        public void An_old_line_is_not_shown_however_long_since_the_last_update()
        {
            _lines.Update(Sent(1, "CQ DE AA9ZZZ"), At((1, 700)), 0);
            _lines.AllQuiet();
            Assert.Single(_lines.List(60_000));
            Assert.Empty(_lines.List(120_000));
        }

        // The first three are real lines from 20 m, 2027-01-02: the edges of
        // strong signals. The rest are what a station sends.
        [Theory]
        [InlineData("SSWRIIN TU KRR SL TN DE EE S", false)]
        [InlineData("/ CT IHS DS C 5CRB S IHS E 7 TSSTHN ST H 5NND EE/ED H H D R WI E5HI I ESS E", false)]
        [InlineData("E B HRI ES SLEE EF H", false)]
        [InlineData("T E5HI", false)]
        [InlineData("E5HI TU E5HI", true)]
        [InlineData("NAME NAME", false)]
        [InlineData("UR NAME ES QTH", true)]
        [InlineData("S CQCQ", true)]
        [InlineData("TEST", true)]
        [InlineData("5NN132", true)]
        [InlineData("DA7GVR A7", true)]
        [InlineData("2E0AAA", true)]
        [InlineData("E EA8/AA9ZZZ/P", true)]
        public void What_makes_sense(string text, bool sense) => Assert.Equal(sense, CwSense.Any(text));

        [Fact]
        public void A_station_that_comes_back_carries_on_its_line()
        {
            _lines.Update(Sent(1, "AA9ZZZ KN"), At((1, 700)), 0);
            int id = _lines.List().Single().Id;
            _lines.Update([], At(), 30_000);
            Assert.True(_lines.List().Single().Quiet);
            _lines.Update(Sent(7, "R TU"), At((7, 712)), 60_000);
            var line = Assert.Single(_lines.List());
            Assert.Equal((id, "AA9ZZZ KN R TU", false), (line.Id, line.Text, line.Quiet));
        }

        [Fact]
        public void A_station_somewhere_else_gets_its_own_line()
        {
            _lines.Update(Sent(1, "AA9ZZZ KN"), At((1, 700)), 0);
            _lines.Update(Sent(7, "CQ CQ"), At((7, 760)), 30_000);
            Assert.Equal(2, _lines.List().Select(l => l.Id).Distinct().Count());
        }

        [Fact]
        public void A_silent_station_goes_in_the_end_and_a_scrap_sooner()
        {
            _lines.Update([.. Sent(1, "CQ DE AA9ZZZ"), .. Sent(2, "TEE")], At((1, 700), (2, 900)), 0);
            _lines.Update([], At(), 30_000);
            Assert.Equal("CQ DE AA9ZZZ", _lines.List().Single().Text);
            _lines.Update([], At(), 100_000);
            Assert.Empty(_lines.List());
        }

        [Fact]
        public void Only_the_last_part_of_a_long_text_is_kept()
        {
            for (int i = 0; i < 100; i++) _lines.Update(Sent(1, "TEST5", i * 10), At((1, 700)), 0);
            Assert.Equal(CwStationLines.MostText, _lines.List().Single().Text.Length);
        }
    }

    public class DeepCwStationsReaderTests
    {
        private readonly FakeSource _source = new(1000);
        private readonly FakeStations _decoder = new();
        private double _ms;

        private DeepCwStationsReader Reader(Func<IDeepCwStations>? open = null, StationsWork work = StationsWork.Open)
            => new(_source, work, open ?? (() => _decoder), () => Volatile.Read(ref _ms));

        private static void Until(Func<bool> done) => Assert.True(SpinWait.SpinUntil(done, 10_000), "timed out");

        private void Seconds(int n)
        {
            for (int i = 0; i < n; i++)
            {
                int before = Volatile.Read(ref _decoder.Seconds);
                _source.Send(new float[1000]);
                Until(() => Volatile.Read(ref _decoder.Seconds) > before);
            }
        }

        [Fact]
        public void Stations_come_out_and_stopping_lets_go_of_the_audio()
        {
            var reader = Reader();
            reader.Start();
            Seconds(4);
            Until(() => reader.List.Stations.Count == 1);
            reader.Stop();
            Assert.False(_source.Listening);
            Assert.Null(reader.Problem);
        }

        [Fact]
        public void A_decoder_that_will_not_load_is_a_problem_not_a_crash()
        {
            var reader = Reader(() => throw new InvalidOperationException("no engine"));
            reader.Start();
            Until(() => reader.Problem != null);
            Assert.Contains("no engine", reader.Problem);
            reader.Stop();
        }

        [Fact]
        public void A_restart_empties_the_list_at_once_and_begins_again()
        {
            var reader = Reader();
            reader.Start();
            Seconds(4);
            Until(() => reader.List.Stations.Count == 1);
            int id = reader.List.Stations[0].Id;
            reader.Restart();
            Assert.Empty(reader.List.Stations);
            Seconds(4);
            Until(() => reader.List.Stations.Count == 1);
            Assert.Equal(1, _decoder.Restarts);
            Assert.NotEqual(id, reader.List.Stations[0].Id);
            reader.Stop();
        }

        [Fact]
        public void A_slow_computer_follows_fewer_and_says_so()
        {
            _decoder.Count = 20;
            _decoder.OnProcess = () => Volatile.Write(ref _ms, _ms + 50 * _decoder.Stations.Count);   // a full core at 20
            var reader = Reader();
            reader.Start();
            for (int i = 0; i < 60; i++) { reader.NotePoll(); Seconds(1); }
            Assert.InRange(_decoder.Max, 8, 14);
            Until(() => reader.List.Limited);
            reader.Stop();
        }

        [Fact]
        public void In_the_background_it_takes_less_and_stops_if_even_that_is_too_much_until_opened()
        {
            _decoder.Count = 20;
            _decoder.OnProcess = () => Volatile.Write(ref _ms, _ms + 500);          // half a core, whatever it does
            var reader = Reader(work: StationsWork.Background);
            reader.Start();
            Assert.False(SpinWait.SpinUntil(() => { reader.NotePoll(); _source.Send(new float[1000]); Thread.Sleep(1); return _decoder.Seconds > 150; }, 3000));
            int stopped = _decoder.Seconds;
            Assert.Equal(2, _decoder.Max);
            reader.Work(StationsWork.Open);
            Seconds(1);
            Assert.Equal(24, _decoder.Max);
            Assert.True(_decoder.Seconds > stopped);
            reader.Stop();
        }

        [Fact]
        public void It_rests_when_nobody_has_looked_for_a_while()
        {
            var reader = Reader();
            reader.Start();
            Seconds(1);
            Volatile.Write(ref _ms, 4 * 60_000);
            _source.Send(new float[1000]);
            Thread.Sleep(100);
            Assert.Equal(1, _decoder.Seconds);
            reader.NotePoll();
            Seconds(1);
            Assert.Equal(1, _decoder.Restarts);
            reader.Stop();
        }
    }

    // The real model, on a band we made up.
    public class DeepCwStationsModelTests
    {
        private static readonly string Model = DeepCwReader.DefaultModelPath;

        private static IReadOnlyDictionary<int, (double Hz, string Text)> Read(float[] audio, int rate)
        {
            using var decoder = new DeepCwStations(Model, rate);
            var hz = new Dictionary<int, double>();
            var text = new Dictionary<int, string>();
            for (int i = 0; i < audio.Length; i += rate / 50)
            {
                foreach (var (station, c) in decoder.Process(audio.AsSpan(i, Math.Min(rate / 50, audio.Length - i))))
                    text[station] = text.GetValueOrDefault(station, "") + (c.SpaceBefore ? " " : "") + c.Character;
                foreach (var s in decoder.Stations) hz[s.Station] = s.ToneHz;
            }
            return text.ToDictionary(t => t.Key, t => (hz[t.Key], t.Value.Trim()));
        }

        [Theory]
        [InlineData(48000)]
        [InlineData(44100)]
        [InlineData(8000)]
        public void Three_stations_at_once_are_each_read(int rate)
        {
            var sent = new[] { ("CQ CQ DE AA9ZZZ AA9ZZZ K", 450.0, 18), ("CQ DE AA9CAE AA9CAE K CQ DE AA9CAE K", 1200.0, 28), ("DE AA9DKQ AA9DKQ AA9DKQ K", 2600.0, 24) };
            var parts = sent.Select(s => DeepCwModelTests.Morse(s.Item1, s.Item2, rate, noise: 0.02, wpm: s.Item3)).ToArray();
            var audio = new float[parts.Max(p => p.Length) + 3 * rate];
            var hiss = new Random(3);
            for (int i = 0; i < audio.Length; i++) audio[i] = 0.02f * (hiss.NextSingle() - 0.5f);
            foreach (var p in parts) for (int i = 0; i < p.Length; i++) audio[i] += p[i] / 3;

            var read = Read(audio, rate).Values.OrderBy(r => r.Hz).ToArray();
            Assert.Equal(3, read.Length);
            Assert.All(read.Zip(sent), r => Assert.InRange(r.First.Hz - r.Second.Item2, -6, 6));
            Assert.Contains("AA9ZZZ", read[0].Text);
            Assert.Contains("AA9CAE", read[1].Text);
            Assert.Contains("AA9DKQ", read[2].Text);
        }

        [Fact]
        public void Hiss_and_a_steady_carrier_give_no_stations()
        {
            var random = new Random(5);
            var audio = Enumerable.Range(0, 8000 * 60).Select(i => (float)(0.1 * (random.NextDouble() + random.NextDouble() + random.NextDouble() - 1.5)
                                                                           + 0.1 * Math.Sin(2 * Math.PI * 900 * i / 8000.0))).ToArray();
            Assert.Empty(Read(audio, 8000));
        }

        [Fact]
        public void A_recording_of_an_empty_band_gives_no_stations()
        {
            var bytes = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "empty-15m-8k.wav"));
            var audio = new float[(bytes.Length - 44) / 2];
            for (int i = 0; i < audio.Length; i++) audio[i] = BitConverter.ToInt16(bytes, 44 + i * 2) / 32768f;
            Assert.Empty(Read(audio, 8000));
        }

        [Fact]
        public void Lowering_the_most_drops_the_weakest()
        {
            const int rate = 8000;
            var loud = DeepCwModelTests.Morse("CQ CQ CQ CQ CQ CQ", 500, rate);
            var soft = DeepCwModelTests.Morse("DE AA9ZZZ AA9ZZZ", 1500, rate);
            var audio = loud.Select((v, i) => v + (i < soft.Length ? soft[i] * 0.2f : 0)).ToArray();
            using var decoder = new DeepCwStations(Model, rate);
            decoder.Process(audio.AsSpan(0, 8 * rate));
            Assert.Equal(2, decoder.Stations.Count);
            decoder.Max = 1;
            decoder.Process(audio.AsSpan(8 * rate, 2 * rate));
            Assert.InRange(decoder.Stations.Single().ToneHz, 490, 510);
        }
    }
}
