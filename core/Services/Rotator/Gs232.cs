using System.Globalization;
using System.Text.RegularExpressions;

namespace RadioWebControl.Core.Services.Rotator;

/// <summary>
/// The Yaesu GS-232 rotator protocol, as text: what to send and how to read
/// the answer. GS-232A and GS-232B (and the many boxes that copy them, such
/// as the ERC and PSTRotator's emulation) share these commands. Each command
/// ends with a carriage return.
///
///   C      read the heading. GS-232A answers "+0123", GS-232B "AZ=123".
///   Mxxx   turn to a heading, three digits (000-450 on a 450 degree rotator).
///   S      stop everything.
///
/// Only these three are used: nothing here moves the rotator except a Turn
/// the operator asked for.
/// </summary>
public static partial class Gs232
{
    public const string Query = "C\r";
    public const string Stop = "S\r";

    /// <summary>"M123\r" for a heading, wrapped into 0-359.</summary>
    public static string Turn(int bearing) =>
        "M" + Normalise(bearing).ToString("000", CultureInfo.InvariantCulture) + "\r";

    /// <summary>A bearing wrapped into 0-359 (-10 is 350, 370 is 10).</summary>
    public static int Normalise(int bearing) => ((bearing % 360) + 360) % 360;

    /// <summary>
    /// Reads the heading from a reply line: "AZ=123", "AZ=123  EL=045",
    /// "+0123", "+0123+0045". On a 450 degree rotator the reply can be over
    /// 359 (the overlap); it is given as the compass heading it points at.
    /// </summary>
    public static bool TryParseHeading(string? line, out int heading)
    {
        heading = 0;
        if (string.IsNullOrWhiteSpace(line)) return false;
        var m = HeadingRegex().Match(line);
        if (!m.Success) return false;
        if (!int.TryParse(m.Groups["az"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var az)) return false;
        if (az > 450) return false;
        heading = az % 360;
        return true;
    }

    [GeneratedRegex(@"(?:AZ\s*=\s*|^\s*\+)(?<az>\d{1,4})", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HeadingRegex();
}
