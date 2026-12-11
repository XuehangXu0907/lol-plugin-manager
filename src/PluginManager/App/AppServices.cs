using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using PluginManager.Apps;
using PluginManager.Pengu;
using PluginManager.Platform;
using PluginManager.Releases;

namespace PluginManager.App
{
    /// <summary>Everything the controller touches outside its own memory, so tests can replace it.</summary>
    public class AppServices
    {
        public IRegistry Registry { get; set; }
        public IProcesses Processes { get; set; }
        public IHttp Http { get; set; }
        public IRecycleBin RecycleBin { get; set; }
        public IReleaseSource Releases { get; set; }

        /// <summary>Source for the manager's own releases; null means no self-update check.</summary>
        public IReleaseSource ManagerReleases { get; set; }

        public IList<string> UsualPenguDirs { get; set; }
        public string SelfExePath { get; set; }
        public string WorkDir { get; set; }
        public string SettingsPath { get; set; }

        /// <summary>Startup shortcut and background process; null in tests and under test flags.</summary>
        public AutoStart AutoStart { get; set; }

        /// <summary>Renames 1.0.0's shortcuts; null whenever AutoStart is null.</summary>
        public ShortcutMigration ShortcutMigration { get; set; }

        public IShortcuts Shortcuts { get; set; }

        /// <summary>Where apps and their shortcuts go.</summary>
        public AppLocations Apps { get; set; }

        /// <summary>An installed app's version from its exe; null when unreadable.</summary>
        public Func<string, string> ReadExeVersion { get; set; }

        public static AppServices Real(Options options)
        {
            var http = new HttpClientHttp();
            bool local = !string.IsNullOrEmpty(options.ReleaseDir);
            bool manage = AutoStart.ShouldManage(options.NoSelfInstall, AutoStart.IsElevated());
            return new AppServices
            {
                Registry = new WindowsRegistry(),
                Processes = new WindowsProcesses(),
                Http = http,
                RecycleBin = new WindowsRecycleBin(),
                Releases = local ? (IReleaseSource)new LocalReleaseSource(options.ReleaseDir) : new GitHubReleaseSource(http),
                ManagerReleases = local ? null : new GitHubReleaseSource(http),
                UsualPenguDirs = PenguLocator.DefaultUsualDirs(),
                SelfExePath = Assembly.GetExecutingAssembly().Location,
                WorkDir = Path.Combine(Path.GetTempPath(), "lol-plugin-manager"),
                SettingsPath = Settings.DefaultPath(),
                AutoStart = manage ? AutoStart.ForThisUser() : null,
                ShortcutMigration = manage ? ShortcutMigration.ForThisUser() : null,
                Shortcuts = new WindowsShortcuts(),
                Apps = AppLocationsFor(options),
                ReadExeVersion = ExeVersion.Read
            };
        }

        // --apps-dir keeps a test run's apps and shortcuts in one folder, away from the real Start menu.
        private static AppLocations AppLocationsFor(Options options)
        {
            if (!string.IsNullOrEmpty(options.AppsDir))
                return new AppLocations
                {
                    AppsDir = options.AppsDir,
                    StartMenuDir = Path.Combine(options.AppsDir, "StartMenu"),
                    StartupDir = Path.Combine(options.AppsDir, "Startup")
                };
            return new AppLocations
            {
                AppsDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs"),
                StartMenuDir = Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                StartupDir = Environment.GetFolderPath(Environment.SpecialFolder.Startup)
            };
        }
    }
}
