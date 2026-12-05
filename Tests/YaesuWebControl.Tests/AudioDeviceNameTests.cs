// Windows only: the audio device code (AudioOutput, MicrophoneCapture) is not
// in the net10.0 build this test project uses, so this runs only in a Windows-TFM test build.
#if WINDOWS
using Yaesu_Web_Control.Services.Voice;
using Xunit;

namespace Yaesu_Web_Control.Tests
{
    /// <summary>MME cuts device names at 31 chars; the name shown and matched is tidied.</summary>
    public class AudioDeviceNameTests
    {
        [Theory]
        [InlineData("Microphone (UGREEN Camera Audio", "Microphone (UGREEN Camera Audio)")]
        [InlineData("1 - PHL 40B1U5600 (2- AMD High ", "1 - PHL 40B1U5600 (2- AMD High)")]
        [InlineData("Speakers (USB AUDIO  CODEC)", "Speakers (USB AUDIO  CODEC)")]
        [InlineData("Headset", "Headset")]
        [InlineData(null, "")]
        public void Normalize_trims_and_closes_a_cut_bracket(string? raw, string want)
        {
            Assert.Equal(want, MicrophoneCapture.Normalize(raw));
            Assert.Equal(want, AudioOutput.Normalize(raw));
        }

        [Fact]
        public void Normalize_is_the_same_twice_so_saved_names_still_match()
        {
            var once = MicrophoneCapture.Normalize("Microphone (UGREEN Camera Audio");
            Assert.Equal(once, MicrophoneCapture.Normalize(once));
        }
    }
}
#endif
