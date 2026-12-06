using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Xml.Linq;
using RadioWebControl.Core.Services.Loggers;

namespace RadioWebControl.Core.Tests.Loggers;

public class Log4omRemoteControlTests
{
    private static readonly Guid Id = Guid.Parse("c0fc027f-d09e-49f5-9ca6-33a11e05a053");

    [Fact]
    public void BuildSetCallsign_MatchesTheInterfaceDocument()
    {
        var xml = XElement.Parse(Log4omRemoteControl.BuildSetCallsign(Id, "G4POP"));
        Assert.Equal("RemoteControlRequest", xml.Name.LocalName);
        Assert.Equal("C0FC027F-D09E-49F5-9CA6-33A11E05A053", xml.Element("MessageId")!.Value);
        Assert.Equal("SetCallsign", xml.Element("RemoteControlMessage")!.Value);
        Assert.Equal("G4POP", xml.Element("Callsign")!.Value);
    }

    [Fact]
    public void BuildAlive_HasNoPayload()
    {
        var xml = XElement.Parse(Log4omRemoteControl.BuildAlive(Id));
        Assert.Equal("Alive", xml.Element("RemoteControlMessage")!.Value);
        Assert.Equal(2, xml.Elements().Count());
    }

    [Theory]
    [InlineData("dl1abc", "DL1ABC")]
    [InlineData(" W2JAZ ", "W2JAZ")]
    [InlineData("VP2E/W2JAZ", "VP2E/W2JAZ")]
    [InlineData("EA8/MM5AGM/P", "EA8/MM5AGM/P")]
    [InlineData("<K1ABC>&", "K1ABC")]   // markup can't get into the XML
    public void CleanCallsign_KeepsLettersDigitsAndSlash(string given, string expected) =>
        Assert.Equal(expected, Log4omRemoteControl.CleanCallsign(given));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("AB")]
    [InlineData("CQ")]
    [InlineData("TEST")]
    [InlineData("12345")]
    public void CleanCallsign_RefusesWhatIsNotACall(string? given) =>
        Assert.Null(Log4omRemoteControl.CleanCallsign(given));

    [Theory]
    [InlineData(2241, 2241)]
    [InlineData(0, 2241)]
    [InlineData(70000, 2241)]
    public void ClampPort(int given, int expected) => Assert.Equal(expected, Log4omRemoteControl.ClampPort(given));

    [Theory]
    [InlineData("192.168.1.20", "192.168.1.20")]
    [InlineData(" shack-pc ", "shack-pc")]
    [InlineData("", "127.0.0.1")]
    [InlineData("a b", "127.0.0.1")]
    public void CleanHost(string given, string expected) => Assert.Equal(expected, Log4omRemoteControl.CleanHost(given));

    [Fact]
    public void IsDone_TrueForTheDocumentedAnswer()
    {
        const string answer = """
            <RemoteControlResponse >
                <MessageId>C0FC027F-D09E-49F5-9CA6-33A11E05A053</MessageId>
                <RemoteControlMessage>SetCallsign</RemoteControlMessage>
                <Done>True</Done>
            </RemoteControlResponse >
            """;
        Assert.True(Log4omRemoteControl.IsDone(answer, Id));
    }

    [Theory]
    [InlineData("<RemoteControlResponse><MessageId>C0FC027F-D09E-49F5-9CA6-33A11E05A053</MessageId><Done>False</Done></RemoteControlResponse>")]
    [InlineData("<RemoteControlResponse><MessageId>00000000-0000-0000-0000-000000000001</MessageId><Done>True</Done></RemoteControlResponse>")]
    [InlineData("<RadioInfo><app>LOG4OM</app></RadioInfo>")]
    [InlineData("not xml")]
    [InlineData("")]
    public void IsDone_FalseOtherwise(string answer) => Assert.False(Log4omRemoteControl.IsDone(answer, Id));

    // A stand-in for Log4OM on loopback: answers each request with Done True.
    private static (UdpClient Server, int Port, Task<string> Received) FakeLog4om(bool answer)
    {
        var server = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        var port = ((IPEndPoint)server.Client.LocalEndPoint!).Port;
        var received = Task.Run(async () =>
        {
            var got = await server.ReceiveAsync();
            var text = Encoding.UTF8.GetString(got.Buffer);
            if (answer)
            {
                var req = XElement.Parse(text);
                var reply = "<RemoteControlResponse>"
                    + $"<MessageId>{req.Element("MessageId")!.Value}</MessageId>"
                    + $"<RemoteControlMessage>{req.Element("RemoteControlMessage")!.Value}</RemoteControlMessage>"
                    + "<Done>True</Done></RemoteControlResponse>";
                var bytes = Encoding.UTF8.GetBytes(reply);
                await server.SendAsync(bytes, bytes.Length, got.RemoteEndPoint);
            }
            return text;
        });
        return (server, port, received);
    }

    [Fact]
    public async Task SetCallsign_ReportsDoneWhenLog4omAnswers()
    {
        var (server, port, received) = FakeLog4om(answer: true);
        using (server)
        {
            var outcome = await new Log4omClient().SetCallsignAsync("127.0.0.1", port, "DL1ABC", TimeSpan.FromSeconds(3));
            Assert.Equal(Log4omOutcome.Done, outcome);
            Assert.Equal("DL1ABC", XElement.Parse(await received).Element("Callsign")!.Value);
        }
    }

    [Fact]
    public async Task Alive_ReportsNoAnswerWhenNothingComesBack()
    {
        var (server, port, received) = FakeLog4om(answer: false);
        using (server)
        {
            var outcome = await new Log4omClient().AliveAsync("127.0.0.1", port, TimeSpan.FromMilliseconds(300));
            Assert.Equal(Log4omOutcome.NoAnswer, outcome);
            Assert.Equal("Alive", XElement.Parse(await received).Element("RemoteControlMessage")!.Value);
        }
    }

    [Fact]
    public async Task Alive_ReportsNotListeningOrNoAnswerOnAClosedPort()
    {
        int port;
        using (var probe = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))
            port = ((IPEndPoint)probe.Client.LocalEndPoint!).Port;
        var outcome = await new Log4omClient().AliveAsync("127.0.0.1", port, TimeSpan.FromMilliseconds(500));
        // Windows and Linux report the ICMP refusal; some hosts just stay silent.
        Assert.Contains(outcome, new[] { Log4omOutcome.NotListening, Log4omOutcome.NoAnswer });
    }
}
