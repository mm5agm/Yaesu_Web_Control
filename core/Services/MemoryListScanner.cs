using RadioWebControl.Core.Models;

namespace RadioWebControl.Core.Services
{
    /// <summary>
    /// What the list scan needs from the radio. Each app fills it in with its
    /// own CAT or CI-V: the scan itself never knows which radio it drives.
    /// </summary>
    public interface IListScanRadio
    {
        bool IsConnected { get; }
        bool IsTransmitting { get; }
        /// <summary>The frequency of the receiver being scanned, as the app last heard it.</summary>
        long FrequencyHz { get; }
        /// <summary>That receiver's S-meter, raw from the radio (0-255 on both brands).</summary>
        int SMeterRaw { get; }
        /// <summary>Whether ReadSquelchOpenAsync works on this radio. An app
        /// that can't read its radio's squelch leaves both of these alone.</summary>
        bool HasSquelchStatus => false;
        /// <summary>Asks the radio whether its squelch is open. Null if it
        /// didn't answer.</summary>
        Task<bool?> ReadSquelchOpenAsync(CancellationToken ct) => Task.FromResult<bool?>(null);
        /// <summary>Put the memory's frequency and mode on that receiver. Only
        /// those two: antennas, filters and the rest are left alone, so relays
        /// don't click on every step. Must never transmit.</summary>
        Task TuneAsync(AppMemory memory, CancellationToken ct);
        /// <summary>As TuneAsync, for a memory the operator asked for by
        /// number: null, or why the radio didn't take it.</summary>
        async Task<string?> GoToAsync(AppMemory memory, CancellationToken ct)
        {
            await TuneAsync(memory, ct);
            return null;
        }
    }

    /// <summary>Why the scan isn't running, for the page to say.</summary>
    public enum ListScanStop { None, Operator, Signal, Transmit, Tuned, Disconnected, Error }

    /// <summary>What the list scan does on a signal: stop there, go on after
    /// a few seconds, or go on once the signal has gone.</summary>
    public enum ListScanResume { Off, Time, Pause }

    /// <param name="Bank">The saved bank being scanned, or null for the
    /// memory list.</param>
    /// <param name="Waiting">Scanning, but staying on a signal for now.</param>
    public sealed record ListScanStatus(
        bool Scanning, ListScanStop StoppedBy, int? MemoryId, string? Label, long FrequencyHz,
        string? Bank = null, bool Waiting = false);

    /// <summary>Where the radio is in the list being scanned.</summary>
    /// <param name="InUse">The list scan is running, or the radio is still on
    /// the memory it stopped on.</param>
    /// <param name="Number">The memory's place, from 1, counting only those the
    /// scan visits; 0 if it isn't on one.</param>
    /// <param name="Count">How many memories the scan visits.</param>
    public sealed record ListScanPlace(bool InUse, int Number, int Count);

    /// <summary>
    /// Scans the app's own memory list (the list on the Memories page) instead
    /// of the radio's channels: tunes to each memory in turn, listens, and
    /// stops on the first one where the S-meter reaches the level the operator
    /// chose. Works on every radio the app drives, whatever its squelch knob,
    /// scan command or memory mode. Receive only. Where the radio can say so,
    /// it can stop when the squelch opens instead (Toine, IWC D#318).
    ///
    /// Stops at once if the radio transmits, disconnects, or someone tunes
    /// away from the memory (the dial, another program, a spot click).
    /// Start again carries on from the memory after the one it stopped on.
    ///
    /// With Resume set it stays on a signal and then goes on by itself, as a
    /// radio's own scan resume does (Bruce VK2RT, YWC D#711).
    ///
    /// It can scan a saved bank instead of the list, without loading it
    /// (Bruce VK2RT's scan banks): an HF bank and a 6 m bank, say.
    /// </summary>
    public sealed class MemoryListScanner
    {
        public const int SettleMs = 350;   // after tuning, before the S-meter means anything
        public const double ListenSecondsDefault = 1;   // listening on each memory
        public const double ListenSecondsMin = 0.5;   // still several readings
        public const double ListenSecondsMax = 10;
        public const int SampleMs = 100;
        public const int HitsToStop = 2;   // readings in a row at or over the level
        public const long TuneToleranceHz = 10;
        public const int ResumeMs = 5000;  // Time: how long it stays on a signal
        public const int QuietMs = 3000;   // Pause: how long the signal must be gone (speech has gaps)

