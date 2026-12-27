using System.Diagnostics;
using System.IO.Compression;
using Microsoft.AspNetCore.Mvc;
using Yaesu_Web_Control.Services;
using RadioWebControl.Core.Models;
using RadioWebControl.Core.Services;

namespace Yaesu_Web_Control.Controllers
{
    /// <summary>
    /// Export / import everything the operator has customised in YWC as a
    /// single zip — settings, memories, memory banks, calibration, labels.
    /// Replaces the v2.0.0 settings-only backup with a clean one-file PC
    /// migration path.
    ///
    /// Files included (whichever exist in %APPDATA%\MM5AGM\Yaesu Web Control\):
    ///   appsettings.user.json   user settings
    ///   memories.json           memory channels
    ///   memory-banks.json       saved memory banks
    ///   calibration.user.json   meter calibration overrides
    ///   labels.user.json        accessible-label customisations
    ///
    /// Excluded:
    ///   radio_state.json   — live transient state, should reset on a new PC
    ///   *.bak              — recovery copies, not for migration
    ///   *.log / *.adi      — diagnostic / export logs
    ///   subfolders         — Backups and Radio menus are never zipped
    ///
    /// The zip is written into the Backups subfolder, not sent as a browser
    /// download, so the user can find it with YWC's other files.
    /// </summary>
    [ApiController]
    [Route("api/backup")]
    public class BackupController : ControllerBase
    {
        private readonly ISettingsService _settingsService;
        private readonly MemoryService _memoryService;
        private readonly ILogger<BackupController> _logger;
        private readonly DxClusterCredentialsStore? _dxClusterCredentials;

        public BackupController(
            ISettingsService settingsService,
            MemoryService memoryService,
            ILogger<BackupController> logger,
            DxClusterCredentialsStore? dxClusterCredentials = null)
        {
            _settingsService = settingsService;
            _memoryService   = memoryService;
            _logger          = logger;
            _dxClusterCredentials = dxClusterCredentials;
        }

        // Files allowed into / out of the backup. Anything else in the
        // AppData folder is silently skipped so we don't accidentally ship
        // logs, .bak files, or future formats we don't yet understand.
        private static readonly HashSet<string> AllowedFiles = new(StringComparer.OrdinalIgnoreCase)
        {
            "appsettings.user.json",
            "memories.json",
            "memory-banks.json",
            "calibration.user.json",
            "labels.user.json",
            "flex-layouts.json",
        };

        /// <summary>Where YWC writes each backup zip.</summary>
        private string BackupsFolder => Path.Combine(
            Path.GetDirectoryName(_settingsService.GetSettingsFilePath()) ?? "", "Backups");

        /// <summary>
        /// A bare .zip name in the Backups folder, nothing that could climb out
        /// of it. Both slashes are refused on every OS, not just the local one.
        /// </summary>
        internal static bool IsBackupFileName(string? name) =>
            !string.IsNullOrWhiteSpace(name)
            && name.IndexOfAny(['/', '\\', ':']) < 0
            && !name.Contains("..")
            && name == Path.GetFileName(name)
            && name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);

