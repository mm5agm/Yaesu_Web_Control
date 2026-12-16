namespace Yaesu_Web_Control.Services
{
    /// <summary>
    /// The choices the setup wizard offers, the same as the Settings page's
    /// Radio Model, Baud Rate and Band Plan boxes. Also what
    /// SetupWizardController checks a request against, so the wizard can only
    /// ever save a value Settings could.
    /// </summary>
    public static class SetupWizardOptions
    {
        public sealed record Option(string Value, string Label, string? Note = null);

        public static readonly IReadOnlyList<Option> Models =
        [
            new("FTdx101MP", "FTdx101MP", "200 W, two receivers"),
            new("FTdx101D", "FTdx101D", "100 W, two receivers"),
            new("FTdx10", "FTdx10", "100 W, one receiver"),
            new("FT-710", "FT-710", "100 W, one receiver"),
            new("FTDX3000", "FTDX3000", "100 W, one receiver"),
            new("FTDX1200", "FTDX1200", "100 W, one receiver; under test"),
            new("FTDX5000MP", "FTDX5000MP", "200 W, two receivers; under test"),
            new("FTDX5000D", "FTDX5000D", "200 W, two receivers; under test"),
            new("FT-991A", "FT-991A", "HF to 70 cm; under test"),
            new("FTX-1", "FTX-1", "HF to 70 cm, two receivers; under test"),
            new("FT-847", "FT-847", "Older CAT: frequency, mode and meters only; under test"),
            new("FT-817", "FT-817 / FT-817ND", "Older CAT: frequency, mode and meters only; under test"),
            new("FT-818", "FT-818ND", "Older CAT: frequency, mode and meters only; under test"),
            new("FT-857", "FT-857 / FT-857D", "Older CAT: frequency, mode and meters only; under test"),
            new("FT-897", "FT-897 / FT-897D", "Older CAT: frequency, mode and meters only; under test"),
        ];

        public static readonly IReadOnlyList<int> Bauds = [4800, 9600, 19200, 38400, 57600, 115200];

        public static readonly IReadOnlyList<Option> BandPlans =
        [
            new("Region1", "IARU Region 1: Europe, Africa, Middle East"),
            new("Region2", "IARU Region 2: the Americas"),
            new("Region3", "IARU Region 3: Asia-Pacific"),
            new("Japan", "Japan (JARL)"),
        ];

        /// <summary>The rate the wizard pre-selects: 4800 (the CAT RATE default) on the five-byte radios, else YWC's default 38400.</summary>
        public static int SuggestedBaud(string model) =>
            RadioCapabilities.UsesFiveByteCat(model) ? 4800 : 38400;

        public static bool IsModel(string? v) => Models.Any(m => m.Value == v);
        public static bool IsBaud(int v) => Bauds.Contains(v);
        public static bool IsBandPlan(string? v) => BandPlans.Any(b => b.Value == v);

        /// <summary>
        /// Looks like a callsign: letters, digits and '/', 3 to 15 long, with a
        /// digit and a letter (the wizard's cleanCallsign, core/js/setup).
        /// </summary>
        public static bool IsCallsign(string? v) =>
            v != null && System.Text.RegularExpressions.Regex.IsMatch(v, "^[A-Z0-9/]{3,15}$")
            && v.Any(char.IsDigit) && v.Any(char.IsLetter);
    }

    /// <summary>
    /// The roofing filters a radio has: the standard ones, plus whichever of
    /// its optional ones were ticked. Keyed on the RF read codes. Used by the
    /// Settings save and the setup wizard.
    /// </summary>
    public static class RoofingFilters
    {
        /// <summary>Null for a model this doesn't cover (the list is then left alone).</summary>
        public static List<string>? For(string? model, IEnumerable<string>? optionalSelected)
        {
            var optional = optionalSelected ?? Array.Empty<string>();
            if (model == "FTdx101MP")
                return new List<string> { "6", "7", "8", "9", "A" };
            if (model == "FTdx101D")
                // 600 Hz standard; 1.2 kHz and 300 Hz optional.
                return new List<string> { "6", "7", "9" }.Concat(optional.Where(f => f is "8" or "A")).Distinct().ToList();
            if (model == "FTdx10")
                // 6=12 kHz, 7=3 kHz, 9=500 Hz standard; A=300 Hz (YF-130CW) optional.
                return new List<string> { "6", "7", "9" }.Concat(optional.Where(f => f is "A")).Distinct().ToList();
            if (model is "FT-710" or "FT-991A" or "FTX-1" || RadioCapabilities.UsesFiveByteCat(model ?? ""))
                return new List<string>();
            if (model == "FTDX1200")
                // 0=Auto, 1=15 kHz, 2=6 kHz, 3=3 kHz; no optional filters.
                return new List<string> { "0", "1", "2", "3" };
            if (RadioCapabilities.IsFtdx3000Family(model))
                // 0=Auto, 1=15 kHz, 2=6 kHz, 3=3 kHz always; 4=600 Hz, 5=300 Hz (YH-77SDE) optional.
                return new List<string> { "0", "1", "2", "3" }.Concat(optional.Where(f => f is "4" or "5")).Distinct().ToList();
            return null;
        }
    }
}
