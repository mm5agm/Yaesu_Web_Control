using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace RadioWebControl.Core.Services.Profiles
{
    /// <summary>What the small web server answers with.</summary>
    public sealed record NewRadioReply(int Status, string ContentType, string Body);

    /// <summary>What to do next.</summary>
    public enum NewRadioNext { Wait, Start, Exit }

    /// <summary>
    /// The page a new profile opens with: what to copy from another radio. It is
    /// shown before the app itself is built, so the copied settings are simply
    /// there when the app reads them. Each app has a small web server that asks
    /// here (NewRadioPage.cs).
    /// </summary>
    public sealed class NewRadioSetup
    {
        /// <summary>How long a browser gets to show the page before the app starts without it.</summary>
        public static readonly TimeSpan ToOpen = TimeSpan.FromMinutes(2);
        /// <summary>Long enough for a reload; then a closed page means "not now".</summary>
        public static readonly TimeSpan ToComeBack = TimeSpan.FromSeconds(15);

        private readonly string _app, _title, _folder;
        private readonly CopyMap _map;
        private readonly IReadOnlyList<RadioProfile> _others;
        private readonly Func<int, int> _portFor;
        private readonly string _token = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        private readonly object _lock = new();
        private int _open;
        private bool _seen, _done;
        private TimeSpan _since;

        private NewRadioSetup(string app, string title, string folder, CopyMap map, IReadOnlyList<RadioProfile> others, Func<int, int> portFor)
            => (_app, _title, _folder, _map, _others, _portFor) = (app, title, folder, map, others, portFor);

        /// <summary>Null unless this is a named profile with no settings, and there is one to copy from.</summary>
        public static NewRadioSetup? IfNeeded(string app, CopyMap map)
            => IfNeeded(DataFolders.Shared, app, RigName.Current, map, FirstFreePort);

        internal static NewRadioSetup? IfNeeded(string shared, string app, string? rig, CopyMap map, Func<int, int> portFor)
        {
            if (rig is null) return null;
            var folder = Path.Combine(shared, $"{app} - {rig}");
            if (File.Exists(Path.Combine(folder, RadioProfiles.SettingsFile))) return null;
            var others = RadioProfiles.List(shared, app);
            return others.Count == 0 ? null : new NewRadioSetup(app, RigName.Title(app, rig), folder, map, others, portFor);
        }

        /// <summary>The page, or the answer to its buttons. Anything else is a 404.</summary>
        public NewRadioReply Answer(string method, string path, string? token, string body)
        {
            if (method == "GET" && path == "/") return new NewRadioReply(200, "text/html; charset=utf-8", Page());
            if (method != "POST" || path != "/choose") return Json(404, new { error = "Not found." });
            if (token is null || !CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(_token), Encoding.UTF8.GetBytes(token)))
                return Json(403, new { error = "This page is out of date. Reload it." });

            lock (_lock)
            {
                if (_done) return Json(409, new { error = "This has already been done." });
                try
                {
                    var choice = JsonSerializer.Deserialize<Choice>(body, new JsonSerializerOptions(JsonSerializerDefaults.Web));
                    if (choice?.From is int from)
                    {
                        if (from < 0 || from >= _others.Count) return Json(400, new { error = "Choose a radio to copy from." });
                        ProfileCopy.Run(_others[from].Dir, _folder, _map, choice.Groups ?? Array.Empty<string>());
                    }
                }
                catch (JsonException) { return Json(400, new { error = "The settings could not be read, so nothing was copied." }); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
                {
                    return Json(500, new { error = $"Nothing was copied. {ex.Message}" });
                }
                _done = true;
                return Json(200, new { port = _portFor(HttpPort()) });
            }
        }

        /// <summary>The user has pressed one of the buttons.</summary>
        public bool Chosen { get { lock (_lock) return _done; } }

        /// <summary>A page is showing, until this is disposed.</summary>
        public IDisposable PageOpened(TimeSpan now)
        {
            lock (_lock) { _open++; _seen = true; _since = now; }
            return new Closer(this);
        }

        /// <summary>Asked every so often, with the time since the start.</summary>
        public NewRadioNext Next(TimeSpan now)
        {
            lock (_lock)
            {
                if (_done) return NewRadioNext.Start;
                if (_open > 0) { _since = now; return NewRadioNext.Wait; }
                if (_seen) return now - _since > ToComeBack ? NewRadioNext.Exit : NewRadioNext.Wait;
                return now > ToOpen ? NewRadioNext.Start : NewRadioNext.Wait;
            }
        }

        private sealed record Choice(int? From, string[]? Groups);

        private sealed class Closer(NewRadioSetup setup) : IDisposable
        {
            private bool _closed;
            public void Dispose()
            {
                lock (setup._lock)
                {
                    if (_closed) return;
                    _closed = true;
                    setup._open--;
                }
            }
        }

        /// <summary>The app's own rule: the port in the settings, or the first free one of the nine after it.</summary>
        private static int FirstFreePort(int wanted)
        {
            var used = IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Select(e => e.Port).ToHashSet();
            for (int port = wanted; port < wanted + 10 && port <= 65535; port++)
                if (!used.Contains(port)) return port;
            return wanted;
        }

        private int HttpPort()
        {
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(_folder, RadioProfiles.SettingsFile)));
                if (doc.RootElement.TryGetProperty("HttpPort", out var p) && p.TryGetInt32(out int port) && port is >= 1 and <= 65535) return port;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException) { }
            return 8080;
        }

        private static NewRadioReply Json(int status, object body) => new(status, "application/json", JsonSerializer.Serialize(body));

        private static string Html(string text) => System.Net.WebUtility.HtmlEncode(text);

        internal string Page()
        {
            var from = string.Concat(_others.Select((p, i) =>
                string.Create(CultureInfo.InvariantCulture, $"<option value=\"{i}\">{Html(p.Rig ?? p.Title + " (your first radio)")}</option>")));
            var boxes = string.Concat(_map.Groups.Select(g =>
                $"<label class=\"box\"><input type=\"checkbox\" name=\"group\" value=\"{Html(g.Id)}\"{(g.Ticked ? " checked" : "")}>" +
                $"<span>{Html(g.Label)}{(g.Note.Length == 0 ? "" : $"<small>{Html(g.Note)}</small>")}</span></label>"));
            return NewRadioHtml.Text
                .Replace("{{title}}", Html(_title)).Replace("{{app}}", Html(_app)).Replace("{{token}}", _token)
                .Replace("{{from}}", from).Replace("{{boxes}}", boxes);
        }
    }
}
