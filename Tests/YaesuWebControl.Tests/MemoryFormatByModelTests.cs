using RadioWebControl.Core.Models;
using Xunit;
using Yaesu_Web_Control.Controllers;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests
{
    /// <summary>
    /// Memory channel commands for every model, from the CAT manuals in
    /// docs/manuals (2026-12-21): frequency width, tags, MW's P7, and the
    /// PMS channels 100-117 (P-1L to P-9U).
    /// </summary>
    public class MemoryFormatByModelTests
    {
        private static readonly AppMemory Mem = new()
        {
            Label = "PMS-TEST", FrequencyHz = 7_000_000, Mode = "CW-U"
        };

        [Theory]
        [InlineData("FTdx101MP", "MW001007000000+000000300000;")]
        [InlineData("FTdx101D",  "MW001007000000+000000300000;")]
        [InlineData("FTdx10",    "MW001007000000+000000300000;")]
        [InlineData("FT-710",    "MW001007000000+000000300000;")]
        [InlineData("FT-991A",   "MW001007000000+0000003000000;")]
        [InlineData("FTDX5000MP","MW00107000000+000000300000;")]
        [InlineData("FTDX5000D", "MW00107000000+000000300000;")]
        [InlineData("FTDX3000",  "MW00107000000+000000300000;")]
        [InlineData("FTDX1200",  "MW00107000000+000000300000;")]
        public void MemoryWriteForEachModel(string model, string expected)
            => Assert.Equal(expected, MemoryController.MwCommand(Mem, 1, model));

        [Theory]
        [InlineData("FTdx101MP", 100, "MWP1L007000000+000000300000;")]
        [InlineData("FTdx10",    117, "MWP9U007000000+000000300000;")]
        [InlineData("FT-710",    101, "MWP1U007000000+000000300000;")]
        [InlineData("FT-991A",   100, "MW100007000000+0000003000000;")]
        [InlineData("FTDX3000",  117, "MW11707000000+000000300000;")]
        public void PmsChannelForEachModel(string model, int channel, string expected)
            => Assert.Equal(expected, MemoryController.MwCommand(Mem, channel, model));

        [Theory]
        [InlineData("FTdx101MP", "MR002014074000+0000002010000", 14_074_000)]
        [InlineData("FT-991A",   "MR002014074000+0000002010000", 14_074_000)]
        [InlineData("FTDX3000",  "MR00214074000+0010112010000", 14_074_000)]
        [InlineData("FTDX5000MP","MR00214074000+0010112010000", 14_074_000)]
        [InlineData("FTDX1200",  "MR00214074000+0010112010000", 14_074_000)]
        public void ReadsTheFrequencyForEachModel(string model, string reply, long hz)
        {
            var mr = MemoryCatFormat.ParseMr(reply, model);
            Assert.NotNull(mr);
            Assert.Equal(hz, mr!.FrequencyHz);
            Assert.Equal('2', mr.ModeCode);
        }

        [Fact]
        public void EightDigitReplyReadsClarifier()
        {
            var mr = MemoryCatFormat.ParseMr("MR00214074000-0120102010000", "FTDX3000")!;
            Assert.Equal(-120, mr.ClarifierOffsetHz);
            Assert.True(mr.RxClarOn);
            Assert.False(mr.TxClarOn);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("?")]
        [InlineData("MR00200000000+0000002010000")]
        public void EmptyChannelOnEightDigitRadio(string? reply)
            => Assert.Null(MemoryCatFormat.ParseMr(reply, "FTDX3000"));

        [Theory]
        [InlineData("FTdx101MP", true)]
        [InlineData("FT-991A", true)]
        [InlineData("FTX-1", true)]
        [InlineData("FTDX5000MP", false)]
        [InlineData("FTDX3000", false)]
        [InlineData("FTDX1200", false)]
        [InlineData("FT-817", false)]
        public void TagsOnlyWhereTheRadioHasMt(string model, bool hasTags)
            => Assert.Equal(hasTags, MemoryCatFormat.HasTags(model));

        [Theory]
        [InlineData("FT-817")]
        [InlineData("FT-857")]
        [InlineData("FT-897")]
        [InlineData("FT-847")]
        public void FiveByteRadiosHaveNoMemoryCommands(string model)
            => Assert.True(MemoryCatFormat.HasNoMemoryCommands(model));

        [Theory]
        [InlineData("FTdx101MP", 117)]
        [InlineData("FTdx10", 117)]
        [InlineData("FT-710", 117)]
        [InlineData("FT-991A", 117)]
        [InlineData("FTDX5000D", 117)]
        [InlineData("FTDX1200", 117)]
        [InlineData("FTX-1", 99)]
        public void LastChannelForEachModel(string model, int last)
            => Assert.Equal(last, MemoryChannelPlanner.LastChannelFor(model));

        [Theory]
        [InlineData(100, "P-1L")]
        [InlineData(101, "P-1U")]
        [InlineData(116, "P-9L")]
        [InlineData(117, "P-9U")]
        [InlineData(5, "05")]
        public void ChannelNames(int ch, string name)
            => Assert.Equal(name, MemoryChannelPlanner.ChannelName(ch));

        [Fact]
        public void PmsIsOnlyWrittenByAMemoryThatNamesIt()
        {
            var list = new List<AppMemory>();
            for (int i = 1; i <= 99; i++) list.Add(new AppMemory { Label = $"M{i}", Channel = i });
            list.Add(new AppMemory { Label = "edge", Channel = 104 });
            list.Add(new AppMemory { Label = "spare" });
            var plan = MemoryChannelPlanner.PlanReplace(list, 117);
            Assert.Contains(plan.Writes, w => w.Memory.Label == "edge" && w.Channel == 104);
            Assert.DoesNotContain(plan.Writes, w => w.Memory.Label == "spare");
            Assert.Equal(1, plan.NoRoom);
        }

        [Fact]
        public void PmsChannelIgnoredOnARadioWithoutIt()
        {
            var plan = MemoryChannelPlanner.PlanReplace(
                [new AppMemory { Label = "edge", Channel = 104 }], MemoryChannelPlanner.LastChannelFor("FTX-1"));
            Assert.Equal(1, plan.Writes.Single().Channel);
        }
    }
}
