using RadioWebControl.Core.Services.Cw;

namespace RadioWebControl.DeepCw.Tests
{
    internal sealed class FakeSource(int rate) : ICwAudioSource
    {
        public int SampleRate => rate;
        public bool IsRunning => true;
        public event Action<ReadOnlyMemory<float>>? FrameAvailable;
        public Task StartAsync(CancellationToken ct = default) => Task.CompletedTask;
        public Task StopAsync(CancellationToken ct = default) => Task.CompletedTask;
        public bool Listening => FrameAvailable != null;
        public void Send(float[] audio) => FrameAvailable?.Invoke(audio);
    }

    /// <summary>Prints one sure letter for every second it is given.</summary>
    internal sealed class FakeDecoder : IDeepCwDecoder
    {
        private const int Rate = 1000;
        public Action? OnProcess;
        public readonly List<double?> Flushes = new();
        public int Seconds;
        private int _samples;
        private double _at;

        public IReadOnlyList<DeepCwCharacter> Process(ReadOnlySpan<float> samples)
        {
            OnProcess?.Invoke();
            _samples += samples.Length;
            if (_samples < Rate) return Array.Empty<DeepCwCharacter>();
            _samples -= Rate;
            Interlocked.Increment(ref Seconds);
            return new[] { new DeepCwCharacter('E', false, _at, _at += 1, 0.99) };
        }

        public IReadOnlyList<DeepCwCharacter> Flush(double? pitch)
        {
            lock (Flushes) Flushes.Add(pitch);
            return Array.Empty<DeepCwCharacter>();
        }

        public void Dispose() { }
    }

    public class DeepCwReaderTests
    {
        private readonly FakeSource _source = new(1000);
        private readonly FakeDecoder _decoder = new();
        private double _ms;
        private readonly System.Text.StringBuilder _text = new();

        private DeepCwReader Reader(Func<double, IDeepCwDecoder>? open = null)
        {
            var reader = new DeepCwReader(_source, 700, open ?? (_ => _decoder), () => Volatile.Read(ref _ms));
            reader.TextDecoded += t => { lock (_text) _text.Append(t); };
            return reader;
        }

        private static void Until(Func<bool> done)
            => Assert.True(SpinWait.SpinUntil(done, 10_000), "timed out");

        // One second of audio at a time, each waited for, so nothing is dropped.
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
        public void Text_comes_out_and_stopping_lets_go_of_the_audio()
        {
            var reader = Reader();
            reader.Start();
            _source.Send(new float[1000]);
            _source.Send(new float[1000]);
            reader.Stop();
            Assert.Equal(" EE", _text.ToString());
            Assert.False(_source.Listening);
            Assert.Null(reader.Problem);
        }

        [Fact]
        public void A_decoder_that_will_not_load_is_a_problem_not_a_crash()
        {
            var reader = Reader(_ => throw new InvalidOperationException("no engine"));
            reader.Start();
            Until(() => reader.Problem != null);
            Assert.Contains("no engine", reader.Problem);
            _source.Send(new float[1000]);
            reader.Stop();
        }

        [Fact]
        public void A_change_of_pitch_reaches_the_decoder()
        {
            var reader = Reader();
            reader.Start();
            Seconds(1);
            reader.SetPitch(700);       // no change
            reader.SetPitch(550);
            Seconds(1);
            reader.Stop();
            Assert.Equal(new double?[] { 550, null }, _decoder.Flushes);
            Assert.Equal(" E E", _text.ToString());
        }

        [Fact]
        public void It_rests_when_nobody_has_been_reading_for_a_while()
        {
            var reader = Reader();
            reader.Start();
            Seconds(1);
            Volatile.Write(ref _ms, 4 * 60_000);
            _source.Send(new float[1000]);
            Until(() => { lock (_decoder.Flushes) return _decoder.Flushes.Count == 1; });
            Assert.Equal(1, _decoder.Seconds);
            reader.NotePoll(false);
            Seconds(1);
            reader.Stop();
            Assert.Equal(" E E", _text.ToString());
        }

        [Fact]
        public void On_a_slow_computer_it_runs_only_while_chosen()
        {
            _decoder.OnProcess = () => Volatile.Write(ref _ms, _ms + 800);   // 0.8 s of work a second
            var reader = Reader();
            reader.Start();
            reader.NotePoll(true);
            Seconds(25);
            Assert.True(reader.OnlyWhenChosen);
            Seconds(3);                                // chosen, so still running
            Volatile.Write(ref _ms, _ms + 6_000);
            reader.NotePoll(false);                    // back to FAST
            int before = _decoder.Seconds;
            _source.Send(new float[1000]);
            Until(() => { lock (_decoder.Flushes) return _decoder.Flushes.Count == 1; });
            Assert.Equal(before, _decoder.Seconds);
            reader.Stop();
        }

