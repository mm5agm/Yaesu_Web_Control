using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using System.Reflection;
using Yaesu_Web_Control.Controllers;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

/// <summary>
/// The ENT keypad's CHANNEL choice: a memory channel by its number. What YWC
/// sends, from the CAT manuals; no real radio has been asked.
/// </summary>
public class MemoryChannelNumberTests
{
    [Theory]
    [InlineData("FTdx101MP", "a", false, new[] { "MC014;", "MA;" })]
    [InlineData("FTdx101MP", "b", false, new[] { "MC014;", "MB;" })]
    [InlineData("FTdx101MP", "a", true, new[] { "MC014;" })]
    [InlineData("FT-991A", "a", false, new[] { "MC014;", "MA;" })]
    public async Task GoesToAChannelThatHoldsSomething(string model, string vfo, bool memory, string[] sent)
    {
        var (c, cat) = New(model, memory);
        Assert.IsType<OkObjectResult>(await c.GoToMemoryChannel(vfo, 14));
        Assert.Equal(sent, cat.Sent);
    }

    [Theory]
    [InlineData("FTdx101MP", "a", 15, false, 409)]   // empty
    [InlineData("FTdx101MP", "a", 16, false, 504)]   // no answer
    [InlineData("FTdx101MP", "a", 0, false, 400)]
    [InlineData("FTdx101MP", "a", 100, false, 400)]
    [InlineData("FTdx101MP", "x", 14, false, 400)]
    [InlineData("FTdx101MP", "b", 14, true, 409)]    // MC would move MAIN
    [InlineData("FT-991A", "b", 14, false, 409)]     // no MB
    [InlineData("FTX-1", "a", 14, false, 409)]
    [InlineData("FT-857", "a", 14, false, 409)]
    public async Task OtherwiseNothingIsSet(string model, string vfo, int n, bool memory, int status)
    {
        var (c, cat) = New(model, memory);
        Assert.Equal(status, Assert.IsAssignableFrom<ObjectResult>(await c.GoToMemoryChannel(vfo, n)).StatusCode);
        Assert.Empty(cat.Sent);
    }

    [Fact]
    public async Task ARefusalIsReported()
    {
        var (c, cat) = New("FTdx101MP", false);
        cat.Refuse = true;
        Assert.Equal(502, Assert.IsAssignableFrom<ObjectResult>(await c.GoToMemoryChannel("a", 14)).StatusCode);
    }

    [Fact]
    public async Task ARadioThatGoesToMemoryModeOnMcIsNotCopiedToTheVfo()
    {
        var (c, cat) = New("FT-710", false);
        cat.McEntersMemory = true;
        Assert.IsType<OkObjectResult>(await c.GoToMemoryChannel("a", 14));
        Assert.Equal(new[] { "MC014;" }, cat.Sent);
    }

    private static (CatController, FakeRadio) New(string model, bool memory)
    {
        var (state, _) = ModeVfoRoutingTests.NewDispatcher(singleReceiver: false, activeVfo: 0);
        state.RadioModel = model;
        var client = DispatchProxy.Create<ICatClient, FakeRadio>();
        var cat = (FakeRadio)(object)client;
        cat.Memory = memory;
        return (new CatController(client, null!, NullLogger<CatController>.Instance, state, null!, null!, null!, null!), cat);
    }

    public class FakeRadio : DispatchProxy
    {
        public List<string> Sent { get; } = new();
        public bool Memory { get; set; }
        public bool Refuse { get; set; }
        public bool McEntersMemory { get; set; }

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            switch (method!.Name)
            {
                case "get_IsConnected":
                    return true;
                case nameof(ICatClient.SendCommandAsync):
                    Assert.Equal("IF;", args![0]);
                    return Task.FromResult($"IF001007000000+0000002{(Memory ? 1 : 0)}0000");
                case nameof(ICatClient.SendReadOrRefusalAsync):
                    return Task.FromResult<string?>((string)args![0]! switch
                    {
                        "MR014;" => "MR014007090000+000000200000",
                        "MR015;" => "?",
                        _ => null,
                    });
                case nameof(ICatClient.SendSetAsync):
                    if (Refuse) return Task.FromException(new CatRejectedException((string)args![0]!));
                    Sent.Add((string)args![0]!);
                    if (McEntersMemory) Memory = true;
                    return Task.CompletedTask;
                default:
                    throw new NotSupportedException(method.Name);
            }
        }
    }
}
