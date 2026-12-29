using RadioWebControl.Core.Services.TxSafety;

namespace Yaesu_Web_Control.Services
{
    /// <summary>
    /// Turns transmit off when a web page or voice command keyed it and then
    /// went away (review 2026-12-10 item 1). The rules are the core's
    /// <see cref="TxWatchdog"/>; this checks them twice a second and, on a trip,
    /// sends TX0; until the radio confirms it, and logs why. It sends nothing else, and nothing at all unless
    /// the app itself keyed the radio for a page or a voice command.
    /// </summary>
    public sealed class TxWatchdogService : BackgroundService
    {
        private const int TickMs = 500;

        private readonly TxWatchdog _watchdog;
        private readonly Func<bool> _radioTransmitting;
        private readonly Func<CancellationToken, Task> _unkey;
        private readonly ILogger<TxWatchdogService> _logger;

        public TxWatchdogService(TxWatchdog watchdog, CatMultiplexerService cat, RadioStateService state, ILogger<TxWatchdogService> logger)
            : this(watchdog, () => state.IsTransmitting, async ct =>
            {
                // Not confirmed: the meter poller goes on showing what the radio says.
                if (await cat.ReleaseTransmitAsync("TxWatchdog", ct)) state.IsTransmitting = false;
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
            // Waits here while the release repeats. That is safe: a page that
            // keys again in the meantime ends the release within half a second.
            try { await _unkey(ct); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "[TxWatchdog] Sending transmit off failed. Check the radio.");
            }
            return trip;
        }
    }
}
