using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using RadioWebControl.Core.Services.TxSafety;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

/// <summary>No radio transmits while more than one is connected.</summary>
public sealed class OneRadioTransmitTests : IDisposable
{
    private const string No = "another radio";
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "OneRadioTransmitTests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try { Directory.Delete(_folder, true); } catch (IOException) { }
    }

    private sealed class Link : ICatTransport
    {
        public readonly List<string> Sent = new();
        public bool Rts;
        public string PortName => "COM199";
        public int BaudRate => 38400;
        public bool IsOpen { get; private set; }
        public int BytesToRead => 3;
        public event Action<string>? DataReceived;
        public void Open() => IsOpen = true;
        public string ReadExisting() => "abc";
        public void Write(byte[] b, int o, int c) => Sent.Add(Encoding.ASCII.GetString(b, o, c));
        public void Close() => IsOpen = false;
        public bool RaiseRts() => Rts = true;
        public void LowerRts() => Rts = false;
        public void Dispose() { }
        public void Say(string s) => DataReceived?.Invoke(s);
    }

    private static List<string> Write(string text, string? refusal)
    {
        var link = new Link();
        var bytes = Encoding.ASCII.GetBytes(text);
        new TransmitGateTransport(link, () => refusal, NullLogger.Instance).Write(bytes, 0, bytes.Length);
        return link.Sent;
    }

    [Theory]
    [InlineData("TX1;")]
    [InlineData("TX2;")]
    [InlineData("tx1;")]
    [InlineData(" TX1 ;")]
    [InlineData("\0TX1;")]
    [InlineData("TX1")]
    [InlineData("MX1;")]
    [InlineData("AC002;")]
    [InlineData("AC103;")]
    [InlineData("KY6;")]
    [InlineData("KY01;")]
    [InlineData("PB01;")]
    [InlineData("VX1;")]
    public void Commands_that_key_the_radio_are_dropped(string command)
    {
        Assert.Empty(Write(command, No));
        Assert.Equal(command, Assert.Single(Write(command, null)));
    }

    [Theory]
    [InlineData("TX0;")]
    [InlineData("TX;")]
    [InlineData("MX0;")]
    [InlineData("VX0;")]
    [InlineData("PB00;")]
    [InlineData("AC000;")]
    [InlineData("AC001;")]
    [InlineData("AC;")]
    [InlineData("FA014074000;")]
    [InlineData("KM1CQ TX1 TEST;")]
    public void Everything_else_goes_through(string command) => Assert.Equal(command, Assert.Single(Write(command, No)));

    [Fact]
    public void Only_the_keying_part_of_a_line_is_dropped() =>
        Assert.Equal("FA014074000;MD02;", Assert.Single(Write("FA014074000;TX1;MD02;", No)));

    [Fact]
    public void The_rest_of_the_link_is_passed_on()
    {
        var link = new Link();
        ICatTransport gate = new TransmitGateTransport(link, () => null, NullLogger.Instance);
        var got = "";
        gate.DataReceived += s => got += s;
        gate.Open();
        link.Say("IF;");
        Assert.True(gate.IsOpen);
        Assert.Equal("IF;", got);
        Assert.Equal("abc", gate.ReadExisting());
        Assert.Equal(3, gate.BytesToRead);
        Assert.True(gate.RaiseRts());
        Assert.True(link.Rts);
        gate.LowerRts();
        Assert.False(link.Rts);
        gate.Close();
        Assert.False(link.IsOpen);
    }

    [Fact]
    public async Task Our_transmission_is_stopped_when_another_radio_connects()
    {
        using var ours = new ConnectedRadios(_folder, () => "Ours");
        using var other = new ConnectedRadios(_folder, () => "Other");
        bool connected = true, transmitting = true;
        int stops = 0;
        var service = new OneRadioTransmitService(ours, () => connected, () => transmitting,
            _ => { stops++; return Task.CompletedTask; }, NullLogger<OneRadioTransmitService>.Instance);

        Assert.False(await service.TickAsync(0, default));
        other.SetConnected(true);
        Assert.True(await service.TickAsync(250, default));
        Assert.False(await service.TickAsync(500, default));
        Assert.True(await service.TickAsync(2300, default));
        Assert.Equal(2, stops);
        Assert.Equal(new[] { "Other" }, service.Others());

        transmitting = false;
        Assert.False(await service.TickAsync(5000, default));
        // Disconnecting ours frees the other one.
        connected = false;
        await service.TickAsync(5250, default);
        Assert.Null(other.Refusal());
        Assert.Empty(service.Others());
    }

    [Fact]
    public async Task A_radio_that_is_not_answering_does_not_stop_another()
    {
        using var ours = new ConnectedRadios(_folder, () => "Ours");
        using var other = new ConnectedRadios(_folder, () => "Other");
        other.SetConnected(true);
        var service = new OneRadioTransmitService(ours, () => false, () => false,
            _ => Task.CompletedTask, NullLogger<OneRadioTransmitService>.Instance);
        await service.TickAsync(0, default);
        Assert.Null(other.Refusal());
    }
}
