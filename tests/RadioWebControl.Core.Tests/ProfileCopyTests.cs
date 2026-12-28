using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using RadioWebControl.Core.Services.Profiles;

namespace RadioWebControl.Core.Tests
{
    public sealed class ProfileCopyTests : IDisposable
    {
        private const string App = "Test Web Control";
        private readonly string _shared = Directory.CreateTempSubdirectory("profile-copy-").FullName;
        public void Dispose() => Directory.Delete(_shared, true);

        private static readonly CopyMap Map = new(
            new[]
            {
                new CopyGroup("spots", "Spots", "", true, new[] { "Cluster", "Rbn" }, Array.Empty<string>()),
                new CopyGroup("voice", "Voice", "A note", false, Array.Empty<string>(), new[] { "Voice/", "words.json" }),
            },
            new[] { "Limit" }, new[] { "Port" });

        private string Folder(string? rig) => Path.Combine(_shared, rig is null ? App : $"{App} - {rig}");

        private string Profile(string? rig, string settings = "{}")
        {
            Directory.CreateDirectory(Folder(rig));
            File.WriteAllText(Path.Combine(Folder(rig), RadioProfiles.SettingsFile), settings);
            return Folder(rig);
        }

        private JsonObject Settings(string rig) =>
            JsonNode.Parse(File.ReadAllText(Path.Combine(Folder(rig), RadioProfiles.SettingsFile)))!.AsObject();

        private NewRadioSetup Setup(string rig = "New") => NewRadioSetup.IfNeeded(_shared, App, rig, Map, p => p + 1)!;
        private static string Token(NewRadioSetup s) => Regex.Match(s.Page(), "'X-Token': '([0-9A-F]{32})'").Groups[1].Value;

        [Fact]
        public void TheListHasTheOrdinaryProfileFirstAndOnlyThisAppsThatAreSetUp()
        {
            Profile("B"); Profile("A"); Profile(null);
            Directory.CreateDirectory(Folder("No settings"));
            Profile("bad (name)");
            Directory.CreateDirectory(Path.Combine(_shared, "Other - A"));
            File.WriteAllText(Path.Combine(_shared, "Other - A", RadioProfiles.SettingsFile), "{}");
            Assert.Equal(new[] { null, "A", "B" }, RadioProfiles.List(_shared, App).Select(p => p.Rig));
        }

        [Fact]
        public void OnlyTheTickedPartsAreCopied()
        {
            var from = Profile(null, """{"Cluster":"a","Rbn":{"On":true},"Port":"COM3","Limit":2.5,"SwrStopEnabled":false}""");
            Directory.CreateDirectory(Path.Combine(from, "Voice", "deep"));
            File.WriteAllText(Path.Combine(from, "Voice", "deep", "x.json"), "x");
            ProfileCopy.Run(from, Folder("New"), Map, new[] { "spots" });
            Assert.Equal(new[] { "Cluster", "Limit", ProfileCopy.RadioNotChosen, "Rbn" }.Order(), Settings("New").Select(p => p.Key).Order());
            Assert.Single(Directory.GetFileSystemEntries(Folder("New")));

            ProfileCopy.Run(from, Folder("Other"), Map, new[] { "voice" });
            Assert.True(File.Exists(Path.Combine(Folder("Other"), "Voice", "deep", "x.json")));
            Assert.False(Settings("Other").ContainsKey("Cluster"));
        }

        [Theory]
        [InlineData("""{"WebAddress":"localhost","WebAddressMigrated":true}""", true)]
        [InlineData("""{"WebAddress":"localhost"}""", false)]
        [InlineData("""{"WebAddress":"0.0.0.0","WebAddressMigrated":true}""", false)]
        [InlineData("""{"WebAddress":"192.168.1.5","WebAddressMigrated":true}""", false)]
        public void OnlyThisPcOnlyIsCarriedOver(string settings, bool carried)
        {
            ProfileCopy.Run(Profile(null, settings), Folder("New"), Map, Array.Empty<string>());
            Assert.Equal(carried, Settings("New").ContainsKey("WebAddress"));
            Assert.Equal(carried, Settings("New").ContainsKey("WebAddressMigrated"));
        }

        [Fact]
        public void AFailureLeavesNoSettingsAndTakesOutWhatItCopied()
        {
            var from = Profile(null);
            File.WriteAllText(Path.Combine(from, "words.json"), "x");
            var to = Folder("New");
            Directory.CreateDirectory(Path.Combine(to, RadioProfiles.SettingsFile + ".tmp"));   // so the last step can't be written
            Assert.ThrowsAny<Exception>(() => ProfileCopy.Run(from, to, Map, new[] { "voice" }));
            Assert.False(File.Exists(Path.Combine(to, "words.json")));
            Assert.False(File.Exists(Path.Combine(to, RadioProfiles.SettingsFile)));
        }

