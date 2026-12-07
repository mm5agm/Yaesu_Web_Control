// Spur positions as physical frequencies at the SDR input (the FT-991A IF OUT is inverted).
// Measured on an RSP1B (direct 50-ohm termination and FT-991A 69.450 MHz PAT-70M tap); nothing is extrapolated.

using RadioWebControl.Core.Services.Spectrum;

namespace Yaesu_Web_Control.Services.Sdr
{
    public static class SpurModel
    {
        public readonly record struct RfLine(long Hz, SpurKind Kind);

        // ── RSP1B ────────────────────────────────────────────────────────────

        /// <summary>The RSP1B's third harmonic of its 24 MHz clock.</summary>
        public const long Rsp1bClockHarmonicHz = 72_000_000;

        // Sample rates at which the 72 MHz clock harmonic and its IQ image were measured.
        private static readonly double[] Rsp1bLineRates = { 10_000_000, 8_000_000, 6_000_000, 2_000_000, 1_000_000 };

        // 8 f_c - 464 MHz: measured only at 1 and 2 Msps with f_c 66.24-66.36 MHz.
        private static readonly double[] Rsp1bMixRates = { 2_000_000, 1_000_000 };
        private const double Rsp1bMixTuneMinHz = 66_240_000;
        private const double Rsp1bMixTuneMaxHz = 66_360_000;

        // Low-IF tuning-dependent lines verified in both RSP1B direct 50-ohm termination and
        // FT-991A 50-ohm termination around the 69.450 MHz IF (69.35-69.55 MHz).
        // Absent in zero-IF (ifKHz == 0), including at the same 8 MHz hardware sample rate.
        private const double Rsp1bLifTuneMinHz = 68_500_000;
        private const double Rsp1bLifTuneMaxHz = 70_500_000;

        /// <summary>RSP1B spurs; <paramref name="tuneHz"/> includes the trim, <paramref name="ifKHz"/> is the active IF (0 = ZIF, 450/2048 = LIF).</summary>
        public static IEnumerable<RfLine> Rsp1b(double tuneHz, double sampleRateHz, int ifKHz = 0)
        {
            if (Array.IndexOf(Rsp1bLineRates, sampleRateHz) >= 0)
            {
                yield return new RfLine(Rsp1bClockHarmonicHz, SpurKind.Tone);

                // I/Q image: level and phase vary over time, so replace bins with neighbouring floor texture.
                yield return new RfLine((long)Math.Round(2 * tuneHz - Rsp1bClockHarmonicHz), SpurKind.Replace);
            }

            if (Array.IndexOf(Rsp1bMixRates, sampleRateHz) >= 0
                && tuneHz >= Rsp1bMixTuneMinHz && tuneHz <= Rsp1bMixTuneMaxHz)
            {
                yield return new RfLine((long)Math.Round(8 * tuneHz - 464_000_000), SpurKind.Tone);
            }

            if (tuneHz >= Rsp1bLifTuneMinHz && tuneHz <= Rsp1bLifTuneMaxHz)
            {
                if (ifKHz == 2048)
                {
                    // 1 MHz / 2 MHz LIF (fs = 8 MHz, IF = 2048 kHz):
                    // 4 f_c - 208 MHz (+45..+48 dB; 69.800 MHz at f_c = 69.450 MHz)
                    // 3 f_c - 138 MHz (+15..+18 dB; 70.350 MHz at f_c = 69.450 MHz)
                    yield return new RfLine((long)Math.Round(4 * tuneHz - 208_000_000), SpurKind.Tone);
                    yield return new RfLine((long)Math.Round(3 * tuneHz - 138_000_000), SpurKind.Tone);
                }
                else if (ifKHz == 450)
                {
                    // 500 kHz LIF (fs = 2 MHz, IF = 450 kHz):
                    // 4 f_c - 208.2 MHz (+20 dB; 69.600 MHz at f_c = 69.450 MHz)
                    yield return new RfLine((long)Math.Round(4 * tuneHz - 208_200_000), SpurKind.Tone);
                }
            }
        }

        public static IEnumerable<SpurLine> ToBaseband(IEnumerable<RfLine> lines, double tuneHz) =>
            lines.Select(l => new SpurLine(l.Hz - tuneHz, l.Kind));
    }
}
