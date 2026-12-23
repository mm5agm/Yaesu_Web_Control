namespace Yaesu_Web_Control.Services
{
    /// <summary>
    /// After CAT set commands have gone out without waiting for answers, read
    /// back what they may have changed so every page shows it: power, both
    /// frequencies, and each receiver's mode, width and shift. A set command
    /// has no answer, and the FTdx101 doesn't report a change made over CAT
    /// (Bruce VK2RT, #250). Used by the RTTY setup and the CAT buttons.
    /// </summary>
    public static class CatReadBack
    {
        public static async Task ReadAsync(ICatClient cat, RadioStateService state, ILogger logger,
                                           string clientId, CancellationToken ct)
        {
            var receivers = state.IsSingleReceiver ? new[] { "A" } : new[] { "A", "B" };
            var reads = new List<string> { "PC;", "FA;", "FB;" };
            foreach (var r in receivers)
            {
                string p1 = RadioCapabilities.VfoP1(state.IsSingleReceiver, r);
                reads.AddRange([$"MD{RadioCapabilities.ModeP1(r)};", $"SH{p1};", $"IS{p1};"]);
            }
            foreach (var q in reads)
            {
                try { await cat.SendCommandAndDispatchAsync(q, clientId, ct); }
                catch (Exception ex) { logger.LogDebug(ex, "{Client}: reading {Command} back failed", clientId, q); }
            }
        }
    }
}