        [Fact]
        public void Falling_behind_drops_the_oldest_audio_and_says_so()
        {
            using var gate = new ManualResetEventSlim();
            _decoder.OnProcess = () => gate.Wait(10_000);
            var reader = Reader();
            reader.Start();
            Assert.True(reader.KeepingUp);
            for (int i = 0; i < 20; i++) _source.Send(new float[1000]);
            Assert.False(reader.KeepingUp);
            gate.Set();
            reader.Stop();
            Assert.InRange(_decoder.Seconds, 10, 11);
        }

        [Fact]
        public void The_real_model_reads_morse_through_it()
        {
            var source = new FakeSource(8000);
            var reader = new DeepCwReader(source, 700);
            var text = new System.Text.StringBuilder();
            reader.TextDecoded += t => text.Append(t);
            reader.Start();
            var audio = DeepCwModelTests.Morse(DeepCwModelTests.Sent, 700, 8000);
            // Under ten seconds at a time, with a pause, or it would be dropped.
            for (int i = 0; i < audio.Length; i += 4000)
            {
                source.Send(audio[i..Math.Min(i + 4000, audio.Length)]);
                Thread.Sleep(50);
            }
            reader.Stop();
            Assert.Null(reader.Problem);
            Assert.True(reader.KeepingUp);
            Assert.Equal(DeepCwModelTests.Sent, text.ToString().Trim());
        }
    }

    public class DeepCwChannelTests : IDisposable
    {
        private readonly string _folder = Path.Combine(Path.GetTempPath(), "deepcw-" + Guid.NewGuid().ToString("N"));
        private readonly FakeSource _source = new(1000);
        private readonly FakeDecoder _decoder = new();
        private readonly FakeStations _stations = new();

        public void Dispose() { if (Directory.Exists(_folder)) Directory.Delete(_folder, true); }

        private DeepCwChannel Channel(Func<double, IDeepCwDecoder>? open = null)
            => new((source, pitch) => new DeepCwReader(source, pitch, open ?? (_ => _decoder), () => 0),
                   (source, work) => new DeepCwStationsReader(source, work, () => _stations, () => 0), null);

        private void Letters(DeepCwChannel channel, int n)
        {
            channel.Read(0, null, out long before, out _);
            for (int i = 0; i < n; i++) _source.Send(new float[1000]);
            Assert.True(SpinWait.SpinUntil(() => { channel.Read(0, null, out long now, out _); return now >= before + n; }, 10_000));
        }

        [Fact]
        public void Text_is_kept_after_stopping_and_goes_with_clear()
        {
            var channel = Channel();
            channel.Start(_source, 700, _folder, "7.030 MHz");
            Letters(channel, 2);
            channel.Stop();
            Assert.Equal(" EE", channel.Read(0, null, out long cursor, out _));
            Assert.Equal(" EE", channel.Read(0, 30, out _, out _));
            channel.Clear();
            Assert.Equal("", channel.Read(0, 30, out long after, out _));
            Assert.Equal(cursor, after);
        }

        [Fact]
        public void No_transcript_unless_DEEP_is_chosen()
        {
            var channel = Channel();
            channel.Start(_source, 700, _folder, "7.030 MHz");
            channel.NotePoll(false);
            Letters(channel, 2);
            channel.Stop();
            Assert.False(Directory.Exists(_folder));
        }

        [Fact]
        public void The_transcript_starts_with_what_was_already_read()
        {
            var channel = Channel();
            channel.Start(_source, 700, _folder, "7.030 MHz");
            Letters(channel, 3);
            channel.NotePoll(true);
            Letters(channel, 1);
            channel.Stop();
            string file = Assert.Single(Directory.GetFiles(_folder));
            Assert.StartsWith("cw-deep-", Path.GetFileName(file));
            string text = File.ReadAllText(file);
            Assert.Contains("# DEEP decoder, 7.030 MHz", text);
            Assert.Contains("] EEEE", text);
        }

        [Fact]
        public void A_problem_is_still_reported_after_stopping_and_forgotten_on_the_next_start()
        {
            bool broken = true;
            var channel = Channel(_ => broken ? throw new InvalidOperationException("no engine") : _decoder);
            channel.Start(_source, 700, _folder, "");
            Assert.True(SpinWait.SpinUntil(() => channel.Status.Problem != null, 10_000));
            channel.Stop();
            Assert.Contains("no engine", channel.Status.Problem);
            broken = false;
            channel.Start(_source, 700, _folder, "");
            Assert.Null(channel.Status.Problem);
            channel.Stop();
        }

