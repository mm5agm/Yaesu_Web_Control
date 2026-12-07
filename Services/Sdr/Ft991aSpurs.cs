// FT-991A spurs, as physical frequencies at the SDR input.

using RadioWebControl.Core.Services.Spectrum;

namespace Yaesu_Web_Control.Services.Sdr
{
    public static class Ft991aSpurs
    {
        /// <summary>FM 2nd LO. Its VCO and buffers stay powered in every mode.</summary>
        public const long Ft991aSecondLoHz = 69_000_000;

        /// <summary>
        /// First LO = VFO + <see cref="YaesuIfOutOffset.DialIfHz"/> (IF = LO - RF). The Settings IF OUT offsets
        /// only correct the display, so they are not applied. Only modes whose leakage was measured.
        /// </summary>
        public static IEnumerable<SpurModel.RfLine> Lines(long vfoHz, string? mode, int ifShiftHz,
            int rttyShiftHz, int dataOffsetHz,
            bool dataOffsetKnown = true, bool rttyShiftKnown = true)
        {
            yield return new SpurModel.RfLine(Ft991aSecondLoHz, SpurKind.Tone);

            string m = (mode ?? "").ToUpperInvariant();
            bool measured = m is "USB" or "LSB" or "DATA-U" or "DATA-L" or "CW-U" or "CW-L"
                or "RTTY-L" or "RTTY-U" or "AM" or "FM" or "C4FM";
            if (!measured || vfoHz <= 0) yield break;

            // Do not suppress a guessed 1st LO frequency when a mode-dependent
            // menu offset has not yet been read from the radio.
            if (m is "DATA-U" or "DATA-L" && !dataOffsetKnown) yield break;
            if (m is "RTTY-L" or "RTTY-U" && !rttyShiftKnown) yield break;

            // IF width and CW pitch do not move the FT-991A's IF OUT.
            long dialIf = YaesuIfOutOffset.DialIfHz("FT-991A", "A", m, null, ifShiftHz, 0,
                rttyShiftHz: rttyShiftHz, dataOffsetHz: dataOffsetHz)!.Value;
            yield return new SpurModel.RfLine(vfoHz + dialIf, SpurKind.Tone);
        }
    }
}
