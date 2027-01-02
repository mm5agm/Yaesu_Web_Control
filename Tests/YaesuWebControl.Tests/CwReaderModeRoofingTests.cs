using System.Reflection;
using Microsoft.Extensions.Logging.Abstractions;
using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services;
using Yaesu_Web_Control.Services.Cw;

namespace YaesuWebControl.Tests;

// The CW Reader's All stations list needs the band let in. On the FTdx10 and
// FTdx101 that means the roofing filter too, and the operator's own one has to
// come back, width and all. The radio here is a stand-in that, like the real
// one, answers RF in different codes from those it is set with.
public sealed class CwReaderModeRoofingTests
{
    [Theory]
    [InlineData("FTdx101MP", 9, "4")]      // 600 Hz
    [InlineData("FTdx10", 10, "5")]        // 300 Hz
    public async Task ANarrowRoofingFilter_IsOpenedForTheList_AndPutBackOnStop(string model, int code, string setCode)
    {
        var (mode, radio) = New(model);
        radio.Roofing = code.ToString("X");

        await mode.OpenForAllStationsAsync(3000);
        Assert.Equal("7", radio.Roofing);
        Assert.NotEqual(FakeRadio.OwnWidth, radio.Width);
        Assert.True(mode.IsOn);

        // Opened again from a chosen station, it must not save its own 3 kHz.
        await mode.OpenForAllStationsAsync(3000);
        await mode.RestoreAsync();

        Assert.Equal(code.ToString("X"), radio.Roofing);
        Assert.Equal(FakeRadio.OwnWidth, radio.Width);
        Assert.Contains($"RF0{setCode};", radio.Sent);
        Assert.False(mode.IsOn);
    }

    [Fact]
    public async Task AStationChosen_GetsTheNarrowRoofingFilterBack_AndANarrowWidth()
    {
        var (mode, radio) = New("FTdx101MP");
        radio.Roofing = "9";

        await mode.OpenForAllStationsAsync(3000);
        int open = int.Parse(radio.Width);
        await mode.ApplyForAutoAsync(250);

        Assert.Equal("9", radio.Roofing);
        Assert.True(int.Parse(radio.Width) < open);
        await mode.RestoreAsync();
        Assert.Equal(FakeRadio.OwnWidth, radio.Width);
    }

    [Theory]
    [InlineData("FTdx101MP", "7")]         // open enough already
    [InlineData("FTdx101MP", "6")]
    [InlineData("FT-991A", "9")]           // not a radio this knows the codes for
    public async Task OtherwiseTheRoofingFilterIsLeftAlone(string model, string code)
    {
        var (mode, radio) = New(model);
        radio.Roofing = code;

        await mode.OpenForAllStationsAsync(3000);
        await mode.RestoreAsync();

        Assert.DoesNotContain(radio.Sent, c => c.StartsWith("RF0") && c.Length > 4);
        Assert.Equal(code, radio.Roofing);
    }

    private static (CwReaderModeService, FakeRadio) New(string model)
    {
        var (state, dispatcher) = ModeVfoRoutingTests.NewDispatcher(singleReceiver: false, activeVfo: 0);
        state.RadioModel = model;
        state.ModeA = "CW-U";
        var mux = new CatMultiplexerService(NullLogger<CatMultiplexerService>.Instance,
            new CatMessageBuffer(NullLogger<CatMessageBuffer>.Instance), dispatcher, state);
        var radio = new FakeRadio();
        mux.AttachTransport(radio);

        var cat = DispatchProxy.Create<ICatClient, ToMux>();
        ((ToMux)(object)cat).Mux = mux;
        var settings = DispatchProxy.Create<ISettingsService, FixedSettings>();
        ((FixedSettings)(object)settings).Settings = new ApplicationSettings { RadioModel = model };
        return (new CwReaderModeService(cat, mux, state, settings, NullLogger<CwReaderModeService>.Instance), radio);
    }

    public class ToMux : DispatchProxy
    {
        public CatMultiplexerService Mux { get; set; } = null!;
        protected override object? Invoke(MethodInfo? method, object?[]? args) => method!.Name switch
        {
            "get_IsConnected" => true,
            nameof(ICatClient.SendCommandAsync) => Mux.SendCommandAsync((string)args![0]!, (string)args[1]!, (CancellationToken)args[2]!, (int)args[3]!),
            nameof(ICatClient.SendSetAsync) => Mux.SendSetAsync((string)args![0]!),
            _ => throw new NotSupportedException(method.Name),
        };
    }

    public class FixedSettings : DispatchProxy
    {
        public ApplicationSettings Settings { get; set; } = null!;
        protected override object? Invoke(MethodInfo? method, object?[]? args) => method!.Name switch
        {
            nameof(ISettingsService.GetSettingsAsync) => Task.FromResult(Settings),
            _ => throw new NotSupportedException(method.Name),
        };
    }

    private sealed class FakeRadio : ICatTransport
    {
        public const string OwnWidth = "08";
        public string Roofing = "7", Width = OwnWidth;
        public List<string> Sent { get; } = new();

        public string PortName => "TEST";
        public int BaudRate => 38400;
        public bool IsOpen { get; private set; }
        public int BytesToRead => 0;
        public event Action<string>? DataReceived;
        public void Open() => IsOpen = true;
        public string ReadExisting() => "";
        public void Close() => IsOpen = false;
        public void Dispose() => Close();

        public void Write(byte[] buffer, int offset, int count)
        {
            string c = System.Text.Encoding.ASCII.GetString(buffer, offset, count);
            lock (Sent) Sent.Add(c);
            string body = c.TrimEnd(';');
            string? reply = body switch
            {
                "MD0" => "MD03;",
                "SH0" => $"SH00{Width};",
                "RF0" => $"RF0{Roofing};",
                _     => null,
            };
            if (reply != null) DataReceived?.Invoke(reply);
            else if (body.StartsWith("RF0"))
            {
                Roofing = ((char)("6789A"[body[3] - '1'])).ToString();
                Width = "00";                       // the real one resets it
            }
            else if (body.StartsWith("SH")) Width = body[^2..];
        }
    }
}
