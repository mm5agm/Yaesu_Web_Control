using System.Reflection;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Yaesu_Web_Control.Hubs;
using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services;
using Yaesu_Web_Control.Services.Audio;
using Yaesu_Web_Control.Services.VoiceKeyer;

namespace YaesuWebControl.Tests;

/// <summary>
/// The PC voice keyer keys the radio, so these pin when it may and when it
/// must let go, and that the MOD source it switches for a message is always
/// put back. A fake radio records every CAT command; a fake sound device
/// plays nothing. Nothing reaches a real radio.
/// </summary>
public class PcVoiceKeyerServiceTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "YaesuWebControl.Tests", "pcvk-" + Guid.NewGuid().ToString("N"));
    private readonly FakeAudio _audio = new();
    private readonly FakeCat _cat;
    private readonly ICatClient _catProxy;
    private readonly RadioStateService _state;
    private readonly FakeSettings _settings = new();
    private readonly PcVoiceMessageStore _store;
    private readonly PcVoiceKeyerService _keyer;

    public PcVoiceKeyerServiceTests()
    {
        _state = NewState();
        _state.RadioModel = "FT-891";      // no menu table: nothing to switch
        _state.ModeA = "USB";
        _state.ActiveVfo = 0;
        _state.TxVfo = 0;
        _catProxy = FakeCat.Create(out _cat);
        _store = new PcVoiceMessageStore(_dir);
        _keyer = NewKeyer(_store, _audio);
    }

    private PcVoiceKeyerService NewKeyer(PcVoiceMessageStore store, IPcVoiceAudio audio) =>
        new(_catProxy, _state, _settings, store, audio, NullLogger<PcVoiceKeyerService>.Instance,
            () => _inTheYaesu);

    // What Windows says is inside the Yaesu (by USB hub). The fake audio's
    // "Speakers (USB AUDIO  CODEC)" is the Yaesu's unless a test changes this.
    private RadioAudioDevices.Found _inTheYaesu = new(
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Line (USB AUDIO  CODEC)" },
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Speakers (USB AUDIO  CODEC)" });

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch { }
    }

    private async Task<string> RecordOne(double seconds = 2)
    {
        _audio.NextSeconds = seconds;
        Assert.True((await _keyer.StartRecordingAsync()).Ok);
        var m = await _keyer.StopRecordingAsync("CQ");
        Assert.NotNull(m);
        return m!.Id;
    }

    /// <summary>An FTdx101MP in USB with the mic selected, as Colin's is.</summary>
    private (string Source, string Rear) Ftdx101OnMic()
    {
        _state.RadioModel = "FTdx101MP";
        var steps = PcVoiceModRoute.For("FTdx101MP", "USB")!;
        var source = steps[0].Item.Address;
        var rear = steps[1].Item.Address;
        _cat.Menu[source] = "0";   // MIC
        _cat.Menu[rear] = "0";     // DATA
        return (source, rear);
    }

    [Fact]
    public async Task RecordingNeverKeysTheRadio()
    {
        await RecordOne();
        Assert.Empty(_cat.Sent);
        Assert.Single(_store.List());
    }

    [Fact]
    public async Task PlayKeysThenPlaysToTheRadioDeviceAndUnkeysWhenTheSoundEnds()
    {
        var id = await RecordOne();
        var (ok, _, error) = await _keyer.PlayAsync(id, default);
        Assert.True(ok, error);
        Assert.Equal(new[] { "TX1;" }, _cat.Keying);
        Assert.Equal("Speakers (USB AUDIO  CODEC)", _audio.PlayedTo);
        Assert.Equal(id, _keyer.PlayingId);
        Assert.True(_state.PcVoiceKeyerSending);   // the meter poller shows POW, not COMP

        _audio.End();
        await WaitFor(() => _cat.Keying.Count == 2);
        Assert.Equal(new[] { "TX1;", "TX0;" }, _cat.Keying);
        Assert.Null(_keyer.PlayingId);
        Assert.False(_state.PcVoiceKeyerSending);
    }

    [Fact]
    public async Task ClosingWithTheShutdownDeadlinePassedStillUnkeysAndDoesNotThrow()
    {
        // The host cancels the StopAsync token after 2 s. That used to make
        // the gate wait throw "A task was canceled" (shown as a Startup Error)
        // and skip the unkey.
        var id = await RecordOne();
        Assert.True((await _keyer.PlayAsync(id, default)).Ok);

        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await ((Microsoft.Extensions.Hosting.IHostedService)_keyer).StopAsync(cts.Token);

        Assert.Equal(new[] { "TX1;", "TX0;" }, _cat.Keying);
        Assert.Null(_keyer.PlayingId);
    }

    [Fact]
    public async Task OnAnFtdx101ItSwitchesToUsbBeforeKeyingAndPutsItBackAfter()
    {
        var (source, rear) = Ftdx101OnMic();
        var id = await RecordOne();
        Assert.True((await _keyer.PlayAsync(id, default)).Ok);

        // Both set before the radio is keyed.
        var sent = _cat.Sent;
        int key = sent.IndexOf("TX1;");
        Assert.True(sent.IndexOf($"EX{source}1;") is >= 0 and var a && a < key);
        Assert.True(sent.IndexOf($"EX{rear}1;") is >= 0 and var b && b < key);
        Assert.True(_keyer.RestorePending);

        await _keyer.StopAsync();
        sent = _cat.Sent;
        int unkey = sent.IndexOf("TX0;");
        Assert.True(sent.LastIndexOf($"EX{source}0;") > unkey);
        Assert.True(sent.LastIndexOf($"EX{rear}0;") > unkey);
        Assert.Equal("0", _cat.Menu[source]);
        Assert.Equal("0", _cat.Menu[rear]);
        Assert.False(_keyer.RestorePending);
    }

    [Fact]
    public async Task AlreadyOnUsbNothingIsChanged()
    {
        var (source, rear) = Ftdx101OnMic();
        _cat.Menu[source] = "1";
        _cat.Menu[rear] = "1";
        var id = await RecordOne();
        Assert.True((await _keyer.PlayAsync(id, default)).Ok);
        await _keyer.StopAsync();
        Assert.DoesNotContain(_cat.Sent, c => c.StartsWith("EX") && c.Length > 2 + source.Length + 1);
        Assert.False(_keyer.RestorePending);
    }

    [Fact]
    public async Task AnUnreadableModSourceIsRefusedAndNothingKeys()
    {
        var (source, _) = Ftdx101OnMic();
        _cat.Menu.Remove(source);
        var id = await RecordOne();
        var (ok, status, error) = await _keyer.PlayAsync(id, default);
        Assert.False(ok);
        Assert.Equal(409, status);
        Assert.Contains("MOD SOURCE", error);
        Assert.Empty(_cat.Keying);
    }

    [Fact]
    public async Task IfTheRadioDoesNotTakeTheSetItIsNotKeyedAndTheFirstIsPutBack()
    {
        var (source, rear) = Ftdx101OnMic();
        _cat.Ignore.Add(rear);
        var id = await RecordOne();
        var (ok, _, error) = await _keyer.PlayAsync(id, default);
        Assert.False(ok);
        Assert.Contains("REAR SELECT", error);
        Assert.Empty(_cat.Keying);
        Assert.Equal("0", _cat.Menu[source]);
        Assert.False(_keyer.RestorePending);
    }

    [Fact]
    public async Task AfterACrashTheOldValuesArePutBackByTheNextStop()
    {
        var (source, rear) = Ftdx101OnMic();
        var id = await RecordOne();
        Assert.True((await _keyer.PlayAsync(id, default)).Ok);
        Assert.Equal("1", _cat.Menu[source]);

        // YWC dies mid-message: a new one starts with the radio still on USB.
        _audio.End();
        await WaitFor(() => _cat.Keying.Count == 2);
        _cat.Menu[source] = "1";
        _cat.Menu[rear] = "1";
        File.WriteAllText(_keyer.RestorePath,
            $"[{{\"Address\":\"{source}\",\"Function\":\"SSB MOD SOURCE\",\"Raw\":\"0\"}},{{\"Address\":\"{rear}\",\"Function\":\"REAR SELECT\",\"Raw\":\"0\"}}]");

        var next = NewKeyer(new PcVoiceMessageStore(_dir), _audio);
        Assert.True(next.RestorePending);
        await next.StopAsync();
        Assert.Equal("0", _cat.Menu[source]);
        Assert.Equal("0", _cat.Menu[rear]);
        Assert.False(next.RestorePending);
    }

    [Fact]
    public async Task APendingRestoreKeepsTheOriginalNotTheUsbLeftBehind()
    {
        var (source, rear) = Ftdx101OnMic();
        Directory.CreateDirectory(_dir);
        File.WriteAllText(_keyer.RestorePath,
            $"[{{\"Address\":\"{source}\",\"Function\":\"SSB MOD SOURCE\",\"Raw\":\"0\"}}]");
        _cat.Menu[source] = "1";   // left on REAR by the crash
        var id = await RecordOne();
        Assert.True((await _keyer.PlayAsync(id, default)).Ok);
        await _keyer.StopAsync();
        Assert.Equal("0", _cat.Menu[source]);
        Assert.Equal("0", _cat.Menu[rear]);
    }

    [Fact]
    public async Task WithTheRadioDisconnectedTheRestoreWaitsForLater()
    {
        var (source, _) = Ftdx101OnMic();
        var id = await RecordOne();
        Assert.True((await _keyer.PlayAsync(id, default)).Ok);
        _cat.Connected = false;
        await _keyer.StopAsync();
        Assert.True(_keyer.RestorePending);
        _cat.Connected = true;
        await _keyer.StopAsync();
        Assert.False(_keyer.RestorePending);
        Assert.Equal("0", _cat.Menu[source]);
    }

    [Theory]
    [InlineData("CW-U")]
    [InlineData("RTTY-L")]
    [InlineData("DATA-U")]
    [InlineData("")]
    public async Task NeverKeysOutsideAPhoneMode(string mode)
    {
        var id = await RecordOne();
        _state.ModeA = mode;
        var (ok, status, _) = await _keyer.PlayAsync(id, default);
        Assert.False(ok);
        Assert.Equal(409, status);
        Assert.Empty(_cat.Sent);
        Assert.Null(_audio.PlayedTo);
    }

    [Fact]
    public async Task UsesTheTransmitVfoOnASingleReceiverRadioInSplit()
    {
        var id = await RecordOne();
        _state.IsSingleReceiver = true;
        _state.ModeA = "USB";
        _state.ModeB = "CW-U";
        _state.SplitMode = 1;
        Assert.False((await _keyer.PlayAsync(id, default)).Ok);
        Assert.Empty(_cat.Keying);
    }

    [Fact]
    public async Task UsesTxVfoOnATwoReceiverRadio()
    {
        var id = await RecordOne();
        _state.ModeA = "USB";
        _state.ModeB = "CW-U";
        _state.TxVfo = 1;
        Assert.False((await _keyer.PlayAsync(id, default)).Ok);
        Assert.Empty(_cat.Keying);
    }

    [Fact]
    public async Task RefusesOnAFiveByteCatRadio()
    {
        var id = await RecordOne();
        _state.RadioModel = "FT-817";
        Assert.False((await _keyer.PlayAsync(id, default)).Ok);
        Assert.Empty(_cat.Sent);
    }

    [Fact]
    public async Task RefusesWhenTheRadioIsNotConnected()
    {
        var id = await RecordOne();
        _cat.Connected = false;
        Assert.False((await _keyer.PlayAsync(id, default)).Ok);
        Assert.Empty(_cat.Sent);
    }

    [Fact]
    public async Task RefusesWhileTheRadioIsAlreadyTransmitting()
    {
        var id = await RecordOne();
        _state.IsTransmitting = true;
        Assert.False((await _keyer.PlayAsync(id, default)).Ok);
        Assert.Empty(_cat.Sent);
    }

    [Fact]
    public async Task RefusesWithNoRadioSoundDeviceRatherThanPlayingToTheSpeakers()
    {
        var id = await RecordOne();
        _audio.Outputs = new[] { "Speakers (Realtek Audio)" };
        Assert.False((await _keyer.PlayAsync(id, default)).Ok);
        Assert.Empty(_cat.Sent);
        Assert.Null(_audio.PlayedTo);
    }

    [Fact]
    public async Task ASavedDeviceThatIsUnpluggedIsRefusedNotSwappedForAnother()
    {
        var id = await RecordOne();
        _settings.Settings.PcVoiceKeyerOutputDeviceName = "Speakers (2- USB AUDIO  CODEC)";
        Assert.Null(await _keyer.OutputDeviceAsync());
        Assert.False((await _keyer.PlayAsync(id, default)).Ok);
        Assert.Empty(_cat.Sent);
    }

    // 2026-12-05, IWC: picking the first CODEC by name played a message into
    // the FTdx101MP's sound card while the IC-7300MK2 was keyed.
    [Fact]
    public async Task ACodecThatIsNotInsideTheYaesuIsNeverChosenOnItsOwn()
    {
        var id = await RecordOne();
        _inTheYaesu = RadioAudioDevices.Found.None;
        Assert.Null(await _keyer.OutputDeviceAsync());
        Assert.False((await _keyer.PlayAsync(id, default)).Ok);
        Assert.Empty(_cat.Sent);
        Assert.Null(_audio.PlayedTo);
    }

    [Fact]
    public async Task TheYaesusOwnDeviceIsPreferredOverAnotherRadiosCodec()
    {
        _audio.Outputs = new[] { "Speakers (USB Audio CODEC)", "Speakers (2- USB AUDIO  CODEC)" };
        var outputs = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Speakers (2- USB AUDIO  CODEC)" };
        var keyer = new PcVoiceKeyerService(_catProxy, _state, _settings, _store, _audio, NullLogger<PcVoiceKeyerService>.Instance,
            () => new RadioAudioDevices.Found(new HashSet<string>(StringComparer.OrdinalIgnoreCase), outputs));
        Assert.Equal("Speakers (2- USB AUDIO  CODEC)", await keyer.OutputDeviceAsync());
    }

    [Theory]
    [InlineData("Speakers (USB AUDIO  CODEC)", true)]   // Yaesu: two spaces
    [InlineData("Microphone (2- USB Audio CODEC )", true)]
    [InlineData("Speakers (Realtek Audio)", false)]
    [InlineData(null, false)]
    public void RecognisesARadiosCodecWhateverTheSpacing(string? name, bool codec)
    {
        Assert.Equal(codec, PcVoiceKeyerService.IsRadioCodec(name));
    }

    [Fact]
    public async Task StopUnkeys()
    {
        var id = await RecordOne();
        Assert.True((await _keyer.PlayAsync(id, default)).Ok);
        await _keyer.StopAsync();
        Assert.Equal(new[] { "TX1;", "TX0;" }, _cat.Keying);
        Assert.True(_audio.Stopped);
        _audio.End();
        await Task.Delay(100);
        Assert.Equal(new[] { "TX1;", "TX0;" }, _cat.Keying);
    }

    [Fact]
    public async Task TheWatchdogUnkeysIfTheSoundNeverEnds()
    {
        var id = await RecordOne(seconds: 0.4);
        Assert.True((await _keyer.PlayAsync(id, default)).Ok);
        await WaitFor(() => _cat.Keying.Count == 2, TimeSpan.FromSeconds(0.4 + PcVoiceKeyerService.WatchdogMarginSeconds + 3));
        Assert.Equal(new[] { "TX1;", "TX0;" }, _cat.Keying);
        Assert.Null(_keyer.PlayingId);
    }

    [Fact]
    public async Task ASoundDeviceErrorUnkeysAtOnceAndPutsTheModSourceBack()
    {
        var (source, _) = Ftdx101OnMic();
        var id = await RecordOne();
        _audio.PlayError = "The sound device isn't plugged in.";
        Assert.False((await _keyer.PlayAsync(id, default)).Ok);
        Assert.Equal(new[] { "TX1;", "TX0;" }, _cat.Keying);
        Assert.Equal("0", _cat.Menu[source]);
        Assert.Null(_keyer.PlayingId);
    }

    [Fact]
    public async Task ClosingYwcUnkeysAndPutsTheModSourceBack()
    {
        var (source, _) = Ftdx101OnMic();
        var id = await RecordOne();
        Assert.True((await _keyer.PlayAsync(id, default)).Ok);
        await ((IHostedService)_keyer).StopAsync(default);
        Assert.Equal(new[] { "TX1;", "TX0;" }, _cat.Keying);
        Assert.Equal("0", _cat.Menu[source]);
    }

    [Fact]
    public async Task OnlyOneMessageAtATimeAndNoneWhileRecording()
    {
        var id = await RecordOne();
        Assert.True((await _keyer.PlayAsync(id, default)).Ok);
        Assert.False((await _keyer.PlayAsync(id, default)).Ok);
        Assert.False((await _keyer.StartRecordingAsync()).Ok);
        await _keyer.StopAsync();

        Assert.True((await _keyer.StartRecordingAsync()).Ok);
        Assert.False((await _keyer.PlayAsync(id, default)).Ok);
        await _keyer.StopAsync();
        Assert.Equal(new[] { "TX1;", "TX0;" }, _cat.Keying);
    }

    [Fact]
    public async Task APlayingMessageCannotBeDeleted()
    {
        var id = await RecordOne();
        Assert.True((await _keyer.PlayAsync(id, default)).Ok);
        Assert.False(_keyer.Delete(id));
        await _keyer.StopAsync();
        Assert.True(_keyer.Delete(id));
        Assert.Empty(_store.List());
    }

    [Fact]
    public async Task TheRadiosCodecIsNeverOfferedAsAMicrophone()
    {
        Assert.Equal(new[] { "Microphone (Webcam)" }, _keyer.Microphones());
        await RecordOne();
        Assert.Equal("Microphone (Webcam)", _audio.RecordedFrom);
    }

    [Fact]
    public async Task WithOnlyTheRadiosCodecThereIsNothingToRecordFrom()
    {
        _audio.Inputs = new[] { "Line (USB AUDIO  CODEC)" };
        var (ok, _, error) = await _keyer.StartRecordingAsync();
        Assert.False(ok);
        Assert.Contains("browser", error);
        Assert.Null(_audio.RecordedFrom);
    }

    [Fact]
    public async Task ASavedMicrophoneThatIsUnpluggedIsNotSwappedForAnother()
    {
        _settings.Settings.PcVoiceKeyerInputDeviceName = "Headset Microphone";
        Assert.Null(await _keyer.MicrophoneAsync());
        Assert.False((await _keyer.StartRecordingAsync()).Ok);
    }

    [Fact]
    public async Task AVeryShortRecordingIsNotKept()
    {
        _audio.NextSeconds = 0.1;
        Assert.True((await _keyer.StartRecordingAsync()).Ok);
        Assert.Null(await _keyer.StopRecordingAsync("x"));
        Assert.Empty(_store.List());
        Assert.Empty(Directory.Exists(_dir) ? Directory.GetFiles(_dir, "*.wav") : Array.Empty<string>());
    }

    [Fact]
    public async Task WithNoSoundOnThisComputerNothingKeys()
    {
        var keyer = NewKeyer(new PcVoiceMessageStore(_dir), new UnavailablePcVoiceAudio());
        var (_, _, refusal) = keyer.Check();
        Assert.NotNull(refusal);
        Assert.False((await keyer.StartRecordingAsync()).Ok);
        Assert.Empty(_cat.Sent);
    }

    private static async Task WaitFor(Func<bool> condition, TimeSpan? limit = null)
    {
        var until = DateTime.UtcNow + (limit ?? TimeSpan.FromSeconds(3));
        while (!condition() && DateTime.UtcNow < until) await Task.Delay(20);
        Assert.True(condition());
    }

    private static RadioStateService NewState()
    {
        var persistence = new RadioStatePersistenceService(NullLogger<RadioStatePersistenceService>.Instance, null!);
        return new RadioStateService(NullLogger<RadioStateService>.Instance, persistence, new SilentHubContext(), new UnknownBandPlan());
    }

    private sealed class FakeSettings : ISettingsService
    {
        public ApplicationSettings Settings { get; } = new();
        public Task<ApplicationSettings> GetSettingsAsync() => Task.FromResult(Settings);
        public Task SaveSettingsAsync(ApplicationSettings settings) => Task.CompletedTask;
        public ApplicationSettings GetCachedSettings() => Settings;
        public string GetSettingsFilePath() => Path.Combine(Path.GetTempPath(), "ywc-test-settings.json");
        public void InvalidateCache() { }
        public void Dispose() { }
    }

    private sealed class FakeAudio : IPcVoiceAudio
    {
        private Action? _ended;
        private string? _recordPath;
        public double NextSeconds = 2;
        public string? PlayError;
        public string? PlayedTo;
        public bool Stopped;
        public IReadOnlyList<string> Outputs = new[] { "Speakers (Realtek Audio)", "Speakers (USB AUDIO  CODEC)" };
        public IReadOnlyList<string> Inputs = new[] { "Line (USB AUDIO  CODEC)", "Microphone (Webcam)" };
        public string? RecordedFrom;

        public string? Unavailable => null;
        public IReadOnlyList<string> InputDevices() => Inputs;
        public IReadOnlyList<string> OutputDevices() => Outputs;
        public double RecordLevel => 0;
        public bool Recording => _recordPath is not null;

        public string? StartRecording(string? inputDevice, string path) { RecordedFrom = inputDevice; _recordPath = path; return null; }

        public RecordedSound? StopRecording()
        {
            if (_recordPath is null) return null;
            File.WriteAllBytes(_recordPath, new byte[] { 1, 2, 3 });
            _recordPath = null;
            return new RecordedSound(NextSeconds, -6);
        }

        public (RecordedSound? Sound, string? Error) Import(Stream wav, string path, double maxSeconds) => (null, "not in tests");

        public string? Play(string path, string outputDevice, Action ended)
        {
            if (PlayError is not null) return PlayError;
            PlayedTo = outputDevice;
            _ended = ended;
            Stopped = false;
            return null;
        }

        public void StopPlaying() => Stopped = true;

        public void End() => _ended?.Invoke();
    }

    /// <summary>
    /// A CAT link with only what the voice keyer uses: EX reads answer from
    /// <see cref="Menu"/>, EX sets change it (unless the address is in
    /// <see cref="Ignore"/>), and every command is recorded. It has no port.
    /// </summary>
    public class FakeCat : DispatchProxy
    {
        public bool Connected = true;
        public readonly Dictionary<string, string> Menu = new();
        public readonly HashSet<string> Ignore = new();
        private readonly List<string> _sent = new();
        public List<string> Sent { get { lock (_sent) return _sent.ToList(); } }
        public List<string> Keying => Sent.Where(c => c is "TX1;" or "TX0;").ToList();

        public static ICatClient Create(out FakeCat fake)
        {
            var proxy = DispatchProxy.Create<ICatClient, FakeCat>();
            fake = (FakeCat)(object)proxy;
            return proxy;
        }

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            switch (method!.Name)
            {
                case "get_IsConnected": return Connected;
                case nameof(ICatClient.SendCommandAsync):
                {
                    var cmd = (string)args![0]!;
                    var address = cmd.Substring(2).TrimEnd(';');
                    return Task.FromResult(Menu.TryGetValue(address, out var v) ? $"EX{address}{v};" : "?;");
                }
                case nameof(ICatClient.SendWithoutReplyAsync):
                {
                    var cmd = (string)args![0]!;
                    lock (_sent) _sent.Add(cmd);
                    if (cmd.StartsWith("EX") && cmd.Length > 9)
                    {
                        var address = cmd.Substring(2, 6);
                        if (!Ignore.Contains(address)) Menu[address] = cmd.Substring(8).TrimEnd(';');
                    }
                    return Task.CompletedTask;
                }
            }
            var type = method.ReturnType;
            if (type == typeof(Task)) return Task.CompletedTask;
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Task<>))
            {
                var inner = type.GetGenericArguments()[0];
                var value = inner.IsValueType ? Activator.CreateInstance(inner) : null;
                return typeof(Task).GetMethod(nameof(Task.FromResult))!.MakeGenericMethod(inner).Invoke(null, new[] { value });
            }
            return type.IsValueType && type != typeof(void) ? Activator.CreateInstance(type) : null;
        }
    }

    private sealed class SilentHubContext : IHubContext<RadioHub>
    {
        public IHubClients Clients { get; } = new SilentClients();
        public IGroupManager Groups => throw new NotSupportedException();
    }

    private sealed class SilentClients : IHubClients
    {
        private static readonly IClientProxy Proxy = new SilentProxy();
        public IClientProxy All => Proxy;
        public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => Proxy;
        public IClientProxy Client(string connectionId) => Proxy;
        public IClientProxy Clients(IReadOnlyList<string> connectionIds) => Proxy;
        public IClientProxy Group(string groupName) => Proxy;
        public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => Proxy;
        public IClientProxy Groups(IReadOnlyList<string> groupNames) => Proxy;
        public IClientProxy User(string userId) => Proxy;
        public IClientProxy Users(IReadOnlyList<string> userIds) => Proxy;
    }

    private sealed class SilentProxy : IClientProxy
    {
        public Task SendCoreAsync(string method, object?[] args, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private sealed class UnknownBandPlan : IBandPlanService
    {
        public string CurrentRegion => "Region1";
        public IReadOnlyList<BandEdge> CurrentEdges => Array.Empty<BandEdge>();
        public string BandForFrequency(long hz) => "Unknown";
    }
}
