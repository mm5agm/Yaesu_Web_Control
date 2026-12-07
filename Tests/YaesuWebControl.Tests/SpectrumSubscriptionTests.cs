using System.Security.Claims;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;
using Yaesu_Web_Control.Hubs;

namespace YaesuWebControl.Tests;

public class SpectrumSubscriptionTests
{
    [Fact]
    public async Task A_connection_is_in_the_groups_of_the_streams_it_asked_for_last()
    {
        var groups = new Groups();
        var hub = new RadioHub(null!, new Lifetime(), null!, null!, null!, null!, null!,
            new ServiceCollection().BuildServiceProvider())
        { Context = new Caller(), Groups = groups };

        await hub.SubscribeSpectrum(["A", "B", "nonsense"]);
        Assert.Equal(["spectrum-A", "spectrum-B"], groups.In.Order());

        await hub.SubscribeSpectrum(["B"]);
        Assert.Equal(["spectrum-B"], groups.In);

        await hub.SubscribeSpectrum([]);
        Assert.Empty(groups.In);
    }

    private sealed class Groups : IGroupManager
    {
        public readonly HashSet<string> In = [];
        public Task AddToGroupAsync(string id, string group, CancellationToken ct = default) { In.Add(group); return Task.CompletedTask; }
        public Task RemoveFromGroupAsync(string id, string group, CancellationToken ct = default) { In.Remove(group); return Task.CompletedTask; }
    }

    private sealed class Lifetime : IHostApplicationLifetime
    {
        public CancellationToken ApplicationStarted => default;
        public CancellationToken ApplicationStopping => default;
        public CancellationToken ApplicationStopped => default;
        public void StopApplication() { }
    }

    private sealed class Caller : HubCallerContext
    {
        public override string ConnectionId => "c1";
        public override string? UserIdentifier => null;
        public override ClaimsPrincipal? User => null;
        public override IDictionary<object, object?> Items { get; } = new Dictionary<object, object?>();
        public override IFeatureCollection Features { get; } = new FeatureCollection();
        public override CancellationToken ConnectionAborted => default;
        public override void Abort() { }
    }
}
