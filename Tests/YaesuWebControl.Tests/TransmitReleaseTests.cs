using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using RadioWebControl.Core.Services.TxSafety;
using Yaesu_Web_Control.Services;
using Yaesu_Web_Control.Services.N1mm;

namespace YaesuWebControl.Tests;

// A program that keyed the radio over the network and then vanished must not
// leave it transmitting, even if the first TX0; gets lost.
public sealed class TransmitReleaseTests
{
    private static Task<bool> Release(Queue<string?> answers, List<string> sent, Func<bool>? keyedAgain = null,
        bool tx2IsOperator = true, CancellationToken stopping = default) =>
        TransmitRelease.UntilReceivingAsync(
            () => { sent.Add("TX0;"); return Task.CompletedTask; },
            () => Task.FromResult(answers.Count > 0 ? answers.Dequeue() : null),
            keyedAgain ?? (() => false), tx2IsOperator, "test", NullLogger.Instance, stopping, retryMs: 1);

    [Fact]
    public async Task Sent_once_when_the_radio_confirms_it()
    {
        var sent = new List<string>();
        Assert.True(await Release(new(["TX0"]), sent));
        Assert.Single(sent);
    }

    [Fact]
    public async Task Sent_again_until_the_radio_is_receiving()
    {
        var sent = new List<string>();
        Assert.True(await Release(new(["TX1", null, "TX1", "TX0"]), sent));
        Assert.Equal(4, sent.Count);
    }

    [Fact]
    public async Task Never_gives_up_while_the_radio_says_it_is_transmitting()
    {
        var sent = new List<string>();
        var answers = Enumerable.Repeat((string?)"TX1", TransmitRelease.MaxUnanswered * 3).Append("TX0");
        Assert.True(await Release(new(answers), sent));
        Assert.Equal(TransmitRelease.MaxUnanswered * 3 + 1, sent.Count);
    }

    [Fact]
    public async Task Gives_up_on_a_radio_that_never_answers()
    {
        var sent = new List<string>();
        Assert.False(await Release(new(), sent));
        Assert.Equal(TransmitRelease.MaxUnanswered, sent.Count);
    }

    [Fact]
    public async Task Stands_aside_when_something_else_keys_the_radio()
    {
        var sent = new List<string>();
        Assert.False(await Release(new(["TX1", "TX1"]), sent, keyedAgain: () => true));
        Assert.Single(sent);
    }

    [Fact]
    public async Task The_operators_own_PTT_is_left_alone_except_on_five_byte_radios()
    {
        var sent = new List<string>();
        Assert.True(await Release(new(["TX2"]), sent));
        Assert.Single(sent);

        sent.Clear();
        Assert.True(await Release(new(["TX2", "TX0"]), sent, tx2IsOperator: false));
        Assert.Equal(2, sent.Count);
    }

    [Fact]
    public async Task A_failed_send_is_tried_again()
    {
        int tries = 0;
        Assert.True(await TransmitRelease.UntilReceivingAsync(
            () => ++tries == 1 ? throw new IOException("port") : Task.CompletedTask,
            () => Task.FromResult<string?>("TX0"), () => false, true, "test", NullLogger.Instance, default, retryMs: 1));
        Assert.Equal(2, tries);
    }

