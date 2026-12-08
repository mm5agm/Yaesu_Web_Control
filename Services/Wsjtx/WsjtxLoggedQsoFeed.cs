namespace Yaesu_Web_Control.Services.Wsjtx
{
    /// <summary>
    /// Passes on each QSO WSJT-X logs, as its ADIF text. WsjtxUdpService holds
    /// WSJT-X's UDP port, so a logger that would listen to WSJT-X itself
    /// can't; this lets YWC hand the QSO on instead (the N3FJP link, Rick
    /// W2JAZ, 2026-12-08). Handlers run on the UDP receive thread and must
    /// return quickly.
    /// </summary>
    public sealed class WsjtxLoggedQsoFeed
    {
        public event Action<string>? Logged;

        public void Publish(string adif)
        {
            var handlers = Logged;
            if (handlers is null) return;
            foreach (Action<string> h in handlers.GetInvocationList())
            {
                try { h(adif); } catch { /* one listener must not stop another */ }
            }
        }
    }
}
