using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Yaesu_Web_Control.Controllers;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

// The IF Width box shows the width the radio took, not the one that was picked
// (#644: an FTDX5000 refused or ignored widths and the box went on showing them).
public sealed class IfWidthReadBackTests
{
    [Fact]
    public async Task ARefusedWidth_IsReadBackAndPutBack()
    {
        var (controller, state, cat) = New("FTdx101MP", "USB", "12");
        cat.Refuse = true;
        var shown = new List<string>();
        state.PropertyChanged += (_, e) => { if (e.PropertyName == "IfWidthA") shown.Add(state.IfWidthA); };

        var result = await controller.SetIfWidth("A", new CatController.IfWidthRequest { Code = "3" }, null!);

        Assert.IsNotType<OkResult>(result);
        Assert.Equal(new[] { "SH0003;", "SH0;" }, cat.Sent);
        Assert.Equal("12", state.IfWidthA);
        Assert.Equal(new[] { "3", "12" }, shown);   // so every page is told
    }

    [Fact]
    public async Task ARadioThatStopsShort_ShowsTheWidthItTook()
    {
        var (controller, state, cat) = New("FTDX5000MP", "USB", "12");
        // Receiver B skips the RTTY tuner, which isn't part of this.
        state.ModeB = "USB";
        cat.Answer = "SH1007;";
        var result = await controller.SetIfWidth("B", new CatController.IfWidthRequest { Code = "3" }, null!);

        Assert.IsType<OkResult>(result);
        Assert.Equal(new[] { "NA11;SH103;", "SH1;" }, cat.Sent);
        Assert.Equal("7", state.IfWidthB);
    }

    private static (CatController, RadioStateService, FakeCat) New(string model, string mode, string width)
    {
        var (state, dispatcher) = ModeVfoRoutingTests.NewDispatcher(singleReceiver: false, activeVfo: 0);
        state.RadioModel = model;
        state.ModeA = mode;
        state.IfWidthA = width;
        var client = DispatchProxy.Create<ICatClient, FakeCat>();
        var cat = (FakeCat)(object)client;
        cat.Dispatcher = dispatcher;
        var controller = new CatController(client, null!, NullLogger<CatController>.Instance,
            state, null!, null!, null!, null!);
        return (controller, state, cat);
    }

    public class FakeCat : DispatchProxy
    {
        public List<string> Sent { get; } = new();
        public bool Refuse { get; set; }
        public string? Answer { get; set; }
        public CatMessageDispatcher Dispatcher { get; set; } = null!;

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            switch (method!.Name)
            {
                case "get_IsConnected":
                    return true;
                case nameof(ICatClient.SendSetAsync):
                    Sent.Add((string)args![0]!);
                    return Refuse ? Task.FromException(new CatRejectedException((string)args[0]!)) : Task.CompletedTask;
                case nameof(ICatClient.SendCommandAndDispatchAsync):
                    Sent.Add((string)args![0]!);
                    if (Answer != null) Dispatcher.DispatchMessage(Answer);
                    return Task.CompletedTask;
                default:
                    throw new NotSupportedException(method.Name);
            }
        }
    }
}
