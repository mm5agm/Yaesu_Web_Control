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
/// The radio's own scans: memory, VFO up or down, and PMS (SC1; / SC2;). Found on Colin's FTdx101MP,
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

    /// <summary>MIC SCAN RESUME's EX address (PAUSE or TIME), or null.</summary>
    public static string? ResumeAddress(string? radioModel) =>
        RadioMenuCat.TableFor(radioModel)?.FirstOrDefault(i => i.Function == "MIC SCAN RESUME")?.Address;

    /// <summary>The radio scans offered for the model, in the order the pages list them.
    /// memory: the memory channels (the current memory group); vfo-up / vfo-down:
    /// the VFO; pms: PMS pair P-1 (P-1L to P-1U), on radios YWC reaches the PMS of.</summary>
    public static IReadOnlyList<string> Kinds(string? radioModel)
    {
        if (!Supported(radioModel)) return Array.Empty<string>();
        var list = new List<string> { "memory", "vfo-up", "vfo-down" };
        if (MemoryChannelPlanner.LastChannelFor(radioModel) >= MemoryChannelPlanner.FirstPmsChannel) list.Add("pms");
        return list;
    }

    /// <summary>Reads MIC SCAN RESUME: "pause", "time", or null.</summary>
    public async Task<string?> ReadResumeAsync(CancellationToken ct = default)
    {
        var address = ResumeAddress(_model());
        if (address == null || !_link.IsConnected) return null;
        var v = RadioMenuCat.ParseAnswer(address, await _link.ReadAsync(RadioMenuCat.ReadCommand(address), ct));
        return v switch { "0" => "pause", "1" => "time", _ => null };
    }

    /// <summary>Sets MIC SCAN RESUME to "pause" or "time". Returns null, or why not.</summary>
    public async Task<string?> SetResumeAsync(string value, CancellationToken ct = default)
    {
        var address = ResumeAddress(_model());
        if (address == null) return "This radio has no scan resume setting YWC can reach.";
        if (!_link.IsConnected) return "The radio isn't connected.";
        string? v = value switch { "pause" => "0", "time" => "1", _ => null };
        if (v == null) return "Resume must be pause or time.";
        await _link.SetAsync(RadioMenuCat.SetCommand(address, v), ct);
        return null;
    }

    /// <summary>Starts the scan. Returns null, or why it can't start.</summary>
    public async Task<string?> StartAsync(CancellationToken ct = default) => await StartAsync("memory", ct);

    /// <summary>Starts a scan of the given kind (see <see cref="Kinds"/>). Returns null, or why it can't start.</summary>
    public async Task<string?> StartAsync(string kind, CancellationToken ct = default)
    {
        kind = string.IsNullOrEmpty(kind) ? "memory" : kind;
        if (!Kinds(_model()).Contains(kind)) return $"This radio has no {kind} scan in YWC.";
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

            var ifr = Parse(await _link.ReadAsync("IF;", ct));
            if (ifr == null) return await FailAndRestore("The radio didn't answer IF.");
            bool wantMemory = kind is "memory" or "pms";
            if (ifr.Value.Memory != wantMemory)
            {
                // VM toggles between VFO and memory mode.
                await _link.SetAsync("VM;", ct);
                await Delay(150, ct);
                ifr = Parse(await _link.ReadAsync("IF;", ct));
                if (ifr == null || ifr.Value.Memory != wantMemory)
                    return await FailAndRestore(wantMemory ? "The radio didn't go to memory mode." : "The radio didn't go to VFO mode.");
            }
            if (kind == "memory" && !IsRegular(ifr.Value.Channel))
            {
                // On a PMS or 5 MHz channel SC1 scans that range, so start on M-01.
                await _link.SetAsync("MC001;", ct);
                await Delay(150, ct);
            }
            if (kind == "pms")
            {
                // PMS scans between P-1L and P-1U once a PMS channel is recalled.
                await _link.SetAsync($"MC{MemoryChannelPlanner.CatChannel(MemoryChannelPlanner.FirstPmsChannel, _model())};", ct);
                await Delay(150, ct);
                // An empty P-1L isn't recalled, and SC1 would then scan the ordinary memories.
                var pms = Parse(await _link.ReadAsync("IF;", ct));
                if (pms == null || !pms.Value.Memory || IsRegular(pms.Value.Channel))
                {
                    Log?.Invoke($"Radio pms scan: P-1L not recalled (IF channel '{pms?.Channel}')");
                    return await FailAndRestore("The radio didn't recall P-1L. Are P-1L and P-1U stored?");
                }
            }

            await _link.SetAsync(kind == "vfo-down" ? "SC2;" : "SC1;", ct);
            // The answer can lag the start, so ask a few times.
            string? sc = null;
            for (int i = 0; i < 4; i++)
            {
                await Delay(250, ct);
                sc = await _link.ReadAsync("SC;", ct);
                if (sc?.TrimEnd(';') is "SC1" or "SC2") break;
            }
            if (sc?.TrimEnd(';') is not ("SC1" or "SC2"))
            {
                Log?.Invoke($"Radio {kind} scan: SC; answered '{sc ?? "nothing"}'");
                try { await _link.SetAsync("SC0;", CancellationToken.None); } catch { }
                return await FailAndRestore(kind switch
                {
                    "pms" => "The radio didn't start the PMS scan. Are P-1L and P-1U stored?",
                    "memory" => "The radio didn't start scanning. Is a memory channel stored?",
                    _ => "The radio didn't start scanning.",
                });
            }
            if (kind == "pms")
            {
                // With P-1U empty the FTdx101MP scans the ordinary memories instead.
                await Delay(600, ct);
                var now = Parse(await _link.ReadAsync("IF;", ct));
                if (now != null && now.Value.Memory && IsRegular(now.Value.Channel))
                {
                    Log?.Invoke($"Radio pms scan: went to {now.Value.Channel}, not a PMS range");
                    try { await _link.SetAsync("SC0;", CancellationToken.None); } catch { }
                    return await FailAndRestore("The radio scanned the ordinary memories, not PMS. Store both P-1L and P-1U.");
                }
            }
        }
        catch (OperationCanceledException) { return await FailAndRestore("Start was cancelled."); }

        Log?.Invoke($"Radio {kind} scan started (MIC SCAN was {(_micScanWas ?? "on")})");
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
        if (cts == null)
        {
            // Not watching a scan, but the radio may be scanning anyway: stop it.
            if (_link.IsConnected && Supported(_model()))
                try { await _link.SetAsync("SC0;", CancellationToken.None); } catch { }
            return;
        }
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
                if (ifr != null) _status = _status with { Channel = ifr.Value.Memory ? Label(ifr.Value.Channel) : null, FrequencyHz = ifr.Value.Hz };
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

    private static string Label(string ch) => IsRegular(ch) ? "M-" + ch.Substring(1)
        : ch.Length == 3 && ch.All(char.IsAsciiDigit) && int.Parse(ch) is >= MemoryChannelPlanner.FirstPmsChannel and <= MemoryChannelPlanner.LastPmsChannel
            ? MemoryChannelPlanner.ChannelName(int.Parse(ch)) : ch;

    /// <summary>IF answer: P1 channel (3), P2 frequency (9), clarifier (5),
    /// RX/TX clarifier, mode, then P7 0 = VFO, 1 = memory.</summary>
    internal static (string Channel, long Hz, bool Memory)? Parse(string? answer)
    {
        var a = answer?.Trim().TrimEnd(';');
        if (a == null || a.Length < 23 || !a.StartsWith("IF")) return null;
        // The FTDX5000, FTDX3000 and FTDX1200 give the frequency in 8 digits,
        // the rest in 9 (their CAT manuals), so what follows sits one earlier.
        int digits = a[13] is '+' or '-' ? 8 : 9;
        if (!long.TryParse(a.AsSpan(5, digits), out var hz)) return null;
        return (a.Substring(2, 3), hz, a[13 + digits] == '1');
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
