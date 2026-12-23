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
            public List<long> Tuned { get; } = new();
            public Action<FakeRadio>? AfterTune { get; set; }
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
            var done = await Task.WhenAny(s.Loop, Task.Delay(5000));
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
