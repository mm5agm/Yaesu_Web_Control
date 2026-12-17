using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Yaesu_Web_Control.Controllers;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

// The FTdx101MP answers "?;" to the first CW command after a frequency change
// and changes mode all the same (bench, 2026-12-17). The mode read back says
// whether a refusal was one.
public sealed class ModeRefusalReadBackTests
{
    [Theory]
    [InlineData("MD13;", "CW-U", true)]
    [InlineData("MD12;", "USB", false)]
    public async Task ARefusalCountsOnlyIfTheModeDidNotChange(string readback, string mode, bool ok)
    {
        var (state, _) = ModeVfoRoutingTests.NewDispatcher(singleReceiver: true, activeVfo: 0);
        state.RadioModel = "FTdx10";   // VFO B idle: no contour to send again
        state.ModeB = "USB";
        var client = DispatchProxy.Create<ICatClient, RefusingCat>();
        ((RefusingCat)(object)client).Readback = readback;
        var controller = new CatController(client, null!, NullLogger<CatController>.Instance,
            state, null!, null!, null!, null!);

        var result = await controller.SetMode("b", new CatController.ModeRequest { Mode = "3" });

        Assert.Equal(ok ? 200 : 502, Assert.IsAssignableFrom<ObjectResult>(result).StatusCode);
        Assert.Equal(mode, state.ModeB);
    }

    public class RefusingCat : DispatchProxy
    {
        public string Readback { get; set; } = "";

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            var command = args is { Length: > 0 } ? args[0] as string : null;
            switch (method!.Name)
            {
                case "get_IsConnected":
                    return true;
                case nameof(ICatClient.SendSetAsync):
                    return command == "MD13;" ? Task.FromException(new CatRejectedException(command)) : Task.CompletedTask;
                case nameof(ICatClient.SendCommandAsync):
                    return Task.FromResult(command == "MD1;" ? Readback : "");
                default:
                    return method.ReturnType == typeof(Task) ? Task.CompletedTask : throw new NotSupportedException(method.Name);
            }
        }
    }
}
