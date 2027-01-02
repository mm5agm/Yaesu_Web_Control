using RadioWebControl.Core.Services.Cw;

namespace RadioWebControl.Core.Tests.Cw
{
    public class CwAllStationsTests
    {
        private sealed class Radio : ICwAllStationsRadio
        {
            public readonly List<string> Did = [];
            public string? NotReady { get; set; }
            public string? Mode { get; set; } = "CW-U";
            public bool Icom { get; set; }
            public bool LowerSideband => Mode == (Icom ? "CW-U" : "CW-L");
            public bool Transmitting { get; set; }
            public bool ReaderRunning { get; set; } = true;
            public double PitchHz => 700;
            public long DialHz { get; set; } = 14_030_000;
            public string? Warning { get; set; }
            public bool Silent;
            public Task StartReaderAsync(CancellationToken ct) { Did.Add("start"); ReaderRunning = true; return Task.CompletedTask; }
            public Task<long> ReadDialAsync(CancellationToken ct) => Task.FromResult(Silent ? 0 : DialHz);
            public Task SetDialAsync(long hz, CancellationToken ct) { Did.Add($"dial {hz}"); DialHz = hz; return Task.CompletedTask; }
            public Task OpenFilterAsync(int w, CancellationToken ct) { Did.Add($"open {w}"); return Task.CompletedTask; }
            public Task<int?> NarrowFilterAsync(int? wpm, CancellationToken ct) { Did.Add($"narrow {wpm}"); return Task.FromResult<int?>(250); }
            public Task RestoreFilterAsync(CancellationToken ct) { Did.Add("restore"); return Task.CompletedTask; }
        }

        private sealed class Deep : ICwDeepDecoder
        {
            public int Restarts;
            public string? Earlier, Problem;
            public void Start(ICwAudioSource source, double pitchHz, string d, string h) { }
            public void Reconfigure(double pitchHz, string h) { }
            public void Stop() { }
            public void Clear() { }
            public void NotePoll(bool deep) { }
            public string Read(long since, double? recent, out long cursor, out bool truncated) { cursor = 0; truncated = false; return ""; }
            public CwDeepStatus Status => new(Problem, true, false);
            public bool AllStations { get; private set; }
            public void SetAllStations(bool on, string? earlier = null) { AllStations = on; Earlier = earlier; }
            public void RestartStations() => Restarts++;
            public CwStationList Stations { get; set; } = new(
                [new(1, 500, 12, 20, "CQ DE AA9ZZZ", false), new(2, 1900, 20, 32, "TEST AA9ABC", false)], false);
        }

        private readonly Radio _radio = new();
        private readonly Deep _deep = new();
        private readonly CwAllStations _all;

        public CwAllStationsTests() => _all = new(_radio, _deep);

        [Fact]
        public async Task The_list_opens_the_filter_and_gives_each_station_its_frequency()
        {
            _radio.ReaderRunning = false;
            Assert.True((await _all.OnAsync()).Ok);
            Assert.Equal(["start", "open 3000"], _radio.Did);
            var view = _all.View();
            Assert.Equal("list", view.State);
            Assert.Equal([14_029_800, 14_031_200], view.Stations.Select(s => s.FreqHz));
        }

        [Fact]
        public async Task On_the_other_sideband_the_frequencies_run_the_other_way()
        {
            _radio.Mode = "CW-L";
            await _all.OnAsync();
            Assert.Equal([(2, 14_028_800L), (1, 14_030_200L)], _all.View().Stations.Select(s => (s.Id, s.FreqHz)));
        }

        [Fact]
        public async Task On_an_Icom_ordinary_CW_is_the_lower_side()
        {
            // 2027-01-02, IC-7300MK2: a station clicked in the list was tuned away from.
            _radio.Icom = true;
            await _all.OnAsync();
            Assert.Equal([(2, 14_028_800L), (1, 14_030_200L)], _all.View().Stations.Select(s => (s.Id, s.FreqHz)));
            await _all.SelectAsync(2);
            Assert.Contains("dial 14028800", _radio.Did);
        }

        [Fact]
        public async Task Choosing_a_station_moves_the_dial_first_then_narrows_and_keeps_its_text()
        {
            await _all.OnAsync();
            _radio.Did.Clear();
            var r = await _all.SelectAsync(2);
            Assert.Equal((true, false, "Tuned to 14.03120 MHz, filter 250 Hz."), (r.Ok, r.Problem, r.Message));
            Assert.Equal(["dial 14031200", "narrow 32"], _radio.Did);
            Assert.Equal("TEST AA9ABC", _deep.Earlier);
            Assert.False(_deep.AllStations);
            Assert.Equal("one", _all.View().State);
        }

        [Fact]
        public async Task A_warning_from_the_radio_is_passed_on()
        {
            _radio.Warning = "Transmit is on VFO B.";
            await _all.OnAsync();
            var r = await _all.SelectAsync(1);
            Assert.True(r.Ok && r.Problem);
            Assert.EndsWith("Transmit is on VFO B.", r.Message);
        }

