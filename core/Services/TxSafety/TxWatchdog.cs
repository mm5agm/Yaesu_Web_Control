using System;

namespace RadioWebControl.Core.Services.TxSafety
{
    /// <summary>Who keyed the radio through the app itself.</summary>
    public enum TxKeySource
    {
        /// <summary>A web page's TX button or TX key. The page sends a keep-alive while it holds TX.</summary>
        WebPage,
        /// <summary>A voice command. No keep-alive; only the long-stop limit and the browsers-gone rule apply.</summary>
        Voice,
    }

    /// <summary>Why the watchdog turned transmit off.</summary>
    public enum TxWatchdogTrip
    {
        None,
        /// <summary>The page that keyed stopped sending keep-alives (closed, crashed, network lost).</summary>
        NoKeepAlive,
        /// <summary>Keyed for longer than <see cref="TxWatchdog.MaxKeyDown"/>.</summary>
        TooLong,
        /// <summary>The last browser connection to the app closed while keyed.</summary>
        LastBrowserClosed,
    }

    /// <summary>
    /// Review 2026-12-10 item 1: transmit keyed from a web page must not stay
    /// on when the page goes away. Pure and clock-free (callers pass the time)
    /// so it can be tested without waiting; the app runs <see cref="Check"/>
    /// about twice a second and sends its own "transmit off" on a trip.
    ///
    /// Only TX the app keyed for a page or a voice command arms it. WSJT-X,
    /// loggers and N1MM key through rigctld or their own ports, which already
    /// unkey when their connection drops, so they never arm it.
    ///
    /// Thread-safe: requests, the hub and the timer call it from different threads.
    /// </summary>
    public sealed class TxWatchdog
    {
        /// <summary>A page sends a keep-alive every 2 s; four missed in a row trips.</summary>
        public static readonly TimeSpan KeepAliveTimeout = TimeSpan.FromSeconds(8);

        /// <summary>Long-stop: no keyed-from-a-page transmission lasts longer than this.</summary>
        public static readonly TimeSpan MaxKeyDown = TimeSpan.FromMinutes(10);

        /// <summary>
        /// The radio says receive for this long while armed: someone unkeyed it
        /// another way (front panel, another program), so stand down rather than
        /// send a late "transmit off" that could cut a transmission WSJT-X started.
        /// </summary>
        public static readonly TimeSpan ReceiveGrace = TimeSpan.FromSeconds(5);

        private readonly object _lock = new();
        private bool _armed;
        private TxKeySource _source;
        private DateTimeOffset _keyedAt;
        private DateTimeOffset _lastKeepAlive;
        private DateTimeOffset? _receiveSince;
        private int _browsers;
        private bool _browsersGone;

        public bool Armed { get { lock (_lock) return _armed; } }

        /// <summary>The app just keyed the radio for a page or a voice command.</summary>
        public void Keyed(TxKeySource source, DateTimeOffset now)
        {
            lock (_lock)
            {
                if (!_armed || source == TxKeySource.WebPage) _source = source;
                if (!_armed) _keyedAt = now;
                _armed = true;
                _lastKeepAlive = now;
                _receiveSince = null;
                _browsersGone = false;
            }
        }

        /// <summary>The app unkeyed the radio (page, voice or the watchdog itself).</summary>
        public void Unkeyed()
        {
            lock (_lock) Disarm();
        }

        /// <summary>A page that holds TX says it's still there. Returns whether TX is still held.</summary>
        public bool KeepAlive(DateTimeOffset now)
        {
            lock (_lock)
            {
                if (_armed) _lastKeepAlive = now;
                return _armed;
            }
        }

        public void BrowserConnected()
        {
            lock (_lock)
            {
                _browsers++;
                _browsersGone = false;
            }
        }

        public void BrowserDisconnected()
        {
            lock (_lock)
            {
                if (_browsers > 0) _browsers--;
                if (_browsers == 0 && _armed) _browsersGone = true;
            }
        }

        /// <summary>
        /// Run on a timer. <paramref name="radioTransmitting"/> is the app's
        /// latest reading of the radio's TX state. On a trip the watchdog
        /// disarms; the caller sends "transmit off".
        /// </summary>
        public TxWatchdogTrip Check(DateTimeOffset now, bool radioTransmitting)
        {
            lock (_lock)
            {
                if (!_armed) return TxWatchdogTrip.None;

                if (_browsersGone) return Trip(TxWatchdogTrip.LastBrowserClosed);
                if (now - _keyedAt >= MaxKeyDown) return Trip(TxWatchdogTrip.TooLong);
                if (_source == TxKeySource.WebPage && now - _lastKeepAlive >= KeepAliveTimeout)
                    return Trip(TxWatchdogTrip.NoKeepAlive);

                if (radioTransmitting)
                {
                    _receiveSince = null;
                }
                else
                {
                    _receiveSince ??= now;
                    if (now - _receiveSince.Value >= ReceiveGrace) Disarm();
                }
                return TxWatchdogTrip.None;
            }
        }

        private TxWatchdogTrip Trip(TxWatchdogTrip why)
        {
            Disarm();
            return why;
        }

        private void Disarm()
        {
            _armed = false;
            _receiveSince = null;
            _browsersGone = false;
        }

        /// <summary>One plain line for the log and the page.</summary>
        public static string Describe(TxWatchdogTrip trip) => trip switch
        {
            TxWatchdogTrip.NoKeepAlive => "Transmit turned off: the page that keyed it stopped answering for 8 seconds.",
            TxWatchdogTrip.TooLong => "Transmit turned off: it had been on for 10 minutes.",
            TxWatchdogTrip.LastBrowserClosed => "Transmit turned off: the last browser page closed.",
            _ => "",
        };
    }
}
