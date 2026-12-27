using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using RadioWebControl.Core.Models;
using RadioWebControl.Core.Services;

namespace RadioWebControl.Core.Tests
{
    /// <summary>
    /// Two silent faults in the memory store, both found while adding row
    /// ordering to the Memories editor on 2026-09-20.
    ///
    /// Loading a memory bank copied six fields and dropped the other ten, so
    /// the receiver setup captured by "Save to Mem" (antenna, IF width, AGC,
    /// power...) vanished on every bank load with nothing to say so. And
    /// every Save renumbered ids from 1, so the Mem panel -- which recalls and
    /// deletes by id -- pointed at the wrong memory after a delete or a
    /// reorder until it happened to reload.
    ///
    /// Both services take a file path; these tests give them a scratch one
    /// and must never touch an app's real files under its user-data folder.
    /// The editor-page half of the same fix (sorting posted rows by their
    /// SortOrder) is app wiring and stays with each app's own tests.
    /// </summary>
    public class MemoryOrderAndBankTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "rwc-core-tests-" + Guid.NewGuid().ToString("N"));

        private MemoryService NewMemoryService() =>
            new MemoryService(Path.Combine(_dir, "memories.json"));

        private MemoryBankService NewBankService(MemoryService memories) =>
            new MemoryBankService(memories, Path.Combine(_dir, "memory-banks.json"));

        public void Dispose()
        {
            try { Directory.Delete(_dir, recursive: true); } catch { }
        }

        private static AppMemory FullMemory(string label, long hz) => new AppMemory
        {
            Label = label, FrequencyHz = hz, Mode = "DATA-U",
            ClarifierOffsetHz = 120, RxClarOn = true, TxClarOn = false,
            Antenna = "2", IfWidthCode = "8", IfShiftHz = -40, RoofingCode = "7",
            NbOn = true, NbLevel = 5, NrLevel = "1", AgcMode = "4", PowerWatts = 50,
            Notes = "the whole setup",
            ToneTxTenths = 885, ToneRxTenths = 770, RepeaterShift = "minus", RepeaterOffsetHz = 600_000
        };

        [Fact]
        public async Task BankLoadKeepsEveryField()
        {
            var memories = NewMemoryService();
            await memories.ReplaceAllAsync(new List<AppMemory> { FullMemory("20m FT8", 14_074_000) });
            var banks = NewBankService(memories);
            await banks.SaveBankAsync("Daily");

            // Wipe the working list, then bring the bank back.
            await memories.ReplaceAllAsync(new List<AppMemory>());
            Assert.True(await banks.LoadBankAsync("Daily"));

            var m = Assert.Single(memories.GetAll());
            var expected = FullMemory("20m FT8", 14_074_000);
            foreach (var prop in typeof(AppMemory).GetProperties().Where(p => p.Name is not ("Id" or "SortOrder")))
            {
                Assert.True(Equals(prop.GetValue(expected), prop.GetValue(m)),
                    $"{prop.Name} was lost on bank load: expected {prop.GetValue(expected)}, got {prop.GetValue(m)}");
            }
        }

        // The Radio panel's M.STORE adds straight to a bank. It must not touch
        // the working list unless that list is the bank, and then it must
        // reach both, or the next save of the list over the bank drops it.
        [Fact]
        public async Task AddToBankGoesToTheWorkingListOnlyWhenItIsThatBank()
        {
            var memories = NewMemoryService();
            await memories.ReplaceAllAsync(new List<AppMemory> { FullMemory("one", 7_000_000) });
            var banks = NewBankService(memories);
            await banks.SaveBankAsync("Daily");
            await banks.SaveBankAsync("Contest");          // the list is now "Contest"

            Assert.True(await banks.AddToBankAsync("Daily", FullMemory("two", 14_000_000)));
            Assert.Single(memories.GetAll());              // not loaded: list untouched

            Assert.True(await banks.LoadBankAsync("Daily"));
            Assert.Equal(new[] { "one", "two" }, memories.GetAll().Select(m => m.Label));

            Assert.True(await banks.AddToBankAsync("Daily", FullMemory("three", 21_000_000)));
            Assert.Equal(new[] { "one", "two", "three" }, memories.GetAll().Select(m => m.Label));
            await banks.SaveBankAsync("Daily");
            await banks.LoadBankAsync("Daily");
            Assert.Equal(new[] { "one", "two", "three" }, memories.GetAll().Select(m => m.Label));

            Assert.False(await banks.AddToBankAsync("Nope", FullMemory("x", 1)));
            banks.ForgetLoadedBank();
            Assert.True(await banks.AddToBankAsync("Daily", FullMemory("four", 28_000_000)));
            Assert.Equal(3, memories.GetAll().Count);
        }

        // Scan banks: a bank's entries are read and trimmed without loading it.
        [Fact]
        public async Task GetBankGivesCopiesAndRemoveTakesOneOut()
        {
            var memories = NewMemoryService();
            await memories.ReplaceAllAsync(new List<AppMemory> { FullMemory("one", 7_000_000), FullMemory("two", 14_000_000) });
            var banks = NewBankService(memories);
            await banks.SaveBankAsync("Scan");
            await banks.SaveBankAsync("Other");                  // the list is now "Other"

            var entries = banks.GetBank("Scan")!;
            Assert.Equal(new[] { "one", "two" }, entries.Select(m => m.Label));
            entries[0].Label = "changed";
            Assert.Equal("one", banks.GetBank("Scan")![0].Label);   // copies
            Assert.Null(banks.GetBank("Nope"));

            Assert.True(await banks.RemoveFromBankAsync("Scan", entries[0].Id));
            Assert.Equal(new[] { "two" }, banks.GetBank("Scan")!.Select(m => m.Label));
            Assert.Equal(2, memories.GetAll().Count);            // not loaded: list untouched
            Assert.False(await banks.RemoveFromBankAsync("Scan", 999));
            Assert.False(await banks.RemoveFromBankAsync("Nope", 1));

            // When it is the loaded bank, the working copy goes too.
            Assert.True(await banks.LoadBankAsync("Other"));
            var two = banks.GetBank("Other")!.Single(m => m.Label == "two");
            Assert.True(await banks.RemoveFromBankAsync("Other", two.Id));
            Assert.Equal(new[] { "one" }, memories.GetAll().Select(m => m.Label));
        }

        // The tick-list (IWC #318). It must never touch the user's memories.
        [Fact]
        public async Task PickMakesABankAndLeavesTheMemoriesAlone()
        {
            var memories = NewMemoryService();
            await memories.ReplaceAllAsync(new List<AppMemory> {
                FullMemory("A", 7_000_000), FullMemory("B", 7_100_000), FullMemory("C", 7_200_000) });
            var ids = memories.GetAll().ToDictionary(m => m.Label, m => m.Id);
            var banks = NewBankService(memories);

            Assert.Equal(MemoryBankService.PickResult.Saved,
                await banks.PickAsync("Scan", new[] { ids["C"], ids["A"] }, Array.Empty<int>(), create: true, overwrite: false));
            Assert.Equal(new[] { "A", "C" }, banks.GetBank("Scan")!.Select(m => m.Label));   // the list's order
            Assert.Equal("the whole setup", banks.GetBank("Scan")![0].Notes);
            Assert.Null(banks.LoadedBank);

            // The name is taken: nothing changes until the user says so.
            Assert.Equal(MemoryBankService.PickResult.AlreadyExists,
                await banks.PickAsync("Scan", new[] { ids["B"] }, Array.Empty<int>(), create: true, overwrite: false));
            Assert.Equal(2, banks.GetBank("Scan")!.Count);
            Assert.Equal(MemoryBankService.PickResult.Saved,
                await banks.PickAsync("Scan", new[] { ids["B"] }, Array.Empty<int>(), create: true, overwrite: true));
            Assert.Equal("B", Assert.Single(banks.GetBank("Scan")!).Label);

            Assert.Equal(new[] { "A", "B", "C" }, memories.GetAll().OrderBy(m => m.SortOrder).ThenBy(m => m.Id).Select(m => m.Label));
            Assert.Equal("B", Assert.Single(NewBankService(memories).GetBank("Scan")!).Label);   // on disk
        }

        [Fact]
        public async Task PickEditsTheLoadedBankWithoutDeletingMemories()
        {
            var memories = NewMemoryService();
            await memories.ReplaceAllAsync(new List<AppMemory> { FullMemory("A", 7_000_000), FullMemory("B", 7_100_000) });
            var banks = NewBankService(memories);
            await banks.SaveBankAsync("Scan");                       // now the loaded bank
            var inBank = banks.GetBank("Scan")!.ToDictionary(m => m.Label, m => m.Id);

            Assert.Equal(MemoryBankService.PickResult.Saved,
                await banks.PickAsync("Scan", Array.Empty<int>(), new[] { inBank["A"] }, create: false, overwrite: false));
            Assert.Equal("B", Assert.Single(banks.GetBank("Scan")!).Label);
            Assert.Equal(2, memories.GetAll().Count);

            // It no longer matches the list, so taking B out later must not delete the memory B either.
            Assert.Null(banks.LoadedBank);
            Assert.True(await banks.RemoveFromBankAsync("Scan", inBank["B"]));
            Assert.Equal(2, memories.GetAll().Count);
        }

        // Bruce VK2RT: rename a scan bank and put it in frequency order.
        [Fact]
        public async Task PickRenamesAndSortsWithoutTouchingTheMemories()
        {
            var memories = NewMemoryService();
            await memories.ReplaceAllAsync(new List<AppMemory> {
                FullMemory("C", 7_200_000), FullMemory("A", 7_000_000), FullMemory("B", 7_100_000) });
            var banks = NewBankService(memories);
            await banks.SaveBankAsync("HF");
            await banks.SaveBankAsync("Scan");                       // now the loaded bank
            var none = Array.Empty<int>();

            Assert.Equal(MemoryBankService.PickResult.NameTaken,
                await banks.PickAsync("Scan", none, none, create: false, overwrite: true, newName: "hf"));
            Assert.Equal(new[] { "HF", "Scan" }, banks.GetBankNames());

            Assert.Equal(MemoryBankService.PickResult.Saved,
                await banks.PickAsync("Scan", none, none, create: false, overwrite: false, newName: " 40 m ", byFrequency: true));
            Assert.Equal(new[] { "40 m", "HF" }, banks.GetBankNames());
            Assert.Equal(new[] { "A", "B", "C" }, banks.GetBank("40 m")!.Select(m => m.Label));
            Assert.Equal("the whole setup", banks.GetBank("40 m")![0].Notes);
            Assert.Equal("40 m", banks.LoadedBank);
            Assert.Equal(new[] { "C", "A", "B" }, banks.GetBank("HF")!.Select(m => m.Label));
            Assert.Equal(new[] { "C", "A", "B" }, memories.GetAll().OrderBy(m => m.SortOrder).ThenBy(m => m.Id).Select(m => m.Label));

            // Only the capitals: the same bank, not a clash.
            Assert.Equal(MemoryBankService.PickResult.Saved,
                await banks.PickAsync("40 m", none, none, create: false, overwrite: false, newName: "40 M"));
            Assert.Equal(new[] { "40 M", "HF" }, NewBankService(memories).GetBankNames());   // on disk
        }

        [Fact]
        public async Task PickKeepsEntriesItWasNotToldAboutAndRefusesMissingOnes()
        {
            var memories = NewMemoryService();
            await memories.ReplaceAllAsync(new List<AppMemory> { FullMemory("A", 7_000_000), FullMemory("B", 7_100_000) });
            var ids = memories.GetAll().ToDictionary(m => m.Label, m => m.Id);
            var banks = NewBankService(memories);
            await banks.PickAsync("Scan", new[] { ids["A"] }, Array.Empty<int>(), create: true, overwrite: false);
            await banks.AddToBankAsync("Scan", FullMemory("Added elsewhere", 7_050_000));

            Assert.Equal(MemoryBankService.PickResult.NoSuchMemory,
                await banks.PickAsync("Scan", new[] { ids["B"], 9999 }, Array.Empty<int>(), create: false, overwrite: false));
            Assert.Equal(MemoryBankService.PickResult.NoSuchBank,
                await banks.PickAsync("Nope", new[] { ids["B"] }, Array.Empty<int>(), create: false, overwrite: false));
            Assert.Equal(2, banks.GetBank("Scan")!.Count);

            await banks.PickAsync("Scan", new[] { ids["B"] }, Array.Empty<int>(), create: false, overwrite: false);
            var after = banks.GetBank("Scan")!;
            Assert.Equal(new[] { "A", "Added elsewhere", "B" }, after.Select(m => m.Label));
            Assert.Equal(3, after.Select(m => m.Id).Distinct().Count());
        }

        [Fact]
        public async Task BankIsASnapshotNotALiveReference()
        {
            var memories = NewMemoryService();
            await memories.ReplaceAllAsync(new List<AppMemory> { FullMemory("before", 7_000_000) });
            var banks = NewBankService(memories);
            await banks.SaveBankAsync("Snap");

            // Edit the working list after the bank was saved...
            var live = memories.GetAll()[0];
            live.Label = "after";
            live.PowerWatts = 5;

            // ...and the bank must still hold what was saved.
            await memories.ReplaceAllAsync(new List<AppMemory>());
            await banks.LoadBankAsync("Snap");
            var m = Assert.Single(memories.GetAll());
            Assert.Equal("before", m.Label);
            Assert.Equal(50, m.PowerWatts);
        }

        [Fact]
        public async Task SaveKeepsIdsWhenRowsAreReorderedOrDeleted()
        {
            var memories = NewMemoryService();
            await memories.ReplaceAllAsync(new List<AppMemory>
            {
                new() { Label = "a", FrequencyHz = 1 },
                new() { Label = "b", FrequencyHz = 2 },
                new() { Label = "c", FrequencyHz = 3 },
            });
            var ids = memories.GetAll().ToDictionary(m => m.Label, m => m.Id);

            // What the editor posts after "b" is deleted and "c" is moved to the top.
            var posted = new List<AppMemory>
            {
                new() { Id = ids["c"], Label = "c", FrequencyHz = 3 },
                new() { Id = ids["a"], Label = "a", FrequencyHz = 1 },
            };
            await memories.ReplaceAllAsync(posted);

            var after = memories.GetAll();
            Assert.Equal(new[] { "c", "a" }, after.Select(m => m.Label));
            Assert.Equal(ids["c"], after[0].Id);
            Assert.Equal(ids["a"], after[1].Id);
            Assert.Equal(new[] { 1, 2 }, after.Select(m => m.SortOrder));
            Assert.Same(after[0], memories.GetById(ids["c"]));
        }

        [Fact]
        public async Task SaveGivesFreshIdsToNewAndDuplicateRows()
        {
            var memories = NewMemoryService();
            await memories.ReplaceAllAsync(new List<AppMemory>
            {
                new() { Id = 7, Label = "kept", FrequencyHz = 1 },
                new() { Id = 0, Label = "new", FrequencyHz = 2 },
                new() { Id = 7, Label = "dup", FrequencyHz = 3 },
            });

            var after = memories.GetAll();
            Assert.Equal(3, after.Select(m => m.Id).Distinct().Count());
            Assert.Equal(7, after.Single(m => m.Label == "kept").Id);
            Assert.True(after.Single(m => m.Label == "new").Id > 7);
            Assert.True(after.Single(m => m.Label == "dup").Id > 7);

            // And the next Add carries on above all of them.
            var added = await memories.AddAsync(new AppMemory { Label = "later", FrequencyHz = 4 });
            Assert.Equal(after.Max(m => m.Id) + 1, added.Id);
        }

        [Fact]
        public async Task OrderSurvivesAReload()
        {
            var path = Path.Combine(_dir, "memories.json");
            var memories = new MemoryService(path);
            await memories.ReplaceAllAsync(new List<AppMemory>
            {
                new() { Label = "second", FrequencyHz = 2 },
                new() { Label = "first", FrequencyHz = 1 },
            });

            var reloaded = new MemoryService(path);
            Assert.Equal(new[] { "second", "first" }, reloaded.GetAll().Select(m => m.Label));
        }

        private static AppMemory Mem(string label, long hz, string mode) =>
            new AppMemory { Label = label, FrequencyHz = hz, Mode = mode };

        // Import (Add) pressed twice used to give two copies of every channel.
        [Fact]
        public async Task ImportAddTwiceAddsNothingTheSecondTime()
        {
            var memories = NewMemoryService();
            await memories.ReplaceAllAsync(new List<AppMemory>());

            Assert.Equal(2, await memories.MergeNewAsync(new List<AppMemory>
                { Mem("A-01", 145_500_000, "FM"), Mem("CH2", 7_074_000, "DATA-U") }));
            Assert.Equal(0, await memories.MergeNewAsync(new List<AppMemory>
                { Mem("A-01", 145_500_000, "FM"), Mem("CH2", 7_074_000, "DATA-U") }));

            Assert.Equal(2, memories.GetAll().Count);
        }

        // Same frequency in another mode is a different memory; mode case doesn't matter.
        [Fact]
        public async Task ImportAddMatchesOnFrequencyAndMode()
        {
            var memories = NewMemoryService();
            await memories.ReplaceAllAsync(new List<AppMemory> { Mem("mine", 14_074_000, "USB") });

            int added = await memories.MergeNewAsync(new List<AppMemory>
                { Mem("same, lower case", 14_074_000, "usb"), Mem("other mode", 14_074_000, "DATA-U") });

            Assert.Equal(1, added);
            Assert.Equal(new[] { "mine", "other mode" }, memories.GetAll().Select(m => m.Label));
        }

        // Two radio channels with the same frequency (one channel copied into two
        // banks) both come in: only what the list held before the import counts.
        [Fact]
        public async Task ImportAddKeepsTheRadiosOwnRepeats()
        {
            var memories = NewMemoryService();
            await memories.ReplaceAllAsync(new List<AppMemory>());

            int added = await memories.MergeNewAsync(new List<AppMemory>
                { Mem("A-04", 144_637_500, "FM"), Mem("C-04", 144_637_500, "FM") });

            Assert.Equal(2, added);
        }
    }
}
