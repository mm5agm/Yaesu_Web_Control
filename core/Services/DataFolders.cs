using System;
using System.IO;

namespace RadioWebControl.Core.Services
{
    /// <summary>
    /// Where the apps keep their files. The one place that works it out: each
    /// app has a small AppFolder class that asks here, and everything else asks
    /// AppFolder. A file that builds the folder by hand would go on using the
    /// first radio's folder once a copy can be started for a second radio
    /// (docs/design/multiple-radios-plan.md in YWC), so a test in each app
    /// refuses it.
    /// </summary>
    public static class DataFolders
    {
        public const string Publisher = "MM5AGM";

        /// <summary>The folder both apps' own folders sit in.</summary>
        public static string Shared => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Publisher);

        /// <summary>One app's folder. Not created here: each writer does that.</summary>
        public static string ForApp(string appName) => Path.Combine(Shared, appName);

        /// <summary>Where one app's QSO recordings go, in the user's Music folder.</summary>
        public static string RecordingsFor(string appName) => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyMusic), appName + " Recordings");
    }
}
