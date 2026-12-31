using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using RadioWebControl.Core.Services;
using Xunit;

namespace RadioWebControl.Core.Tests;

public class TcpPortsTests
{
    [Fact]
    public void TheWantedPortIsUsedWhenItIsFree()
        => Assert.Equal(8080, TcpPorts.FirstFree(8080, _ => true, refused: _ => false));

    [Fact]
    public void AReservedBlockIsPassedOver()
    {
        var tried = new List<int>();
        Assert.Equal(8160, TcpPorts.FirstFree(8080, _ => true, tried, p => p is >= 8061 and <= 8159));
        Assert.Equal([8160], tried);
    }

    [Fact]
    public void ItGivesUpAfterTenPortsInUse()
    {
        var tried = new List<int>();
        Assert.Null(TcpPorts.FirstFree(8080, _ => false, tried, _ => false));
        Assert.Equal(Enumerable.Range(8080, 10), tried);
    }

    [Fact]
    public void ItStopsAtTheLastPort()
        => Assert.Null(TcpPorts.FirstFree(65530, _ => false, refused: _ => false));

    [Fact]
    public void APortInUseIsReportedAsInUse()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try { Assert.Contains(((IPEndPoint)listener.LocalEndpoint).Port, TcpPorts.InUse()); }
        finally { listener.Stop(); }
    }

    /// <summary>Whatever this PC has reserved: a port that isn't refused can be opened, and a refused one can't.</summary>
    [Fact]
    public void RefusedAgreesWithOpeningThePort()
    {
        var inUse = TcpPorts.InUse();
        foreach (int port in Enumerable.Range(16950, 160).Where(p => !inUse.Contains(p)))
        {
            var error = SocketError.Success;
            var listener = new TcpListener(IPAddress.Loopback, port);
            try { listener.Start(); }
            catch (SocketException ex) { error = ex.SocketErrorCode; }
            finally { listener.Stop(); }
            if (error is SocketError.Success or SocketError.AccessDenied)
                Assert.Equal(error == SocketError.AccessDenied, TcpPorts.Refused(port));
        }
    }
}
