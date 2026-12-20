using System.IO;
using Microsoft.Extensions.Logging.Abstractions;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

// VK2RT's FTdx101D went into transmit with YWC running and stopped when YWC
// closed. YWC used to open the CAT port with DTR and RTS up, and a radio whose
// PC KEYING uses either line transmits while it is up. The port now opens with
// both low; RTS alone goes up only when the radio won't answer without it.
public sealed class CatPortLinesTests
{
    [Fact]
    public void CatPort_NeverRaisesDtr_AndOpensWithRtsLow()
    {
        var src = File.ReadAllText(Locate("Services/CatTransport.cs"));
        Assert.DoesNotContain("DtrEnable = true", src);
        Assert.DoesNotContain("RtsEnable = true,", src);
        Assert.DoesNotContain("RtsEnable = true\n", src.Replace("\r", ""));
    }

    [Fact]
    public void RaiseRtsForCat_DoesNothing_OnALinkWithoutRts()
    {
        var (state, dispatcher) = ModeVfoRoutingTests.NewDispatcher(singleReceiver: true, activeVfo: 0);
        var mux = new CatMultiplexerService(
            NullLogger<CatMultiplexerService>.Instance,
            new CatMessageBuffer(NullLogger<CatMessageBuffer>.Instance),
            dispatcher,
            state);
        mux.AttachTransport(new StubRadio(state.RadioModel, "TEST", 38400));

        Assert.False(mux.RaiseRtsForCat());
    }

    [Fact]
    public void LowerRtsForCat_PutsRtsBackLow_WhenRaisingItDidNotHelp()
    {
        var (state, dispatcher) = ModeVfoRoutingTests.NewDispatcher(singleReceiver: true, activeVfo: 0);
        var mux = new CatMultiplexerService(
            NullLogger<CatMultiplexerService>.Instance,
            new CatMessageBuffer(NullLogger<CatMessageBuffer>.Instance),
            dispatcher,
            state);
        var link = new RtsLink();
        mux.AttachTransport(link);

        Assert.True(mux.RaiseRtsForCat());
        Assert.True(link.Rts);
        mux.LowerRtsForCat();
        Assert.False(link.Rts);
    }

    [Fact]
    public void Init_LowersRts_WhenTheRadioStillDoesNotAnswer()
    {
        var src = File.ReadAllText(Locate("Services/RadioInitializationService.cs"));
        Assert.Contains("multiplexer.LowerRtsForCat()", src);
    }

    private sealed class RtsLink : ICatTransport
    {
        public bool Rts { get; private set; }
        public string PortName => "TEST";
        public int BaudRate => 38400;
        public bool IsOpen => true;
        public int BytesToRead => 0;
        public event Action<string>? DataReceived { add { } remove { } }
        public void Open() { }
        public string ReadExisting() => "";
        public void Write(byte[] buffer, int offset, int count) { }
        public void Close() { }
        public void Dispose() { }
        public bool RaiseRts() { if (Rts) return false; Rts = true; return true; }
        public void LowerRts() => Rts = false;
    }

    private static string Locate(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Yaesu_Web_Control.csproj")))
            dir = dir.Parent;
        return Path.Combine(dir!.FullName, relative);
    }
}
