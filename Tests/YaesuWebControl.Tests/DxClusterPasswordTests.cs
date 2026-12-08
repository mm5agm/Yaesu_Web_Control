using System.IO.Compression;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using RadioWebControl.Core.Services;
using Yaesu_Web_Control.Controllers;
using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Services;

namespace YaesuWebControl.Tests;

/// <summary>
/// DX cluster password handling: prompt detection, separate credential store,
/// one-time migration out of appsettings.user.json, exclusion from exports,
/// full backups and HTML responses, and preservation across backup imports.
/// </summary>
public class DxClusterPasswordTests
{
    [Theory]
    [InlineData("password:")]
    [InlineData("Password: ")]
    [InlineData("Please enter your password:")]
    [InlineData("Enter password")]
    [InlineData("password?")]
    public void Password_prompts_are_seen(string line)
        => Assert.True(DxClusterService.IsPasswordPrompt(line));

    [Theory]
    [InlineData("login:")]
    [InlineData("Please enter your call:")]
    [InlineData("DX de G4ABC:     14025.0  K1ABC        forgot my password again, sorry   1234Z")]
    [InlineData("")]
    public void Other_lines_are_not(string line)
        => Assert.False(DxClusterService.IsPasswordPrompt(line));

    [Fact]
    public void Settings_page_never_embeds_saved_password_and_offers_replace_and_clear()
    {
        var page = File.ReadAllText(Path.Combine(RepoRoot(), "Pages/Settings.cshtml"));
        Assert.DoesNotContain("Settings.DxClusterPassword", page);
        Assert.Contains("DxClusterPasswordInput", page);
        Assert.Contains("value=\"\"", page);
        Assert.Contains("Model.DxClusterHasPassword", page);
        Assert.Contains("ClearDxClusterPassword", page);

        var model = File.ReadAllText(Path.Combine(RepoRoot(), "Pages/Settings.cshtml.cs"));
        Assert.Contains("_dxClusterCredentials.ClearPassword()", model);
        Assert.Contains("_dxClusterCredentials.SavePassword(DxClusterPasswordInput)", model);
    }

