using RadioWebControl.Core.Services.Loggers;

namespace Yaesu_Web_Control.Services.Loggers
{
    /// <summary>
    /// Sends a clicked spot's call to Log4OM's callsign box (Rick W2JAZ,
    /// 2026-12-06), through Log4OM's UDP Remote Control interface (core
    /// Log4omRemoteControl). The pages call it through
    /// POST api/loggers/callsign whenever a spot is clicked; it does nothing
    /// unless Settings, Log4OM, is switched on. Never touches the radio:
    /// Log4OM follows the radio's frequency and mode through rigctld.
    /// </summary>
    public sealed class LoggerCallsignService
    {
        private readonly ISettingsService _settings;
        private readonly ILogger<LoggerCallsignService> _logger;
        private readonly Log4omClient _client;

        public LoggerCallsignService(ISettingsService settings, ILogger<LoggerCallsignService> logger, Log4omClient? client = null)
        {
            _settings = settings;
            _logger = logger;
            _client = client ?? new Log4omClient();
        }

        public bool Log4omEnabled => _settings.GetCachedSettings().Log4omCallsignEnabled;

        public record Result(bool Sent, string Message);

        /// <summary>Sends the call to Log4OM when that's switched on.</summary>
        public async Task<Result> SendCallsignAsync(string? call, CancellationToken ct = default)
        {
            var s = _settings.GetCachedSettings();
            if (!s.Log4omCallsignEnabled) return new Result(false, "Sending calls to Log4OM is off (Settings, Log4OM)");
            var clean = Log4omRemoteControl.CleanCallsign(call);
            if (clean is null) return new Result(false, "That doesn't look like a callsign");
            var host = Log4omRemoteControl.CleanHost(s.Log4omHost);
            var port = Log4omRemoteControl.ClampPort(s.Log4omPort);
            var outcome = await _client.SetCallsignAsync(host, port, clean, Log4omClient.DefaultWait, ct);
            _logger.LogInformation("[Log4OM] SetCallsign {Call} to {Host}:{Port}: {Outcome}", clean, host, port, outcome);
            return Describe(outcome, clean, host, port);
        }

        /// <summary>Settings page "Check connection": sends Log4OM an Alive message.</summary>
        public async Task<Result> CheckAsync(string? host, int port, CancellationToken ct = default)
        {
            var h = Log4omRemoteControl.CleanHost(host);
            var p = Log4omRemoteControl.ClampPort(port);
            var outcome = await _client.AliveAsync(h, p, Log4omClient.DefaultWait, ct);
            _logger.LogInformation("[Log4OM] Alive to {Host}:{Port}: {Outcome}", h, p, outcome);
            return outcome switch
            {
                Log4omOutcome.Done => new Result(true, $"Log4OM answered on {h}:{p}."),
                // Log4OM sends its answers to its output port, and only when "Enable data
                // output through UDP" is ticked, so silence is normal. On this PC a closed
                // port is refused straight away (NotListening), so silence means something
                // has the port open, most likely Log4OM.
                Log4omOutcome.NoAnswer => new Result(true, $"Something is listening on {h}:{p}, most likely Log4OM, but it didn't answer. That's normal: click a spot and look at Log4OM's callsign box."),
                Log4omOutcome.NotListening => new Result(false, $"Nothing is listening on {h}:{p}. Is Log4OM running, with Enable remote control ticked on that port (Connections, Remote Control tab)?"),
                _ => new Result(false, $"Couldn't reach {h}:{p}. Check the address.")
            };
        }

        internal static Result Describe(Log4omOutcome outcome, string call, string host, int port) => outcome switch
        {
            Log4omOutcome.Done => new Result(true, $"Sent {call} to Log4OM"),
            // Log4OM may still have taken it: say so, but not as a failure.
            Log4omOutcome.NoAnswer => new Result(true, $"Sent {call} to Log4OM (no answer)"),
            Log4omOutcome.NotListening => new Result(false, $"Log4OM isn't listening on {host}:{port}"),
            _ => new Result(false, $"Couldn't reach Log4OM at {host}:{port}")
        };
    }
}