        [Fact]
        public async Task Back_goes_to_where_the_list_was()
        {
            await _all.OnAsync();
            await _all.SelectAsync(2);
            _radio.DialHz += 40;                 // touched up by ear
            _radio.Did.Clear();
            await _all.OnAsync();
            Assert.Equal(["dial 14030000", "open 3000"], _radio.Did);
            Assert.Equal("list", _all.View().State);
            Assert.Equal(1, _deep.Restarts);     // only for the first time it opened: these lines are kept
        }

        [Fact]
        public async Task Back_stays_put_when_the_operator_has_gone_elsewhere()
        {
            await _all.OnAsync();
            await _all.SelectAsync(2);
            _radio.DialHz = 7_010_000;
            _radio.Did.Clear();
            await _all.OnAsync();
            Assert.Equal(["open 3000"], _radio.Did);
            Assert.Equal(7_009_800, _all.View().Stations[0].FreqHz);
        }

        [Fact]
        public async Task Closing_the_list_puts_the_filter_back_but_not_from_one_station()
        {
            await _all.OnAsync();
            await _all.OffAsync();
            Assert.Equal("restore", _radio.Did.Last());
            Assert.False(_deep.AllStations);

            await _all.OnAsync();
            await _all.SelectAsync(1);
            _radio.Did.Clear();
            await _all.OffAsync();
            Assert.Empty(_radio.Did);
            Assert.Equal("off", _all.View().State);
        }

        [Theory]
        [InlineData("USB", false, null, null, "in USB")]
        [InlineData("CW-U", true, null, null, "transmitting")]
        [InlineData("CW-U", false, "The radio is not connected.", null, "not connected")]
        [InlineData("CW-U", false, null, "DEEP needs something.", "DEEP needs")]
        public async Task It_says_why_not_and_touches_nothing(string mode, bool tx, string? notReady, string? problem, string says)
        {
            (_radio.Mode, _radio.Transmitting, _radio.NotReady, _deep.Problem) = (mode, tx, notReady, problem);
            var r = await _all.OnAsync();
            Assert.False(r.Ok);
            Assert.Contains(says, r.Message);
            Assert.Empty(_radio.Did);
        }

        [Fact]
        public async Task No_station_is_tuned_while_transmitting_or_once_it_has_gone()
        {
            await _all.OnAsync();
            _radio.Did.Clear();
            Assert.Contains("gone", (await _all.SelectAsync(99)).Message);
            _radio.Transmitting = true;
            Assert.False((await _all.SelectAsync(1)).Ok);
            _radio.Transmitting = false;
            _radio.Silent = true;
            Assert.False((await _all.SelectAsync(1)).Ok);
            Assert.Empty(_radio.Did);
        }

        [Fact]
        public async Task Tuning_the_radio_begins_the_list_again_and_a_late_click_is_refused()
        {
            await _all.OnAsync();
            _deep.Restarts = 0;
            _radio.DialHz += 15;
            _all.View();
            Assert.Equal(0, _deep.Restarts);     // a touch on the knob is followed
            _radio.DialHz += 100;
            _all.View(); _all.View();
            Assert.Equal(1, _deep.Restarts);

            _radio.DialHz += 500;
            _radio.Did.Clear();
            Assert.Contains("begun again", (await _all.SelectAsync(1)).Message);
            Assert.Empty(_radio.Did);
        }

        [Fact]
        public async Task What_was_heard_before_opening_is_kept_unless_the_radio_has_moved()
        {
            _all.View();
            Assert.Equal(1, _deep.Restarts);     // the first sight of the dial
            _all.View();
            await _all.OnAsync();
            await _all.OffAsync();
            Assert.Equal(1, _deep.Restarts);

            _radio.DialHz += 100;
            await _all.OnAsync();
            Assert.Equal(2, _deep.Restarts);
            await _all.OffAsync();
            _radio.Mode = "CW-L";
            _all.View(); _all.View();
            Assert.Equal(3, _deep.Restarts);
        }

        [Fact]
        public async Task Closing_from_one_station_lets_the_list_go()
        {
            await _all.OnAsync();
            await _all.SelectAsync(1);
            _all.View();
            Assert.Equal(1, _deep.Restarts);     // held, though the radio has moved
            await _all.OffAsync();
            Assert.Equal(2, _deep.Restarts);
        }

        [Fact]
        public async Task Leaving_CW_or_stopping_the_reader_closes_it()
        {
            await _all.OnAsync();
            _radio.Did.Clear();
            _radio.Mode = "USB";
            Assert.Equal("off", _all.View().State);
            Assert.False(_deep.AllStations);
            Assert.Empty(_radio.Did);            // no fighting the knob

            _radio.Mode = "CW-U";
            await _all.OnAsync();
            _radio.ReaderRunning = false;
            Assert.Equal("off", _all.View().State);
        }

        [Fact]
        public async Task An_app_without_DEEP_says_so()
        {
            var all = new CwAllStations(_radio, null);
            Assert.False((await all.OnAsync()).Ok);
            Assert.Equal("off", all.View().State);
            Assert.True((await all.OffAsync()).Ok);
        }
    }
}
