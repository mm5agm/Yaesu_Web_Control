namespace Yaesu_Web_Control.Services
{
    /// <summary>
    /// How each radio lays out a memory channel in MR (read), MW (write) and
    /// MT (tag), from the CAT manuals in docs/manuals. Pure, so it is
    /// unit-tested without a radio.
    ///
    /// The layout is the same on every radio: channel (3), frequency, then
    /// clarifier direction and offset (5), RX clar, TX clar, mode, and the
    /// tone/shift fields. What differs:
    ///  - The FTDX5000, FTDX3000 and FTDX1200 give the frequency in 8 digits,
    ///    the rest in 9. YWC read 9 everywhere until 2026-12-21, so on those
    ///    three every channel parsed as empty and Import found nothing.
    ///  - The FTDX5000, FTDX3000 and FTDX1200 have no MT (no tags).
    ///  - MW's fixed P7 is "00" on the FT-991A and "0" on the others.
    ///  - The FT-817/857/897/847 have no memory commands at all.
    /// </summary>
    public static class MemoryCatFormat
    {
        public sealed record MemoryChannel(
            long FrequencyHz, int ClarifierOffsetHz, bool RxClarOn, bool TxClarOn, char ModeCode);

        private static bool EightDigit(string? radioModel) =>
            radioModel is "FTDX5000MP" or "FTDX5000D" or "FTDX3000" or "FTDX1200";

        public static int FrequencyDigits(string? radioModel) => EightDigit(radioModel) ? 8 : 9;

        /// <summary>The radio has MT, so channels have tags.</summary>
        public static bool HasTags(string? radioModel) =>
            !EightDigit(radioModel) && !HasNoMemoryCommands(radioModel);

        /// <summary>The FT-817/857/897/847 cannot read or write memories over CAT.</summary>
        public static bool HasNoMemoryCommands(string? radioModel) =>
            radioModel is "FT-817" or "FT-818" or "FT-857" or "FT-897" or "FT-847"
            || (radioModel != null && RadioCapabilities.UsesFiveByteCat(radioModel));

        /// <summary>
        /// The channel in an MR reply, or null for an empty channel ("?;",
        /// no reply, a short reply, or frequency 0).
        /// </summary>
        public static MemoryChannel? ParseMr(string? reply, string? radioModel)
        {
            int d = FrequencyDigits(radioModel);
            if (string.IsNullOrWhiteSpace(reply) || !reply.StartsWith("MR") || reply.Length < 13 + d)
                return null;
            if (!long.TryParse(reply.Substring(5, d), out long hz) || hz == 0)
                return null;
            int at = 5 + d;                                   // clarifier direction
            int clar = int.TryParse(reply.Substring(at + 1, 4), out int abs)
                ? (reply[at] == '-' ? -abs : abs) : 0;
            return new MemoryChannel(hz, clar, reply[at + 5] == '1', reply[at + 6] == '1',
                char.ToUpperInvariant(reply[at + 7]));
        }

        /// <summary>Channel, frequency, clarifier and mode: the start MW and MT share.</summary>
        public static string Head(string catChannel, long frequencyHz, int clarifierOffsetHz,
            bool rxClarOn, bool txClarOn, char modeCode, string? radioModel)
        {
            string dir = clarifierOffsetHz >= 0 ? "+" : "-";
            string off = Math.Abs(clarifierOffsetHz).ToString("D4");
            string freq = frequencyHz.ToString("D" + FrequencyDigits(radioModel));
            return $"{catChannel}{freq}{dir}{off}{(rxClarOn ? 1 : 0)}{(txClarOn ? 1 : 0)}{modeCode}";
        }

        /// <summary>MW's tail after the mode: P7, CTCSS off, tone 00, simplex.</summary>
        public static string MwTail(string? radioModel) => radioModel == "FT-991A" ? "000000" : "00000";
    }
}
