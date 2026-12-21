using Xunit;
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
    }
}