        [Fact]
        public void The_list_takes_the_place_of_the_one_station_and_gives_it_back()
        {
            var channel = Channel();
            channel.Start(_source, 700, _folder, "7.030 MHz");
            Letters(channel, 2);

            channel.SetAllStations(true);
            channel.SetAllStations(true);              // twice is once
            Assert.True(channel.AllStations);
            channel.Read(0, null, out long before, out _);
            for (int i = 0; i < 4; i++) _source.Send(new float[1000]);
            Assert.True(SpinWait.SpinUntil(() => channel.Stations.Stations.Count == 1, 10_000));
            channel.Read(0, null, out long during, out _);
            Assert.Equal(before, during);              // the one station is not being read

            channel.SetAllStations(false, "CQ DE AA9ZZZ");
            Assert.False(channel.AllStations);
            Assert.Empty(channel.Stations.Stations);
            Letters(channel, 1);
            channel.Stop();
            Assert.Equal(" EE\nCQ DE AA9ZZZ E", channel.Read(0, null, out _, out _));
            Assert.False(_source.Listening);
        }

        /// <summary>Enough seconds of audio for the channel to know that this computer is fast.</summary>
        private DeepCwChannel Settled()
        {
            var channel = Channel();
            channel.Start(_source, 700, _folder, "");
            for (int i = 0; i < 6; i++) Letters(channel, 3);      // the queue holds ten
            channel.NotePoll(true);
            return channel;
        }

        private void Heard(int letters)
        {
            int before = Volatile.Read(ref _stations.Seconds);
            for (int i = 0; i < letters; i++) _source.Send(new float[1000]);
            Assert.True(SpinWait.SpinUntil(() => Volatile.Read(ref _stations.Seconds) >= before + letters, 10_000));
        }

        [Fact]
        public void With_DEEP_showing_the_list_is_listened_for_and_does_not_open_empty()
        {
            var channel = Settled();
            Heard(6);
            Assert.False(channel.AllStations);
            Assert.Empty(channel.Stations.Stations);   // not asked for yet
            channel.SetAllStations(true);
            Assert.True(SpinWait.SpinUntil(() => channel.Stations.Stations.Count == 1, 10_000));
            Assert.Equal(0, _stations.Restarts);

            channel.SetAllStations(false);             // closed: still listening
            Heard(1);
            channel.Stop();
            Assert.False(_source.Listening);
        }

        [Fact]
        public void With_FAST_showing_nothing_listens_for_the_list()
        {
            var channel = Channel();
            channel.Start(_source, 700, _folder, "");
            for (int i = 0; i < 6; i++) Letters(channel, 3);      // the queue holds ten
            channel.NotePoll(false);
            Letters(channel, 2);
            Assert.Equal(0, _stations.Seconds);
            channel.Stop();
        }

        [Fact]
        public void The_list_is_held_while_one_station_is_read_until_the_radio_moves()
        {
            var channel = Settled();
            channel.SetAllStations(true);
            Heard(6);
            Assert.True(SpinWait.SpinUntil(() => channel.Stations.Stations.Count == 1, 10_000));
            int id = channel.Stations.Stations[0].Id;

            channel.SetAllStations(false, "CQ DE AA9ZZZ");
            int seconds = _stations.Seconds;
            Letters(channel, 2);
            Assert.Equal(seconds, _stations.Seconds);
            channel.SetAllStations(true);
            Assert.Equal(id, channel.Stations.Stations.Single().Id);

            channel.SetAllStations(false, "CQ DE AA9ZZZ");
            channel.RestartStations();
            Heard(1);
            channel.Stop();
        }

        [Fact]
        public void A_fault_while_only_listening_does_not_stop_DEEP()
        {
            _stations.OnProcess = () => throw new InvalidOperationException("broken");
            var channel = Settled();
            _source.Send(new float[1000]);
            Letters(channel, 1);
            Assert.Null(channel.Status.Problem);
            Assert.True(SpinWait.SpinUntil(() => Volatile.Read(ref _stations.Disposed) == 1, 10_000));
            _stations.OnProcess = null;
            channel.SetAllStations(true);              // tried afresh
            Heard(1);
            Assert.Null(channel.Status.Problem);
            channel.Stop();
        }

        [Fact]
        public void The_list_needs_a_running_reader_and_stops_with_it()
        {
            var channel = Channel();
            channel.SetAllStations(true);
            Assert.False(channel.AllStations);
            channel.Start(_source, 700, _folder, "");
            channel.SetAllStations(true);
            channel.Stop();
            Assert.False(channel.AllStations);
            Assert.False(_source.Listening);
            channel.Start(_source, 700, _folder, "");
            Letters(channel, 1);                       // one station again
            channel.Stop();
        }
    }
}
