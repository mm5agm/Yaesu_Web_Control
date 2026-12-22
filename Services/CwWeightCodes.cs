namespace Yaesu_Web_Control.Services;

/// <summary>
/// Where each model keeps CW WEIGHT, the keyer's dot:dash ratio. Every
/// model here takes it as two digits, 25-45 for 1:2.5 to 1:4.5, and 30 is
/// the textbook 1:3. Yaesu-specific, so this stays out of core/.
///
/// CW Send needs it because a heavier weight makes each piece key for
/// longer than the textbook says, and the next piece is timed from that:
/// on an FTDX3000 at 3.5 the pieces ran into each other (YWC D#686,
/// 2026-12-21).
///
/// Addresses from each model's CAT manual menu table (docs/manuals):
/// FTdx101MP/D 020205 (CW SETTING / KEYER / 05), FTdx10 and FT-710 020203,
/// FTX-1 020203, FT-991A 014, FTDX3000 022, FTDX1200 023, FTDX5000 065.
/// None of these has been read on a radio yet.
/// </summary>
public static class CwWeightCodes
{
    public const int Min = 25;
    public const int Max = 45;
    public const int Textbook = 30;

    /// <summary>The EX address (the text after "EX") of CW WEIGHT, or null where YWC has none.</summary>
    public static string? ExAddress(string? radioModel) => radioModel switch
    {
        "FTdx101MP" or "FTdx101D"   => "020205",
        "FTdx10" or "FT-710"        => "020203",
        "FTX-1"                     => "020203",
        "FT-991A"                   => "014",
        "FTDX3000"                  => "022",
        "FTDX1200"                  => "023",
        "FTDX5000MP" or "FTDX5000D" => "065",
        _ => null,
    };

    public static bool Supported(string? radioModel) => ExAddress(radioModel) != null;

    /// <summary>The set command, the weight clamped to what the radio holds.</summary>
    public static string? SetCommand(string? radioModel, int tenths) =>
        ExAddress(radioModel) is string addr ? $"EX{addr}{Math.Clamp(tenths, Min, Max):D2};" : null;

    /// <summary>
    /// The weight in tenths from this model's EX answer ("EX02020535;" is
    /// 3.5), or null when the message is not CW WEIGHT or is out of range.
    /// </summary>
    public static int? Parse(string? radioModel, string? message)
    {
        if (ExAddress(radioModel) is not string addr || string.IsNullOrEmpty(message)) return null;
        var body = message.Trim().TrimEnd(';');
        if (!body.StartsWith("EX" + addr, StringComparison.Ordinal)) return null;
        return ParseValue(body.Substring(2 + addr.Length));
    }

    /// <summary>The weight in tenths from the value part of the answer alone.</summary>
    public static int? ParseValue(string? value) =>
        value is { Length: 2 } && int.TryParse(value, out var v) && v >= Min && v <= Max ? v : null;
}
