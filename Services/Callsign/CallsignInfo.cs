using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace RadioWebControl.Core.Services.Callsign;

/// <summary>
/// What an online callbook says about a station. Only what an operator wants
/// at the radio: no street address, e-mail or photo. Fields the callbook
/// leaves out are empty or null.
/// </summary>
public sealed record CallsignInfo(
    string Call,
    string Name,
    string Qth,
    string State,
    string County,
    string Country,
    string Grid,
    double? Lat,
    double? Lon,
    int? CqZone,
    int? ItuZone,
    string QslVia,
    bool? Lotw,
    bool? Eqsl,
    string Source);

/// <summary>The answer to a callbook query: a session key, a station, or an error.</summary>
public sealed record CallbookReply(string? SessionKey, CallsignInfo? Info, string Error, string Message);

public static partial class CallsignText
{
    [GeneratedRegex("^(?=.*[0-9])(?=.*[A-Z])[A-Z0-9/]{3,15}$")]
    private static partial Regex CallRx();

    /// <summary>Upper case, trimmed, or null if it can't be a callsign.</summary>
    public static string? Normalise(string? call)
    {
        var c = (call ?? "").Trim().ToUpperInvariant();
        return CallRx().IsMatch(c) && !c.StartsWith('/') && !c.EndsWith('/') ? c : null;
    }
}

/// <summary>Reads the XML of HamQTH (free) and QRZ.com (XML subscription).</summary>
public static class CallbookXml
{
    private static XElement? Load(string xml)
    {
        if (string.IsNullOrWhiteSpace(xml)) return null;
        try
        {
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            using var reader = XmlReader.Create(new StringReader(xml), settings);
            return XDocument.Load(reader).Root;
        }
        catch (XmlException)
        {
            return null;
        }
    }

    // Both feeds use a default namespace; match on local names so a version
    // bump in the namespace doesn't break anything.
    private static XElement? Child(XElement? e, string name) =>
        e?.Elements().FirstOrDefault(x => x.Name.LocalName.Equals(name, StringComparison.OrdinalIgnoreCase));

    private static string Text(XElement? e, string name) => (Child(e, name)?.Value ?? "").Trim();

    /// <summary>
    /// HamQTH: https://www.hamqth.com/developers.php. A login answers with
    /// session/session_id; a search with search/...; trouble with session/error.
    /// </summary>
    public static CallbookReply ParseHamQth(string xml)
    {
        var root = Load(xml);
        if (root is null || !root.Name.LocalName.Equals("HamQTH", StringComparison.OrdinalIgnoreCase))
            return new(null, null, "Not a HamQTH reply", "");
        var session = Child(root, "session");
        var error = Text(session, "error");
        if (error.Length > 0) return new(null, null, error, "");
        var key = Text(session, "session_id");
        var s = Child(root, "search");
        if (s is null) return new(key.Length > 0 ? key : null, null, key.Length > 0 ? "" : "Empty HamQTH reply", "");

        var qth = Text(s, "qth");
        if (qth.Length == 0) qth = Text(s, "adr_city");
        var name = Text(s, "adr_name");
        if (name.Length == 0) name = Text(s, "nick");
        var info = new CallsignInfo(
            Call: Text(s, "callsign").ToUpperInvariant(),
            Name: name,
            Qth: qth,
            State: Text(s, "us_state"),
            County: Text(s, "us_county"),
            Country: Text(s, "country"),
            Grid: FixGrid(Text(s, "grid")),
            Lat: Dbl(Text(s, "latitude")),
            Lon: Dbl(Text(s, "longitude")),
            CqZone: Int(Text(s, "cq")),
            ItuZone: Int(Text(s, "itu")),
            QslVia: Text(s, "qsl_via"),
            Lotw: YesNo(Text(s, "lotw")),
            Eqsl: YesNo(Text(s, "eqsl")),
            Source: "HamQTH");
        return new(key.Length > 0 ? key : null, info, "", "");
    }

    /// <summary>
    /// QRZ.com XML: https://www.qrz.com/XML/current_spec.html. A login answers
    /// with Session/Key; a search with Callsign/...; trouble with Session/Error.
    /// Without an XML subscription QRZ sends only the name and country, and says
    /// so in Session/Message.
    /// </summary>
    public static CallbookReply ParseQrz(string xml)
    {
        var root = Load(xml);
        if (root is null || !root.Name.LocalName.Equals("QRZDatabase", StringComparison.OrdinalIgnoreCase))
            return new(null, null, "Not a QRZ reply", "");
        var session = Child(root, "Session");
        var key = Text(session, "Key");
        var error = Text(session, "Error");
        var message = Text(session, "Message");
        var c = Child(root, "Callsign");
        if (c is null)
            return new(key.Length > 0 ? key : null, null, error.Length > 0 ? error : key.Length > 0 ? "" : "Empty QRZ reply", message);

        var first = Text(c, "fname");
        var last = Text(c, "name");
        var name = Title($"{first} {last}".Trim());
        var info = new CallsignInfo(
            Call: Text(c, "call").ToUpperInvariant(),
            Name: name,
            Qth: Text(c, "addr2"),
            State: Text(c, "state"),
            County: Text(c, "county"),
            Country: Text(c, "country"),
            Grid: FixGrid(Text(c, "grid")),
            Lat: Dbl(Text(c, "lat")),
            Lon: Dbl(Text(c, "lon")),
            CqZone: Int(Text(c, "cqzone")),
            ItuZone: Int(Text(c, "ituzone")),
            QslVia: Text(c, "qslmgr"),
            Lotw: YesNo(Text(c, "lotw")),
            Eqsl: YesNo(Text(c, "eqsl")),
            Source: "QRZ.com");
        return new(key.Length > 0 ? key : null, info, "", message);
    }

    // QRZ sends names in capitals ("FRED L LLOYD"); HamQTH as typed.
    private static string Title(string s) =>
        s.Length > 0 && s == s.ToUpperInvariant() ? CultureInfo.InvariantCulture.TextInfo.ToTitleCase(s.ToLowerInvariant()) : s;

    // "jo70gg" -> "JO70gg", the usual way of writing a locator.
    private static string FixGrid(string g) =>
        g.Length >= 4 ? g[..4].ToUpperInvariant() + g[4..].ToLowerInvariant() : g.ToUpperInvariant();

    private static int? Int(string s) =>
        int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) && v > 0 ? v : null;

    private static double? Dbl(string s) =>
        double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : null;

    private static bool? YesNo(string s) => s.ToUpperInvariant() switch
    {
        "Y" or "1" => true,
        "N" or "0" => false,
        _ => null,
    };
}