        /// <summary>POST /api/backup/save — writes ywc-backup-{stamp}.zip into the Backups folder.</summary>
        [HttpPost("save")]
        public IActionResult Save()
        {
            var appDataDir = Path.GetDirectoryName(_settingsService.GetSettingsFilePath());
            if (string.IsNullOrEmpty(appDataDir) || !Directory.Exists(appDataDir))
                return NotFound(new { error = "User data folder not found yet — has YWC ever saved any settings?" });

            using var ms = new MemoryStream();
            int included = 0;
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
            {
                foreach (var name in AllowedFiles)
                {
                    var path = Path.Combine(appDataDir, name);
                    if (!System.IO.File.Exists(path)) continue;
                    var entry = zip.CreateEntry(name, CompressionLevel.Optimal);
                    using var src  = System.IO.File.OpenRead(path);
                    using var dest = entry.Open();
                    src.CopyTo(dest);
                    included++;
                }

                // README so a user opening the zip later knows what it is.
                var readme = zip.CreateEntry("README.txt", CompressionLevel.Optimal);
                using (var w = new StreamWriter(readme.Open()))
                {
                    w.WriteLine($"YWC user data backup — created {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
                    w.WriteLine($"App version: {AppVersion.Display}");
                    w.WriteLine();
                    w.WriteLine("To restore: open YWC → Settings → Backup & Restore, and press Import this one beside this zip (or Import from another file… if it is somewhere else).");
                    w.WriteLine("Files included: " + included);
                }
            }

            var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            var fileName = $"ywc-backup-{(RadioWebControl.Core.Services.RigName.Current is { } rig ? rig + "-" : "")}{stamp}.zip";
            var target = Path.Combine(BackupsFolder, fileName);
            try
            {
                Directory.CreateDirectory(BackupsFolder);
                System.IO.File.WriteAllBytes(target, ms.ToArray());
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.LogError(ex, "Backup save: could not write {Path}", target);
                return StatusCode(500, new { error = $"Could not write {target}: {ex.Message}" });
            }
            _logger.LogInformation("Backup saved to {Path} ({Included} files).", target, included);
            return Ok(new { name = fileName, path = target, included });
        }

        /// <summary>GET /api/backup/files/{name} — a saved zip as a download, for a browser on another PC.</summary>
        [HttpGet("files/{name}")]
        public IActionResult Download(string name)
        {
            if (!IsBackupFileName(name))
                return BadRequest(new { error = "Not a backup file name." });
            var path = Path.Combine(BackupsFolder, name);
            if (!System.IO.File.Exists(path))
                return NotFound(new { error = $"{name} is not in {BackupsFolder}." });
            return PhysicalFile(path, "application/zip", name);
        }

        /// <summary>
        /// POST /api/backup/open-folder — opens the Backups folder in Explorer on
        /// the PC YWC runs on. Created if missing so the user lands somewhere real.
        /// </summary>
        [HttpPost("open-folder")]
        public IActionResult OpenFolder()
        {
            try
            {
                Directory.CreateDirectory(BackupsFolder);
                Process.Start(new ProcessStartInfo { FileName = BackupsFolder, UseShellExecute = true });
                return Ok(new { path = BackupsFolder });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Backup: could not open {Folder}", BackupsFolder);
                return StatusCode(500, new { error = ex.Message, path = BackupsFolder });
            }
        }

        /// <summary>
        /// GET /api/backup/files — the zips in the Backups folder, newest first,
        /// so Settings can offer "Import this one" without a file picker (#459).
        /// </summary>
        [HttpGet("files")]
        public IActionResult Files()
        {
            var dir = new DirectoryInfo(BackupsFolder);
            var files = dir.Exists
                ? dir.GetFiles("*.zip")
                    .OrderByDescending(f => f.LastWriteTime)
                    .Select(f => new
                    {
                        name = f.Name,
                        modified = f.LastWriteTime.ToString("yyyy-MM-dd HH:mm"),
                        size = f.Length,
                    })
                    .ToArray()
                : [];
            return Ok(new { folder = BackupsFolder, files });
        }

        public sealed record ImportSavedRequest(string? Name);

        /// <summary>POST /api/backup/import-saved — imports a zip already in the Backups folder, by name.</summary>
        [HttpPost("import-saved")]
        public async Task<IActionResult> ImportSaved([FromBody] ImportSavedRequest? request)
        {
            var name = request?.Name ?? "";
            if (!IsBackupFileName(name))
                return BadRequest(new { error = "Not a backup file name." });
            var path = Path.Combine(BackupsFolder, name);
            if (!System.IO.File.Exists(path))
                return NotFound(new { error = $"{name} is not in {BackupsFolder}." });
            byte[] bytes;
            try { bytes = await System.IO.File.ReadAllBytesAsync(path); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return StatusCode(500, new { error = $"Could not read {path}: {ex.Message}" });
            }
            _logger.LogInformation("Backup import from saved file {Name}.", name);
            return await ImportBytesAsync(bytes);
        }

        [HttpPost("import")]
        public async Task<IActionResult> Import(IFormFile? file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { error = "No file uploaded." });

            // Read the upload into memory, then the shared import validates the
            // zip end-to-end before touching any existing files.
            using var ms = new MemoryStream();
            await file.CopyToAsync(ms);
            return await ImportBytesAsync(ms.ToArray());
        }

