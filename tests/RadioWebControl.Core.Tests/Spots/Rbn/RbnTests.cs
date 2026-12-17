using System.Net;
using System.Net.Sockets;
using RadioWebControl.Core.Models;
using RadioWebControl.Core.Services.Spots.Rbn;
using Xunit;

namespace RadioWebControl.Core.Tests.Spots.Rbn
{
    public class RbnTests
    {
        private static readonly DateTime T0 = new(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc);

        private static DxSpot Spot(string call, string spotter = "KM3T-2", long hz = 14_021_000, DateTime? at = null) =>
            new() { Callsign = call, Spotter = spotter, FrequencyHz = hz, ReceivedUtc = at ?? T0, IsRbn = true };

        [Theory]
        [InlineData("G4ABC", "EU")]
        [InlineData("W2AAA", "NA")]
        [InlineData("KH6ABC", "OC")]
        [InlineData("JA1ABC", "AS")]
        [InlineData("EA8/G4ABC", "AF")]
        [InlineData("G4ABC/P", "EU")]
        [InlineData("PY2ABC", "SA")]
        public void Continent_of_a_callsign(string call, string continent) =>
            Assert.Equal(continent, CountryLookup.Find(call)?.Continent);

        [Theory]
        [InlineData("G4ABC/MM")]
        [InlineData("")]
        [InlineData(null)]
        public void No_country(string? call) => Assert.Null(CountryLookup.Find(call));

        [Theory]
        [InlineData("DX de KM3T-2-#:  14021.0  aa9zzz         CW    24 dB  22 WPM  CQ      1234Z", "KM3T-2", "AA9ZZZ", 14_021_000)]
        [InlineData("DX de EA8/DF4UE-#: 7010.3  AA9ZZZ/P  RTTY  10 dB  45 BPS  CQ  1234Z", "EA8/DF4UE", "AA9ZZZ/P", 7_010_300)]
        public void Reads_a_spot_line(string line, string spotter, string call, long hz)
        {
            var s = RbnLine.Parse(line, T0)!;
            Assert.Equal((spotter, call, hz, true), (s.Spotter, s.Callsign, s.FrequencyHz, s.IsRbn));
            Assert.DoesNotContain("  ", s.Comment);
        }

        [Theory]
        [InlineData("Please enter your call: ")]
        [InlineData("Hello, AA9ZZZ!")]
        [InlineData("")]
        public void Other_lines_are_not_spots(string line) => Assert.Null(RbnLine.Parse(line, T0));

        [Fact]
        public void Distance_in_miles()
        {
            // Edinburgh to London, about 330 miles.
            Assert.InRange(GridSquare.Miles(GridSquare.ToLatLon("IO85JW")!.Value, GridSquare.ToLatLon("IO91WM")!.Value), 320, 345);
            Assert.Null(GridSquare.ToLatLon("ZZ99"));
        }

        [Fact]
        public void Skimmer_list_page()
        {
            const string html = """
                <tr><th>call</th></tr>
                <tr class="online1h"><td><a href="x">KM3T-2</a></td><td>160m,80m</td><td>FN42et</td><td>K</td><td>NA</td></tr>
                <tr class="online7d"><td>NOGRID</td><td>40m</td><td></td><td>K</td><td>NA</td></tr>
                """;
            var found = RbnLists.ParseSkimmers(html);
            Assert.Equal(42.8, Assert.Single(found, f => f.Key == "KM3T-2").Value.Lat, 1);
            Assert.Single(found);
        }

        [Fact]
        public void Wwa_page_gives_the_teams_not_their_operators()
        {
            const string html = """
                <div style="float:left;font-size:16px;font-weight:bold;"><a href="https://www.qrz.com/db/4M5A" target="_blank">4M5A</a></div>
                <div style="color:#a7acb7;font-size:13px;"><span style="font-weight:bold;">Coordinator:</span> <a href="https://www.qrz.com/db/AA9ZZZ">AA9ZZZ</a></div>
                <div style="font-size:15px;"><a href="https://www.qrz.com/db/AA9YYY">AA9YYY</a></div>
                """;
            Assert.Equal(["4M5A"], RbnLists.ParseWwaStations(html));
        }

        private static RbnFilter Filter(RbnSettings s) => new(s.Cleaned(),
            new Dictionary<string, (double, double)> { ["G4NEAR"] = GridSquare.ToLatLon("IO85JW")!.Value, ["KM3T-2"] = GridSquare.ToLatLon("FN42ET")!.Value },
            new HashSet<string> { "4M5A" });

        [Fact]
        public void No_filters_passes_everything() => Assert.True(Filter(new()).Passes(Spot("AA9ZZZ")));

        [Fact]
        public void Continent_of_the_station_or_of_the_skimmer()
        {
            var station = Filter(new() { Continent = "eu" });
            Assert.True(station.Passes(Spot("G4ABC", "KM3T-2")));
            Assert.False(station.Passes(Spot("W2AAA", "G4NEAR")));
            var skimmer = Filter(new() { Continent = "EU", ContinentOfSkimmer = true });
            Assert.False(skimmer.Passes(Spot("G4ABC", "KM3T-2")));
            Assert.True(skimmer.Passes(Spot("W2AAA", "G4NEAR")));
        }

        [Fact]
        public void Near_you()
        {
            var f = Filter(new() { NearMiles = 100, Grid = "IO85" });
            Assert.Equal(1, f.NearCount);
            Assert.True(f.Passes(Spot("W2AAA", "G4NEAR")));
            Assert.False(f.Passes(Spot("W2AAA", "KM3T-2")));
            // Without a locator nothing can be near.
            Assert.False(Filter(new() { NearMiles = 100 }).Passes(Spot("W2AAA", "G4NEAR")));
        }

