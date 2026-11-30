using System.Security;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace ScreenPace.Services;

internal static class UpgradeMigration
{
    internal const string LegacyMutexName = @"Local\HzSwitcher.SingleInstance";
    internal const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    internal const string RunName = "ScreenPace";
    internal const string LegacyRunName = "HzSwitcher";

    internal static void Run(string appData, string executablePath)
    {
        var (folder, message) = MigrateDataFolder(appData);
        Log.Dir = folder;
        if (message != null)
        {
            Log.Write(message);
        }
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            if (key != null && MigrateStartup(key, executablePath))
            {
                Log.Write("Migrated Start with Windows from HzSwitcher.");
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or SecurityException)
        {
            Log.Write("Start with Windows migration failed: " + error.Message);
        }
    }

    internal static (string Folder, string Message) MigrateDataFolder(string appData)
    {
        string legacy = Path.Combine(appData, LegacyRunName);
        string destination = Path.Combine(appData, RunName);
        string legacySettings = Path.Combine(legacy, "settings.json");
        if (!Directory.Exists(legacy))
        {
            return (destination, null);
        }

        bool destinationExists = Directory.Exists(destination);
        string destinationSettings = Path.Combine(destination, "settings.json");
        if (destinationExists && (File.Exists(destinationSettings) || !File.Exists(legacySettings)))
        {
            return (destination, null);
        }

        // Publish only after the full copy succeeds, so a retry never sees a partial upgrade.
        string staging = Path.Combine(appData, $"ScreenPace.migration-{Guid.NewGuid():N}");
        try
        {
            if (destinationExists)
            {
                // An earlier launch can create a log before any settings are saved.
                // Keep the existing directory intact and publish just the missing settings.
                Directory.CreateDirectory(staging);
                string stagedSettings = Path.Combine(staging, "settings.json");
                File.Copy(legacySettings, stagedSettings);
                File.Move(stagedSettings, destinationSettings);
                Directory.Delete(staging, recursive: true);
            }
            else
            {
                CopyFolder(new DirectoryInfo(legacy), staging);
                Directory.Move(staging, destination);
            }
            return (destination, "Migrated data from HzSwitcher.");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            string folder = File.Exists(destinationSettings) ? destination : legacy;
            string message = "Could not migrate the HzSwitcher folder: " + error.Message;
            try
            {
                if (Directory.Exists(staging))
                {
                    Directory.Delete(staging, recursive: true);
                }
            }
            catch (Exception cleanupError) when (cleanupError is IOException or UnauthorizedAccessException)
            {
                message += " Could not remove temporary folder: " + cleanupError.Message;
            }

            return (folder, message);
        }
    }

    private static void CopyFolder(DirectoryInfo source, string destination)
    {
        if (source.Attributes.HasFlag(FileAttributes.ReparsePoint))
        {
            throw new IOException("The migration source contains a linked folder.");
        }

        Directory.CreateDirectory(destination);
        foreach (FileInfo file in source.EnumerateFiles())
        {
            if (file.Attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                throw new IOException("The migration source contains a linked file.");
            }

            file.CopyTo(Path.Combine(destination, file.Name));
        }

        foreach (DirectoryInfo folder in source.EnumerateDirectories())
        {
            CopyFolder(folder, Path.Combine(destination, folder.Name));
        }
    }

    internal static bool MigrateStartup(RegistryKey key, string executablePath)
    {
        if (key.GetValue(LegacyRunName) is not string legacyCommand || string.IsNullOrWhiteSpace(legacyCommand))
        {
            return false;
        }

        if (key.GetValue(RunName) == null)
        {
            bool minimized = Regex.IsMatch(legacyCommand, @"\s--minimized\s*$", RegexOptions.IgnoreCase);
            string command = $"\"{executablePath}\"";
            if (minimized)
            {
                command += " --minimized";
            }

            key.SetValue(RunName, command, RegistryValueKind.String);
        }

        key.DeleteValue(LegacyRunName, throwOnMissingValue: false);
        return true;
    }
}
