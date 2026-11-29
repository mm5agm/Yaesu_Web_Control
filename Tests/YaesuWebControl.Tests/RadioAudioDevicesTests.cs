using System.Collections.Generic;
using System.IO;
using Xunit;
using Yaesu_Web_Control.Services.Audio;

namespace YaesuWebControl.Tests
{
    /// <summary>
    /// The Radio RX and TX device boxes in Settings mark (★) the sound devices
    /// inside the Yaesu. The mark must match the names the sound library gives,
    /// even when they are cut short, must not match other devices, and finding
    /// them must never open a sound device.
    /// </summary>
    public class RadioAudioDevicesTests
    {
        private static readonly HashSet<string> Names = new(System.StringComparer.OrdinalIgnoreCase)
        {
            "Line (USB AUDIO  CODEC)",
            "Microphone (Realtek(R) Audio with a long name)",
        };

        [Theory]
        [InlineData("Line (USB AUDIO  CODEC)", true)]
        [InlineData("line (usb audio  codec)", true)]          // case does not matter
        [InlineData("Microphone (Realtek(R) Audio ", true)]   // cut short at 29+ characters
        [InlineData("Line (USB", false)]                       // too short to trust
        [InlineData("Line (USB AUDIO  CODEC) 2", false)]       // a second, different device
        [InlineData("Speakers (USB AUDIO  CODEC)", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void Matches(string? name, bool expected)
            => Assert.Equal(expected, RadioAudioDevices.Matches(Names, name));

        [Fact]
        public void NoneMarksNothing()
        {
            Assert.False(RadioAudioDevices.Found.None.IsRadio("Line (USB AUDIO  CODEC)", input: true));
            Assert.False(RadioAudioDevices.Found.None.IsRadio("Speakers (USB AUDIO  CODEC)", input: false));
        }

        [Fact]
        public void InputsAndOutputsAreKeptApart()
        {
            var found = new RadioAudioDevices.Found(
                new HashSet<string> { "Line (USB AUDIO  CODEC)" },
                new HashSet<string> { "Speakers (USB AUDIO  CODEC)" });
            Assert.True(found.IsRadio("Line (USB AUDIO  CODEC)", input: true));
            Assert.False(found.IsRadio("Line (USB AUDIO  CODEC)", input: false));
            Assert.True(found.IsRadio("Speakers (USB AUDIO  CODEC)", input: false));
        }

        [Fact]
        public void FindNeverThrows()
        {
            var found = RadioAudioDevices.Find();
            Assert.NotNull(found.Inputs);
            Assert.NotNull(found.Outputs);
        }

        [Fact]
        public void ItNeverOpensADevice()
        {
            var src = File.ReadAllText(Locate("Services/Audio/RadioAudioDevices.cs"));
            Assert.DoesNotContain("new SerialPort", src);
            Assert.DoesNotContain("WasapiCapture", src);
            Assert.DoesNotContain("WasapiOut", src);
            Assert.DoesNotContain(".Open(", src);
            Assert.DoesNotContain("CreateSubKey", src);
            Assert.DoesNotContain("SetValue", src);
        }

        private static string Locate(string relative)
        {
            var dir = new DirectoryInfo(System.AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Yaesu_Web_Control.csproj")))
                dir = dir.Parent;
            return Path.Combine(dir!.FullName, relative);
        }
    }
}
