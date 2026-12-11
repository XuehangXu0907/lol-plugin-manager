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

        /// <summary>Null when the exe is missing.</summary>
        public static InstalledApp Scan(AppLocations loc, CatalogApp app, IProcesses processes, Func<string, string> readVersion)
        {
            string exe = ExePath(loc, app);
            if (!File.Exists(exe)) return null;
            string old = exe + ".old";
            bool running = processes.MainModulePaths(Path.GetFileNameWithoutExtension(app.Asset))
                .Any(p => string.Equals(p, exe, StringComparison.OrdinalIgnoreCase) || string.Equals(p, old, StringComparison.OrdinalIgnoreCase));
            return new InstalledApp
            {
                ExePath = exe,
                Version = readVersion(exe),
                Running = running,
                StartWithWindows = File.Exists(StartupLink(loc, app))
            };
        }

        /// <summary>Moves a downloaded (and checked) exe into place. A running exe can be renamed but not overwritten,
        /// so the installed one becomes .old first; the running copy keeps working and the new one starts next time.
        /// On failure the installed exe stays as it was.</summary>
        public static void Place(string downloadedExe, string exePath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(exePath));
            if (!File.Exists(exePath))
            {
                File.Move(downloadedExe, exePath);
                return;
            }
            string old = exePath + ".old";
            // Throws while the copy that ran before the last update still runs from it: the next check retries.
            if (File.Exists(old)) File.Delete(old);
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

        /// <summary>Deletes the .old copy an update left; it stays while it still runs. Never throws.</summary>
        public static void CleanupOld(string exePath)
        {
            try
            {
                string old = exePath + ".old";
                if (File.Exists(old)) File.Delete(old);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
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
