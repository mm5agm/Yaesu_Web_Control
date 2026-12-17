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
            Assert.Equal("FN42ET", Assert.Single(found, f => f.Key == "KM3T-2").Value);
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
            new Dictionary<string, string> { ["G4NEAR"] = "IO85JW", ["KM3T-2"] = "FN42ET" },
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

        private static DxSpot Line(string line, DateTime? at = null) => RbnLine.Parse(line, at ?? T0)!;

        [Fact]
        public void Every_receiver_that_heard_the_operator_is_kept()
        {
            var heard = new RbnHeardMe();
            heard.Watch("aa9zzz-2");
            Assert.True(heard.Add(Line("DX de KM3T-2-#:  14021.0  AA9ZZZ   CW  24 dB  22 WPM  CQ  1234Z"), "FN42ET"));
            Assert.True(heard.Add(Line("DX de G4NEAR-#:  14021.1  AA9ZZZ/P   RTTY  -3 dB  45 BPS  CQ  1234Z"), null));
            Assert.False(heard.Add(Line("DX de G4NEAR-#:  14021.1  AA9YYY   CW  3 dB  22 WPM  CQ  1234Z"), null));

            var (seq, all) = heard.Since("AA9ZZZ", 0);
            Assert.Equal(2, all.Count);
            Assert.Equal(new RbnReport(1, "KM3T-2", "FN42ET", 14_021_000, "CW", 24, 22, T0), all[0]);
            Assert.Equal(("G4NEAR", "", "RTTY", -3, 45), (all[1].Receiver, all[1].Grid, all[1].Mode, all[1].Db, all[1].Speed));
            Assert.Empty(heard.Since("AA9ZZZ", seq).Reports);
            Assert.Empty(heard.Since("AA9YYY", 0).Reports);

            // Heard again by the same receiver: one report a band, with a new number.
            heard.Add(Line("DX de KM3T-2-#:  14021.0  AA9ZZZ   CW  9 dB  22 WPM  CQ  1235Z"), "FN42ET");
            heard.Add(Line("DX de KM3T-2-#:  7021.0  AA9ZZZ   CW  9 dB  22 WPM  CQ  1235Z"), "FN42ET");
            Assert.Equal(2, heard.Since("AA9ZZZ", seq).Reports.Count);
            Assert.Equal(3, heard.Since("AA9ZZZ", 0).Reports.Count);

            // A day later only the new one is left.
            heard.Add(Line("DX de KM3T-2-#:  21021.0  AA9ZZZ   CW  9 dB  22 WPM  CQ  1235Z", T0.AddHours(25)), "FN42ET");
            Assert.Single(heard.Since("AA9ZZZ", 0).Reports);
        }

        // Only the Spot Map's switch is on: it connects, but nothing goes in the DX Spots list.
        [Fact]
        public async Task Feed_for_the_spot_map_alone()
        {
            var server = new TcpListener(IPAddress.Loopback, 0);
            server.Start();
            var settings = new RbnSettings { HeardMe = true, Continent = "EU" };
            int listed = 0;
            var pages = new HttpClient(new OnePage("<tr><td>KM3T-2</td><td>20m</td><td>FN42et</td></tr>"));
            var feed = new RbnFeed(() => Task.FromResult(new RbnContext(settings, "AA9ZZZ", 15, _ => true)), pages)
            {
                Host = "127.0.0.1", Port = ((IPEndPoint)server.LocalEndpoint).Port, LoginDelay = TimeSpan.Zero,
                SpotReady = (_, _) => { listed++; return Task.CompletedTask; },
            };
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            var run = feed.RunAsync(cts.Token);
            using var peer = await server.AcceptTcpClientAsync(cts.Token);
            var reader = new StreamReader(peer.GetStream());
            var writer = new StreamWriter(peer.GetStream()) { AutoFlush = true, NewLine = "\r\n" };
            Assert.Equal("AA9ZZZ", await reader.ReadLineAsync(cts.Token));
            await writer.WriteLineAsync("DX de KM3T-2-#:  14022.0  G4ABC   CW  24 dB  22 WPM  CQ  1234Z");
            await writer.WriteLineAsync("DX de KM3T-2-#:  14021.0  AA9ZZZ   CW  24 dB  22 WPM  CQ  1234Z");
            while (feed.HeardMe.Since("AA9ZZZ", 0).Reports.Count == 0) await Task.Delay(10, cts.Token);
            Assert.Equal("FN42ET", Assert.Single(feed.HeardMe.Since("AA9ZZZ", 0).Reports).Grid);
            Assert.Equal((0, 0), (listed, feed.Spots.Count));

            settings = new RbnSettings();
            await feed.RefreshAsync();
            Assert.Null(await ReadToEnd(reader, cts.Token));
            while (feed.Status != "off") await Task.Delay(10, cts.Token);
            cts.Cancel();
            await run;
            server.Stop();
        }

        // The Spot Map's stations go through the filters and are held for it,
        // but nothing goes to the DX Spots list or sounds an alert.
        [Fact]
        public async Task Feed_for_the_stations_on_the_map()
        {
            var server = new TcpListener(IPAddress.Loopback, 0);
            server.Start();
            var settings = new RbnSettings { OnMap = true, Continent = "EU" };
            int listed = 0;
            var feed = new RbnFeed(() => Task.FromResult(new RbnContext(settings, "AA9ZZZ", 15, _ => true)), new HttpClient())
            {
                Host = "127.0.0.1", Port = ((IPEndPoint)server.LocalEndpoint).Port, LoginDelay = TimeSpan.Zero,
                SpotReady = (_, _) => { listed++; return Task.CompletedTask; },
            };
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            var run = feed.RunAsync(cts.Token);
            using var peer = await server.AcceptTcpClientAsync(cts.Token);
            var reader = new StreamReader(peer.GetStream());
            var writer = new StreamWriter(peer.GetStream()) { AutoFlush = true, NewLine = "\r\n" };
            Assert.Equal("AA9ZZZ", await reader.ReadLineAsync(cts.Token));
            await writer.WriteLineAsync("DX de KM3T-2-#:  14021.0  W2AAA   CW  24 dB  22 WPM  CQ  1234Z");
            await writer.WriteLineAsync("DX de KM3T-2-#:  14022.0  G4ABC   CW  24 dB  22 WPM  CQ  1234Z");
            while (feed.Spots.Count == 0) await Task.Delay(10, cts.Token);
            Assert.Equal("G4ABC", Assert.Single(feed.Spots.All()).Callsign);
            Assert.Empty(feed.Listed);
            Assert.Equal(0, listed);

            // The list switched on as well: what is already held shows there.
            settings = new RbnSettings { OnMap = true, Enabled = true, Continent = "EU" };
            await feed.RefreshAsync();
            Assert.Single(feed.Listed);

            settings = new RbnSettings();
            await feed.RefreshAsync();
            Assert.Equal(0, feed.Spots.Count);
            cts.Cancel();
            await run;
            server.Stop();
        }

        private sealed class OnePage(string html) : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
                Task.FromResult(new HttpResponseMessage { Content = new StringContent(html) });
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
