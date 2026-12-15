// SDRplay receiver limits (API specification v3.15) and the investigation override of the receiver settings.

using System.Globalization;

namespace Yaesu_Web_Control.Services.Sdr;

/// <summary>
/// Replaces the span's receiver settings, for investigation: either <see cref="IfMode"/> ("lif" or
/// "zif"), or all of ADC rate, IF, filter and decimation. Held in memory only.
/// </summary>
public sealed record SdrTuneOverride(string? IfMode, double FsHz = 0, int IfKHz = 0, int BwKHz = 0, int Decimation = 0)
{
    private static readonly int[] Filters     = [200, 300, 600, 1536, 5000, 6000, 7000, 8000];
    private static readonly int[] Decimations = [1, 2, 4, 8, 16, 32];

    /// <summary>Why this cannot be run, or null.</summary>
    public string? Error()
    {
        if (IfMode is not null)
            return IfMode is not ("lif" or "zif") ? "ifMode must be 'lif' or 'zif'."
                 : FsHz != 0 || IfKHz != 0 || BwKHz != 0 || Decimation != 0 ? "Give either ifMode, or fsHz, ifKHz, bwKHz and decimation."
                 : null;
        if (FsHz is < 2_000_000 or > 10_660_000 || double.IsNaN(FsHz)) return "fsHz must be 2000000 to 10660000.";
        if (!Filters.Contains(BwKHz))        return "bwKHz must be one of " + string.Join(", ", Filters) + ".";
        if (!Decimations.Contains(Decimation)) return "decimation must be one of " + string.Join(", ", Decimations) + ".";
        // Only the low-IF settings whose output rate has been measured.
        bool lif450  = IfKHz == 450  && FsHz == 2_000_000 && BwKHz is 200 or 300 or 600;
        bool lif2048 = IfKHz == 2048 && FsHz == 8_000_000 && BwKHz == 5000;
        return IfKHz == 0 || lif450 || lif2048 ? null
            : "Unsupported low-IF setting: use IF 450 kHz at 2 MS/s with a 200, 300 or 600 kHz filter, " +
              "IF 2048 kHz at 8 MS/s with the 5000 kHz filter, or IF 0.";
    }

    public string ToArg() => IfMode ?? string.Create(CultureInfo.InvariantCulture, $"{FsHz},{IfKHz},{BwKHz},{Decimation}");

    public static SdrTuneOverride? Parse(string? arg)
    {
        if (string.IsNullOrEmpty(arg)) return null;
        var p = arg.Split(',');
        SdrTuneOverride o;
        if (p.Length == 4)
        {
            var inv = CultureInfo.InvariantCulture;
            if (!double.TryParse(p[0], NumberStyles.Float, inv, out var fs)
                || !int.TryParse(p[1], NumberStyles.Integer, inv, out var ifKHz)
                || !int.TryParse(p[2], NumberStyles.Integer, inv, out var bwKHz)
                || !int.TryParse(p[3], NumberStyles.Integer, inv, out var dec))
                throw new ArgumentException("tune must be fsHz,ifKHz,bwKHz,decimation or 'lif' / 'zif'.");
            o = new SdrTuneOverride(null, fs, ifKHz, bwKHz, dec);
        }
        else o = new SdrTuneOverride(arg);
        return o.Error() is { } e ? throw new ArgumentException(e) : o;
    }
}

public static class SdrplayLimits
{
    private const byte Rsp1 = 1, Rsp2 = 2, RspDuo = 3, Rsp1B = 6, Rsp1A = 255;

    /// <summary>Highest LNA state (API specification section 5), capped at the wire format's 9.</summary>
    public static int MaxLnaState(byte hwVer, double rfHz) => hwVer switch
    {
        Rsp1   => 3,
        Rsp2   => rfHz < 420e6 ? 8 : 5,
        Rsp1A or RspDuo => rfHz < 60e6 ? 6 : rfHz < 1000e6 ? 9 : 8,
        Rsp1B  => rfHz < 50e6 ? 6 : rfHz < 1000e6 ? 9 : 8,
        _      => 9,
    };

    /// <summary>The AGC set point: the API's -60 dBFS, which is out of range above 9.216 MS/s.</summary>
    public static int AgcSetPointDbfs(double fsHz) => fsHz > 9_216_000 ? -48 : -60;

    /// <summary>ADC resolution of an RSP1A or RSP1B at this rate (datasheet); null for other models.</summary>
    public static int? AdcBits(byte hwVer, double fsHz) =>
        hwVer is not (Rsp1A or Rsp1B) ? null
        : fsHz <= 6_048_000 ? 14 : fsHz <= 8_064_000 ? 12 : fsHz <= 9_216_000 ? 10 : 8;
}
