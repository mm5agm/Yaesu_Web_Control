using System.Runtime.InteropServices;

namespace Yaesu_Web_Control.Services.Audio
{
    /// <summary>
    /// Which sound devices are inside the Yaesu, for the Radio RX and TX device
    /// boxes in Settings.
    ///
    /// A Yaesu with a USB socket has a small USB hub inside it, with two things
    /// on it: the Silicon Labs CP2105 (the COM ports) and a TI "USB AUDIO CODEC"
    /// (the sound card). Windows can say which hub a device is on, so a sound
    /// device on the same hub as a CP2105 is the radio's own. That tells it
    /// apart from an Icom, a capture box or a headset that also has "USB Audio"
    /// in its name.
    ///
    /// It only reads what Windows already knows about the devices. No sound
    /// device or port is opened. The person still chooses.
    /// </summary>
    public static class RadioAudioDevices
    {
        public sealed record Found(IReadOnlySet<string> Inputs, IReadOnlySet<string> Outputs)
        {
            public static readonly Found None = new(
                new HashSet<string>(StringComparer.OrdinalIgnoreCase),
                new HashSet<string>(StringComparer.OrdinalIgnoreCase));

            /// <summary>True when <paramref name="deviceName"/> is one of the radio's inputs or outputs.</summary>
            public bool IsRadio(string? deviceName, bool input) =>
                Matches(input ? Inputs : Outputs, deviceName);
        }

        /// <summary>
        /// The Windows names ("Line (USB AUDIO  CODEC)", "Speakers (USB AUDIO  CODEC)")
        /// of the recording and playback devices inside any Yaesu that is plugged in.
        /// Empty on Linux and macOS, and when no Yaesu is plugged in.
        /// </summary>
        public static Found Find()
        {
            if (!OperatingSystem.IsWindows()) return Found.None;
            try
            {
                using var root = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum");
                using var usb = root?.OpenSubKey("USB");
                if (root == null || usb == null) return Found.None;

                // 1. The hub each plugged-in CP2105 sits on.
                var hubs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using (var cp = usb.OpenSubKey(SerialPortDescriptions.Cp2105))
                {
                    foreach (var instance in cp?.GetSubKeyNames() ?? Array.Empty<string>())
                        if (ParentOf($@"USB\{SerialPortDescriptions.Cp2105}\{instance}") is { } hub)
                            hubs.Add(hub);
                }
                if (hubs.Count == 0) return Found.None;

                // 2. The other devices on those hubs, by their container (Windows'
                //    name for "one physical thing"; the sound card's endpoints share it).
                var containers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var device in usb.GetSubKeyNames())
                {
                    if (device.Contains("&MI_", StringComparison.OrdinalIgnoreCase)) continue;
                    if (device.Equals(SerialPortDescriptions.Cp2105, StringComparison.OrdinalIgnoreCase)) continue;
                    using var deviceKey = usb.OpenSubKey(device);
                    foreach (var instance in deviceKey?.GetSubKeyNames() ?? Array.Empty<string>())
                    {
                        var parent = ParentOf($@"USB\{device}\{instance}");
                        if (parent == null || !hubs.Contains(parent)) continue;
                        using var key = deviceKey!.OpenSubKey(instance);
                        if (key?.GetValue("ContainerID") is string container) containers.Add(container);
                    }
                }
                if (containers.Count == 0) return Found.None;

                // 3. The sound endpoints in those containers. Capture endpoints
                //    have ids starting {0.0.1., playback ones {0.0.0.
                var inputs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var outputs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using var endpoints = root.OpenSubKey(@"SWD\MMDEVAPI");
                foreach (var instance in endpoints?.GetSubKeyNames() ?? Array.Empty<string>())
                {
                    using var key = endpoints!.OpenSubKey(instance);
                    if (key?.GetValue("ContainerID") is not string container || !containers.Contains(container)) continue;
                    if (key.GetValue("FriendlyName") is not string name || string.IsNullOrWhiteSpace(name)) continue;
                    if (!IsPresent($@"SWD\MMDEVAPI\{instance}")) continue;
                    if (instance.StartsWith("{0.0.1.", StringComparison.Ordinal)) inputs.Add(name);
                    else if (instance.StartsWith("{0.0.0.", StringComparison.Ordinal)) outputs.Add(name);
                }
                return new Found(inputs, outputs);
            }
            catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException
                                           or IOException or DllNotFoundException or EntryPointNotFoundException)
            {
                // Without it the boxes still list every device, as before.
                return Found.None;
            }
        }

        /// <summary>
        /// Whether a sound library's device name is one of <paramref name="windowsNames"/>.
        /// Names can come back cut short (the old MME interface stops at 31
        /// characters), so a shortened name matches the start of the full one.
        /// </summary>
        public static bool Matches(IReadOnlySet<string> windowsNames, string? deviceName)
        {
            if (string.IsNullOrWhiteSpace(deviceName)) return false;
            if (windowsNames.Contains(deviceName)) return true;
            return deviceName.Length >= 24 &&
                   windowsNames.Any(n => n.StartsWith(deviceName, StringComparison.OrdinalIgnoreCase));
        }

        // ── Windows Configuration Manager: only devices that are plugged in now ──

        private const int CR_SUCCESS = 0;

        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
        private static extern int CM_Locate_DevNodeW(out uint devInst, string deviceId, int flags);

        [DllImport("cfgmgr32.dll")]
        private static extern int CM_Get_Parent(out uint parent, uint devInst, int flags);

        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
        private static extern int CM_Get_Device_IDW(uint devInst, char[] buffer, int length, int flags);

        private static bool IsPresent(string deviceId) =>
            CM_Locate_DevNodeW(out _, deviceId, 0) == CR_SUCCESS;

        // The device id of the parent (for a USB device, its hub), or null when
        // the device is not plugged in.
        private static string? ParentOf(string deviceId)
        {
            if (CM_Locate_DevNodeW(out var node, deviceId, 0) != CR_SUCCESS) return null;
            if (CM_Get_Parent(out var parent, node, 0) != CR_SUCCESS) return null;
            var buffer = new char[400];
            if (CM_Get_Device_IDW(parent, buffer, buffer.Length, 0) != CR_SUCCESS) return null;
            var id = new string(buffer).TrimEnd('\0');
            var end = id.IndexOf('\0');
            return end >= 0 ? id[..end] : id;
        }
    }
}
