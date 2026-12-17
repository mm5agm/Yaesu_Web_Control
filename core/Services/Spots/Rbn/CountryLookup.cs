using System.Globalization;

namespace RadioWebControl.Core.Services.Spots.Rbn
{
    /// <summary>A country from cty.dat: its continent (EU, NA, SA, AF, AS, OC) and centre, longitude east positive.</summary>
    public sealed record Country(string Name, string Continent, double Lat, double Lon);

    /// <summary>
    /// The country a callsign belongs to, from AD1C's cty.dat. The C# twin of
    /// countryFor in js/spotmap/spot-data.js, reading the same cty-data.js
    /// (embedded in this assembly). Keep the two in step.
    /// </summary>
    public static class CountryLookup
    {
        private sealed record Table(Dictionary<string, Country> Prefixes, Dictionary<string, Country> Exact, int Longest);

        private static readonly Lazy<Table> Cty = new(Load);
        private static readonly HashSet<string> Suffixes = ["P", "M", "A", "QRP", "LH", "B", "R", "J", "T"];

        /// <summary>Null when the callsign fits no country, or is at sea or in the air (/MM, /AM).</summary>
        public static Country? Find(string? call)
        {
            var c = (call ?? "").Trim().Trim('<', '>').ToUpperInvariant();
            if (c.Length == 0) return null;
            var t = Cty.Value;
            if (t.Exact.TryGetValue(c, out var hit)) return hit;

            var parts = c.Split('/', StringSplitOptions.RemoveEmptyEntries).ToList();
            if (parts.Contains("MM") || parts.Contains("AM")) return null;
            parts.RemoveAll(p => Suffixes.Contains(p) || (p.Length == 1 && char.IsAsciiDigit(p[0])));
            if (parts.Count == 0) return null;

            var bare = parts[0];
            if (parts.Count > 1)
            {
                if (t.Exact.TryGetValue(string.Join('/', parts), out hit)) return hit;
                // The shorter part is the prefix where the station is operating.
                bare = parts.Aggregate((a, b) => b.Length < a.Length ? b : a);
                if (t.Exact.TryGetValue(bare, out hit)) return hit;
            }
            for (int n = Math.Min(bare.Length, t.Longest); n > 0; n--)
                if (t.Prefixes.TryGetValue(bare[..n], out hit)) return hit;
            return null;
        }

        private static Table Load()
        {
            var prefixes = new Dictionary<string, Country>();
            var exact = new Dictionary<string, Country>();
            int longest = 0;
            using var stream = typeof(CountryLookup).Assembly.GetManifestResourceStream("cty-data.js")
                ?? throw new InvalidOperationException("cty-data.js is not embedded in the core assembly");
            using var reader = new StreamReader(stream);
            while (reader.ReadLine() is { } line)
            {
                var f = line.Split('|');
                if (f.Length < 5 || line.StartsWith("//", StringComparison.Ordinal)) continue;
                foreach (var tok in f[3].Split(',', StringSplitOptions.RemoveEmptyEntries))
                {
                    var byContinent = tok.Split('^');
                    var byPlace = byContinent[0].Split('@');
                    var place = byPlace.Length > 1 ? byPlace[1].Split('/') : [f[1], f[2]];
                    var country = new Country(f[0], byContinent.Length > 1 ? byContinent[1] : f[4].Trim(), Num(place[0]), Num(place[1]));
                    var key = byPlace[0];
                    if (key.StartsWith('=')) exact[key[1..]] = country;
                    else { prefixes[key] = country; longest = Math.Max(longest, key.Length); }
                }
            }
            return new Table(prefixes, exact, longest);
        }

        private static double Num(string s) => double.Parse(s, CultureInfo.InvariantCulture);
    }
}