    [Fact]
    public void ApplicationSettings_json_never_contains_dx_cluster_password()
    {
        var json = JsonSerializer.Serialize(new ApplicationSettings());
        Assert.DoesNotContain("DxClusterPassword", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Store_save_reload_and_clear_roundtrip()
    {
        var dir = NewTempDir();
        try
        {
            var path = Path.Combine(dir, DxClusterCredentialsStore.FileName);
            var store = new DxClusterCredentialsStore(path);

            Assert.False(store.HasPassword());
            Assert.Equal("", store.LoadPassword());

            store.SavePassword("  secret-pass  ");
            Assert.True(store.HasPassword());
            Assert.Equal("secret-pass", store.LoadPassword());
            Assert.True(File.Exists(path));

            // Fresh instance reads from disk.
            var reloaded = new DxClusterCredentialsStore(path);
            Assert.True(reloaded.HasPassword());
            Assert.Equal("secret-pass", reloaded.LoadPassword());

            reloaded.ClearPassword();
            Assert.False(reloaded.HasPassword());
            Assert.Equal("", reloaded.LoadPassword());
            Assert.False(File.Exists(path));
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public void Migration_moves_legacy_password_once_and_strips_it_from_settings_file()
    {
        var dir = NewTempDir();
        try
        {
            var settingsPath = Path.Combine(dir, "appsettings.user.json");
            var credPath = Path.Combine(dir, DxClusterCredentialsStore.FileName);
            File.WriteAllText(settingsPath, """
                {
                  "SerialPort": "COM5",
                  "DxClusterHost": "dxc.example.org",
                  "DxClusterPassword": "  my-cluster-secret  ",
                  "HttpPort": 8080
                }
                """);

            var store = new DxClusterCredentialsStore(credPath);
            Assert.True(store.MigrateFromSettingsFile(settingsPath, out var err));
            Assert.Null(err);
            Assert.Equal("my-cluster-secret", store.LoadPassword());

            var updatedJson = File.ReadAllText(settingsPath);
            Assert.DoesNotContain("DxClusterPassword", updatedJson);
            Assert.DoesNotContain("my-cluster-secret", updatedJson);
            using var doc = JsonDocument.Parse(updatedJson);
            Assert.Equal("COM5", doc.RootElement.GetProperty("SerialPort").GetString());
            Assert.Equal("dxc.example.org", doc.RootElement.GetProperty("DxClusterHost").GetString());
            Assert.Equal(8080, doc.RootElement.GetProperty("HttpPort").GetInt32());

            // Second run is a no-op.
            Assert.False(store.MigrateFromSettingsFile(settingsPath, out err));
            Assert.Null(err);
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public void Migration_does_not_overwrite_existing_store_password_and_skips_missing_file()
    {
        var dir = NewTempDir();
        try
        {
            var settingsPath = Path.Combine(dir, "appsettings.user.json");
            var credPath = Path.Combine(dir, DxClusterCredentialsStore.FileName);
            var store = new DxClusterCredentialsStore(credPath);

            // Missing settings file: no-op, does not create file (preserves IsFirstRun).
            Assert.False(store.MigrateFromSettingsFile(settingsPath, out var err));
            Assert.Null(err);
            Assert.False(File.Exists(settingsPath));

            // Pre-existing password in store must not be overwritten by legacy settings file.
            store.SavePassword("current-secret");
            File.WriteAllText(settingsPath, """{"DxClusterPassword": "older-secret", "HttpPort": 8080}""");

            Assert.True(store.MigrateFromSettingsFile(settingsPath, out err));
            Assert.Null(err);
            Assert.Equal("current-secret", store.LoadPassword());
            Assert.DoesNotContain("DxClusterPassword", File.ReadAllText(settingsPath));
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public async Task SettingsBackup_export_excludes_password_and_import_preserves_saved_password()
    {
        var dir = NewTempDir();
        try
        {
            var settingsPath = Path.Combine(dir, "appsettings.user.json");
            var credPath = Path.Combine(dir, DxClusterCredentialsStore.FileName);
            File.WriteAllText(settingsPath, JsonSerializer.Serialize(new ApplicationSettings { SerialPort = "COM4" }));

            var store = new DxClusterCredentialsStore(credPath);
            store.SavePassword("keep-me-secret");

            var settingsSvc = new FakeSettingsService(settingsPath);
            var controller = new SettingsBackupController(settingsSvc, NullLogger<SettingsBackupController>.Instance, store);

            // Export never contains the password.
            var exportResult = Assert.IsType<FileContentResult>(await controller.Export());
            var exportedText = Encoding.UTF8.GetString(exportResult.FileContents);
            Assert.DoesNotContain("keep-me-secret", exportedText);
            Assert.DoesNotContain("DxClusterPassword", exportedText);

            // Importing a settings file without a password preserves the saved one.
            var uploadJson = """{"SerialPort": "COM9", "HttpPort": 8081}""";
            var formFile = MakeFormFile("settings.json", uploadJson);
            var importResult = Assert.IsType<OkObjectResult>(await controller.Import(formFile));
            Assert.NotNull(importResult.Value);
            Assert.Equal("keep-me-secret", store.LoadPassword());

            // Importing a legacy settings file that still carries DxClusterPassword strips it
            // from appsettings.user.json and preserves the existing saved password.
            var legacyUpload = """{"SerialPort": "COM7", "DxClusterPassword": "old-backup-secret"}""";
            var legacyResult = Assert.IsType<OkObjectResult>(await controller.Import(MakeFormFile("legacy.json", legacyUpload)));
            Assert.NotNull(legacyResult.Value);
            Assert.Equal("keep-me-secret", store.LoadPassword());
            Assert.DoesNotContain("old-backup-secret", File.ReadAllText(settingsPath));
            Assert.DoesNotContain("DxClusterPassword", File.ReadAllText(settingsPath));
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public void FullBackup_zip_excludes_credential_file_and_password()
    {
        var dir = NewTempDir();
        try
        {
            var settingsPath = Path.Combine(dir, "appsettings.user.json");
            var credPath = Path.Combine(dir, DxClusterCredentialsStore.FileName);
            File.WriteAllText(settingsPath, JsonSerializer.Serialize(new ApplicationSettings { SerialPort = "COM4" }));

            var store = new DxClusterCredentialsStore(credPath);
            store.SavePassword("super-secret-zip-test");

            var settingsSvc = new FakeSettingsService(settingsPath);
            var memSvc = new MemoryService(Path.Combine(dir, "memories.json"));
            var controller = new BackupController(settingsSvc, memSvc, NullLogger<BackupController>.Instance, store);

            var saveResult = Assert.IsType<OkObjectResult>(controller.Save());
            var backupsDir = Path.Combine(dir, "Backups");
            var zipPath = Assert.Single(Directory.GetFiles(backupsDir, "ywc-backup-*.zip"));

            using var zip = ZipFile.OpenRead(zipPath);
            Assert.DoesNotContain(zip.Entries, e => e.Name.Equals(DxClusterCredentialsStore.FileName, StringComparison.OrdinalIgnoreCase));
            var settingsEntry = Assert.Single(zip.Entries, e => e.Name.Equals("appsettings.user.json", StringComparison.OrdinalIgnoreCase));
            using var reader = new StreamReader(settingsEntry.Open());
            var content = reader.ReadToEnd();
            Assert.DoesNotContain("super-secret-zip-test", content);
            Assert.DoesNotContain("DxClusterPassword", content);
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    private static IFormFile MakeFormFile(string name, string content)
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, "file", name);
    }

    private static string NewTempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"ywc-dxcred-{Guid.NewGuid():N}");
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
