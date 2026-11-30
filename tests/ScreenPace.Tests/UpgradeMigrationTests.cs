using Microsoft.Win32;
using ScreenPace.Services;
using Xunit;

namespace ScreenPace.Tests;

public sealed class UpgradeMigrationTests : IDisposable
{
    private readonly string _data = Directory.CreateTempSubdirectory("ScreenPace-upgrade-").FullName;
    private readonly string _registryPath = $@"Software\ScreenPace.Tests\{Guid.NewGuid():N}";
    private string Legacy => Path.Combine(_data, "HzSwitcher");
    private string Destination => Path.Combine(_data, "ScreenPace");

    [Fact]
    public void FreshInstallChoosesScreenPaceFolder()
    {
        var result = UpgradeMigration.MigrateDataFolder(_data);

        Assert.Equal(Destination, result.Folder);
        Assert.Null(result.Message);
        Assert.False(Directory.Exists(Legacy));
    }

    [Fact]
    public void UpgradeCopiesContentsAndKeepsExistingDataOnLaterLaunches()
    {
        Directory.CreateDirectory(Path.Combine(Legacy, "nested"));
        const string settings = """{"MonitorBrightness":{"monitor":42}}""";
        File.WriteAllText(Path.Combine(Legacy, "settings.json"), settings);
        File.WriteAllText(Path.Combine(Legacy, "nested", "backup.txt"), "backup");

        var result = UpgradeMigration.MigrateDataFolder(_data);

        Assert.Equal(Destination, result.Folder);
        Assert.Equal(settings, File.ReadAllText(Path.Combine(Legacy, "settings.json")));
        Assert.Equal(settings, File.ReadAllText(Path.Combine(Destination, "settings.json")));
        Assert.Equal("backup", File.ReadAllText(Path.Combine(Destination, "nested", "backup.txt")));

        File.WriteAllText(Path.Combine(Destination, "settings.json"), "{}");
        Assert.Null(UpgradeMigration.MigrateDataFolder(_data).Message);
        Assert.Equal("{}", File.ReadAllText(Path.Combine(Destination, "settings.json")));
    }

    [Fact]
    public void ExistingLogOnlyFolderReceivesLegacySettings()
    {
        Directory.CreateDirectory(Legacy);
        Directory.CreateDirectory(Destination);
        File.WriteAllText(Path.Combine(Legacy, "settings.json"), """{"MonitorBrightness":{"monitor":42}}""");
        string log = Path.Combine(Destination, "log.txt");
        File.WriteAllText(log, "new log");

        Assert.Equal(Destination, UpgradeMigration.MigrateDataFolder(_data).Folder);
        Assert.True(File.Exists(Path.Combine(Destination, "settings.json")));
        Assert.Equal("new log", File.ReadAllText(log));
        Assert.Empty(Directory.GetDirectories(_data, "ScreenPace.migration-*"));
    }

    [Fact]
    public void FailedCopyFallsBackAndCanBeRetried()
    {
        Directory.CreateDirectory(Legacy);
        string settings = Path.Combine(Legacy, "settings.json");
        File.WriteAllText(settings, "{}");
        using (File.Open(settings, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            var result = UpgradeMigration.MigrateDataFolder(_data);

            Assert.Equal(Legacy, result.Folder);
            Assert.NotNull(result.Message);
            Assert.False(Directory.Exists(Destination));
            Assert.Empty(Directory.GetDirectories(_data, "ScreenPace.migration-*"));
        }

        Assert.Equal(Destination, UpgradeMigration.MigrateDataFolder(_data).Folder);
        Assert.Equal("{}", File.ReadAllText(Path.Combine(Destination, "settings.json")));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" --minimized")]
    public void StartupMigrationPreservesLaunchMode(string arguments)
    {
        using var key = Registry.CurrentUser.CreateSubKey(_registryPath);
        const string executable = @"C:\New Location\ScreenPace.exe";
        key.SetValue("HzSwitcher", $"\"C:\\Old Location\\HzSwitcher.exe\"{arguments}");

        Assert.True(UpgradeMigration.MigrateStartup(key, executable));
        Assert.Equal($"\"{executable}\"{arguments}", key.GetValue("ScreenPace"));
        Assert.Null(key.GetValue("HzSwitcher"));
        Assert.False(UpgradeMigration.MigrateStartup(key, executable));
    }

    [Fact]
    public void ExistingScreenPaceStartupEntryTakesPrecedence()
    {
        using var key = Registry.CurrentUser.CreateSubKey(_registryPath);
        key.SetValue("HzSwitcher", "old.exe --minimized");
        key.SetValue("ScreenPace", "custom.exe");

        Assert.True(UpgradeMigration.MigrateStartup(key, "new.exe"));
        Assert.Equal("custom.exe", key.GetValue("ScreenPace"));
        Assert.Null(key.GetValue("HzSwitcher"));
    }

    [Fact]
    public void FailedRegistryWriteLeavesLegacyStartupEntry()
    {
        using (var writable = Registry.CurrentUser.CreateSubKey(_registryPath))
        {
            writable.SetValue("HzSwitcher", "old.exe --minimized");
        }

        using var readOnly = Registry.CurrentUser.OpenSubKey(_registryPath);
        Assert.Throws<UnauthorizedAccessException>(() => UpgradeMigration.MigrateStartup(readOnly, "new.exe"));
        Assert.Equal("old.exe --minimized", readOnly.GetValue("HzSwitcher"));
        Assert.Null(readOnly.GetValue("ScreenPace"));
    }

    public void Dispose()
    {
        Directory.Delete(_data, recursive: true);
        Registry.CurrentUser.DeleteSubKeyTree(_registryPath, throwOnMissingSubKey: false);
    }
}
