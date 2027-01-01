using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using RadioWebControl.Core.Models;
using RadioWebControl.Core.Services;

namespace RadioWebControl.Core.Tests
{
    /// <summary>
    /// The list scan: steps through the app's memories and stops on a signal,
    /// on transmit, or when someone tunes away. A fake radio stands in; the
    /// loop's delays are replaced so the tests run without waiting.
    /// </summary>
    public class MemoryListScannerTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "rwc-core-tests-" + Guid.NewGuid().ToString("N"));

        public MemoryListScannerTests() => Directory.CreateDirectory(_dir);
        public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

        private sealed class FakeRadio : IListScanRadio
        {
            public bool IsConnected { get; set; } = true;
            public bool IsTransmitting { get; set; }
            public long FrequencyHz { get; set; }
            public Func<long, int> SMeterAt { get; set; } = _ => 0;
            public int SMeterRaw => SMeterAt(FrequencyHz);
            public bool HasSquelchStatus { get; set; }
            public Func<long, bool?> SquelchAt { get; set; } = _ => null;
            public Task<bool?> ReadSquelchOpenAsync(CancellationToken ct) => Task.FromResult(SquelchAt(FrequencyHz));
            public List<long> Tuned { get; } = new();
            public Action<FakeRadio>? AfterTune { get; set; }
            public string? Refuses { get; set; }
            public async Task<string?> GoToAsync(AppMemory memory, CancellationToken ct)
            {
                if (Refuses != null) return Refuses;
                await TuneAsync(memory, ct);
                return null;
            }
            public Task TuneAsync(AppMemory memory, CancellationToken ct)
            {
                Tuned.Add(memory.FrequencyHz);
                FrequencyHz = memory.FrequencyHz;
                AfterTune?.Invoke(this);
                return Task.CompletedTask;
            }
        }

        private async Task<MemoryService> Memories(params long[] freqs)
        {
            var svc = new MemoryService(Path.Combine(_dir, "memories.json"));
            foreach (var f in freqs)
                await svc.AddAsync(new AppMemory { Label = "M" + f, FrequencyHz = f, Mode = "USB" });
            return svc;
        }

        private static MemoryListScanner Scanner(MemoryService m, FakeRadio r) =>
            new(m, r) { Delay = async (_, ct) => { ct.ThrowIfCancellationRequested(); await Task.Yield(); } };

        private static async Task Finished(MemoryListScanner s)
        {
            // Long enough for a busy build machine; only a scan that is stuck waits it out.
            var done = await Task.WhenAny(s.Loop, Task.Delay(30000));
            Assert.Same(s.Loop, done);
        }

        [Fact]
        public async Task StopsOnTheFirstMemoryWithASignal()
        {
            var m = await Memories(7_000_000, 14_000_000, 21_000_000);
            var r = new FakeRadio { SMeterAt = f => f == 14_000_000 ? 120 : 20 };
            var s = Scanner(m, r);
            Assert.Null(s.Start(100));
            await Finished(s);
            Assert.False(s.Status.Scanning);
            Assert.Equal(ListScanStop.Signal, s.Status.StoppedBy);
            Assert.Equal("M14000000", s.Status.Label);
            Assert.Equal(new long[] { 7_000_000, 14_000_000 }, r.Tuned);
        }

        [Fact]
        public async Task StopsWhereTheSquelchOpensWhateverTheSMeterSays()
        {
            var m = await Memories(7_000_000, 14_000_000, 21_000_000);
            var r = new FakeRadio { HasSquelchStatus = true, SMeterAt = f => f == 7_000_000 ? 255 : 0, SquelchAt = f => f == 14_000_000 };
            var s = Scanner(m, r);
            Assert.Null(s.Start(0, onSquelch: true));
            await Finished(s);
            Assert.Equal(ListScanStop.Signal, s.Status.StoppedBy);
            Assert.Equal(new long[] { 7_000_000, 14_000_000 }, r.Tuned);
        }

        // Toine, IWC D#318: a squelch that opens late, 1.5 s after tuning.
        // The scan passes that signal at 1 s and stops on it at 3 s.
        [Theory]
        [InlineData(1, ListScanStop.Transmit)]
        [InlineData(3, ListScanStop.Signal)]
        public async Task ListeningLongerCatchesASquelchThatOpensLate(int seconds, ListScanStop why)
        {
            var m = await Memories(7_000_000, 14_000_000);
            int ms = 0;                    // since the last tune
            var r = new FakeRadio { HasSquelchStatus = true, SquelchAt = _ => ms >= 1500 };
            r.AfterTune = x => { ms = 0; if (x.Tuned.Count == 2) x.IsTransmitting = true; };
            var s = Scanner(m, r);
            s.Delay = async (d, ct) => { ct.ThrowIfCancellationRequested(); ms += d; await Task.Yield(); };
            Assert.True(s.SetListen(seconds));
            Assert.Null(s.Start(0, onSquelch: true));
            await Finished(s);
            Assert.Equal(why, s.Status.StoppedBy);
        }

        [Fact]
        public async Task ListenTimeOutsideItsRangeChangesNothing()
        {
            var s = Scanner(await Memories(), new FakeRadio());
            Assert.Equal(MemoryListScanner.ListenSecondsDefault, s.ListenSeconds);
            Assert.True(s.SetListen(5));
            Assert.False(s.SetListen(0));
            Assert.False(s.SetListen(0.4));
            Assert.False(s.SetListen(double.NaN));
            Assert.False(s.SetListen(MemoryListScanner.ListenSecondsMax + 1));
            Assert.Equal(5, s.ListenSeconds);
            Assert.True(s.SetListen(0.5));
            Assert.Equal(0.5, s.ListenSeconds);
        }

        [Theory]
        [InlineData(0.5, 5)]
        [InlineData(1, 10)]
        public async Task ListensForTheTimeChosen(double seconds, int samples)
        {
            var m = await Memories(7_000_000, 14_000_000);
            var perMemory = new List<int>();
            int now = 0;
            var r = new FakeRadio { HasSquelchStatus = true, SquelchAt = _ => { now++; return false; } };
            r.AfterTune = x => { if (x.Tuned.Count > 1) perMemory.Add(now); now = 0; if (x.Tuned.Count == 3) x.IsTransmitting = true; };
            var s = Scanner(m, r);
            Assert.True(s.SetListen(seconds));
            Assert.Null(s.Start(0, onSquelch: true));
            await Finished(s);
            Assert.Equal(new[] { samples, samples }, perMemory);
        }

        [Theory]
        [InlineData(ListScanResume.Time)]
        [InlineData(ListScanResume.Pause)]
        public async Task WithResumeItGoesOnFromASignalByItself(ListScanResume resume)
        {
            var m = await Memories(7_000_000, 14_000_000);
            int left = 20;                 // the signal on 7 MHz goes after 20 readings
            var r = new FakeRadio { SMeterAt = f => f == 7_000_000 && left-- > 0 ? 200 : 0 };
            bool waited = false;
            var s = Scanner(m, r);
            s.Delay = async (_, ct) => { ct.ThrowIfCancellationRequested(); waited |= s.Status.Waiting; await Task.Yield(); };
            s.Resume = resume;
            r.AfterTune = x => { if (x.Tuned.Count == 2) { Assert.False(s.Status.Waiting); x.IsTransmitting = true; } };
            Assert.Null(s.Start(100));
            await Finished(s);
            Assert.True(waited);
            Assert.Equal(ListScanStop.Transmit, s.Status.StoppedBy);
            Assert.False(s.Status.Waiting);
            Assert.Equal(new long[] { 7_000_000, 14_000_000 }, r.Tuned);
        }

        [Fact]
        public async Task PauseStaysWhileTheSignalLastsAndTimeDoesNot()
        {
            var m = await Memories(7_000_000, 14_000_000);
            var r = new FakeRadio { SMeterAt = f => f == 7_000_000 ? 200 : 0 };
            int delays = 0;
            var s = Scanner(m, r);
            s.Resume = ListScanResume.Pause;
            s.Delay = async (_, ct) =>
            {
                ct.ThrowIfCancellationRequested();
                if (++delays == 500) { Assert.Single(r.Tuned); s.Resume = ListScanResume.Time; }   // 50 s on
                if (r.Tuned.Count == 2) r.IsTransmitting = true;
                await Task.Yield();
            };
            Assert.Null(s.Start(100));
            await Finished(s);
            Assert.True(delays >= 500);
            Assert.Equal(ListScanStop.Transmit, s.Status.StoppedBy);
        }

        [Fact]
        public async Task TransmittingWhileItWaitsOnASignalEndsTheScan()
        {
            var m = await Memories(7_000_000, 14_000_000);
            var r = new FakeRadio { SMeterAt = _ => 200 };
            var s = Scanner(m, r);
            s.Resume = ListScanResume.Pause;
            s.Delay = async (_, ct) => { ct.ThrowIfCancellationRequested(); if (s.Status.Waiting) r.IsTransmitting = true; await Task.Yield(); };
            Assert.Null(s.Start(100));
            await Finished(s);
            Assert.Equal(ListScanStop.Transmit, s.Status.StoppedBy);
            Assert.Single(r.Tuned);
            Assert.True(s.SetResume("off"));
            Assert.False(s.SetResume("nonsense"));
        }

        [Fact]
        public async Task OneOpenSquelchReadingIsNotEnough()
        {
            var m = await Memories(7_000_000, 14_000_000);
            int reads = 0;
            var r = new FakeRadio { HasSquelchStatus = true };
            r.SquelchAt = f => f == 14_000_000 || reads++ == 0;
            var s = Scanner(m, r);
            Assert.Null(s.Start(0, onSquelch: true));
            await Finished(s);
            Assert.Equal("M14000000", s.Status.Label);
        }

        [Fact]
        public async Task ARadioThatNeverSaysIfItsSquelchIsOpenEndsTheScan()
        {
            var m = await Memories(7_000_000, 14_000_000);
            var r = new FakeRadio { HasSquelchStatus = true };
            var s = Scanner(m, r);
            Assert.Null(s.Start(0, onSquelch: true));
            await Finished(s);
            Assert.Equal(ListScanStop.Error, s.Status.StoppedBy);
            Assert.Single(r.Tuned);
        }

        [Fact]
        public async Task WontStopOnSquelchWhereTheAppCantReadIt()
        {
            var m = await Memories(7_000_000, 14_000_000);
            Assert.Contains("squelch", Scanner(m, new FakeRadio()).Start(100, onSquelch: true));
        }

        [Fact]
        public async Task OneLoudReadingIsNotEnough()
        {
            var m = await Memories(7_000_000, 14_000_000);
            int reads = 0;
            var r = new FakeRadio();
            r.SMeterAt = f => f == 7_000_000 && reads++ == 0 ? 200 : 0;   // one spike only
            r.AfterTune = x => { if (x.Tuned.Count == 4) x.IsTransmitting = true; };
            var s = Scanner(m, r);
            Assert.Null(s.Start(100));
            await Finished(s);
            Assert.Equal(ListScanStop.Transmit, s.Status.StoppedBy);
            Assert.Equal(new long[] { 7_000_000, 14_000_000, 7_000_000, 14_000_000 }, r.Tuned);   // went round twice
        }

        [Fact]
        public async Task StopsWhenTheRadioTransmits()
        {
            var m = await Memories(7_000_000, 14_000_000);
            var r = new FakeRadio { AfterTune = x => x.IsTransmitting = true };
            var s = Scanner(m, r);
            Assert.Null(s.Start(100));
            await Finished(s);
            Assert.Equal(ListScanStop.Transmit, s.Status.StoppedBy);
            Assert.Single(r.Tuned);
        }

        [Fact]
        public async Task StopsWhenSomeoneTunesAway()
        {
            var m = await Memories(7_000_000, 14_000_000);
            var r = new FakeRadio { AfterTune = x => x.FrequencyHz += 500 };   // the dial moved
            var s = Scanner(m, r);
            Assert.Null(s.Start(100));
            await Finished(s);
            Assert.Equal(ListScanStop.Tuned, s.Status.StoppedBy);
        }

        [Fact]
        public async Task StopsWhenTheRadioDisconnects()
        {
            var m = await Memories(7_000_000, 14_000_000);
            var r = new FakeRadio { AfterTune = x => x.IsConnected = false };
            var s = Scanner(m, r);
            Assert.Null(s.Start(100));
            await Finished(s);
            Assert.Equal(ListScanStop.Disconnected, s.Status.StoppedBy);
        }

        [Fact]
        public async Task StartAgainCarriesOnFromTheNextMemory()
        {
            var m = await Memories(7_000_000, 14_000_000, 21_000_000);
            var r = new FakeRadio { SMeterAt = f => f == 14_000_000 ? 120 : 0 };
            var s = Scanner(m, r);
            s.Start(100);
            await Finished(s);
            r.Tuned.Clear();
            r.SMeterAt = f => f == 7_000_000 ? 120 : 0;
            s.Start(100);
            await Finished(s);
            Assert.Equal(new long[] { 21_000_000, 7_000_000 }, r.Tuned);
        }

        [Fact]
        public async Task OperatorStop()
        {
            var m = await Memories(7_000_000, 14_000_000);
            var r = new FakeRadio();
            var s = new MemoryListScanner(m, r);   // real delays
            Assert.Null(s.Start(100));
            Assert.True(s.Status.Scanning);
            s.Stop();
            await Finished(s);
            Assert.False(s.Status.Scanning);
            Assert.Equal(ListScanStop.Operator, s.Status.StoppedBy);
        }

        // Bruce VK2RT's scan banks: a saved bank is scanned without being
        // loaded, so the working list stays as it is.
        private async Task<MemoryBankService> BankOf(MemoryService list, string name, params long[] freqs)
        {
            var banks = new MemoryBankService(list, Path.Combine(_dir, "memory-banks.json"));
            var entries = freqs.Select((f, i) => new AppMemory
                { Id = i + 1, SortOrder = i + 1, Label = "B" + f, FrequencyHz = f, Mode = "USB" }).ToList();
            await banks.CreateBankWithEntriesAsync(name, entries, overwriteIfExists: true);
            return banks;
        }

        private static MemoryListScanner Scanner(MemoryService m, FakeRadio r, MemoryBankService b) =>
            new(m, r, b) { Delay = async (_, ct) => { ct.ThrowIfCancellationRequested(); await Task.Yield(); } };

        // Going to a memory by its place in the list being scanned (Toine, IWC D#318).
        [Fact]
        public async Task GoesToANumberCountingOnlyFilledMemoriesAndCarriesOnAfterIt()
        {
            var m = await Memories(7_100_000, 0, 14_200_000, 21_300_000);
            var r = new FakeRadio { SMeterAt = f => f == 7_100_000 ? 200 : 0 };
            var s = Scanner(m, r);
            Assert.False(s.Place.InUse);
            Assert.Null(s.Start(100));
            await Finished(s);
            Assert.Equal(new ListScanPlace(true, 1, 3), s.Place);

            Assert.Null(await s.GoToAsync(2));
            Assert.Equal(14_200_000, r.FrequencyHz);
            Assert.Equal(new ListScanPlace(true, 2, 3), s.Place);
            Assert.Equal("M14200000", s.Status.Label);

            r.Tuned.Clear();
            Assert.Null(s.Start(100));
            await Finished(s);
            Assert.Equal(new long[] { 21_300_000, 7_100_000 }, r.Tuned);
        }

        [Fact]
        public async Task GoingToANumberStopsARunningScanAndStaysThere()
        {
            var m = await Memories(7_100_000, 14_200_000, 21_300_000);
            var r = new FakeRadio();
            var s = Scanner(m, r);
            Assert.Null(s.Start(100));
            Assert.True(s.Place.InUse);
            Assert.Null(await s.GoToAsync(3));
            int tuned = r.Tuned.Count;
            await Finished(s);
            await Task.Delay(30);
            Assert.False(s.Status.Scanning);
            Assert.Equal(tuned, r.Tuned.Count);
            Assert.Equal(21_300_000, r.FrequencyHz);
        }

        [Fact]
        public async Task ANumberNotInTheListLeavesTheScanRunning()
        {
            var s = Scanner(await Memories(7_100_000, 14_200_000), new FakeRadio());
            Assert.Null(s.Start(100));
            Assert.Contains("2 memories", await s.GoToAsync(3));
            Assert.NotNull(await s.GoToAsync(0));
            Assert.True(s.Status.Scanning);
            s.Stop();
            await Finished(s);
        }

        [Fact]
        public async Task WontGoWhileTransmittingOrWhereTheRadioRefuses()
        {
            var r = new FakeRadio { SMeterAt = _ => 200 };
            var s = Scanner(await Memories(7_100_000, 14_200_000), r);
            Assert.Null(s.Start(100));
            await Finished(s);
            r.IsTransmitting = true;
            Assert.NotNull(await s.GoToAsync(2));
            r.IsTransmitting = false;
            r.Refuses = "No.";
            Assert.Equal("No.", await s.GoToAsync(2));
            Assert.Equal(7_100_000, r.FrequencyHz);
            Assert.Equal(1, s.Place.Number);
        }

        [Fact]
        public async Task TheListIsNoLongerInUseOnceTunedAwayOrOnTheRadiosOwnChannels()
        {
            var r = new FakeRadio { SMeterAt = _ => 200 };
            var s = Scanner(await Memories(7_100_000, 14_200_000), r);
            Assert.Null(s.Start(100));
            await Finished(s);
            r.FrequencyHz = 7_105_000;
            Assert.False(s.Place.InUse);
            r.FrequencyHz = 7_100_000;
            Assert.True(s.Place.InUse);
            s.Leave();
            Assert.False(s.Place.InUse);
        }

        [Fact]
        public async Task CountsInTheBankBeingScanned()
        {
            var m = await Memories(7_100_000, 14_200_000);
            var b = await BankOf(m, "Scan 6m", 50_100_000, 50_200_000, 50_300_000);
            var r = new FakeRadio { SMeterAt = _ => 200 };
            var s = Scanner(m, r, b);
            Assert.Null(s.Start(100, "Scan 6m"));
            await Finished(s);
            Assert.Null(await s.GoToAsync(3));
            Assert.Equal(50_300_000, r.FrequencyHz);
            Assert.Equal(new ListScanPlace(true, 3, 3), s.Place);
        }

        [Fact]
        public async Task ScansABankWithoutLoadingIt()
        {
            var m = await Memories(7_000_000, 14_000_000);
            var b = await BankOf(m, "Scan 6m", 50_100_000, 50_200_000, 50_300_000);
            var r = new FakeRadio { SMeterAt = f => f == 50_200_000 ? 120 : 0 };
            var s = Scanner(m, r, b);
            Assert.Null(s.Start(100, "Scan 6m"));
            await Finished(s);
            Assert.Equal(ListScanStop.Signal, s.Status.StoppedBy);
            Assert.Equal("Scan 6m", s.Status.Bank);
            Assert.Equal("B50200000", s.Status.Label);
            Assert.Equal(new long[] { 50_100_000, 50_200_000 }, r.Tuned);
            Assert.Equal(new long[] { 7_000_000, 14_000_000 }, m.GetAll().Select(x => x.FrequencyHz));
            Assert.Null(b.LoadedBank);
        }

        [Fact]
        public async Task ResumeIsKeptPerSource()
        {
            var m = await Memories(7_000_000, 14_000_000, 21_000_000);
            var b = await BankOf(m, "HF", 3_500_000, 7_100_000, 10_100_000);
            // Bank ids 1-3 and list ids 1-3 overlap: stop on bank id 2, then
            // scan the list, which must start at its top, not after its id 2.
            var r = new FakeRadio { SMeterAt = f => f is 7_100_000 or 21_000_000 ? 120 : 0 };
            var s = Scanner(m, r, b);
            Assert.Null(s.Start(100, "HF"));
            await Finished(s);
            Assert.Equal(7_100_000, s.Status.FrequencyHz);
            r.Tuned.Clear();
            Assert.Null(s.Start(100));
            await Finished(s);
            Assert.Null(s.Status.Bank);
            Assert.Equal(new long[] { 7_000_000, 14_000_000, 21_000_000 }, r.Tuned);
        }

        [Fact]
        public async Task WontStartOnAMissingOrShortBank()
        {
            var m = await Memories(7_000_000, 14_000_000);
            var b = await BankOf(m, "One", 7_100_000);
            var r = new FakeRadio();
            Assert.Contains("no bank", Scanner(m, r, b).Start(100, "Nope"));
            Assert.Contains("One", Scanner(m, r, b).Start(100, "One"));
            Assert.NotNull(Scanner(m, r).Start(100, "One"));   // no banks given
        }

        [Fact]
        public async Task WontStartWithoutTwoMemoriesOrARadio()
        {
            var r = new FakeRadio();
            Assert.NotNull(Scanner(await Memories(7_000_000), r).Start(100));
            var m = await Memories(7_000_000, 14_000_000);
            Assert.NotNull(Scanner(m, new FakeRadio { IsConnected = false }).Start(100));
            Assert.NotNull(Scanner(m, new FakeRadio { IsTransmitting = true }).Start(100));
            Assert.NotNull(Scanner(m, r).Start(0));
        }
    }
}
