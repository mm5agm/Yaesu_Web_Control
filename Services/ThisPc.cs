using System.Net;
using System.Net.NetworkInformation;

namespace Yaesu_Web_Control.Services
{
    /// <summary>
    /// Whether a connection comes from the PC YWC runs on: loopback, or one of
    /// this PC's own network addresses (a browser on this PC that opened YWC
    /// by its LAN address, say http://192.168.1.20:8080).
    /// </summary>
    public static class ThisPc
    {
        public static bool Is(IPAddress? remote)
        {
            if (remote is null) return false;
            if (remote.IsIPv4MappedToIPv6) remote = remote.MapToIPv4();
            if (IPAddress.IsLoopback(remote)) return true;
            try
            {
                foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
                    foreach (var ua in nic.GetIPProperties().UnicastAddresses)
                    {
                        var a = ua.Address.IsIPv4MappedToIPv6 ? ua.Address.MapToIPv4() : ua.Address;
                        if (a.Equals(remote)) return true;
                    }
            }
            catch (NetworkInformationException) { }
            return false;
        }
    }
}