        [Theory]
        [InlineData("GB2WWA", true)]
        [InlineData("GB2WWA/P", true)]
        [InlineData("4M5A", true)]
        [InlineData("W2AAA", false)]
        public void Wwa_only(string call, bool passes) =>
            Assert.Equal(passes, Filter(new() { WwaOnly = true }).Passes(Spot(call)));

        [Fact]
        public void Settings_are_put_right_when_saved()
        {
            var s = new RbnSettings { Continent = "XX", NearMiles = -5, Grid = "rubbish" }.Cleaned();
            Assert.Equal(("", 0, ""), (s.Continent, s.NearMiles, s.Grid));
            Assert.Equal("IO85JW", new RbnSettings { Grid = " io85jw " }.Cleaned().Grid);
        }

        [Fact]
        public void A_station_heard_by_many_skimmers_is_one_entry()
        {
            var store = new RbnSpotStore();
            Assert.Equal((true, true), Flags(store.Add(Spot("AA9ZZZ"))));
            var again = store.Add(Spot("AA9ZZZ", "G4NEAR", 14_021_200, T0.AddSeconds(10)));
            Assert.Equal((false, false), Flags(again));
            Assert.Equal(14_021_000, again.Spot.FrequencyHz);
            Assert.Equal((true, false), Flags(store.Add(Spot("AA9ZZZ", at: T0.AddSeconds(61)))));
            Assert.Equal((true, true), Flags(store.Add(Spot("AA9ZZZ", hz: 7_010_000, at: T0.AddSeconds(62)))));
            Assert.Equal(2, store.Count);
            store.AgeOff(T0.AddSeconds(62));
            Assert.Equal(7_010_000, Assert.Single(store.All()).FrequencyHz);

            static (bool, bool) Flags((DxSpot Spot, bool Send, bool IsNew) r) => (r.Send, r.IsNew);
        }

        [Fact]
        public void The_store_drops_the_oldest_when_full()
        {
            var store = new RbnSpotStore();
            for (int i = 0; i <= RbnSpotStore.Capacity; i++) store.Add(Spot($"AA{i}ZZZ", at: T0.AddSeconds(i)));
            Assert.Equal(RbnSpotStore.Capacity, store.Count);
            Assert.DoesNotContain(store.All(), s => s.Callsign == "AA0ZZZ");
        }

        // The whole feed against a stand-in server on this PC.
        [Fact]
        public async Task Feed_logs_in_filters_and_stops_when_switched_off()
        {
            var server = new TcpListener(IPAddress.Loopback, 0);
            server.Start();
            var settings = new RbnSettings { Enabled = true, Continent = "EU" };
            var got = new List<string>();
            int listChanges = 0;
            var first = new TaskCompletionSource();
            var second = new TaskCompletionSource();
            var feed = new RbnFeed(() => Task.FromResult(new RbnContext(settings, "aa9zzz", 15, c => c == "G4ABC")), new HttpClient())
            {
                Host = "127.0.0.1", Port = ((IPEndPoint)server.LocalEndpoint).Port, LoginDelay = TimeSpan.Zero,
                SpotReady = (s, isNew) =>
                {
                    got.Add($"{s.Callsign} {s.IsWatched} {isNew}");
                    (got.Count == 1 ? first : second).TrySetResult();
                    return Task.CompletedTask;
                },
                ListChanged = () => { listChanges++; return Task.CompletedTask; },
            };
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            var run = feed.RunAsync(cts.Token);

            using var peer = await server.AcceptTcpClientAsync(cts.Token);
            var reader = new StreamReader(peer.GetStream());
            var writer = new StreamWriter(peer.GetStream()) { AutoFlush = true, NewLine = "\r\n" };
            await writer.WriteAsync("Please enter your call: ");
            Assert.Equal("AA9ZZZ", await reader.ReadLineAsync(cts.Token));
            await writer.WriteLineAsync("Hello");
            await writer.WriteLineAsync("DX de KM3T-2-#:  14021.0  W2AAA   CW  24 dB  22 WPM  CQ  1234Z");
            await writer.WriteLineAsync("DX de KM3T-2-#:  14022.0  G4ABC   CW  24 dB  22 WPM  CQ  1234Z");
            await first.Task.WaitAsync(cts.Token);
            Assert.Equal("connected", feed.Status);

            // A changed filter takes effect at once, on what is held as well.
            settings = new RbnSettings { Enabled = true, Continent = "NA" };
            await feed.RefreshAsync();
            Assert.Equal((1, 0), (listChanges, feed.Spots.Count));
            await writer.WriteLineAsync("DX de KM3T-2-#:  14021.0  W2AAA   CW  24 dB  22 WPM  CQ  1234Z");
            await second.Task.WaitAsync(cts.Token);
            Assert.Equal(["G4ABC True True", "W2AAA False True"], got);

            // Off closes the connection and empties the list.
            settings = new RbnSettings();
            await feed.RefreshAsync();
            Assert.Null(await ReadToEnd(reader, cts.Token));
            Assert.Equal(0, feed.Spots.Count);
            while (feed.Status != "off") await Task.Delay(10, cts.Token);

            cts.Cancel();
            await run;
            server.Stop();
        }

        private static async Task<string?> ReadToEnd(StreamReader r, CancellationToken ct)
        {
            try { return await r.ReadLineAsync(ct); }
            catch (IOException) { return null; }    // closed the hard way
        }
    }
}
