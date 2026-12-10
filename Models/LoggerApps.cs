namespace Yaesu_Web_Control.Models
{
    /// <summary>
    /// One logger YWC can open from a button at the top of Home and the
    /// Experimental view (Rick W2JAZ's idea, 2026-12-10). Id is used in the
    /// API route (/api/apps/{id}/launch), the button id and the Apps menu.
    /// </summary>
    /// <param name="ProcessNames">Running-program names, without .exe. The first is
    /// the one the command line starts; any of them counts as "running".</param>
    public sealed record LoggerApp(string Id, string Name, string[] ProcessNames, string DefaultCommandLine);

    /// <summary>
    /// The logger buttons, in the order they appear. Each has its own Show
    /// switch and command line in Application Setup; the command lines follow
    /// the same this-PC-only rule as the five application buttons
    /// (<see cref="Services.ExternalAppCommandLines"/>).
    /// </summary>
    public static class LoggerApps
    {
        public static readonly LoggerApp N1mm = new("n1mm", "N1MM Logger+",
            ["N1MMLogger.net"], @"""C:\Program Files (x86)\N1MM Logger+\N1MMLogger.net.exe""");

        // DXLab Launcher starts the DXLab apps the user picked (DXKeeper,
        // Commander, ...). DXKeeper on its own also counts as running.
        public static readonly LoggerApp Dxlab = new("dxlab", "DXLab",
            ["DXLabLauncher", "DXKeeper"], @"""C:\DXLab\Launcher\DXLabLauncher.exe""");

        public static readonly LoggerApp HrdLog = new("hrdlog", "HRD Logbook",
            ["HRDLogbook"], @"""C:\Program Files (x86)\HRD Software LLC\Ham Radio Deluxe\HRDLogbook.exe""");

        public static readonly LoggerApp Aclog = new("aclog", "N3FJP ACL",
            ["ACLog"], @"""C:\Program Files (x86)\Affirmatech\N3FJP Software\ACLog\ACLog.exe""");

        public static readonly IReadOnlyList<LoggerApp> All = [N1mm, Dxlab, HrdLog, Aclog];

        public static LoggerApp? Find(string? id)
            => All.FirstOrDefault(a => string.Equals(a.Id, id, StringComparison.OrdinalIgnoreCase));

        public static string CommandLine(ApplicationSettings s, LoggerApp app) => app.Id switch
        {
            "n1mm" => s.N1mmCommandLine,
            "dxlab" => s.DxlabCommandLine,
            "hrdlog" => s.HrdLogCommandLine,
            "aclog" => s.AclogCommandLine,
            _ => string.Empty,
        };

        public static void SetCommandLine(ApplicationSettings s, LoggerApp app, string? value)
        {
            value ??= string.Empty;
            switch (app.Id)
            {
                case "n1mm": s.N1mmCommandLine = value; break;
                case "dxlab": s.DxlabCommandLine = value; break;
                case "hrdlog": s.HrdLogCommandLine = value; break;
                case "aclog": s.AclogCommandLine = value; break;
            }
        }

        public static bool Show(ApplicationSettings s, LoggerApp app) => app.Id switch
        {
            "n1mm" => s.ShowN1mmButton,
            "dxlab" => s.ShowDxlabButton,
            "hrdlog" => s.ShowHrdLogButton,
            "aclog" => s.ShowAclogButton,
            _ => false,
        };

        public static void SetShow(ApplicationSettings s, LoggerApp app, bool value)
        {
            switch (app.Id)
            {
                case "n1mm": s.ShowN1mmButton = value; break;
                case "dxlab": s.ShowDxlabButton = value; break;
                case "hrdlog": s.ShowHrdLogButton = value; break;
                case "aclog": s.ShowAclogButton = value; break;
            }
        }
    }
}
