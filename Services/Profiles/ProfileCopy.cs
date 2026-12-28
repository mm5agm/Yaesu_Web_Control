using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace RadioWebControl.Core.Services.Profiles
{
    /// <summary>
    /// One tick box. Settings are property names in the settings file; Files are
    /// names in the data folder, a folder's ending with "/".
    /// </summary>
    public sealed record CopyGroup(string Id, string Label, string Note, bool Ticked, string[] Settings, string[] Files);

    /// <summary>
    /// What an app lets a new radio take from another. Never is there so that a
    /// test in each app can say that every setting has been thought about.
    /// </summary>
    public sealed record CopyMap(IReadOnlyList<CopyGroup> Groups, IReadOnlyList<string> Always, IReadOnlyList<string> Never);

    /// <summary>Copies the ticked parts of one radio's profile into a new one.</summary>
    public static class ProfileCopy
    {
        /// <summary>
        /// In a copied file until the app first saves its settings: the radio
        /// itself hasn't been chosen yet, so the setup wizard still opens.
        /// </summary>
        public const string RadioNotChosen = "RadioNotChosenYet";

        private static readonly JsonDocumentOptions Lenient = new() { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip };

        /// <summary>True when there are no settings yet, or only copied ones.</summary>
        public static bool IsFirstRun(string settingsFile)
        {
            if (!File.Exists(settingsFile)) return true;
            try { return Read(settingsFile)[RadioNotChosen] is JsonValue v && v.TryGetValue(out bool yes) && yes; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException) { return false; }
        }

        /// <summary>
        /// Files already in the new folder are left alone. The settings file goes in
        /// last; if anything fails, what was copied is taken out again.
        /// </summary>
        public static void Run(string from, string to, CopyMap map, IReadOnlyCollection<string> ticked)
        {
            var groups = map.Groups.Where(g => ticked.Contains(g.Id)).ToList();
            var settingsFile = Path.Combine(to, RadioProfiles.SettingsFile);
            if (File.Exists(settingsFile)) throw new InvalidOperationException("This radio already has settings.");

            var settings = Pick(Read(Path.Combine(from, RadioProfiles.SettingsFile)),
                groups.SelectMany(g => g.Settings).Concat(map.Always));

            var written = new List<string>();
            try
            {
                Directory.CreateDirectory(to);
                foreach (var name in groups.SelectMany(g => g.Files))
                    foreach (var (source, target) in Expand(from, to, name))
                    {
                        if (File.Exists(target)) continue;
                        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                        written.Add(target);
                        File.Copy(source, target);
                    }

                var temp = settingsFile + ".tmp";
                written.Add(temp);
                File.WriteAllText(temp, settings.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
                File.Move(temp, settingsFile);
            }
            catch
            {
                foreach (var file in written)
                    try { File.Delete(file); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                throw;
            }
        }

        internal static JsonObject Pick(JsonObject from, IEnumerable<string> names)
        {
            var to = new JsonObject { [RadioNotChosen] = true };
            foreach (var name in names)
                if (from.TryGetPropertyValue(name, out var value)) to[name] = value?.DeepClone();

            // This PC only is carried over, so a new radio is never more open to the
            // network than the one it came from. Before the migration the saved
            // address had no effect, so it says nothing about what the user wants.
            if (Text(from, "WebAddress") == "localhost" && from["WebAddressMigrated"] is JsonValue m && m.TryGetValue(out bool done) && done)
            {
                to["WebAddress"] = "localhost";
                to["WebAddressMigrated"] = true;
            }
            return to;
        }

        private static string? Text(JsonObject o, string name) => o[name] is JsonValue v && v.TryGetValue(out string? s) ? s : null;

        private static JsonObject Read(string file) =>
            JsonNode.Parse(File.ReadAllText(file), documentOptions: Lenient) as JsonObject
            ?? throw new InvalidDataException("The settings file could not be read.");

        private static IEnumerable<(string Source, string Target)> Expand(string from, string to, string name)
        {
            var source = Path.Combine(from, name.TrimEnd('/'));
            if (!name.EndsWith('/'))
                return File.Exists(source) ? new[] { (source, Path.Combine(to, name)) } : Array.Empty<(string, string)>();
            return Directory.Exists(source)
                ? Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories).ToList()
                    .Select(f => (f, Path.Combine(to, Path.GetRelativePath(from, f))))
                : Array.Empty<(string, string)>();
        }
    }
}
