using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging.Abstractions;
using Yaesu_Web_Control.Hubs;
using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services;
using Yaesu_Web_Control.Services.Cw;

namespace YaesuWebControl.Tests;

/// <summary>
/// Choosing the paddle key line. What matters for safety: it starts as the
/// dry run, and it never opens the CAT port (which YWC holds with DTR
/// raised), on any OS. No test here opens a real port: the CAT port and the
/// missing port are names no PC has.
/// </summary>
public sealed class CwKeyingServiceTests
{
    private const string CatPort = "COM199";

    [Fact]
    public void Starts_as_the_dry_run()
    {
        using var service = CreateService();
        var status = service.LineStatus();
        Assert.Null(Prop(status, "keyPort"));
        Assert.Equal(CatPort, Prop(status, "catPort"));
    }

    [Fact]
    public void Refuses_the_CAT_port()
    {
        using var service = CreateService();
        var error = service.SetKeyPort(CatPort.ToLowerInvariant());
        Assert.NotNull(error);
        Assert.Contains("CAT port", error);
        Assert.Null(Prop(service.LineStatus(), "keyPort"));
    }

    [Fact]
    public void Refuses_a_port_that_is_not_there()
    {
        using var service = CreateService();
        var error = service.SetKeyPort("COM198");
        Assert.NotNull(error);
        Assert.Contains("not on this PC", error);
    }

    [Fact]
    public void Refuses_the_CAT_port_on_RTS_too()
    {
        using var service = CreateService();
        var error = service.SetKeyPort(CatPort, "RTS");
        Assert.NotNull(error);
        Assert.Contains("CAT port", error);
        Assert.Null(Prop(service.LineStatus(), "keySignal"));
    }

    [Theory]
    [InlineData("RTS", CwKeySignal.Rts)]
    [InlineData(" rts ", CwKeySignal.Rts)]
    [InlineData("DTR", CwKeySignal.Dtr)]
    [InlineData(null, CwKeySignal.Dtr)]
    [InlineData("", CwKeySignal.Dtr)]
    [InlineData("CTS", CwKeySignal.Dtr)]
    public void Signal_is_RTS_only_when_asked_for(string? text, CwKeySignal expected) =>
        Assert.Equal(expected, CwKeySignals.Parse(text));

    [Fact]
    public void Choosing_the_dry_run_always_works()
    {
        using var service = CreateService();
        Assert.Null(service.SetKeyPort(null));
    }

    [Fact]
    public void Says_where_it_has_been_tested()
    {
        using var service = CreateService();
        var status = service.LineStatus();
        Assert.Equal(OperatingSystem.IsWindows(), Prop(status, "tested"));
        Assert.Equal(150.0, Prop(status, "bufferMs"));
    }

    [Theory]
    [InlineData("usb-Silicon_Labs_CP2105_Dual_USB_to_UART_Bridge_Controller_01234567-if00-port0",
                "Silicon Labs CP2105 Dual USB to UART Bridge Controller: Enhanced port (/dev/ttyUSB0)")]
    [InlineData("usb-Silicon_Labs_CP2105_Dual_USB_to_UART_Bridge_Controller_01234567-if01-port0",
                "Silicon Labs CP2105 Dual USB to UART Bridge Controller: Standard port (/dev/ttyUSB0)")]
    [InlineData("usb-FTDI_FT232R_USB_UART_A10K1234-if00-port0", "FTDI FT232R USB UART, interface 0 (/dev/ttyUSB0)")]
    [InlineData("not-a-by-id-name", "/dev/ttyUSB0")]
    public void Names_Linux_ports_from_their_by_id_links(string id, string expected) =>
        Assert.Equal(expected, SerialCwKeyLine.DescribeById(id, "/dev/ttyUSB0"));

    private static object? Prop(object o, string name) => o.GetType().GetProperty(name)!.GetValue(o);

    private static CwKeyingService CreateService() =>
        new(new NoHub(), NullLogger<CwKeyingService>.Instance, new FakeSettingsService());

    // Reports are sent from a background task that catches failures, so a
    // hub with no clients is enough here.
    private sealed class NoHub : IHubContext<RadioHub>
    {
        public IHubClients Clients => null!;
        public IGroupManager Groups => null!;
    }

    private sealed class FakeSettingsService : ISettingsService
    {
        private ApplicationSettings _settings = new() { SerialPort = CatPort };
        public Task<ApplicationSettings> GetSettingsAsync() => Task.FromResult(_settings);
        public Task SaveSettingsAsync(ApplicationSettings settings) { _settings = settings; return Task.CompletedTask; }
        public ApplicationSettings GetCachedSettings() => _settings;
        public string GetSettingsFilePath() => Path.Combine(Path.GetTempPath(), "ywc-test-settings.json");
        public void InvalidateCache() { }
        public void Dispose() { }
    }
}
