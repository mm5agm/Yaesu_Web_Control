// Spur positions as physical frequencies at the SDR input (the FT-991A IF OUT is inverted).
// The spur lines themselves come from the JSON profiles (SpurProfile.cs).

using RadioWebControl.Core.Services.Spectrum;

namespace Yaesu_Web_Control.Services.Sdr
{
    public static class SpurModel
    {
        public readonly record struct RfLine(long Hz, SpurKind Kind);

        public static IEnumerable<SpurLine> ToBaseband(IEnumerable<RfLine> lines, double tuneHz) =>
            lines.Select(l => new SpurLine(l.Hz - tuneHz, l.Kind));
    }
}