        private readonly MemoryService _memories;
        private readonly MemoryBankService? _banks;
        private readonly IListScanRadio _radio;
        private readonly object _gate = new();
        private CancellationTokenSource? _cts;
        private Task _loop = Task.CompletedTask;
        private volatile ListScanStatus _status = new(false, ListScanStop.None, null, null, 0);
        private int? _resumeAfterId;
        private string? _resumeBank;   // the source _resumeAfterId belongs to
        private string? _bank;         // null: the memory list
        private volatile bool _left;   // the operator has gone to the radio's own channels

        /// <summary>Delay used by the loop; tests replace it to run without waiting.</summary>
        public Func<int, CancellationToken, Task> Delay { get; set; } = (ms, ct) => Task.Delay(ms, ct);

        /// <summary>One line per start and stop, for the app's log.</summary>
        public Action<string>? Log { get; set; }

        /// <param name="banks">The saved banks, for scanning one; null when
        /// the app only scans its list.</param>
        public MemoryListScanner(MemoryService memories, IListScanRadio radio, MemoryBankService? banks = null)
        {
            _memories = memories;
            _radio = radio;
            _banks = banks;
        }

        public ListScanStatus Status => _status;

        /// <summary>What to do on a signal. Can be changed while scanning.</summary>
        public ListScanResume Resume { get => _resume; set => _resume = value; }
        private volatile ListScanResume _resume = ListScanResume.Off;

        /// <summary>Sets Resume from the page's word for it: "off", "time" or
        /// "pause". Anything else changes nothing and returns false.</summary>
        public bool SetResume(string? value)
        {
            switch (value)
            {
                case "off": Resume = ListScanResume.Off; return true;
                case "time": Resume = ListScanResume.Time; return true;
                case "pause": Resume = ListScanResume.Pause; return true;
                default: return false;
            }
        }

        /// <summary>How long it listens on each memory, in seconds. Longer
        /// for a radio whose squelch or S-meter is slow to follow a change of
        /// frequency (Toine, IWC D#318). A change while scanning takes effect
        /// on the next memory.</summary>
        public double ListenSeconds => _listenMs / 1000.0;
        private volatile int _listenMs = (int)(ListenSecondsDefault * 1000);

        /// <summary>Sets ListenSeconds, ListenSecondsMin to
        /// ListenSecondsMax. Anything else changes nothing and returns false.</summary>
        public bool SetListen(double seconds)
        {
            if (!(seconds >= ListenSecondsMin && seconds <= ListenSecondsMax)) return false;
            _listenMs = (int)Math.Round(seconds * 1000);
            return true;
        }

        /// <summary>The loop, for tests to await.</summary>
        public Task Loop => _loop;

