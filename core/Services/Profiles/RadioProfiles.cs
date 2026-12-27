using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RadioWebControl.Core.Services.Profiles
{
    /// <summary>One radio's settings on this PC. Rig is null for the ordinary profile.</summary>
    public sealed record RadioProfile(string? Rig, string Title, string Dir);

    /// <summary>Finds one app's radio profiles (<see cref="RigName"/>).</summary>
    public static class RadioProfiles
    {
        public const string SettingsFile = "appsettings.user.json";

        /// <summary>The ordinary profile first, then the named ones. Only those that have been set up.</summary>
        public static IReadOnlyList<RadioProfile> List(string app) => List(DataFolders.Shared, app);

        internal static IReadOnlyList<RadioProfile> List(string shared, string app)
        {
            var found = new List<RadioProfile>();
            try
            {
                foreach (var dir in Directory.EnumerateDirectories(shared).OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
                {
                    if (!File.Exists(Path.Combine(dir, SettingsFile))) continue;
                    var folder = Path.GetFileName(dir);
                    if (folder.Equals(app, StringComparison.OrdinalIgnoreCase))
                        found.Insert(0, new RadioProfile(null, app, dir));
                    else if (folder.StartsWith(app + " - ", StringComparison.OrdinalIgnoreCase)
                             && IsName(folder[(app.Length + 3)..], out var rig))
                        found.Add(new RadioProfile(rig, RigName.Title(app, rig), dir));
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* none to show */ }
            return found;
        }

        /// <summary>The name tidied, or false with the reason in <paramref name="nameOrReason"/>.</summary>
        public static bool IsName(string? value, out string nameOrReason)
        {
            try { nameOrReason = RigName.Check(value ?? ""); return true; }
            catch (ArgumentException ex) { nameOrReason = ex.Message; return false; }
        }
    }
}
