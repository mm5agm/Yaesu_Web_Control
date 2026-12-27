using RadioWebControl.Core.Services;

namespace Yaesu_Web_Control.Services
{
    /// <summary>
    /// This app's own folder, where its settings, memories, logs and the rest
    /// are kept. Always ask here: AppFolderTests fails if another file builds
    /// the folder by hand.
    /// </summary>
    public static class AppFolder
    {
        public const string AppName = "Yaesu Web Control";

        /// <summary>The name shown to the user: "Yaesu Web Control (FT-991A)" when a radio profile is named.</summary>
        public static string Title => RadioWebControl.Core.Services.RigName.Title(AppName);

        /// <summary>%APPDATA%\MM5AGM\Yaesu Web Control on Windows.</summary>
        public static string Dir => DataFolders.ForApp(AppName);

        /// <summary>Where QSO recordings go.</summary>
        public static string Recordings => DataFolders.RecordingsFor(AppName);
    }
}
