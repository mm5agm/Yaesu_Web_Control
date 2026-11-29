namespace Yaesu_Web_Control.Services
{
    /// <summary>
    /// What each serial port is, for the Serial Port box in Settings: the name
    /// Windows gives it ("Silicon Labs Dual CP2105 USB to UART Bridge: Enhanced
    /// COM Port") and whether it looks like a Yaesu radio's CAT port.
    ///
    /// It only reads names Windows (or Linux, or macOS) already has. No port is
    /// opened and nothing is sent to the radio. The person still chooses the port.
    ///
    /// Yaesu radios with a USB socket (FTdx101, FTdx10, FT-710, FT-991A,
    /// FTDX3000) have a Silicon Labs CP2105 inside. Its first half (Enhanced,
    /// interface 00) is CAT; the second (Standard, interface 01) is for PTT and
    /// keying lines and is the one people pick by mistake.
    /// </summary>
    public static class SerialPortDescriptions
    {
        public const string Cp2105 = "VID_10C4&PID_EA70";

        public const string YaesuCat = "yaesu-cat";
        public const string YaesuStandard = "yaesu-standard";

        public sealed record PortDetail(string Port, string? Description, string? Role);

        /// <summary>A detail for each port in <paramref name="ports"/>, in the same order.</summary>
        public static IReadOnlyList<PortDetail> Describe(IEnumerable<string> ports)
        {
            var windows = OperatingSystem.IsWindows() ? WindowsNames() : new Dictionary<string, (string? Name, string Path)>();
            return ports.Select(p =>
            {
                if (windows.TryGetValue(p, out var w))
                    return new PortDetail(p, w.Name, RoleForWindowsDevice(w.Path));
                return new PortDetail(p, null, RoleForPath(p));
            }).ToList();
        }

        /// <summary>The role of a Windows device, from its Enum key path (USB\VID_10C4&amp;PID_EA70&amp;MI_00\...).</summary>
        public static string? RoleForWindowsDevice(string enumPath)
        {
            if (!enumPath.Contains(Cp2105, StringComparison.OrdinalIgnoreCase)) return null;
            if (enumPath.Contains("&MI_00", StringComparison.OrdinalIgnoreCase)) return YaesuCat;
            if (enumPath.Contains("&MI_01", StringComparison.OrdinalIgnoreCase)) return YaesuStandard;
            return null;
        }

        /// <summary>
        /// The role of a Linux /dev/serial/by-id name (usb-Silicon_Labs_CP2105_..._xxxx-if00-port0)
        /// or a Mac name (/dev/cu.SLAB_USBtoUART, then cu.SLAB_USBtoUART3 for the Standard half).
        /// </summary>
        public static string? RoleForPath(string path)
        {
            var name = path.Replace('\\', '/');
            name = name[(name.LastIndexOf('/') + 1)..];
            if (name.Contains("CP2105", StringComparison.OrdinalIgnoreCase))
            {
                if (name.Contains("-if00", StringComparison.Ordinal)) return YaesuCat;
                if (name.Contains("-if01", StringComparison.Ordinal)) return YaesuStandard;
                return null;
            }
            if (name.Equals("cu.SLAB_USBtoUART", StringComparison.Ordinal)) return YaesuCat;
            return null;
        }

        // Port name -> (FriendlyName, Enum key path), from HKLM\SYSTEM\CurrentControlSet\Enum.
        // Only the buses serial ports sit on, so it stays quick.
        private static Dictionary<string, (string? Name, string Path)> WindowsNames()
        {
            var result = new Dictionary<string, (string? Name, string Path)>(StringComparer.OrdinalIgnoreCase);
            if (!OperatingSystem.IsWindows()) return result;
            try
            {
                using var root = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum");
                if (root == null) return result;
                foreach (var bus in new[] { "USB", "FTDIBUS", "ACPI", "BTHENUM", "PCI" })
                {
                    using var busKey = root.OpenSubKey(bus);
                    if (busKey == null) continue;
                    foreach (var device in busKey.GetSubKeyNames())
                    {
                        using var deviceKey = busKey.OpenSubKey(device);
                        if (deviceKey == null) continue;
                        foreach (var instance in deviceKey.GetSubKeyNames())
                        {
                            using var key = deviceKey.OpenSubKey(instance);
                            using var parameters = key?.OpenSubKey("Device Parameters");
                            if (parameters?.GetValue("PortName") is not string port || !port.StartsWith("COM", StringComparison.OrdinalIgnoreCase)) continue;
                            var name = key?.GetValue("FriendlyName") as string;
                            // A port can be listed more than once (unplugged devices keep their key);
                            // the first with a name wins.
                            if (!result.TryGetValue(port, out var had) || had.Name == null)
                                result[port] = (string.IsNullOrWhiteSpace(name) ? null : name, $@"{bus}\{device}\{instance}");
                        }
                    }
                }
            }
            catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
            {
                // Without the names the box still lists the ports, as before.
            }
            return result;
        }
    }
}
