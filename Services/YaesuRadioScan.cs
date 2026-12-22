using Yaesu_Web_Control.Services.RadioMenu;

namespace Yaesu_Web_Control.Services;

/// <summary>What the radio scan needs from the CAT link; tests fill it in.</summary>
public interface IRadioScanLink
{
    bool IsConnected { get; }
    bool IsTransmitting { get; }
    /// <summary>Sends a read and returns the answer, "?" on a refusal, or null.</summary>
    Task<string?> ReadAsync(string command, CancellationToken ct);
    /// <summary>Sends a set; the radio gives no answer.</summary>
    Task SetAsync(string command, CancellationToken ct);
}

/// <summary>Why the radio scan isn't running, for the page to say.</summary>
public enum RadioScanStop { None, Operator, Radio, Transmit, Disconnected, Error }

public sealed record RadioScanStatus(bool Scanning, RadioScanStop StoppedBy, string? Channel, long FrequencyHz);

/// <summary>
/// The radio's own memory scan (SC1;). Found on Colin's FTdx101MP,
/// 2026-12-22: the radio refuses every scan, from the front panel too, while
/// menu MIC SCAN is DISABLE, although the manual says that item only covers
/// the mic UP/DWN keys. So Start reads MIC SCAN, turns it on if it is off,
/// and the scan puts it back when it ends, however it ends (Stop, a key on
/// the radio, transmit), unless the radio disconnected.
///
/// Offered only for models whose menu table YWC has (MIC SCAN's EX address
/// comes from it). In SSB, CW and data modes the radio only slows down on a
/// signal; in FM and AM the squelch makes it pause. Receive only: it sends
/// IF, SC, VM, MC and the one EX item, nothing that keys the radio.
/// </summary>
public sealed class YaesuRadioScan
{
    public const int PollMs = 400;

    private readonly IRadioScanLink _link;
    private readonly Func<string?> _model;
    private readonly object _gate = new();
    private CancellationTokenSource? _cts;
    private Task _loop = Task.CompletedTask;
    private volatile RadioScanStatus _status = new(false, RadioScanStop.None, null, 0);
    private string? _micScanAddress;
    private string? _micScanWas;   // the value to put back, or null if we left it alone

    public Func<int, CancellationToken, Task> Delay { get; set; } = (ms, ct) => Task.Delay(ms, ct);
    public Action<string>? Log { get; set; }

    public YaesuRadioScan(IRadioScanLink link, Func<string?> model)
    {
        _link = link;
        _model = model;
    }

    public RadioScanStatus Status => _status;
    public Task Loop => _loop;

    /// <summary>MIC SCAN's EX address for the model, or null if YWC has no menu table for it.</summary>
    public static string? MicScanAddress(string? radioModel) =>
        RadioMenuCat.TableFor(radioModel)?.FirstOrDefault(i => i.Function == "MIC SCAN")?.Address;

    public static bool Supported(string? radioModel) => MicScanAddress(radioModel) != null;

    /// <summary>Starts the scan. Returns null, or why it can't start.</summary>
    public async Task<string?> StartAsync(CancellationToken ct = default)
    {
        var address = MicScanAddress(_model());
        if (address == null) return "This radio's own scan isn't supported in YWC yet. Use My list instead.";
        if (!_link.IsConnected) return "The radio isn't connected.";
        if (_link.IsTransmitting) return "The radio is transmitting.";
        lock (_gate)
        {
            if (_status.Scanning) return null;
            _status = new RadioScanStatus(true, RadioScanStop.None, null, 0);
        }
        try
        {
            // MIC SCAN on, remembering what it was.
            var read = RadioMenuCat.ParseAnswer(address, await _link.ReadAsync(RadioMenuCat.ReadCommand(address), ct));
            if (read == null) return Fail("The radio didn't answer the MIC SCAN menu read.");
            _micScanAddress = address;
            _micScanWas = null;
            if (read != "1")
            {
                await _link.SetAsync(RadioMenuCat.SetCommand(address, "1"), ct);
                _micScanWas = read;
            }

            // Memory mode on a regular channel, or SC1 scans the VFO (or a PMS range).
            var ifr = Parse(await _link.ReadAsync("IF;", ct));
            if (ifr == null) return await FailAndRestore("The radio didn't answer IF.");
            if (!ifr.Value.Memory)
            {
                await _link.SetAsync("VM;", ct);
                await Delay(150, ct);
                ifr = Parse(await _link.ReadAsync("IF;", ct));
                if (ifr == null || !ifr.Value.Memory) return await FailAndRestore("The radio didn't go to memory mode.");
            }
            if (!IsRegular(ifr.Value.Channel))
            {
                await _link.SetAsync("MC001;", ct);
                await Delay(150, ct);
            }

            await _link.SetAsync("SC1;", ct);
            await Delay(200, ct);
            var sc = await _link.ReadAsync("SC;", ct);
            if (sc?.TrimEnd(';') is not ("SC1" or "SC2"))
                return await FailAndRestore("The radio didn't start scanning. Is a memory channel stored?");
        }
        catch (OperationCanceledException) { return await FailAndRestore("Start was cancelled."); }

        Log?.Invoke($"Radio scan started (MIC SCAN was {(_micScanWas ?? "on")})");
        var cts = new CancellationTokenSource();
        lock (_gate) { _cts = cts; _loop = Task.Run(() => WatchAsync(cts.Token)); }
        return null;
    }

