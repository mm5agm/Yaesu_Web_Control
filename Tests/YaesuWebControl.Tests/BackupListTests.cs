using System.IO.Compression;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using RadioWebControl.Core.Services;
using Yaesu_Web_Control.Controllers;
using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

/// <summary>
/// #459: Backup &amp; Restore lists the zips in the Backups folder, each with
/// Import this one, so nobody has to find the folder in a browser file picker.
/// </summary>
public class BackupListTests
{
    [Fact]
    public void Files_lists_saved_zips_newest_first_with_date_and_size()
    {
        var dir = NewTempDir();
        try
        {
            var backups = Directory.CreateDirectory(Path.Combine(dir, "Backups")).FullName;
            var older = Path.Combine(backups, "ywc-backup-20261201-090000.zip");
            var newer = Path.Combine(backups, "ywc-backup-20261208-090000.zip");
            File.WriteAllBytes(older, new byte[2048]);
            File.WriteAllBytes(newer, new byte[10]);
            File.WriteAllText(Path.Combine(backups, "notes.txt"), "not a backup");
            File.SetLastWriteTime(older, new DateTime(2026, 12, 1, 9, 0, 0));
            File.SetLastWriteTime(newer, new DateTime(2026, 12, 8, 9, 0, 0));

            var ok = Assert.IsType<OkObjectResult>(NewController(dir).Files());
            using var doc = JsonDocument.Parse(JsonSerializer.Serialize(ok.Value));
            var files = doc.RootElement.GetProperty("files").EnumerateArray().ToArray();

            Assert.Equal(2, files.Length);
            Assert.Equal("ywc-backup-20261208-090000.zip", files[0].GetProperty("name").GetString());
            Assert.Equal("2026-12-08 09:00", files[0].GetProperty("modified").GetString());
            Assert.Equal(2048, files[1].GetProperty("size").GetInt64());
            Assert.Equal(backups, doc.RootElement.GetProperty("folder").GetString());
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public void Files_is_empty_when_there_is_no_Backups_folder_yet()
    {
        var dir = NewTempDir();
        try
        {
            var ok = Assert.IsType<OkObjectResult>(NewController(dir).Files());
            using var doc = JsonDocument.Parse(JsonSerializer.Serialize(ok.Value));
            Assert.Empty(doc.RootElement.GetProperty("files").EnumerateArray());
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public async Task Import_this_one_restores_the_saved_zip_and_keeps_a_bak()
    {
        var dir = NewTempDir();
        try
        {
            var memories = Path.Combine(dir, "memories.json");
            File.WriteAllText(memories, "[\"old\"]");
            var backups = Directory.CreateDirectory(Path.Combine(dir, "Backups")).FullName;
            var zipPath = Path.Combine(backups, "ywc-backup-20261209-120000.zip");
            using (var zip = ZipFile.Open(zipPath, ZipArchiveMode.Create))
            {
                using (var w = new StreamWriter(zip.CreateEntry("memories.json").Open())) w.Write("[]");
                using (var w = new StreamWriter(zip.CreateEntry("README.txt").Open())) w.Write("readme");
            }

            var result = await NewController(dir).ImportSaved(new BackupController.ImportSavedRequest("ywc-backup-20261209-120000.zip"));

            var ok = Assert.IsType<OkObjectResult>(result);
            using var doc = JsonDocument.Parse(JsonSerializer.Serialize(ok.Value));
            Assert.Equal(1, doc.RootElement.GetProperty("restored").GetInt32());
            Assert.Equal(1, doc.RootElement.GetProperty("skipped").GetInt32());
            Assert.True(doc.RootElement.GetProperty("restartNeeded").GetBoolean());
            Assert.Equal("[]", File.ReadAllText(memories));
            Assert.Equal("[\"old\"]", File.ReadAllText(memories + ".bak"));
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Theory]
    [InlineData(@"..\appsettings.user.json")]
    [InlineData(@"..\..\secret.zip")]
    [InlineData("sub/ywc-backup.zip")]
    [InlineData("ywc-backup.txt")]
    [InlineData("")]
    [InlineData(null)]
    public async Task Import_this_one_refuses_anything_but_a_bare_zip_name(string? name)
    {
        var dir = NewTempDir();
        try
        {
            var result = await NewController(dir).ImportSaved(new BackupController.ImportSavedRequest(name));
            Assert.IsType<BadRequestObjectResult>(result);
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public async Task Import_this_one_says_not_found_for_a_missing_zip()
    {
        var dir = NewTempDir();
        try
        {
            var result = await NewController(dir).ImportSaved(new BackupController.ImportSavedRequest("ywc-backup-gone.zip"));
            Assert.IsType<NotFoundObjectResult>(result);
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public void Settings_page_lists_saved_backups_with_Import_this_one()
    {
        var page = File.ReadAllText(Path.Combine(RepoRoot(), "Pages", "Settings.cshtml"));
        Assert.Contains("/api/backup/files'", page);
        Assert.Contains("/api/backup/import-saved", page);
        Assert.Contains("Import this one", page);
        Assert.Contains("Import from another file…", page);
        Assert.DoesNotContain("Import full backup…", page);
    }

    private static BackupController NewController(string dir) => new(
        new FakeSettingsService(Path.Combine(dir, "appsettings.user.json")),
        new MemoryService(Path.Combine(dir, "memories.json")),
        NullLogger<BackupController>.Instance);

    private static string NewTempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"ywc-backuplist-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static string RepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "Yaesu_Web_Control.csproj"))) return dir.FullName;
        throw new DirectoryNotFoundException($"No Yaesu_Web_Control.csproj above {AppContext.BaseDirectory}.");
    }

    private sealed class FakeSettingsService : ISettingsService
    {
        private readonly string _path;
        public FakeSettingsService(string path) => _path = path;
        public bool IsFirstRun => false;
        public string GetSettingsFilePath() => _path;
        public ApplicationSettings GetCachedSettings() => new();
        public Task<ApplicationSettings> GetSettingsAsync() => Task.FromResult(new ApplicationSettings());
        public Task SaveSettingsAsync(ApplicationSettings settings) => Task.CompletedTask;
        public void InvalidateCache() { }
        public void Dispose() { }
    }
}
