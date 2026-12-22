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
        /// <summary>Put the memory's frequency and mode on that receiver. Only
        /// those two: antennas, filters and the rest are left alone, so relays
        /// don't click on every step. Must never transmit.</summary>
        Task TuneAsync(AppMemory memory, CancellationToken ct);
    }

    /// <summary>Why the scan isn't running, for the page to say.</summary>
    public enum ListScanStop { None, Operator, Signal, Transmit, Tuned, Disconnected, Error }

    public sealed record ListScanStatus(
        bool Scanning, ListScanStop StoppedBy, int? MemoryId, string? Label, long FrequencyHz);

    /// <summary>
    /// Scans the app's own memory list (the list on the Memories page) instead
    /// of the radio's channels: tunes to each memory in turn, listens, and
    /// stops on the first one where the S-meter reaches the level the operator
    /// chose. Works on every radio the app drives, whatever its squelch knob,
    /// scan command or memory mode. Receive only.
    ///
    /// Stops at once if the radio transmits, disconnects, or someone tunes
    /// away from the memory (the dial, another program, a spot click).
    /// Start again carries on from the memory after the one it stopped on.
    /// </summary>
    public sealed class MemoryListScanner
    {
        public const int SettleMs = 350;   // after tuning, before the S-meter means anything
        public const int ListenMs = 900;   // listening on each memory
        public const int SampleMs = 100;
        public const int HitsToStop = 2;   // readings in a row at or over the level
        public const long TuneToleranceHz = 10;

        private readonly MemoryService _memories;
        private readonly IListScanRadio _radio;
        private readonly object _gate = new();
        private CancellationTokenSource? _cts;
        private Task _loop = Task.CompletedTask;
        private volatile ListScanStatus _status = new(false, ListScanStop.None, null, null, 0);
        private int? _resumeAfterId;

        /// <summary>Delay used by the loop; tests replace it to run without waiting.</summary>
        public Func<int, CancellationToken, Task> Delay { get; set; } = (ms, ct) => Task.Delay(ms, ct);

        /// <summary>One line per start and stop, for the app's log.</summary>
        public Action<string>? Log { get; set; }

        public MemoryListScanner(MemoryService memories, IListScanRadio radio)
        {
            _memories = memories;
            _radio = radio;
        }

        public ListScanStatus Status => _status;

        /// <summary>The loop, for tests to await.</summary>
        public Task Loop => _loop;

        /// <summary>Starts the scan. Returns null, or why it can't start.</summary>
        /// <param name="thresholdRaw">Raw S-meter value to stop at (the page
        /// turns the operator's S-level into this with their calibration).</param>
        public string? Start(int thresholdRaw)
        {
            if (thresholdRaw < 1 || thresholdRaw > 255)
                return "The stop level must be between 1 and 255.";
            if (!_radio.IsConnected)
                return "The radio isn't connected.";
            if (_radio.IsTransmitting)
                return "The radio is transmitting.";
            if (Scannable().Count < 2)
                return "The scan needs at least two memories in the list.";
            lock (_gate)
            {
                if (_status.Scanning) return null;
                _cts = new CancellationTokenSource();
                _status = _status with { Scanning = true, StoppedBy = ListScanStop.None };
                var ct = _cts.Token;
                _loop = Task.Run(() => RunAsync(thresholdRaw, ct));
            }
            Log?.Invoke($"List scan started, stop level {thresholdRaw}");
            return null;
        }

        public void Stop() => Finish(ListScanStop.Operator);

        private List<AppMemory> Scannable() =>
            _memories.GetAll().Where(m => m.FrequencyHz > 0).ToList();

        private void Finish(ListScanStop why, AppMemory? on = null)
        {
            lock (_gate)
            {
                if (!_status.Scanning) return;
                _cts?.Cancel();
                var s = _status;
                _status = new ListScanStatus(false, why,
                    on?.Id ?? s.MemoryId, on?.Label ?? s.Label, on?.FrequencyHz ?? s.FrequencyHz);
                _resumeAfterId = _status.MemoryId;
            }
            Log?.Invoke($"List scan stopped: {why}{(on != null ? $" on {on.Label} ({on.FrequencyHz} Hz)" : "")}");
        }

        private async Task RunAsync(int thresholdRaw, CancellationToken ct)
        {
            try
            {
                var list = Scannable();
                int i = _resumeAfterId is int after ? list.FindIndex(m => m.Id == after) + 1 : 0;
                while (!ct.IsCancellationRequested)
                {
                    list = Scannable();          // edits while scanning take effect next step
                    if (list.Count < 2) { Finish(ListScanStop.Operator); return; }
                    if (i >= list.Count || i < 0) i = 0;
                    var m = list[i];
                    if (!_radio.IsConnected) { Finish(ListScanStop.Disconnected, m); return; }
                    if (_radio.IsTransmitting) { Finish(ListScanStop.Transmit, m); return; }

                    await _radio.TuneAsync(m, ct);
                    _status = _status with { MemoryId = m.Id, Label = m.Label, FrequencyHz = m.FrequencyHz };
                    await Delay(SettleMs, ct);

                    int hits = 0;
                    for (int t = 0; t < ListenMs; t += SampleMs)
                    {
                        if (!_radio.IsConnected) { Finish(ListScanStop.Disconnected, m); return; }
                        if (_radio.IsTransmitting) { Finish(ListScanStop.Transmit, m); return; }
                        if (Math.Abs(_radio.FrequencyHz - m.FrequencyHz) > TuneToleranceHz)
                        {
                            Finish(ListScanStop.Tuned, m); return;
                        }
                        hits = _radio.SMeterRaw >= thresholdRaw ? hits + 1 : 0;
                        if (hits >= HitsToStop) { Finish(ListScanStop.Signal, m); return; }
                        await Delay(SampleMs, ct);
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