        /// <summary>Starts the scan. Returns null, or why it can't start.</summary>
        /// <param name="thresholdRaw">Raw S-meter value to stop at (the page
        /// turns the operator's S-level into this with their calibration).</param>
        /// <param name="bank">A saved bank to scan instead of the memory list,
        /// or null for the list.</param>
        /// <param name="onSquelch">Stop when the radio's squelch opens, instead
        /// of at an S-meter level; thresholdRaw is then not used.</param>
        public string? Start(int thresholdRaw, string? bank = null, bool onSquelch = false)
        {
            if (string.IsNullOrWhiteSpace(bank)) bank = null;
            if (onSquelch && !_radio.HasSquelchStatus)
                return "This radio's squelch can't be read. Choose a stop level instead.";
            if (!onSquelch && (thresholdRaw < 1 || thresholdRaw > 255))
                return "The stop level must be between 1 and 255.";
            if (!_radio.IsConnected)
                return "The radio isn't connected.";
            if (_radio.IsTransmitting)
                return "The radio is transmitting.";
            if (bank != null && (_banks == null || _banks.GetBank(bank) == null))
                return $"There is no bank called {bank}.";
            if (Scannable(bank).Count < 2)
                return bank == null ? "The scan needs at least two memories in the list."
                                    : $"The scan needs at least two memories in the bank {bank}.";
            lock (_gate)
            {
                if (_status.Scanning) return null;
                _cts = new CancellationTokenSource();
                _bank = bank;
                _left = false;
                // The place to carry on from is only good for the source it came from.
                if (_resumeBank != bank) _resumeAfterId = null;
                _status = _status with { Scanning = true, StoppedBy = ListScanStop.None, Bank = bank };
                var ct = _cts.Token;
                _loop = Task.Run(() => RunAsync(thresholdRaw, onSquelch, ct));
            }
            Log?.Invoke($"List scan started{(bank != null ? $" on bank {bank}" : "")}, {(onSquelch ? "stop when the squelch opens" : $"stop level {thresholdRaw}")}, listening {ListenSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture)} s on each memory");
            return null;
        }

        public void Stop() => Finish(ListScanStop.Operator);

        /// <summary>Where the radio is in the list being scanned.</summary>
        public ListScanPlace Place
        {
            get
            {
                var s = _status;
                bool on = s.MemoryId != null && !_left
                    && Math.Abs(_radio.FrequencyHz - s.FrequencyHz) <= TuneToleranceHz;
                if (!s.Scanning && !on) return new(false, 0, 0);
                var list = Scannable(s.Bank);
                return new(list.Count > 0, list.FindIndex(m => m.Id == s.MemoryId) + 1, list.Count);
            }
        }

        /// <summary>The operator went to one of the radio's own channels, so a
        /// number is the radio's again, even on the same frequency.</summary>
        public void Leave() => _left = true;

        /// <summary>Goes to memory number n, from 1, of the list or bank last
        /// scanned, counting only the memories the scan visits (Toine, IWC
        /// D#318). Stops the scan; Start then carries on from the memory after
        /// it. Returns null, or why it didn't go, with the scan left as it was
        /// if the number was no good.</summary>
        public async Task<string?> GoToAsync(int number, CancellationToken ct = default)
        {
            var bank = _status.Bank;
            var list = Scannable(bank);
            if (list.Count == 0)
                return bank == null ? "There are no memories in the list." : $"There are no memories in the bank {bank}.";
            if (number < 1 || number > list.Count)
                return $"There {(list.Count == 1 ? "is 1 memory" : $"are {list.Count} memories")} in {(bank == null ? "the list" : $"the bank {bank}")}.";
            if (!_radio.IsConnected) return "The radio isn't connected.";
            if (_radio.IsTransmitting) return "The radio is transmitting.";
            Finish(ListScanStop.Operator);
            await _loop;      // so its last step can't tune the radio after this
            var m = list[number - 1];
            if (await _radio.GoToAsync(m, ct) is string why) return why;
            lock (_gate)
            {
                if (_status.Scanning) return null;     // started again meanwhile
                _status = new ListScanStatus(false, ListScanStop.Operator, m.Id, m.Label, m.FrequencyHz, bank);
                _resumeAfterId = m.Id;
                _resumeBank = bank;
                _left = false;
            }
            Log?.Invoke($"List scan: went to memory {number} of {list.Count}, {m.Label} ({m.FrequencyHz} Hz)");
            return null;
        }

        private List<AppMemory> Scannable(string? bank) =>
            (bank == null ? _memories.GetAll() : _banks?.GetBank(bank) ?? [])
                .Where(m => m.FrequencyHz > 0).ToList();

        private void Finish(ListScanStop why, AppMemory? on = null)
        {
            lock (_gate)
            {
                if (!_status.Scanning) return;
                _cts?.Cancel();
                var s = _status;
                _status = new ListScanStatus(false, why,
                    on?.Id ?? s.MemoryId, on?.Label ?? s.Label, on?.FrequencyHz ?? s.FrequencyHz, s.Bank);
                _resumeAfterId = _status.MemoryId;
                _resumeBank = s.Bank;
            }
            Log?.Invoke($"List scan stopped: {why}{(on != null ? $" on {on.Label} ({on.FrequencyHz} Hz)" : "")}");
        }

