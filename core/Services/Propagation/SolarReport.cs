using System.Globalization;
using System.Xml;
using System.Xml.Linq;

namespace RadioWebControl.Core.Services.Propagation;

/// <summary>HF conditions for one group of bands, by day and by night.</summary>
public sealed record BandCondition(string Bands, string Day, string Night);

/// <summary>A VHF propagation mode (aurora, E-skip) and whether it is open.</summary>
public sealed record VhfCondition(string Name, string Location, string Status);

/// <summary>
/// Solar and band-condition figures from N0NBH's free feed at hamqsl.com
/// (the numbers behind the familiar solar banner). Values the feed leaves
/// blank or reports as "No Report" are null or empty, never zero.
/// </summary>
public sealed record SolarReport(
    string Updated,
    int? SolarFlux,
    int? Sunspots,
    int? AIndex,
    int? KIndex,
    string XRay,
    double? SolarWind,
    double? MagneticField,
    string GeomagField,
    string SignalNoise,
    string Muf,
    IReadOnlyList<BandCondition> Bands,
    IReadOnlyList<VhfCondition> Vhf,
    DateTime FetchedUtc);

public static class SolarXmlParser
{
    /// <summary>Reads hamqsl.com's solarxml.php. Null if it isn't that feed.</summary>
    public static SolarReport? Parse(string xml, DateTime fetchedUtc)
    {
        if (string.IsNullOrWhiteSpace(xml)) return null;
        XDocument doc;
        try
        {
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            using var reader = XmlReader.Create(new StringReader(xml), settings);
            doc = XDocument.Load(reader);
        }
        catch (XmlException)
        {
            return null;
        }

        var d = doc.Root?.Element("solardata");
        if (d is null) return null;

        string Text(string name) => (d.Element(name)?.Value ?? "").Trim();

        var day = new Dictionary<string, string>();
        var night = new Dictionary<string, string>();
        var order = new List<string>();
        foreach (var b in d.Element("calculatedconditions")?.Elements("band") ?? [])
        {
            var name = ((string?)b.Attribute("name") ?? "").Trim();
            if (name.Length == 0) continue;
            if (!order.Contains(name)) order.Add(name);
            var when = ((string?)b.Attribute("time") ?? "").Trim().ToLowerInvariant();
            (when == "night" ? night : day)[name] = b.Value.Trim();
        }
        var bands = order
            .Select(n => new BandCondition(n, day.GetValueOrDefault(n, ""), night.GetValueOrDefault(n, "")))
            .ToList();

        var vhf = (d.Element("calculatedvhfconditions")?.Elements("phenomenon") ?? [])
            .Select(p => new VhfCondition(
                ((string?)p.Attribute("name") ?? "").Trim(),
                ((string?)p.Attribute("location") ?? "").Trim(),
                p.Value.Trim()))
            .Where(v => v.Name.Length > 0)
            .ToList();

        return new SolarReport(
            Updated: Text("updated"),
            SolarFlux: Int(Text("solarflux")),
            Sunspots: Int(Text("sunspots")),
            AIndex: Int(Text("aindex")),
            KIndex: Int(Text("kindex")),
            XRay: Text("xray"),
            SolarWind: Dbl(Text("solarwind")),
            MagneticField: Dbl(Text("magneticfield")),
            GeomagField: Text("geomagfield"),
            SignalNoise: Text("signalnoise"),
            Muf: Report(Text("muf")),
            Bands: bands,
            Vhf: vhf,
            FetchedUtc: fetchedUtc);
    }

    private static int? Int(string s) =>
        int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : null;

    private static double? Dbl(string s) =>
        double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : null;

    private static string Report(string s) =>
        s.Equals("NoRpt", StringComparison.OrdinalIgnoreCase) || s.Equals("No Report", StringComparison.OrdinalIgnoreCase) ? "" : s;
}
