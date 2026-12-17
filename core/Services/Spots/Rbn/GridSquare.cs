namespace RadioWebControl.Core.Services.Spots.Rbn
{
    /// <summary>Maidenhead locators and distances; the C# twin of gridToLatLon and distanceKm in js/spotmap/spot-data.js.</summary>
    public static class GridSquare
    {
        public const double KmPerMile = 1.609344;

        /// <summary>The centre of a 4 or 6 character square, longitude east positive; null when it isn't a locator.</summary>
        public static (double Lat, double Lon)? ToLatLon(string? grid)
        {
            var g = (grid ?? "").Trim().ToUpperInvariant();
            if (g.Length < 4 || g[0] is < 'A' or > 'R' || g[1] is < 'A' or > 'R'
                || !char.IsAsciiDigit(g[2]) || !char.IsAsciiDigit(g[3])) return null;
            double lon = (g[0] - 'A') * 20 - 180 + (g[2] - '0') * 2;
            double lat = (g[1] - 'A') * 10 - 90 + (g[3] - '0');
            if (g.Length >= 6 && g[4] is >= 'A' and <= 'X' && g[5] is >= 'A' and <= 'X')
                return (lat + (g[5] - 'A') / 24.0 + 1 / 48.0, lon + (g[4] - 'A') / 12.0 + 1 / 24.0);
            return (lat + 0.5, lon + 1);
        }

        /// <summary>Great-circle distance in miles.</summary>
        public static double Miles((double Lat, double Lon) a, (double Lat, double Lon) b)
        {
            const double rad = Math.PI / 180;
            double dLat = (b.Lat - a.Lat) * rad, dLon = (b.Lon - a.Lon) * rad;
            double h = Math.Pow(Math.Sin(dLat / 2), 2)
                + Math.Cos(a.Lat * rad) * Math.Cos(b.Lat * rad) * Math.Pow(Math.Sin(dLon / 2), 2);
            return 2 * 6371 * Math.Asin(Math.Min(1, Math.Sqrt(h))) / KmPerMile;
        }
    }
}
