using RadioWebControl.Core.Services.TxSafety;

namespace Yaesu_Web_Control.Services
{
    /// <summary>
    /// Turns transmit off when a web page or voice command keyed it and then
    /// went away (review 2026-12-10 item 1). The rules are the core's
    /// <see cref="TxWatchdog"/>; this checks them twice a second and, on a trip,
    /// sends TX0; and logs why. It sends nothing else, and nothing at all unless
    /// the app itself keyed the radio for a page or a voice command.
    /// </summary>
    public sealed class TxWatchdogService : BackgroundService
    {
        private const int TickMs = 500;
        private const int MaxRetries = 5;
        private int _retries;

        private readonly TxWatchdog _watchdog;
        private readonly Func<bool> _radioTransmitting;
        private readonly Func<CancellationToken, Task> _unkey;
        private readonly ILogger<TxWatchdogService> _logger;

        public TxWatchdogService(TxWatchdog watchdog, ICatClient catClient, RadioStateService state, ILogger<TxWatchdogService> logger)
            : this(watchdog, () => state.IsTransmitting, async ct =>
            {
                await catClient.SendCommandAsync("TX0;", "TxWatchdog", ct);
                state.IsTransmitting = false;
            }, logger)
        {
        }

        internal TxWatchdogService(TxWatchdog watchdog, Func<bool> radioTransmitting, Func<CancellationToken, Task> unkey, ILogger<TxWatchdogService> logger)
        {
            _watchdog = watchdog;
            _radioTransmitting = radioTransmitting;
            _unkey = unkey;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(TickMs));
            try
            {
                while (await timer.WaitForNextTickAsync(stoppingToken))
                    await TickAsync(DateTimeOffset.UtcNow, stoppingToken);
            }
            catch (OperationCanceledException) { }
        }

        /// <summary>One look. Returns the trip, if any, after acting on it.</summary>
        internal async Task<TxWatchdogTrip> TickAsync(DateTimeOffset now, CancellationToken ct)
        {
            var trip = _watchdog.Check(now, _radioTransmitting());
            if (trip == TxWatchdogTrip.None) return trip;

            _logger.LogWarning("[TxWatchdog] {Message} ({Trip})", TxWatchdog.Describe(trip), trip);
            try
            {
                await _unkey(ct);
                _retries = 0;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Couldn't send it: arm again (already past the long-stop) so
                // the next look tries once more rather than leaving the radio keyed.
                if (_retries++ < MaxRetries)
                {
                    _logger.LogError(ex, "[TxWatchdog] Sending transmit off failed; will retry.");
                    _watchdog.Keyed(TxKeySource.Voice, now - TxWatchdog.MaxKeyDown);
                }
                else
                {
                    _logger.LogError(ex, "[TxWatchdog] Sending transmit off failed {Count} times; giving up. Check the radio.", _retries);
                    _retries = 0;
                }
            }
            return trip;
        }
    }
}
