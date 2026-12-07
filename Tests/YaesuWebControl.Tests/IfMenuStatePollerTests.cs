using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using Yaesu_Web_Control.Hubs;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

public class IfMenuStatePollerTests
{
    private sealed class StubBandPlan : IBandPlanService
    {
        public string CurrentRegion => "Region1";
        public IReadOnlyList<BandEdge> CurrentEdges => Array.Empty<BandEdge>();
        public string BandForFrequency(long hz) => "20m";
    }

    private sealed class NoOpClientProxy : IClientProxy
    {
        public Task SendCoreAsync(string method, object?[] args, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class NoOpHubClients : IHubClients
    {
        private readonly IClientProxy _p = new NoOpClientProxy();
        public IClientProxy All => _p;
        public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => _p;
        public IClientProxy Client(string connectionId) => _p;
        public IClientProxy Clients(IReadOnlyList<string> connectionIds) => _p;
        public IClientProxy Group(string groupName) => _p;
        public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => _p;
        public IClientProxy Groups(IReadOnlyList<string> groupNames) => _p;
        public IClientProxy User(string userId) => _p;
        public IClientProxy Users(IReadOnlyList<string> userIds) => _p;
    }

    private sealed class NoOpHubContext : IHubContext<RadioHub>
    {
        public IHubClients Clients { get; } = new NoOpHubClients();
        public IGroupManager Groups => null!;
    }

    private static RadioStateService CreateState()
    {
        var persistence = new RadioStatePersistenceService(
            NullLogger<RadioStatePersistenceService>.Instance, null!);
        var state = new RadioStateService(
            NullLogger<RadioStateService>.Instance,
            persistence,
            new NoOpHubContext(),
            new StubBandPlan());
        // Isolate from any persisted ModeA/ModeB in the host's radio_state.json.
        state.ModeA = "USB";
        state.ModeB = "USB";
        return state;
    }

    [Fact]
    public async Task NonDataNonRttyMode_IssuesZeroCatCommands()
    {
        var state = CreateState();
        state.ModeA = "USB";
        state.ModeB = "CW-U";
        var sent = new List<string>();

        await IfMenuStatePoller.PollAsync("FT-991A", state, (cmd, _) =>
        {
            sent.Add(cmd);
            return Task.FromResult<string?>(null);
        }, CancellationToken.None);

        Assert.Empty(sent);
        Assert.False(IfMenuStatePoller.NeedsInitialPoll("FT-991A", state));
    }

    [Fact]
    public async Task Ft991a_DataU_Others_PopulatesDataOffsetHzWithoutBrowser()
    {
        var state = CreateState();
        state.ModeA = "DATA-U";
        Assert.False(state.DataOffsetKnown);
        Assert.True(IfMenuStatePoller.NeedsInitialPoll("FT-991A", state));

        var sent = new List<string>();
        await IfMenuStatePoller.PollAsync("FT-991A", state, (cmd, _) =>
        {
            sent.Add(cmd);
            return Task.FromResult<string?>(cmd switch
            {
                "EX062;" => "EX0621;",
                "EX064;" => "EX064+1500;",
                _ => null,
            });
        }, CancellationToken.None);

        Assert.Equal(new[] { "EX062;", "EX064;" }, sent);
        Assert.Equal(1500, state.DataOffsetHz);
        Assert.True(state.DataOffsetKnown);
        Assert.False(IfMenuStatePoller.NeedsInitialPoll("FT-991A", state));
    }

    [Fact]
    public async Task Ft991a_DataL_Psk_SetsZeroOffsetWithoutPolling064()
    {
        var state = CreateState();
        state.ModeB = "DATA-L";
        state.DataOffsetHz = 1500;
        var sent = new List<string>();

        await IfMenuStatePoller.PollAsync("FT-991A", state, (cmd, _) =>
        {
            sent.Add(cmd);
            return Task.FromResult<string?>(cmd == "EX062;" ? "EX0620;" : null);
        }, CancellationToken.None);

        Assert.Equal(new[] { "EX062;" }, sent);
        Assert.Equal(0, state.DataOffsetHz);
        Assert.True(state.DataOffsetKnown);
    }

    [Fact]
    public async Task Ft991a_InvalidMenuReply_LeavesDataOffsetUnknown()
    {
        var state = CreateState();
        state.ModeA = "DATA-U";

        await IfMenuStatePoller.PollAsync("FT-991A", state, (cmd, _) =>
            Task.FromResult<string?>(cmd == "EX062;" ? "EX0621;" : "?;"),
            CancellationToken.None);

        Assert.False(state.DataOffsetKnown);
        Assert.True(IfMenuStatePoller.NeedsInitialPoll("FT-991A", state));
    }

    [Fact]
    public async Task Ft991a_RttyL_PopulatesRttyShiftHz()
    {
        var state = CreateState();
        state.ModeA = "RTTY-L";
        Assert.False(state.RttyShiftKnown);
        Assert.True(IfMenuStatePoller.NeedsInitialPoll("FT-991A", state));

        await IfMenuStatePoller.PollAsync("FT-991A", state, (cmd, _) =>
            Task.FromResult<string?>(cmd == "EX100;" ? "EX1002;" : null),
            CancellationToken.None);

        Assert.Equal(425, state.RttyShiftHz);
        Assert.True(state.RttyShiftKnown);
    }

    [Fact]
    public async Task Ftdx101_DataU_PopulatesDataShiftHz()
    {
        var state = CreateState();
        state.ModeA = "DATA-U";
        Assert.False(state.DataShiftKnown);

        await IfMenuStatePoller.PollAsync("FTdx101MP", state, (cmd, _) =>
            Task.FromResult<string?>(cmd == "EX010405;" ? "EX0104051000;" : null),
            CancellationToken.None);

        Assert.Equal(1000, state.DataShiftHz);
        Assert.True(state.DataShiftKnown);
    }

    [Fact]
    public void CatDisconnect_ClearsMenuKnownFlags()
    {
        var state = CreateState();
        state.IsConnected = true;
        state.DataOffsetKnown = true;
        state.RttyShiftKnown = true;
        state.DataShiftKnown = true;

        state.IsConnected = false;

        Assert.False(state.DataOffsetKnown);
        Assert.False(state.RttyShiftKnown);
        Assert.False(state.DataShiftKnown);
    }
}
