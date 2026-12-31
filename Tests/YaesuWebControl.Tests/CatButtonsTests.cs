using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Yaesu_Web_Control.Controllers;
using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

// The operator's CAT buttons (Bruce VK2RT, 2026-12-22): a button only sends its
// own commands, and nothing that could transmit or write a memory gets out,
// whether at save or at press.
public sealed class CatButtonsTests
{
    [Fact]
    public void BrucesFlrigCommandsAllPass()
    {
        var b = new List<CatButton> { new() { Name = "RTTY", Commands = "VS0;NR01;MD06;EX030201;RF02;PC050;ML00;SH0010;LK0;SS05;\n20m: FA014090000;" } };
        Assert.Empty(CatButtonsController.Problems(b));
    }

    [Theory]
    [InlineData("TX1;")]
    [InlineData("MW00114074000+000000C0000;")]
    [InlineData("AC002;")]
    [InlineData("PS0;")]
    [InlineData("20m: KY TEST;")]
    public void TransmitAndMemoryWritesAreRefusedAtSave(string commands)
    {
        var errors = CatButtonsController.Problems([new CatButton { Name = "Bad", Commands = commands }]);
        Assert.Single(errors);
        Assert.Contains("Button 1 (Bad)", errors[0]);
        Assert.Contains("not allowed", errors[0]);
    }

    [Fact]
    public void ANameAndCommandsAreBothNeeded()
    {
        var errors = CatButtonsController.Problems([new CatButton { Name = "", Commands = "NR01;" }, new CatButton { Name = "Empty", Commands = "" }]);
        Assert.Equal(2, errors.Count);
        Assert.Contains("Button 1 needs a name", errors[0]);
        Assert.Contains("Button 2 (Empty) has no commands", errors[1]);
    }

    [Fact]
    public void NoMoreThan34()
    {
        var many = Enumerable.Range(1, 35).Select(i => new CatButton { Name = "B" + i, Commands = "NR01;" }).ToList();
        Assert.Contains(CatButtonsController.Problems(many), e => e.Contains("at most 34"));
    }

    [Fact]
    public async Task AButtonCanBeInSeveralBanks_AndABankHasOneSpelling()
    {
        var (c, _, _, settings) = New(14_080_000);
        Assert.IsType<OkObjectResult>(await c.Save([
            new() { Name = "A", Commands = "NR01;", Banks = [" SSB ", "WSJT-X", "ssb", ""] },
            new() { Name = "B", Commands = "RF02;", Banks = ["Ssb"] },
            new() { Name = "C", Commands = "RF01;", Banks = null! }]));
        Assert.Equal(["SSB", "WSJT-X"], settings.CatButtons[0].Banks);
        Assert.Equal(["SSB"], settings.CatButtons[1].Banks);
        Assert.Empty(settings.CatButtons[2].Banks);
        Assert.Equal(["SSB", "WSJT-X"], CatButtonsController.BankNames(settings.CatButtons));
    }

    [Fact]
    public void ABankCannotBeCalledAll_NorHaveALongName_AndThereAreAtMost20()
    {
        static CatButton In(params string[] banks) => new() { Name = "A", Commands = "NR01;", Banks = [.. banks] };
        Assert.Contains("All", Assert.Single(CatButtonsController.Problems([In("all")])));
        Assert.Contains("at most 24", Assert.Single(CatButtonsController.Problems([In(new string('x', 25))])));
        Assert.Contains("at most 20 banks", Assert.Single(CatButtonsController.Problems([In([.. Enumerable.Range(1, 21).Select(i => "Bank " + i)])])));
        Assert.Empty(CatButtonsController.Problems([In("SSB", "RTTY")]));
    }

    [Fact]
    public async Task SaveDropsBlankRowsAndRefusesABadButtonWhole()
    {
        var (c, _, _, settings) = New(14_080_000);
        var bad = await c.Save([new() { Name = "Good", Commands = "NR01;" }, new() { Name = "", Commands = "" }, new() { Name = "Tx", Commands = "TX1;" }]);
        Assert.IsType<BadRequestObjectResult>(bad);
        Assert.Empty(settings.CatButtons);

        var ok = await c.Save([new() { Name = " Good ", Commands = "NR01;\r\n20m: FA014090000;" }, new() { Name = "", Commands = "  " }, new() { Name = "Two", Commands = "RF02;" }]);
        Assert.IsType<OkObjectResult>(ok);
        Assert.Equal(2, settings.CatButtons.Count);
        Assert.Equal("Good", settings.CatButtons[0].Name);
        Assert.Equal("NR01;\n20m: FA014090000;", settings.CatButtons[0].Commands);
    }

    [Fact]
    public async Task SendGivesTheAllBandLinesThenTheRadiosBand_ThenReadsBack()
    {
        var (c, _, cat, settings) = New(14_080_000);
        settings.CatButtons = [new() { Name = "B", Commands = "NR01;\n40m: FA007040000;\n20m: FA014090000;" }];

        var r = await c.Send(1, cat.Client);

        Assert.IsType<OkObjectResult>(r);
        Assert.Equal(new[] { "NR01;", "FA014090000;" }, cat.Set);
        Assert.Contains("PC;", cat.Read);
        Assert.Contains("FA;", cat.Read);
    }