        /// <summary>
        /// Restores the allowed files from a backup zip's bytes. Each replaced
        /// file is kept as a .bak, and every one is rolled back if any fails.
        /// </summary>
        private async Task<IActionResult> ImportBytesAsync(byte[] uploadedBytes)
        {
            var appDataDir = Path.GetDirectoryName(_settingsService.GetSettingsFilePath());
            if (string.IsNullOrEmpty(appDataDir))
                return StatusCode(500, new { error = "Cannot resolve user data folder." });
            Directory.CreateDirectory(appDataDir);

            // Validate the zip end-to-end before touching any existing files.
            // If anything goes wrong we either reject the import or roll back
            // via .bak copies.
            using var verifyStream = new MemoryStream(uploadedBytes, writable: false);
            ZipArchive verifyZip;
            try
            {
                verifyZip = new ZipArchive(verifyStream, ZipArchiveMode.Read, leaveOpen: false);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = $"Not a valid zip file: {ex.Message}" });
            }

            // Snapshot what we're about to overwrite, in case any single
            // entry fails partway and we need to roll back.
            var backedUp = new Dictionary<string, string>();
            // Program paths YWC starts: only an import from this PC may change them.
            var savedCommandLines = ExternalAppCommandLines.Take(await _settingsService.GetSettingsAsync());
            bool fromThisPc = ExternalAppCommandLines.FromThisPc(HttpContext);
            try
            {
                int restored = 0, skipped = 0;
                foreach (var entry in verifyZip.Entries)
                {
                    if (string.IsNullOrEmpty(entry.Name)) continue;          // directory entries
                    if (!AllowedFiles.Contains(entry.Name))
                    {
                        skipped++;
                        continue;
                    }
                    var target = Path.Combine(appDataDir, entry.Name);
                    if (System.IO.File.Exists(target))
                    {
                        var bak = target + ".bak";
                        System.IO.File.Copy(target, bak, overwrite: true);
                        backedUp[target] = bak;
                    }
                    using var src  = entry.Open();
                    using var dest = System.IO.File.Create(target);
                    await src.CopyToAsync(dest);
                    restored++;
                }

                // If an older backup contained a legacy DxClusterPassword key in
                // appsettings.user.json, strip it (and preserve any already-saved password).
                _dxClusterCredentials?.MigrateFromSettingsFile(_settingsService.GetSettingsFilePath(), out _);

                // Tell the in-memory caches to reload from the new files.
                _settingsService.InvalidateCache();
                bool keptCommandLines = !fromThisPc && await ExternalAppCommandLines.KeepAsync(_settingsService, savedCommandLines, _logger);
                _memoryService.ReloadFromDisk();

                _logger.LogInformation("Backup import: restored {Restored} files, skipped {Skipped}.", restored, skipped);
                return Ok(new
                {
                    restored,
                    skipped,
                    restartNeeded = true,
                    message = $"Imported {restored} file{(restored == 1 ? "" : "s")}. " +
                              (keptCommandLines ? "Program paths were kept: they can only be changed on the PC running YWC. " : "") +
                              "Restart YWC for the radio-connection, DX-cluster, SDR and rigctld services to pick up the new values."
                });
            }
            catch (Exception ex)
            {
                // Roll back every file we already overwrote.
                foreach (var (target, bak) in backedUp)
                {
                    try { System.IO.File.Copy(bak, target, overwrite: true); } catch { }
                }
                _logger.LogError(ex, "Backup import failed; rolled back.");
                return StatusCode(500, new { error = $"Import failed and rolled back: {ex.Message}" });
            }
            finally
            {
                verifyZip.Dispose();
            }
        }
    }
}
