using Xunit;
using RadioWebControl.Core.Models;
using Yaesu_Web_Control.Controllers;

namespace YaesuWebControl.Tests
{
    /// <summary>
    /// The tag in an MT{ch}; reply (FTDX101 layout: MT, channel 3, frequency
    /// 9, clarifier 5, then P4-P11 in 9, tag from character 29). Import used
    /// to need the reply padded to 40 characters and dropped the 12th, so a
    /// short tag such as TEST-14MHz came in as CH002.
    /// </summary>
    public class MemoryTagTests
    {
        // MT 002 014074000 +0000 0 0 2 1 0 00 0 0  = 28 characters before the tag.
        private const string Head = "MT002014074000+0000" + "002100000";

        [Fact]
        public void HeadIsTwentyEightCharacters() => Assert.Equal(28, Head.Length);

        [Theory]
        [InlineData("TEST-14MHz", "TEST-14MHz")]      // short tag, not padded
        [InlineData("TEST-14MHz  ", "TEST-14MHz")]    // padded to 12
        [InlineData("ABCDEFGHIJKL", "ABCDEFGHIJKL")]  // all 12 kept
        public void ReadsTheTag(string tagField, string expected)
            => Assert.Equal(expected, MemoryController.MemoryTag(Head + tagField));

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("?")]
        [InlineData("MT002014074000+0000002100000")]  // no tag field at all
        [InlineData("MT002014074000+0000002100000            ")]  // blank tag
        public void NoTag(string? reply) => Assert.Null(MemoryController.MemoryTag(reply));

        // MW and MT layouts from the CAT manuals (YWC #682): the FTdx101MP
        // refused the FT-991A's longer MW with "?;".
        private static readonly AppMemory Mem = new()
        {
            Label = "EXPORT-TEST", FrequencyHz = 7_082_900, Mode = "CW-U"
        };

        [Theory]
        [InlineData("FTDX101MP", "MW001007082900+000000300000;")]
        [InlineData("FTDX10",    "MW001007082900+000000300000;")]
        [InlineData("FT-710",    "MW001007082900+000000300000;")]
        [InlineData("FTDX3000",  "MW001007082900+000000300000;")]
        [InlineData("FT-991A",   "MW001007082900+0000003000000;")]
        public void MemoryWriteFitsTheRadio(string model, string expected)
            => Assert.Equal(expected, MemoryController.MwCommand(Mem, 1, model));

        [Fact]
        public void TagWritePutsTheTagWhereTheRadioReadsIt()
        {
            var cmd = MemoryController.MtCommand(Mem, 1);
            Assert.Equal("MT001007082900+0000003000000EXPORT-TEST ;", cmd);
            Assert.Equal("EXPORT-TEST", MemoryController.MemoryTag(cmd.TrimEnd(';')));
        }
    }
}