    [Fact]
    public async Task SendIsRefusedWhileTransmitting_WithCatDown_AndForAnUnknownButton()
    {
        var (c, state, cat, settings) = New(14_080_000);
        settings.CatButtons = [new() { Name = "B", Commands = "NR01;" }];

        state.IsTransmitting = true;
        Assert.IsType<ConflictObjectResult>(await c.Send(1, cat.Client));
        state.IsTransmitting = false;

        cat.Connected = false;
        Assert.Equal(503, Assert.IsType<ObjectResult>(await c.Send(1, cat.Client)).StatusCode);
        cat.Connected = true;

        Assert.IsType<NotFoundObjectResult>(await c.Send(2, cat.Client));
        Assert.IsType<NotFoundObjectResult>(await c.Send(0, cat.Client));
        Assert.Empty(cat.Set);
    }

    [Fact]
    public async Task ARefusedCommandInTheSettingsFileIsNeverSent()
    {
        // Saved by hand in the file, past the check at save.
        var (c, _, cat, settings) = New(14_080_000);
        settings.CatButtons = [new() { Name = "B", Commands = "NR01;TX1;" }];
        Assert.IsType<BadRequestObjectResult>(await c.Send(1, cat.Client));
        Assert.Empty(cat.Set);
    }

    [Fact]
    public async Task AButtonWithNothingForThisBandSendsNothing()
    {
        var (c, _, cat, settings) = New(7_040_000);
        settings.CatButtons = [new() { Name = "B", Commands = "20m: FA014090000;" }];
        Assert.IsType<BadRequestObjectResult>(await c.Send(1, cat.Client));
        Assert.Empty(cat.Set);
    }

    [Fact]
    public async Task TheSecondCommandsGoOnlyWhenAskedFor()
    {
        var (c, _, cat, settings) = New(14_080_000);
        settings.CatButtons = [new() { Name = "NR", Commands = "NR01;", Second = "NR00;\n40m: RF01;\n20m: RF02;" }, new() { Name = "One", Commands = "NR01;" }];

        Assert.IsType<OkObjectResult>(await c.Send(1, cat.Client));
        Assert.Equal(new[] { "NR01;" }, cat.Set);
        cat.Set.Clear();
        Assert.IsType<OkObjectResult>(await c.Send(1, cat.Client, second: true));
        Assert.Equal(new[] { "NR00;", "RF02;" }, cat.Set);
        cat.Set.Clear();
        Assert.IsType<BadRequestObjectResult>(await c.Send(2, cat.Client, second: true));
        Assert.Empty(cat.Set);
    }

    [Theory]
    [InlineData("TX1;")]
    [InlineData("NR01;AC002;")]
    [InlineData("20m: KY TEST;")]
    public async Task TheSecondCommandsAreCheckedAtSaveAndAtPress(string second)
    {
        var (c, state, cat, settings) = New(14_080_000);
        Assert.IsType<BadRequestObjectResult>(await c.Save([new() { Name = "B", Commands = "NR01;", Second = second }]));
        Assert.Empty(settings.CatButtons);
        Assert.Contains("second commands", Assert.Single(CatButtonsController.Problems([new CatButton { Name = "B", Commands = "NR01;", Second = second }])));

        settings.CatButtons = [new() { Name = "B", Commands = "NR01;", Second = second }];
        Assert.IsType<BadRequestObjectResult>(await c.Send(1, cat.Client, second: true));

        settings.CatButtons = [new() { Name = "B", Commands = "NR01;", Second = "NR00;" }];
        state.IsTransmitting = true;
        Assert.IsType<ConflictObjectResult>(await c.Send(1, cat.Client, second: true));
        Assert.Empty(cat.Set);
    }

    [Fact]
    public void ABandLineIsSeen()
    {
        Assert.True(CatButtonsController.HasBandLine("NR01;\n20m: FA014090000;", "20m"));
        Assert.False(CatButtonsController.HasBandLine("NR01;\n20m: FA014090000;", "40m"));
        Assert.False(CatButtonsController.HasBandLine("NR01;", "20m"));
    }

    private static (CatButtonsController, RadioStateService, FakeCat, ApplicationSettings) New(long hz)
    {
        var (state, _) = ModeVfoRoutingTests.NewDispatcher(singleReceiver: false, activeVfo: 0);
        state.FrequencyA = hz;
        var settings = new ApplicationSettings();
        var client = DispatchProxy.Create<ICatClient, FakeCat>();
        var cat = (FakeCat)(object)client;
        cat.Client = client;
        var c = new CatButtonsController(new FakeSettings(settings), state, NullLogger<CatButtonsController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
        };
        return (c, state, cat, settings);
    }

    private sealed class FakeSettings(ApplicationSettings s) : ISettingsService
    {
        public Task<ApplicationSettings> GetSettingsAsync() => Task.FromResult(s);
        public Task SaveSettingsAsync(ApplicationSettings settings) => Task.CompletedTask;
        public ApplicationSettings GetCachedSettings() => s;
        public string GetSettingsFilePath() => "";
        public void InvalidateCache() { }
        public void Dispose() { }
    }

    public class FakeCat : DispatchProxy
    {
        public ICatClient Client { get; set; } = null!;
        public bool Connected { get; set; } = true;
        public List<string> Set { get; } = new();
        public List<string> Read { get; } = new();

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            switch (method!.Name)
            {
                case "get_IsConnected":
                    return Connected;
                case nameof(ICatClient.SendWithoutReplyAsync):
                    Set.Add((string)args![0]!);
                    return Task.CompletedTask;
                case nameof(ICatClient.SendCommandAndDispatchAsync):
                    Read.Add((string)args![0]!);
                    return Task.CompletedTask;
                default:
                    throw new NotSupportedException(method.Name);
            }
        }
    }
}
