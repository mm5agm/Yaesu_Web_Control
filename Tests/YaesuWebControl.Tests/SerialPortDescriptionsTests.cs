using System.IO;
using Xunit;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests
{
    /// <summary>
    /// The Serial Port box in Settings marks the port that looks like a Yaesu
    /// CAT port: the Enhanced half (interface 00) of the radio's CP2105. It must
    /// never mark the Standard half, another make of radio or a keyer, and it
    /// must never open a port to find out.
    /// </summary>
    public class SerialPortDescriptionsTests
    {
        [Theory]
        [InlineData(@"USB\VID_10C4&PID_EA70&MI_00\7&2A1B3C4D&0&0000", SerialPortDescriptions.YaesuCat)]
        [InlineData(@"USB\VID_10C4&PID_EA70&MI_01\7&2A1B3C4D&0&0001", SerialPortDescriptions.YaesuStandard)]
        [InlineData(@"USB\VID_0C26&PID_0036&MI_00\8&1234&0&0000", null)]   // an Icom radio
        [InlineData(@"FTDIBUS\VID_0403+PID_6001+A1B2C3D4A\0000", null)]     // an FTDI cable or keyer
        [InlineData(@"ACPI\PNP0501\0", null)]                              // a built-in COM1
        public void WindowsRoles(string enumPath, string? role)
            => Assert.Equal(role, SerialPortDescriptions.RoleForWindowsDevice(enumPath));

        [Theory]
        [InlineData("/dev/serial/by-id/usb-Silicon_Labs_CP2105_Dual_USB_to_UART_Bridge_Controller_00A1B2C3-if00-port0", SerialPortDescriptions.YaesuCat)]
        [InlineData("/dev/serial/by-id/usb-Silicon_Labs_CP2105_Dual_USB_to_UART_Bridge_Controller_00A1B2C3-if01-port0", SerialPortDescriptions.YaesuStandard)]
        [InlineData("/dev/serial/by-id/usb-Icom_Inc._IC-7300_IC-7300_12345-if00-port0", null)]
        [InlineData("/dev/ttyUSB0", null)]
        [InlineData("/dev/cu.SLAB_USBtoUART", SerialPortDescriptions.YaesuCat)]
        [InlineData("/dev/cu.SLAB_USBtoUART3", null)]
        [InlineData("COM4", null)]
        public void PathRoles(string path, string? role)
            => Assert.Equal(role, SerialPortDescriptions.RoleForPath(path));

        [Fact]
        public void DescribeKeepsEveryPortInOrder()
        {
            var d = SerialPortDescriptions.Describe(new[] { "/dev/ttyS0", "/dev/serial/by-id/usb-Silicon_Labs_CP2105_x-if00-port0" });
            Assert.Equal(2, d.Count);
            Assert.Equal("/dev/ttyS0", d[0].Port);
            Assert.Equal(SerialPortDescriptions.YaesuCat, d[1].Role);
        }

        [Fact]
        public void ItNeverOpensAPort()
        {
            var src = File.ReadAllText(Locate("Services/SerialPortDescriptions.cs"));
            Assert.DoesNotContain("new SerialPort", src);
            Assert.DoesNotContain(".Open(", src);
        }

        private static string Locate(string relative)
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Yaesu_Web_Control.csproj")))
                dir = dir.Parent;
            return Path.Combine(dir!.FullName, relative);
        }
    }
}
