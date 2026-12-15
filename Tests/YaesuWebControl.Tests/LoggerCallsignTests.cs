using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Xml.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using RadioWebControl.Core.Services.Loggers;
using Yaesu_Web_Control.Controllers;
using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services;
using Yaesu_Web_Control.Services.Loggers;

namespace YaesuWebControl.Tests;

/// <summary>
/// A clicked spot's call for Log4OM (Rick W2JAZ, 2026-12-06): nothing is
/// sent while it's off, and when it's on the call reaches a stand-in for
/// Log4OM on loopback as a SetCallsign message. No radio is involved.
/// </summary>
public class LoggerCallsignTests
{
    [Fact]
    public void OffByDefault()
    {
        var s = new ApplicationSettings();
        Assert.False(s.Log4omCallsignEnabled);
        Assert.Equal("127.0.0.1", s.Log4omHost);
        Assert.Equal(2241, s.Log4omPort);
    }

    [Fact]
    public async Task Off_SendsNothing()
    {
        using var log4om = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        var port = ((IPEndPoint)log4om.Client.LocalEndPoint!).Port;
        var service = Service(new ApplicationSettings { Log4omCallsignEnabled = false, Log4omPort = port });

        var r = await service.SendCallsignAsync("DL1ABC");

        Assert.False(r.Sent);
        Assert.Contains("off", r.Message);
        Assert.Equal(0, log4om.Available);
    }

    [Fact]
    public async Task On_SendsSetCallsignToLog4om()
    {
        using var log4om = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        var port = ((IPEndPoint)log4om.Client.LocalEndPoint!).Port;
        var answered = Task.Run(async () =>
        {
            var got = await log4om.ReceiveAsync();
            var req = XElement.Parse(Encoding.UTF8.GetString(got.Buffer));
            var reply = Encoding.UTF8.GetBytes("<RemoteControlResponse>"
                + $"<MessageId>{req.Element("MessageId")!.Value}</MessageId>"
                + "<RemoteControlMessage>SetCallsign</RemoteControlMessage><Done>True</Done></RemoteControlResponse>");
            await log4om.SendAsync(reply, reply.Length, got.RemoteEndPoint);
            return req;
        });
        var service = Service(new ApplicationSettings { Log4omCallsignEnabled = true, Log4omHost = "127.0.0.1", Log4omPort = port });

        var r = await service.SendCallsignAsync("dl1abc");

        Assert.True(r.Sent);
        Assert.Equal("Sent DL1ABC to Log4OM", r.Message);
        var req = await answered;
        Assert.Equal("SetCallsign", req.Element("RemoteControlMessage")!.Value);
        Assert.Equal("DL1ABC", req.Element("Callsign")!.Value);
    }

    [Fact]
    public async Task On_RefusesSomethingThatIsNotACall()
    {
        var service = Service(new ApplicationSettings { Log4omCallsignEnabled = true });
        var r = await service.SendCallsignAsync("CQ");
        Assert.False(r.Sent);
    }

    [Theory]
    [InlineData(Log4omOutcome.Done, true, "Sent K1ABC to Log4OM")]
    [InlineData(Log4omOutcome.NoAnswer, true, "Sent K1ABC to Log4OM (no answer)")]
    [InlineData(Log4omOutcome.NotListening, false, "Log4OM isn't listening on 127.0.0.1:2241")]
    [InlineData(Log4omOutcome.Failed, false, "Couldn't reach Log4OM at 127.0.0.1:2241")]
    public void Describe(Log4omOutcome outcome, bool sent, string message)
    {
        var r = LoggerCallsignService.Describe(outcome, "K1ABC", "127.0.0.1", 2241);
        Assert.Equal(sent, r.Sent);
        Assert.Equal(message, r.Message);
    }

    [Fact]
    public async Task Controller_AnswersOkEvenWhenOff()
    {
        var controller = new LoggersController(Service(new ApplicationSettings()))
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        Assert.IsType<OkObjectResult>(controller.Status());
        Assert.IsType<OkObjectResult>(await controller.Callsign(new LoggersController.CallRequest("DL1ABC"), default));
    }

    [Fact]
    public async Task N3FJP_alone_takes_the_call_and_says_when_it_is_not_connected()
    {
        var s = new ApplicationSettings { AcLogEnabled = true, AcLogSendSpotCalls = true };
        var settings = new FakeSettings(s);
        using var acl = new Yaesu_Web_Control.Services.AcLog.AcLogClient(new NoRadio(), settings,
            NullLogger<Yaesu_Web_Control.Services.AcLog.AcLogClient>.Instance, null);
        var service = new LoggerCallsignService(settings, NullLogger<LoggerCallsignService>.Instance, acl);

        Assert.True(service.AcLogEnabled);
        Assert.False(service.Log4omEnabled);
        var r = await service.SendCallsignAsync("dl1abc");
        Assert.False(r.Sent);
        Assert.Equal("N3FJP isn't connected", r.Message);

        s.AcLogSendSpotCalls = false;
        Assert.False(service.AcLogEnabled);
        Assert.False((await service.SendCallsignAsync("DL1ABC")).Sent);
    }

    private sealed class NoRadio : Yaesu_Web_Control.Services.AcLog.IAcLogRadio
    {
        public long FrequencyA => 0;
        public string ModeA => "";
        public Task<bool> SetFrequencyAsync(long hz, CancellationToken ct) => Task.FromResult(false);
    }

    private static LoggerCallsignService Service(ApplicationSettings s) =>
        new(new FakeSettings(s), NullLogger<LoggerCallsignService>.Instance);

    private sealed class FakeSettings(ApplicationSettings s) : ISettingsService
    {
        public Task<ApplicationSettings> GetSettingsAsync() => Task.FromResult(s);
        public Task SaveSettingsAsync(ApplicationSettings settings) => Task.CompletedTask;
        public ApplicationSettings GetCachedSettings() => s;
        public string GetSettingsFilePath() => "";
        public void InvalidateCache() { }
        public void Dispose() { }
    }
}
