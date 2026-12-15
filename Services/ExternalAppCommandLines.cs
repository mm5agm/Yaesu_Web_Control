using RadioWebControl.Core.Services.WebAccess;
using Yaesu_Web_Control.Models;

namespace Yaesu_Web_Control.Services
{
    /// <summary>
    /// The external-app command lines (Application Setup: the five application
    /// buttons and the logger buttons) are programs YWC
    /// starts on this PC. Only a browser on this PC may change them: from a
    /// tablet or over the internet the Save keeps the old ones, and a settings
    /// or backup import keeps the ones already saved. Launching stays allowed
    /// from anywhere; it only runs what was set here.
    /// </summary>
    public static class ExternalAppCommandLines
    {
        public const string NotThisPcMessage =
            "Program paths can only be changed in a browser on the PC running YWC, so they were kept. Your other changes were saved.";

        /// <summary>
        /// True when the request comes from this PC (loopback, no proxy or
        /// tunnel header). Uses the facts the web access gate stored for this
        /// request, or works them out if the gate has not run (tests). No
        /// request at all counts as not this PC.
        /// </summary>
        public static bool FromThisPc(HttpContext? ctx)
            => ctx is not null
               && (ctx.Items.TryGetValue(typeof(WebAccessRequest), out var f) && f is WebAccessRequest facts
                   ? facts.FromThisPc
                   : WebAccessEndpoints.Facts(ctx).FromThisPc);

        public record Snapshot(string Wsjtx, string Jtalert, string Log4om, string Gridtracker, string Fldigi,
            string N1mm = "", string Dxlab = "", string HrdLog = "", string Aclog = "");

        public static Snapshot Take(ApplicationSettings s)
            => new(s.WsjtxCommandLine, s.JtalertCommandLine, s.Log4omCommandLine, s.GridtrackerCommandLine, s.FldigiCommandLine,
                   s.N1mmCommandLine, s.DxlabCommandLine, s.HrdLogCommandLine, s.AclogCommandLine);

        /// <summary>Puts the saved command lines back. Returns true if any differed.</summary>
        public static bool Restore(ApplicationSettings s, Snapshot old)
        {
            bool changed = s.WsjtxCommandLine != old.Wsjtx || s.JtalertCommandLine != old.Jtalert
                || s.Log4omCommandLine != old.Log4om || s.GridtrackerCommandLine != old.Gridtracker
                || s.FldigiCommandLine != old.Fldigi
                || s.N1mmCommandLine != old.N1mm || s.DxlabCommandLine != old.Dxlab
                || s.HrdLogCommandLine != old.HrdLog || s.AclogCommandLine != old.Aclog;
            s.WsjtxCommandLine = old.Wsjtx;
            s.JtalertCommandLine = old.Jtalert;
            s.Log4omCommandLine = old.Log4om;
            s.GridtrackerCommandLine = old.Gridtracker;
            s.FldigiCommandLine = old.Fldigi;
            s.N1mmCommandLine = old.N1mm;
            s.DxlabCommandLine = old.Dxlab;
            s.HrdLogCommandLine = old.HrdLog;
            s.AclogCommandLine = old.Aclog;
            return changed;
        }

        /// <summary>
        /// After an import from another device, puts this PC's command lines
        /// back and saves. Returns true if the import had tried to change them.
        /// </summary>
        public static async Task<bool> KeepAsync(ISettingsService settingsService, Snapshot saved, ILogger logger)
        {
            var settings = await settingsService.GetSettingsAsync();
            if (!Restore(settings, saved)) return false;
            await settingsService.SaveSettingsAsync(settings);
            logger.LogWarning("Import from another device: external app command lines kept (they can only be changed on this PC).");
            return true;
        }
    }
}
