using System;
using System.IO;

namespace RadioWebControl.Core.Services
{
    /// <summary>
    /// Where the apps keep their files. The one place that works it out: each
    /// app has a small AppFolder class that asks here, and everything else asks
    /// AppFolder. A file that builds the folder by hand would use the wrong
    /// radio's folder when a profile is named (<see cref="RigName"/>), so a test
    /// in each app refuses it.
    /// </summary>
    public static class DataFolders
    {
        public const string Publisher = "MM5AGM";

        /// <summary>The folder both apps' own folders sit in.</summary>
        public static string Shared => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Publisher);

        /// <summary>One app's folder. Not created here: each writer does that.</summary>
        public static string ForApp(string appName) => ForApp(appName, RigName.Current);

        /// <summary>"Icom Web Control", or "Icom Web Control - IC-7100" for a named profile.</summary>
        internal static string ForApp(string appName, string? rig) => Path.Combine(Shared, Named(appName, rig));

        /// <summary>Where one app's QSO recordings go, in the user's Music folder.</summary>
        public static string RecordingsFor(string appName) => RecordingsFor(appName, RigName.Current);

        internal static string RecordingsFor(string appName, string? rig) => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyMusic), Named(appName, rig) + " Recordings");

        private static string Named(string appName, string? rig) => rig is null ? appName : $"{appName} - {rig}";
    }
}
