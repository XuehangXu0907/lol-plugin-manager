using System;
using System.Collections.Generic;
using System.IO;
using PluginManager.Platform;

namespace PluginManager.App
{
    /// <summary>
    /// Renames our shortcuts to the current product name: 1.0.0 made "插件管家.lnk" or "LoL Plugin Manager.lnk".
    /// A shortcut is ours only when its target is the installed exe; anything else, or one we cannot read, is left alone.
    /// </summary>
    public sealed class ShortcutMigration
    {
        private readonly IShortcuts _shortcuts;
        private readonly string _installedExe;
        private readonly string _desktopDir;
        private readonly string _programsDir;
        private readonly string _startupDir;

        public ShortcutMigration(IShortcuts shortcuts, string installedExe, string desktopDir, string programsDir, string startupDir)
        {
            _shortcuts = shortcuts;
            _installedExe = installedExe;
            _desktopDir = desktopDir;
            _programsDir = programsDir;
            _startupDir = startupDir;
        }

        public static ShortcutMigration ForThisUser()
        {
            return new ShortcutMigration(new WindowsShortcuts(), SelfInstall.InstalledExePath(),
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                Environment.GetFolderPath(Environment.SpecialFolder.Startup));
        }

        /// <summary>Desktop and Start menu get a Leagueforge.lnk in place of the old one; AutoStart rewrites Startup's.</summary>
        public void Run()
        {
            string name = AppInfo.ProductName + ".lnk";
            int migrated = Migrate(_shortcuts, _installedExe, _desktopDir, name, recreate: true).Count
                + Migrate(_shortcuts, _installedExe, _programsDir, name, recreate: true).Count
                + Migrate(_shortcuts, _installedExe, _startupDir, AutoStart.ShortcutName, recreate: false).Count;
            // Old shortcuts mean this exe replaced 1.0.0's in place: the shell may still cache its blank icon.
            if (migrated > 0) _shortcuts.RefreshIcon(_installedExe);
        }

        /// <summary>
        /// Deletes every shortcut in <paramref name="folder"/> that points at <paramref name="installedExe"/> and is not
        /// named <paramref name="newFileName"/>; with <paramref name="recreate"/>, puts the new one in their place when
        /// it is missing. Returns the deleted paths.
        /// </summary>
        public static IList<string> Migrate(IShortcuts shortcuts, string installedExe, string folder, string newFileName, bool recreate)
        {
            var deleted = new List<string>();
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return deleted;
            string target = Path.GetFullPath(installedExe);
            foreach (string link in Directory.GetFiles(folder, "*.lnk"))
            {
                if (string.Equals(Path.GetFileName(link), newFileName, StringComparison.OrdinalIgnoreCase)) continue;
                string linkTarget = shortcuts.ReadTarget(link);
                if (string.IsNullOrEmpty(linkTarget)) continue;
                if (!string.Equals(SafeFullPath(linkTarget), target, StringComparison.OrdinalIgnoreCase)) continue;
                try
                {
                    File.Delete(link);
                    deleted.Add(link);
                    Log.Info("Removed the old shortcut " + link + ".");
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    Log.Error("Could not remove the old shortcut " + link + ".", ex);
                }
            }
            string newLink = Path.Combine(folder, newFileName);
            if (recreate && deleted.Count > 0 && !File.Exists(newLink))
            {
                shortcuts.Create(newLink, installedExe, AppInfo.ProductName);
                Log.Info("Created " + newLink + ".");
            }
            return deleted;
        }

        private static string SafeFullPath(string path)
        {
            try { return Path.GetFullPath(path); }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException) { return path; }
        }
    }
}
