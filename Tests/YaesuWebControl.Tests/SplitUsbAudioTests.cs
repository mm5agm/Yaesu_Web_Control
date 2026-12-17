using System;
using Yaesu_Web_Control.Services;
using Yaesu_Web_Control.Services.Audio;
using Xunit;

namespace YaesuWebControl.Tests
{
    /// <summary>
    /// VFO B's Filter Function Display (Don KE2DC, discussion #638): MAIN is the
    /// left side of the radio's USB audio and SUB the right, so each VFO's bars
    /// come from its own side.
    /// </summary>
    public class SplitUsbAudioTests
    {
        [Theory]
        [InlineData("FTdx101MP", true)]
        [InlineData("FTdx101D", true)]
        [InlineData("FTX-1", true)]
        [InlineData("FTDX5000MP", false)]
        [InlineData("FTdx10", false)]
        [InlineData("FT-710", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void OnlyTheseRadiosSplitTheirUsbAudio(string? model, bool split) =>
            Assert.Equal(split, RadioCapabilities.HasSplitUsbAudio(model));

        [Fact]
        public void EachSideIsTakenOnItsOwn()
        {
            float[] stereo = { 0.2f, -0.4f, 0.6f, -0.8f };
            var left = new float[2];
            var right = new float[2];

            RadioAudioBridgeService.TakeChannel(stereo, 0, 0.5f, left);
            RadioAudioBridgeService.TakeChannel(stereo, 1, 0.5f, right);

            Assert.Equal(new[] { 0.1f, 0.3f }, left);
            Assert.Equal(new[] { -0.2f, -0.4f }, right);
        }

        [Fact]
        public void GainCannotPushASideOutOfRange()
        {
            var left = new float[1];
            RadioAudioBridgeService.TakeChannel(new[] { 0.9f, 0f }, 0, 4f, left);
            Assert.Equal(1f, left[0]);
        }
    }
}