    [Fact]
    public async Task Still_sent_once_while_the_app_is_closing()
    {
        var sent = new List<string>();
        Assert.False(await Release(new(["TX1"]), sent, stopping: new CancellationToken(true)));
        Assert.Single(sent);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_client_that_drops_while_keyed_is_released_until_confirmed(bool n1mm)
    {
        var (state, dispatcher) = ModeVfoRoutingTests.NewDispatcher(singleReceiver: true, activeVfo: 0);
        var mux = new CatMultiplexerService(NullLogger<CatMultiplexerService>.Instance,
            new CatMessageBuffer(NullLogger<CatMessageBuffer>.Instance), dispatcher, state);
        var radio = new DeafRadio(ignoreTx0: 2);
        mux.AttachTransport(radio);

        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            var client = new TcpClient();
            await client.ConnectAsync((IPEndPoint)listener.LocalEndpoint);
            var accepted = await listener.AcceptTcpClientAsync();
            var socket = accepted.Client;
            var presence = new CatClientPresence();
            var handling = n1mm
                ? new N1mmCatServer(mux, null!, state, NullLogger<N1mmCatServer>.Instance, presence).HandleClientAsync(accepted, default)
                : new RigctldServer(mux, state, NullLogger<RigctldServer>.Instance, null!, presence).HandleClientAsync(accepted, default);

            await client.GetStream().WriteAsync(Encoding.ASCII.GetBytes(n1mm ? "TX1;" : "T 1\n"));
            await Until(() => radio.Transmitting);
            Assert.NotEqual(0, (int)socket.GetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive)!);

            client.Client.LingerState = new LingerOption(true, 0); // a reset, not a tidy goodbye
            client.Close();
            await handling.WaitAsync(TimeSpan.FromSeconds(20));

            Assert.False(radio.Transmitting);
            Assert.Equal(3, radio.Tx0Count);
        }
        finally { listener.Stop(); }
    }

    // A web page that keyed the radio and disappeared (TxWatchdogService).
    [Theory]
    [InlineData(2, false)]
    [InlineData(int.MaxValue, true)] // the radio never obeys, then the page keys it again
    public async Task A_page_that_vanished_is_released_until_confirmed(int ignoreTx0, bool keyedAgain)
    {
        var (state, dispatcher) = ModeVfoRoutingTests.NewDispatcher(singleReceiver: true, activeVfo: 0);
        var mux = new CatMultiplexerService(NullLogger<CatMultiplexerService>.Instance,
            new CatMessageBuffer(NullLogger<CatMessageBuffer>.Instance), dispatcher, state);
        var radio = new DeafRadio(ignoreTx0);
        mux.AttachTransport(radio);
        var watchdog = new TxWatchdog();
        var service = new TxWatchdogService(watchdog, mux, state, NullLogger<TxWatchdogService>.Instance);
        var keyedAt = DateTimeOffset.UtcNow;
        watchdog.BrowserConnected();
        watchdog.Keyed(TxKeySource.WebPage, keyedAt);
        await mux.SendCommandAsync("TX1;", "page");
        state.IsTransmitting = true;

        var tick = service.TickAsync(keyedAt.AddSeconds(9), default);
        if (keyedAgain)
        {
            await Until(() => radio.Tx0Count >= 2);
            await mux.SendCommandAsync("TX1;", "page");
        }
        Assert.Equal(TxWatchdogTrip.NoKeepAlive, await tick.WaitAsync(TimeSpan.FromSeconds(20)));

        // Never shown as receiving while it is still transmitting.
        Assert.Equal(keyedAgain, radio.Transmitting);
        Assert.Equal(keyedAgain, state.IsTransmitting);
        if (!keyedAgain) Assert.Equal(3, radio.Tx0Count);
    }

    private static async Task Until(Func<bool> done)
    {
        for (int i = 0; i < 1000 && !done(); i++) await Task.Delay(10);
        Assert.True(done());
    }

    // Misses the first few TX0;, and answers TX; truthfully.
    private sealed class DeafRadio(int ignoreTx0) : ICatTransport
    {
        public volatile bool Transmitting;
        public int Tx0Count;
        public string PortName => "TEST";
        public int BaudRate => 38400;
        public bool IsOpen => true;
        public int BytesToRead => 0;
        public event Action<string>? DataReceived;
        public void Open() { }
        public string ReadExisting() => "";
        public void Close() { }
        public void Dispose() { }

        public void Write(byte[] buffer, int offset, int count)
        {
            switch (Encoding.ASCII.GetString(buffer, offset, count))
            {
                case "TX1;": Transmitting = true; break;
                case "TX0;": if (++Tx0Count > ignoreTx0) Transmitting = false; break;
                case "TX;": DataReceived?.Invoke(Transmitting ? "TX1;" : "TX0;"); break;
            }
        }
    }
}