    /// <summary>Stops the scan and puts MIC SCAN back.</summary>
    public async Task StopAsync()
    {
        CancellationTokenSource? cts;
        Task loop;
        lock (_gate) { cts = _cts; loop = _loop; }
        if (cts == null) return;
        cts.Cancel();
        try { await loop; } catch { }
    }

    private async Task WatchAsync(CancellationToken ct)
    {
        var why = RadioScanStop.Operator;
        try
        {
            while (!ct.IsCancellationRequested)
            {
                if (!_link.IsConnected) { why = RadioScanStop.Disconnected; break; }
                if (_link.IsTransmitting) { why = RadioScanStop.Transmit; break; }
                var ifr = Parse(await _link.ReadAsync("IF;", ct));
                if (ifr != null) _status = _status with { Channel = Label(ifr.Value.Channel), FrequencyHz = ifr.Value.Hz };
                var sc = await _link.ReadAsync("SC;", ct);
                if (sc?.TrimEnd(';') == "SC0") { why = RadioScanStop.Radio; break; }
                await Delay(PollMs, ct);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { Log?.Invoke($"Radio scan error: {ex.Message}"); why = RadioScanStop.Error; }

        if (why != RadioScanStop.Disconnected)
        {
            try
            {
                if (why != RadioScanStop.Radio) await _link.SetAsync("SC0;", CancellationToken.None);
                await RestoreAsync();
            }
            catch (Exception ex) { Log?.Invoke($"Radio scan: couldn't stop or put MIC SCAN back: {ex.Message}"); }
        }
        lock (_gate) { _cts = null; _status = _status with { Scanning = false, StoppedBy = why }; }
        Log?.Invoke($"Radio scan stopped ({why}) on {_status.Channel}");
    }

    private async Task RestoreAsync()
    {
        if (_micScanAddress != null && _micScanWas != null)
            await _link.SetAsync(RadioMenuCat.SetCommand(_micScanAddress, _micScanWas), CancellationToken.None);
        _micScanWas = null;
    }

    private string Fail(string why)
    {
        _status = new RadioScanStatus(false, RadioScanStop.Error, null, 0);
        return why;
    }

    private async Task<string> FailAndRestore(string why)
    {
        try { await RestoreAsync(); } catch { }
        return Fail(why);
    }

    private static bool IsRegular(string ch) =>
        ch.Length == 3 && ch.All(char.IsAsciiDigit) && int.Parse(ch) is >= 1 and <= 99;

    private static string Label(string ch) => IsRegular(ch) ? "M-" + ch.Substring(1) : ch;

    /// <summary>IF answer: P1 channel (3), P2 frequency (9), clarifier (5),
    /// RX/TX clarifier, mode, then P7 0 = VFO, 1 = memory.</summary>
    internal static (string Channel, long Hz, bool Memory)? Parse(string? answer)
    {
        var a = answer?.Trim().TrimEnd(';');
        if (a == null || a.Length < 23 || !a.StartsWith("IF")) return null;
        if (!long.TryParse(a.AsSpan(5, 9), out var hz)) return null;
        return (a.Substring(2, 3), hz, a[22] == '1');
    }
}

/// <summary>The radio scan's CAT link, over YWC's own client.</summary>
public sealed class YaesuRadioScanLink(ICatClient cat, RadioStateService state) : IRadioScanLink
{
    public bool IsConnected => cat.IsConnected;
    public bool IsTransmitting => state.IsTransmitting;
    public Task<string?> ReadAsync(string command, CancellationToken ct) => cat.SendReadOrRefusalAsync(command, "RadioScan", ct);
    public Task SetAsync(string command, CancellationToken ct) => cat.SendWithoutReplyAsync(command, "RadioScan", ct);
}
