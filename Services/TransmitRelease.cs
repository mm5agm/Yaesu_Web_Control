namespace Yaesu_Web_Control.Services
{
    /// <summary>
    /// Transmit off for a program that has gone, or held transmit too long.
    /// Nobody may be at the radio to see it still transmitting, so one TX0; that
    /// got lost isn't good enough: it is sent again until the radio says it is
    /// receiving. It never keys the radio, and stands aside as soon as anything
    /// else keys it.
    /// </summary>
    internal static class TransmitRelease
    {
        public const int RetryMs = 500;
        /// <summary>Tries without an answer that says transmit or receive, then give up (about 10 s).</summary>
        public const int MaxUnanswered = 20;

        /// <param name="send">Sends TX0;.</param>
        /// <param name="read">Asks the radio (TX;): "TX0", "TX1", "TX2" or null.</param>
        /// <param name="keyedAgain">True once something has keyed the radio since the release began.</param>
        /// <param name="tx2IsOperator">
        /// TX2 means the radio's own PTT, not CAT, so there is nothing of ours
        /// left to release. The five-byte radios answer TX2 for any transmission.
        /// </param>
        /// <returns>True when the radio confirmed it.</returns>
        public static async Task<bool> UntilReceivingAsync(Func<Task> send, Func<Task<string?>> read, Func<bool> keyedAgain,
            bool tx2IsOperator, string who, ILogger logger, CancellationToken stopping, int retryMs = RetryMs)
        {
            int unanswered = 0;
            for (int attempt = 1; ; attempt++)
            {
                string? answer = null;
                try
                {
                    await send();
                    answer = await read();
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Transmit off for {Who}: try {Attempt} failed", who, attempt);
                }

                if (answer?.StartsWith("TX0") == true || (tx2IsOperator && answer?.StartsWith("TX2") == true))
                {
                    logger.LogInformation("Transmit off for {Who}: the radio confirms it ({Attempts} tries)", who, attempt);
                    return true;
                }

                if (answer?.StartsWith("TX1") == true)
                {
                    unanswered = 0;
                    if (attempt % 20 == 2)
                        logger.LogError("Transmit off for {Who}: the radio still says it is transmitting after {Attempts} tries. Trying again.", who, attempt);
                }
                else if (++unanswered >= MaxUnanswered)
                {
                    // With no link there is nothing more to do here: TX0; is
                    // also the first thing sent when the radio reconnects.
                    logger.LogError("Transmit off for {Who}: sent {Attempts} times, but the radio hasn't confirmed it. Check the radio.", who, attempt);
                    return false;
                }

                try { await Task.Delay(retryMs, stopping); }
                catch (OperationCanceledException) { return false; } // closing down sends its own TX0;

                if (keyedAgain())
                {
                    logger.LogInformation("Transmit off for {Who}: something else has keyed the radio since, so not sent again", who);
                    return false;
                }
            }
        }
    }
}
