using Yaesu_Web_Control.Models;

namespace Yaesu_Web_Control.Services
{
    /// <summary>
    /// Where a band key tunes to. Leaving a band with a band key keeps its
    /// frequency in the band's <see cref="BandProfile"/>; coming back goes
    /// there instead of the band's fixed starting frequency (Felix DF3FX,
    /// Discussion #379). Pressing the key of the band you're on stays put.
    /// </summary>
    public static class BandMemory
    {
        /// <summary>
        /// The frequency to keep for <paramref name="band"/>: the one the VFO
        /// is on, if it is in that band, otherwise the one already kept.
        /// </summary>
        public static long FrequencyToKeep(string band, long currentHz, BandProfile? kept, Func<long, string> bandOf) =>
            currentHz > 0 && SameBand(bandOf(currentHz), band) ? currentHz : kept?.FrequencyHz ?? 0;

        /// <summary>
        /// The frequency to tune to for <paramref name="band"/>: the kept one,
        /// or <paramref name="startHz"/> when there is none or it is no longer
        /// in the band (another IARU region or another radio since).
        /// </summary>
        public static long FrequencyFor(string band, long startHz, BandProfile? kept, Func<long, string> bandOf) =>
            kept is { FrequencyHz: > 0 } && SameBand(bandOf(kept.FrequencyHz), band) ? kept.FrequencyHz : startHz;

        private static bool SameBand(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
