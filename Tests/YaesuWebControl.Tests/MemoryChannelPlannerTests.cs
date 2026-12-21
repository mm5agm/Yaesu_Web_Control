using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RadioWebControl.Core.Models;
using Xunit;
using Yaesu_Web_Control.Controllers;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests
{
    /// <summary>
    /// YWC #678: Import dropped the radio's channel numbers and Export
    /// (Replace) wrote the list from channel 1, so a round trip packed the
    /// memories together and moved them between the FT-991A's memory groups.
    /// Export (Add) scanned with MR{ch}0; (recall, no reply), so it saw every
    /// channel as empty. These tests pin the channel rules and the scan.
    /// </summary>
    public class MemoryChannelPlannerTests
    {
        private static AppMemory Mem(string label, int? ch = null)
            => new() { Label = label, FrequencyHz = 14_074_000, Channel = ch };

        private static Dictionary<string, int> ByLabel(MemoryChannelPlanner.Plan plan)
            => plan.Writes.ToDictionary(w => w.Memory.Label, w => w.Channel);

        [Fact]
        public void Replace_KeepsEveryMemoryOnItsOwnChannel_GapsAndAll()
        {
            var list = new[] { Mem("A", 1), Mem("B", 5), Mem("C", 20), Mem("D", 24), Mem("E", 99) };
            var plan = MemoryChannelPlanner.PlanReplace(list);

            Assert.Equal(new Dictionary<string, int> { ["A"] = 1, ["B"] = 5, ["C"] = 20, ["D"] = 24, ["E"] = 99 }, ByLabel(plan));
            Assert.Equal(0, plan.NoRoom);
        }

        [Fact]
        public void Replace_MemoriesWithNoChannel_FillUnclaimedChannelsLowestFirst()
        {
            var list = new[] { Mem("X"), Mem("A", 1), Mem("Y"), Mem("B", 3) };
            var plan = MemoryChannelPlanner.PlanReplace(list);

            // A and B keep 1 and 3; X and Y take 2 and 4, in list order.
            Assert.Equal(new Dictionary<string, int> { ["A"] = 1, ["B"] = 3, ["X"] = 2, ["Y"] = 4 }, ByLabel(plan));
        }

        [Fact]
        public void Replace_ListOrderDoesNotMoveNumberedMemories()
        {
            // Sorted by label on the Memories page: channel numbers still rule.
            var list = new[] { Mem("Z", 2), Mem("M", 40), Mem("A", 21) };
            var plan = MemoryChannelPlanner.PlanReplace(list);

            Assert.Equal(new Dictionary<string, int> { ["Z"] = 2, ["M"] = 40, ["A"] = 21 }, ByLabel(plan));
        }

        [Fact]
        public void Replace_DuplicateChannel_FirstInListWins_SecondGoesToAFreeChannel()
        {
            var list = new[] { Mem("First", 20), Mem("Second", 20) };
            var plan = MemoryChannelPlanner.PlanReplace(list);

            Assert.Equal(20, ByLabel(plan)["First"]);
            Assert.Equal(1, ByLabel(plan)["Second"]);
        }

        [Fact]
        public void Replace_MoreThan99_CountsTheOverflow()
        {
            var list = Enumerable.Range(1, 105).Select(i => Mem("M" + i)).ToList();
            var plan = MemoryChannelPlanner.PlanReplace(list);

            Assert.Equal(99, plan.Writes.Count);
            Assert.Equal(6, plan.NoRoom);
            Assert.Equal(Enumerable.Range(1, 99), plan.Writes.Select(w => w.Channel));
        }

        [Fact]
        public void Replace_OutOfRangeChannel_IsTreatedAsNone()
        {
            var plan = MemoryChannelPlanner.PlanReplace(new[] { Mem("Bad", 117), Mem("Zero", 0) });

            Assert.Equal(new Dictionary<string, int> { ["Bad"] = 1, ["Zero"] = 2 }, ByLabel(plan));
        }

        [Fact]
        public void Add_WritesOnlyEmptyChannels_AndPrefersAMemorysOwnChannel()
        {
            // Radio: 1-10 used, 11-99 empty. The memory for 20 goes to 20; the
            // memory for 5 (in use) and the one with none take 11 and 12.
            var empty = Enumerable.Range(11, 89);
            var list = new[] { Mem("Own5", 5), Mem("Own20", 20), Mem("None") };
            var plan = MemoryChannelPlanner.PlanAdd(list, empty);

            Assert.Equal(new Dictionary<string, int> { ["Own20"] = 20, ["Own5"] = 11, ["None"] = 12 }, ByLabel(plan));
            Assert.All(plan.Writes, w => Assert.True(w.Channel >= 11));
        }

        [Fact]
        public void Add_RadioFull_WritesNothing()
        {
            var plan = MemoryChannelPlanner.PlanAdd(new[] { Mem("A", 1), Mem("B") }, Array.Empty<int>());

            Assert.Empty(plan.Writes);
            Assert.Equal(2, plan.NoRoom);
        }

        [Fact]
        public void Add_SkipsAMemoryTheRadioAlreadyHas_SameFrequencyAndMode()
        {
            // Import then Export (Add) used to copy every channel again.
            var onRadio = new[] { (14_074_000L, 'C'), (7_100_000L, '1') };
            var list = new[]
            {
                new AppMemory { Label = "Same", FrequencyHz = 14_074_000, Mode = "DATA-U" },
                new AppMemory { Label = "OtherMode", FrequencyHz = 14_074_000, Mode = "USB" },
                new AppMemory { Label = "OtherFreq", FrequencyHz = 7_101_000, Mode = "LSB" },
                new AppMemory { Label = "SameLsb", FrequencyHz = 7_100_000, Mode = "LSB" },
            };
            var code = new Dictionary<string, char> { ["DATA-U"] = 'C', ["USB"] = '2', ["LSB"] = '1' };

            var (toWrite, skipped) = MemoryChannelPlanner.SkipAlreadyOnRadio(list, onRadio, m => code[m.Mode]);

            Assert.Equal(2, skipped);
            Assert.Equal(new[] { "OtherMode", "OtherFreq" }, toWrite.Select(m => m.Label));
        }

        [Fact]
        public void Add_SkipCompare_IgnoresTheCaseOfTheModeCode()
        {
            var (toWrite, skipped) = MemoryChannelPlanner.SkipAlreadyOnRadio(
                new[] { Mem("A") }, new[] { (14_074_000L, 'c') }, _ => 'C');
            Assert.Empty(toWrite);
            Assert.Equal(1, skipped);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("?;")]
        [InlineData("MR001")]
        [InlineData("MR001000000000+000000200000")]   // frequency zero
        public void EmptyChannelReply_True(string? reply)
            => Assert.True(MemoryController.IsEmptyChannelReply(reply));

        [Fact]
        public void EmptyChannelReply_FalseForAStoredChannel()
            => Assert.False(MemoryController.IsEmptyChannelReply("MR020014074000+000000C00000"));

        [Fact]
        public void ExportAdd_ScansWithTheReadCommand_NotTheRecallCommand()
        {
            // MR{ch}0; recalls a channel to the VFO and gets no reply; MR{ch};
            // reads it. Import was fixed for this in May 2026 (11e003fc);
            // Export (Add) kept the recall form until #678.
            string src = File.ReadAllText(LocateRepoPath("Controllers/MemoryController.cs"));
            Assert.DoesNotContain("$\"MR{ch:D3}0;\"", src);
            Assert.DoesNotContain("RadioModel)}0;\"", src);
            Assert.Contains("$\"MR{MemoryChannelPlanner.CatChannel(ch, settings.RadioModel)};\"", src);
        }

        private static string LocateRepoPath(string relative)
        {
            string native = relative.Replace('/', Path.DirectorySeparatorChar);
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir is not null)
            {
                string candidate = Path.Combine(dir.FullName, native);
                if (File.Exists(candidate)) return candidate;
                dir = dir.Parent;
            }
            throw new FileNotFoundException($"Could not find {relative} above {AppContext.BaseDirectory}");
        }
    }
}