        [Fact]
        public void WhatIsAlreadyThereIsNeverReplaced()
        {
            var from = Profile(null);
            File.WriteAllText(Path.Combine(from, "words.json"), "theirs");
            Directory.CreateDirectory(Folder("New"));
            File.WriteAllText(Path.Combine(Folder("New"), "words.json"), "mine");
            ProfileCopy.Run(from, Folder("New"), Map, new[] { "voice" });
            Assert.Equal("mine", File.ReadAllText(Path.Combine(Folder("New"), "words.json")));
            Assert.Throws<InvalidOperationException>(() => ProfileCopy.Run(from, Folder("New"), Map, new[] { "voice" }));
        }

        [Theory]
        [InlineData(null, true)]
        [InlineData("""{"RadioNotChosenYet":true}""", true)]
        [InlineData("""{"RadioModel":"X"}""", false)]
        [InlineData("not json", false)]
        public void TheWizardStillOpensAfterACopy(string? settings, bool first)
        {
            var file = Path.Combine(_shared, "s.json");
            if (settings is not null) File.WriteAllText(file, settings);
            Assert.Equal(first, ProfileCopy.IsFirstRun(file));
        }

        [Fact]
        public void ThePageIsOnlyForANewNamedRadioWithSomethingToCopy()
        {
            Assert.Null(NewRadioSetup.IfNeeded(_shared, App, "New", Map, p => p));
            Profile(null);
            Assert.Null(NewRadioSetup.IfNeeded(_shared, App, null, Map, p => p));
            Assert.NotNull(NewRadioSetup.IfNeeded(_shared, App, "New", Map, p => p));
            Profile("New");
            Assert.Null(NewRadioSetup.IfNeeded(_shared, App, "New", Map, p => p));
        }

        [Fact]
        public void ThePageShowsTheTicksAndNothingIsLeftUnfilled()
        {
            Profile(null); Profile("Old");
            var page = Setup().Page();
            Assert.DoesNotContain("{{", page);
            Assert.Contains("value=\"spots\" checked", page);
            Assert.Contains("value=\"voice\">", page);
            Assert.Contains(">Old</option>", page);
        }

        [Fact]
        public void ChoosingCopiesOnceAndSaysWhereTheAppWillBe()
        {
            Profile(null, """{"Cluster":"a"}""");
            var s = Setup();
            const string body = """{"from":0,"groups":["spots"]}""";
            Assert.Equal(403, s.Answer("POST", "/choose", null, body).Status);
            Assert.Equal(403, s.Answer("POST", "/choose", "wrong", body).Status);
            Assert.Equal(400, s.Answer("POST", "/choose", Token(s), """{"from":7,"groups":[]}""").Status);
            Assert.Equal(404, s.Answer("GET", "/choose", Token(s), "").Status);
            Assert.False(s.Chosen);
            Assert.Contains("8081", s.Answer("POST", "/choose", Token(s), body).Body);
            Assert.Equal("a", (string?)Settings("New")["Cluster"]);
            Assert.Equal(409, s.Answer("POST", "/choose", Token(s), body).Status);
            Assert.Equal(NewRadioNext.Start, s.Next(TimeSpan.Zero));
        }

        [Fact]
        public void StartWithNothingWritesNothing()
        {
            Profile(null);
            var s = Setup();
            Assert.Equal(200, s.Answer("POST", "/choose", Token(s), """{"from":null,"groups":["spots"]}""").Status);
            Assert.False(Directory.Exists(Folder("New")));
        }

        [Fact]
        public void AClosedPageEndsTheProgramButAReloadOrNoBrowserDoesNot()
        {
            Profile(null);
            static TimeSpan At(double seconds) => TimeSpan.FromSeconds(seconds);
            var s = Setup();
            Assert.Equal(NewRadioNext.Wait, s.Next(At(119)));
            Assert.Equal(NewRadioNext.Start, s.Next(At(121)));   // no browser ever came

            s = Setup();
            var page = s.PageOpened(At(5));
            Assert.Equal(NewRadioNext.Wait, s.Next(At(5000)));
            page.Dispose(); page.Dispose();
            Assert.Equal(NewRadioNext.Wait, s.Next(At(5010)));
            using (s.PageOpened(At(5012))) Assert.Equal(NewRadioNext.Wait, s.Next(At(5100)));   // reloaded
            Assert.Equal(NewRadioNext.Wait, s.Next(At(5110)));
            Assert.Equal(NewRadioNext.Exit, s.Next(At(5116)));
            Assert.False(s.Chosen);
        }

        [Fact]
        public void AShortcutStartsTheRightProfile()
        {
            Assert.Equal("\"C:\\x y\\a.exe\" --rig-name=\"IC-7300 shack\"", RadioShortcut.Command("C:\\x y\\a.exe", "IC-7300 shack"));
            Assert.Throws<ArgumentException>(() => RadioShortcut.Command("a", "x\" --bad"));
            if (!OperatingSystem.IsWindows()) return;
            Assert.Equal("Test Web Control (IC-7300 shack)", RadioShortcut.Make(_shared, App, "IC-7300 shack", Environment.ProcessPath!));
            Assert.True(new FileInfo(Path.Combine(_shared, "Test Web Control (IC-7300 shack).lnk")).Length > 0);
        }
    }
}
