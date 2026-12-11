using System;
using System.IO;
using System.Linq;
using PluginManager.Catalogs;
using PluginManager.Platform;

namespace PluginManager.Apps
{
    /// <summary>An app's files: its exe under the apps folder, a Start-menu shortcut and an optional Startup shortcut,
    /// both named after the catalog folder so a language change never leaves a stale one.</summary>
    public static class AppOps
    {
        public static string ExePath(AppLocations loc, CatalogApp app)
        {
            return Path.Combine(loc.AppsDir, app.Folder, app.Asset);
        }

        public static string StartMenuLink(AppLocations loc, CatalogApp app)
        {
            return Path.Combine(loc.StartMenuDir, app.Folder + ".lnk");
        }

        public static string StartupLink(AppLocations loc, CatalogApp app)
        {
            return Path.Combine(loc.StartupDir, app.Folder + ".lnk");
        }

        /// <summary>Null when the exe is missing. A process started from a copy that an update renamed afterwards
        /// still reports the exe's own path; so an old copy that cleanup left (it still runs) means the copy that
        /// runs is the old version.</summary>
        public static InstalledApp Scan(AppLocations loc, CatalogApp app, IProcesses processes, Func<string, string> readVersion)
        {
            string exe = ExePath(loc, app);
            if (!File.Exists(exe)) return null;
            bool running = processes.MainModulePaths(Path.GetFileNameWithoutExtension(app.Asset))
                .Any(p => string.Equals(p, exe, StringComparison.OrdinalIgnoreCase) || IsOldCopyOf(p, exe));
            return new InstalledApp
            {
                ExePath = exe,
                Version = readVersion(exe),
                Running = running,
                RestartPending = running && OldCopies(exe).Length > 0,
                StartWithWindows = File.Exists(StartupLink(loc, app))
            };
        }

        /// <summary>Moves a downloaded (and checked) exe into place. A running exe can be renamed but not overwritten,
        /// so the installed one is renamed aside first (.old, or .old2, .old3… while an older copy still runs from
        /// .old); the running copy keeps working and the new one starts next time. On failure the installed exe stays
        /// as it was.</summary>
        public static void Place(string downloadedExe, string exePath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(exePath));
            if (!File.Exists(exePath))
            {
                File.Move(downloadedExe, exePath);
                return;
            }
            CleanupOld(exePath);
            string old = exePath + ".old";
            for (int n = 2; File.Exists(old); n++) old = exePath + ".old" + n;
            File.Move(exePath, old);
            try
            {
                File.Move(downloadedExe, exePath);
            }
            catch
            {
                File.Move(old, exePath);
                throw;
            }
        }

        /// <summary>Deletes the old copies updates left; one that still runs stays. Never throws.</summary>
        public static void CleanupOld(string exePath)
        {
            foreach (string old in OldCopies(exePath))
            {
                try { File.Delete(old); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        /// <summary>The copies updates renamed aside: LobbyBuddy.exe.old, LobbyBuddy.exe.old2, …</summary>
        public static string[] OldCopies(string exePath)
        {
            try
            {
                string dir = Path.GetDirectoryName(exePath);
                if (!Directory.Exists(dir)) return new string[0];
                return Directory.GetFiles(dir, Path.GetFileName(exePath) + ".old*").Where(p => IsOldCopyOf(p, exePath)).ToArray();
            }
            catch (IOException) { return new string[0]; }
            catch (UnauthorizedAccessException) { return new string[0]; }
        }

        private static bool IsOldCopyOf(string path, string exePath)
        {
            string prefix = exePath + ".old";
            if (path == null || !path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;
            return path.Substring(prefix.Length).All(char.IsDigit);
        }

        public static void CreateStartMenuShortcut(AppLocations loc, CatalogApp app, IShortcuts shortcuts)
        {
            Directory.CreateDirectory(loc.StartMenuDir);
            shortcuts.Create(StartMenuLink(loc, app), ExePath(loc, app), app.NameFor("en"));
        }

        public static void SetStartWithWindows(AppLocations loc, CatalogApp app, IShortcuts shortcuts, bool on)
        {
            string link = StartupLink(loc, app);
            if (on)
            {
                Directory.CreateDirectory(loc.StartupDir);
                shortcuts.Create(link, ExePath(loc, app), app.NameFor("en"));
            }
            else if (File.Exists(link))
            {
                File.Delete(link);
            }
        }

        /// <summary>Sends the program folder and both shortcuts to the Recycle Bin. The app's own settings stay.</summary>
        public static void Remove(AppLocations loc, CatalogApp app, IRecycleBin bin)
        {
            string folder = Path.GetDirectoryName(ExePath(loc, app));
            if (Directory.Exists(folder)) bin.Send(folder);
            foreach (string link in new[] { StartMenuLink(loc, app), StartupLink(loc, app) })
                if (File.Exists(link)) bin.Send(link);
        }
    }
}
