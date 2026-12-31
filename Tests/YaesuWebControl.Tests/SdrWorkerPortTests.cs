using System.Net;
using System.Net.Sockets;
using Xunit;
using Yaesu_Web_Control.Services.Sdr;

namespace YaesuWebControl.Tests;

/// <summary>The port each SDR worker is given. Windows can reserve some, or all, of 17001-17099.</summary>
public class SdrWorkerPortTests
{
    [Fact]
    public void BothWorkersGetPortsThatOpen()
    {
        int a = WorkerProcess.PickFreePort(), b = WorkerProcess.PickFreePort();
        Assert.NotEqual(a, b);
        foreach (int port in new[] { a, b })
        {
            var listener = new TcpListener(IPAddress.Loopback, port);
            listener.Start();
            listener.Stop();
        }
    }

    [Fact]
    public void ReservedPortsArePassedOver()
        => Assert.InRange(WorkerProcess.PickFreePort(p => p < 17060), 17060, 17099);

    [Fact]
    public void WithTheWholeRangeReservedTheyStillGetTwoPorts()
    {
        int a = WorkerProcess.PickFreePort(_ => true), b = WorkerProcess.PickFreePort(_ => true);
        Assert.NotEqual(a, b);
        Assert.False(a is >= 17001 and <= 17099 && b is >= 17001 and <= 17099);
    }
}