        // Why the scan must end now, or null to carry on.
        private ListScanStop? Interrupted(AppMemory m) =>
            !_radio.IsConnected ? ListScanStop.Disconnected
            : _radio.IsTransmitting ? ListScanStop.Transmit
            : Math.Abs(_radio.FrequencyHz - m.FrequencyHz) > TuneToleranceHz ? ListScanStop.Tuned
            : null;

        // Is there a signal? Null if the radio didn't answer about its squelch.
        private async Task<bool?> HearAsync(int thresholdRaw, bool onSquelch, CancellationToken ct) =>
            onSquelch ? await _radio.ReadSquelchOpenAsync(ct) : _radio.SMeterRaw >= thresholdRaw;

        // On a signal: stops the scan and returns false, or stays as long as
        // Resume says and returns true to go on to the next memory.
        private async Task<bool> StayAsync(AppMemory m, int thresholdRaw, bool onSquelch, CancellationToken ct)
        {
            if (Resume != ListScanResume.Off) _status = _status with { Waiting = true };
            int stayed = 0, quiet = 0;
            while (true)
            {
                if (Interrupted(m) is ListScanStop why) { Finish(why, m); return false; }
                var resume = Resume;     // may change while it waits
                if (resume == ListScanResume.Off) { Finish(ListScanStop.Signal, m); return false; }
                quiet = await HearAsync(thresholdRaw, onSquelch, ct) == true ? 0 : quiet + SampleMs;
                if (resume == ListScanResume.Time ? stayed >= ResumeMs : quiet >= QuietMs) break;
                await Delay(SampleMs, ct);
                stayed += SampleMs;
            }
            _status = _status with { Waiting = false };
            return true;
        }

        private async Task RunAsync(int thresholdRaw, bool onSquelch, CancellationToken ct)
        {
            try
            {
                var bank = _bank;
                var list = Scannable(bank);
                int i = _resumeAfterId is int after ? list.FindIndex(m => m.Id == after) + 1 : 0;
                while (!ct.IsCancellationRequested)
                {
                    list = Scannable(bank);      // edits while scanning take effect next step
                    if (list.Count < 2) { Finish(ListScanStop.Operator); return; }
                    if (i >= list.Count || i < 0) i = 0;
                    var m = list[i];
                    if (!_radio.IsConnected) { Finish(ListScanStop.Disconnected, m); return; }
                    if (_radio.IsTransmitting) { Finish(ListScanStop.Transmit, m); return; }

                    await _radio.TuneAsync(m, ct);
                    _status = _status with { MemoryId = m.Id, Label = m.Label, FrequencyHz = m.FrequencyHz };
                    await Delay(SettleMs, ct);

                    int hits = 0;
                    bool answered = false;
                    int listenMs = _listenMs;
                    for (int t = 0; t < listenMs; t += SampleMs)
                    {
                        if (Interrupted(m) is ListScanStop why) { Finish(why, m); return; }
                        var signal = await HearAsync(thresholdRaw, onSquelch, ct);
                        answered |= signal != null;
                        hits = signal == true ? hits + 1 : 0;
                        if (hits >= HitsToStop)
                        {
                            if (!await StayAsync(m, thresholdRaw, onSquelch, ct)) return;
                            break;
                        }
                        await Delay(SampleMs, ct);
                    }
                    // Not one answer on this memory: say so, or the scan would
                    // go round for ever and never stop on anything.
                    if (!answered)
                    {
                        Log?.Invoke("List scan: the radio didn't answer when asked if its squelch is open");
                        Finish(ListScanStop.Error, m);
                        return;
                    }
                    i++;
                }
            }
            catch (OperationCanceledException) { /* Stop() */ }
            catch (Exception ex)
            {
                Log?.Invoke($"List scan failed: {ex.Message}");
                Finish(ListScanStop.Error);
            }
        }
    }
}
