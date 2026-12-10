using System.Collections.Generic;
using System.IO;
using System.Reflection;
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

        public static AppServices Real(Options options)
        {
            var http = new HttpClientHttp();
            bool local = !string.IsNullOrEmpty(options.ReleaseDir);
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
                AutoStart = AutoStart.ShouldManage(options.NoSelfInstall, AutoStart.IsElevated()) ? AutoStart.ForThisUser() : null
            };
        }
    }
}
