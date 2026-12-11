using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;
using PluginManager.App;
using PluginManager.Core;
using PluginManager.Apps;
using PluginManager.Catalogs;
using PluginManager.Model;
using PluginManager.Pengu;
using PluginManager.Platform;
using PluginManager.Releases;
using PluginManager.Tests.Fakes;
using Xunit;

namespace PluginManager.Tests.App
{
    public class ControllerTests
    {
        private const string ApiUrl = "https://api.github.com/repos/XuehangXu0907/lobby-buddy/releases/latest";
        private const string SelfApiUrl = "https://api.github.com/repos/" + AppInfo.Repo + "/releases/latest";

        private class Env : IDisposable
        {
            public TempDir Dir = new TempDir();
            public FakeRegistry Registry = new FakeRegistry();
            public FakeProcesses Processes = new FakeProcesses();
            public FakeHttp Http = new FakeHttp();
            public FakeRecycleBin Bin = new FakeRecycleBin();
            public string PenguDir;
            public string PluginsDir;
            public string ReleaseDir;
            public Options Options = new Options();
            public AppServices Services;
            public string AppsDir;
            public FakeShortcuts Shortcuts = new FakeShortcuts { WriteFiles = true };

            public Env(bool withPengu = true, bool localReleases = true)
            {
                ReleaseDir = Dir.Sub("releases");
                if (withPengu)
                {
                    PenguDir = Dir.Sub("Pengu Loader");
                    File.WriteAllText(Path.Combine(PenguDir, "core.dll"), "");
                    PluginsDir = Path.Combine(PenguDir, "plugins");
                    Options.PenguDir = PenguDir;
                }
                // The IFEO value points away from the fake folder (and from any real one) so it is never "activated".
                Registry.Set(Hive.LocalMachine, PenguStatus.IfeoKey, "Debugger", "rundll32 \"X:\\NoSuch\\Pengu Loader\\core.dll\", #6000");
                Services = new AppServices
                {
                    Registry = Registry,
                    Processes = Processes,
                    Http = Http,
                    RecycleBin = Bin,
                    Releases = localReleases ? (IReleaseSource)new LocalReleaseSource(ReleaseDir) : new GitHubReleaseSource(Http),
                    ManagerReleases = null,
                    UsualPenguDirs = new List<string>(),
                    SelfExePath = Path.Combine(Dir.Path, "PluginManager.exe"),
                    WorkDir = Path.Combine(Dir.Path, "work"),
                    SettingsPath = Path.Combine(Dir.Path, "settings", "settings.json"),
                    Shortcuts = Shortcuts,
                    // Fake app exes hold their version as text.
                    ReadExeVersion = p => File.Exists(p) ? File.ReadAllText(p) : null
                };
                AppsDir = Path.Combine(Dir.Path, "apps");
                Services.Apps = new AppLocations
                {
                    AppsDir = AppsDir,
                    StartMenuDir = Path.Combine(AppsDir, "StartMenu"),
                    StartupDir = Path.Combine(AppsDir, "Startup")
                };
            }

            public string AppExe { get { return Path.Combine(AppsDir, "Lobby Buddy", "LobbyBuddy.exe"); } }

            public void AppRelease(string version)
            {
                File.WriteAllText(Path.Combine(ReleaseDir, "LobbyBuddy-" + version + ".exe"), version);
            }

            public void InstallAppFile(string version)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(AppExe));
                File.WriteAllText(AppExe, version);
            }

            public void Dispose() { Dir.Dispose(); }

            public Controller Controller()
            {
                return new Controller(Services, Options);
            }

            public void InstalledRoomShuffle(string version)
            {
                string folder = Path.Combine(PluginsDir, "room-shuffle");
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder, "index.js"), "export const VERSION = '" + version + "'");
            }

            public void Release(string version)
            {
                ZipFixture.MakePluginZip(ReleaseDir, "lobby-buddy-v" + version + ".zip", "lobby-buddy", version);
            }
        }

        [Fact]
        public async Task LoadAsync_ShowsOutdatedRowFromLocalReleases()
        {
            using (var e = new Env())
            {
                e.InstalledRoomShuffle("1.3.0");
                e.Release("1.4.0");
                ViewState state = await e.Controller().LoadAsync();

                Assert.NotNull(state.Pengu);
                Assert.Equal(e.PenguDir, state.Pengu.Dir);
                Assert.Equal(e.PluginsDir, state.PluginsDir);
                PluginRow row = state.CatalogRows.Single();
                Assert.Equal(RowState.Outdated, row.State);
                Assert.True(row.FoundUnderOldName);
                Assert.True(row.CanUpdate);
                Assert.False(state.Offline);
                Assert.Null(state.ManagerUpdate);
            }
        }

        [Fact]
        public async Task LoadAsync_Offline_StillListsInstalledPlugins()
        {
            using (var e = new Env(localReleases: false))
            {
                e.Http.AllFail = true;
                e.InstalledRoomShuffle("1.3.0");
                ViewState state = await e.Controller().LoadAsync();

                Assert.True(state.Offline);
                Assert.True(state.UsedBuiltInCatalog);
                PluginRow row = state.CatalogRows.Single();
                Assert.Equal(RowState.Unknown, row.State);
                Assert.True(row.CanToggle);
            }
        }

        [Fact]
        public async Task LoadAsync_RateLimited_TreatedAsOffline()
        {
            using (var e = new Env(localReleases: false))
            {
                e.Http.FailWith[ApiUrl] = 403;
                ViewState state = await e.Controller().LoadAsync();
                Assert.True(state.Offline);
                Assert.Equal(RowState.Unknown, state.CatalogRows.Single().State);
            }
        }

        [Fact]
        public async Task LoadAsync_ManagerCheckFailureDoesNotSetOffline()
        {
            using (var e = new Env())
            {
                e.Release("1.4.0");
                e.Services.ManagerReleases = new GitHubReleaseSource(e.Http);
                e.Http.FailWith[SelfApiUrl] = 500;
                ViewState state = await e.Controller().LoadAsync();
                Assert.False(state.Offline);
                Assert.Null(state.ManagerUpdate);
            }
        }

        [Fact]
        public async Task LoadAsync_ManagerUpdateOnlyWhenNewer()
        {
            using (var e = new Env())
            {
                e.Release("1.4.0");
                e.Services.ManagerReleases = new GitHubReleaseSource(e.Http);
                e.Http.Strings[SelfApiUrl] = Release("v99.0.0");
                ViewState newer = await e.Controller().LoadAsync();
                Assert.NotNull(newer.ManagerUpdate);
                Assert.Equal("99.0.0", newer.ManagerUpdate.Version.ToString());

                e.Http.Strings[SelfApiUrl] = Release("v" + AppInfo.Version);
                ViewState same = await e.Controller().LoadAsync();
                Assert.Null(same.ManagerUpdate);
            }
        }

        private static string Release(string tag)
        {
            return "{\"tag_name\":\"" + tag + "\",\"assets\":[{\"name\":\"" + SelfUpdate.AssetName +
                "\",\"browser_download_url\":\"https://x/" + SelfUpdate.AssetName + "\"}]}";
        }

        [Fact]
        public async Task LoadAsync_NoPengu_NoPluginButtons()
        {
            using (var e = new Env(withPengu: false))
            {
                e.Release("1.4.0");
                ViewState state = await e.Controller().LoadAsync();
                Assert.Null(state.Pengu);
                Assert.Null(state.PluginsDir);
                Assert.All(state.CatalogRows.Concat(state.OtherRows), r =>
                {
                    Assert.False(r.CanInstall);
                    Assert.False(r.CanUpdate);
                    Assert.False(r.CanToggle);
                    Assert.False(r.CanRemove);
                });
            }
        }

        [Fact]
        public async Task LoadAsync_PenguDirOptionNotAPenguFolder_MeansNotFound()
        {
            using (var e = new Env())
            {
                e.Options.PenguDir = e.Dir.Sub("empty");
                ViewState state = await e.Controller().LoadAsync();
                Assert.Null(state.Pengu);
            }
        }

        [Fact]
        public async Task LoadAsync_PenguDirGivenWithoutValue_MeansNotFoundNotLocator()
        {
            using (var e = new Env())
            {
                // The locator would find this folder through the usual dirs; the bare flag must not fall back to it.
                e.Services.UsualPenguDirs = new List<string> { e.PenguDir };
                e.Options.PenguDir = null;
                e.Options.PenguDirGiven = true;
                ViewState state = await e.Controller().LoadAsync();
                Assert.Null(state.Pengu);
            }
        }

        [Fact]
        public async Task LoadAsync_UnreadablePluginsFolder_ShowsNoInstalledPlugins()
        {
            using (var e = new Env())
            {
                // A file where the plugins folder should be makes the scan fail with an IO error.
                File.WriteAllText(e.PluginsDir, "not a folder");
                e.Release("1.4.0");
                ViewState state = await e.Controller().LoadAsync();
                Assert.NotNull(state.Pengu);
                Assert.Empty(state.OtherRows);
                Assert.Null(state.CatalogRows.Single().Installed);
            }
        }

        [Fact]
        public async Task LoadAsync_RegistryRefusingTheStatusRead_StillShowsPenguAsOff()
        {
            using (var e = new Env())
            {
                e.Release("1.4.0");
                e.Registry.ThrowOnRead = new System.Security.SecurityException("Requested registry access is not allowed.");
                ViewState state = await e.Controller().LoadAsync();
                Assert.NotNull(state.Pengu);
                Assert.Equal(e.PenguDir, state.Pengu.Dir);
                Assert.False(state.Pengu.Activated);
                Assert.True(state.CatalogRows.Single().CanInstall);
            }
        }

        [Fact]
        public async Task PenguDirOptionWinsOverIfeo()
        {
            using (var e = new Env())
            {
                string other = e.Dir.Sub("Other Pengu");
                File.WriteAllText(Path.Combine(other, "core.dll"), "");
                e.Registry.Set(Hive.LocalMachine, PenguStatus.IfeoKey, "Debugger", "rundll32 \"" + other + "\\core.dll\", #6000");
                ViewState state = await e.Controller().LoadAsync();
                Assert.Equal(e.PenguDir, state.Pengu.Dir);
                Assert.False(state.Pengu.Activated);
            }
        }

        [Fact]
        public async Task UpdateAll_InstallsNewVersion()
        {
            using (var e = new Env())
            {
                e.InstalledRoomShuffle("1.3.0");
                e.Release("1.4.0");
                Controller c = e.Controller();
                await c.LoadAsync();
                await c.UpdateAllAsync();

                string text = File.ReadAllText(Path.Combine(e.PluginsDir, "lobby-buddy", "index.js"));
                Assert.Contains("1.4.0", text);
                Assert.False(Directory.Exists(Path.Combine(e.PluginsDir, "room-shuffle")));
                Assert.Empty(Directory.GetFiles(e.Services.WorkDir)); // the downloaded zip is removed
                ViewState after = await c.LoadAsync();
                Assert.Equal(RowState.Current, after.CatalogRows.Single().State);
            }
        }

        private static FakeBackgroundProcess WithAutoStart(Env e)
        {
            var process = new FakeBackgroundProcess();
            e.Services.AutoStart = new AutoStart(new FakeShortcuts(), e.Dir.Sub("Startup"), e.Services.SelfExePath, process);
            return process;
        }

        [Fact]
        public void EnsureAutoStart_FirstRun_SavesOnAndEnables()
        {
            using (var e = new Env())
            {
                FakeBackgroundProcess process = WithAutoStart(e);
                e.Controller().EnsureAutoStart();
                Assert.True(Settings.Load(e.Services.SettingsPath).AutoUpdate);
                Assert.Equal(new[] { "start" }, process.Calls);
            }
        }

        [Fact]
        public void EnsureAutoStart_MigratesShortcutsBeforeEnabling()
        {
            using (var e = new Env())
            {
                var shortcuts = new FakeShortcuts();
                string startup = e.Dir.Sub("Startup");
                string old = Path.Combine(startup, "LoL Plugin Manager.lnk");
                File.WriteAllText(old, "lnk");
                shortcuts.Targets[old] = e.Services.SelfExePath;
                e.Services.AutoStart = new AutoStart(shortcuts, startup, e.Services.SelfExePath, new FakeBackgroundProcess());
                e.Services.ShortcutMigration = new ShortcutMigration(shortcuts, e.Services.SelfExePath,
                    e.Dir.Sub("Desktop"), e.Dir.Sub("Programs Menu"), startup);

                e.Controller().EnsureAutoStart();

                Assert.False(File.Exists(old));
                Assert.Equal((Path.Combine(startup, "Leagueforge.lnk"), e.Services.SelfExePath), Assert.Single(shortcuts.Created));
                Assert.Equal("--background", Assert.Single(shortcuts.Arguments));
            }
        }

        [Fact]
        public void CheckClientReadsLeagueClientUx()
        {
            using (var e = new Env())
            {
                Assert.Equal(PluginManager.Pengu.ClientLoadState.NotRunning, e.Controller().CheckClient());
                e.Processes.Modules["LeagueClientUx"] = new ModuleList
                {
                    Running = true,
                    Readable = true,
                    Paths = new List<string> { @"C:\Riot Games\League of Legends\LeagueClientUx.exe", @"D:\Pengu Loader\core.dll" }
                };
                Assert.Equal(PluginManager.Pengu.ClientLoadState.Loaded, e.Controller().CheckClient());
                Assert.Equal(new[] { "LeagueClientUx", "LeagueClientUx" }, e.Processes.ModuleRequests);
            }
        }

        [Fact]
        public void MarkGuideDoneSavesTheSetting()
        {
            using (var e = new Env())
            {
                new Settings { AutoUpdate = false }.Save(e.Services.SettingsPath);
                Controller controller = e.Controller();
                Assert.Null(controller.GuideDone());
                controller.MarkGuideDone();
                Assert.True(controller.GuideDone());
                Settings saved = Settings.Load(e.Services.SettingsPath);
                Assert.True(saved.GuideDone);
                Assert.False(saved.AutoUpdate);
            }
        }

        [Fact]
        public void EnsureAutoStart_TurnedOff_Disables()
        {
            using (var e = new Env())
            {
                FakeBackgroundProcess process = WithAutoStart(e);
                new Settings { AutoUpdate = false }.Save(e.Services.SettingsPath);
                e.Controller().EnsureAutoStart();
                Assert.Equal(new[] { "stop" }, process.Calls);
                Assert.False(Settings.Load(e.Services.SettingsPath).AutoUpdate);
            }
        }

        [Fact]
        public void EnsureAutoStart_WithoutAutoStartService_DoesNothing()
        {
            using (var e = new Env())
            {
                e.Controller().EnsureAutoStart();
                Assert.False(File.Exists(e.Services.SettingsPath));
            }
        }

        [Fact]
        public void SetAutoUpdate_SavesAndSwitches()
        {
            using (var e = new Env())
            {
                FakeBackgroundProcess process = WithAutoStart(e);
                Controller c = e.Controller();
                c.SetAutoUpdate(false);
                Assert.False(Settings.Load(e.Services.SettingsPath).AutoUpdate);
                c.SetAutoUpdate(true);
                Assert.True(Settings.Load(e.Services.SettingsPath).AutoUpdate);
                Assert.Equal(new[] { "stop", "start" }, process.Calls);
            }
        }

        [Fact]
        public void RestartBackground_OnlyWhenAutomaticUpdatesAreOn()
        {
            using (var e = new Env())
            {
                FakeBackgroundProcess process = WithAutoStart(e);
                new Settings { AutoUpdate = false }.Save(e.Services.SettingsPath);
                e.Controller().RestartBackground();
                Assert.Empty(process.Calls);

                new Settings { AutoUpdate = true }.Save(e.Services.SettingsPath);
                e.Controller().RestartBackground();
                Assert.Equal(new[] { "stop", "start" }, process.Calls);
            }
        }

        [Fact]
        public async Task LoadAsync_ReportsTheAutomaticUpdateSwitch()
        {
            using (var e = new Env())
            {
                ViewState plain = await e.Controller().LoadAsync();
                Assert.True(plain.AutoUpdate);
                Assert.False(plain.AutoUpdateAvailable);

                WithAutoStart(e);
                new Settings { AutoUpdate = false }.Save(e.Services.SettingsPath);
                ViewState off = await e.Controller().LoadAsync();
                Assert.False(off.AutoUpdate);
                Assert.True(off.AutoUpdateAvailable);
            }
        }

        [Fact]
        public async Task UpdateInBackground_UpdatesOutdatedPlugin()
        {
            using (var e = new Env())
            {
                e.InstalledRoomShuffle("1.3.0");
                e.Release("1.4.0");
                BackgroundReport report = await e.Controller().UpdateInBackgroundAsync();

                Assert.Equal(new[] { "lobby-buddy" }, report.Updated);
                Assert.Empty(report.Failed);
                Assert.False(report.PenguMissing);
                Assert.False(report.RetrySoon);
                Assert.Contains("1.4.0", File.ReadAllText(Path.Combine(e.PluginsDir, "lobby-buddy", "index.js")));
            }
        }

        [Fact]
        public async Task UpdateInBackground_SkipsLinkedPlugin()
        {
            using (var e = new Env())
            {
                string dev = e.Dir.Sub("dev-lobby-buddy");
                File.WriteAllText(Path.Combine(dev, "index.js"), "export const VERSION = '1.3.0'");
                Directory.CreateDirectory(e.PluginsDir);
                TempDir.MakeJunction(Path.Combine(e.PluginsDir, "lobby-buddy"), dev);
                e.Release("1.4.0");

                BackgroundReport report = await e.Controller().UpdateInBackgroundAsync();

                Assert.Empty(report.Updated);
                Assert.Empty(report.Failed);
                Assert.Contains("1.3.0", File.ReadAllText(Path.Combine(dev, "index.js")));
            }
        }

        [Fact]
        public async Task UpdateInBackground_BusyPluginFails_OthersStillUpdate()
        {
            using (var e = new Env())
            {
                string catalog = Path.Combine(e.Dir.Path, "catalog.json");
                File.WriteAllText(catalog, "{\"schema\":1,"
                    + "\"pengu\":{\"version\":\"1.1.6\",\"setupUrl\":\"https://x/setup.exe\",\"sha256\":\"" + new string('a', 64) + "\"},"
                    + "\"plugins\":["
                    + "{\"id\":\"lobby-buddy\",\"name\":{\"en\":\"Lobby Buddy\"},\"repo\":\"x/lobby-buddy\",\"asset\":\"lobby-buddy-v*.zip\",\"folder\":\"lobby-buddy\"},"
                    + "{\"id\":\"other\",\"name\":{\"en\":\"Other\"},\"repo\":\"x/other\",\"asset\":\"other-v*.zip\",\"folder\":\"other\"}]}");
                e.Options.CatalogPath = catalog;
                foreach (string folder in new[] { "lobby-buddy", "other" })
                {
                    Directory.CreateDirectory(Path.Combine(e.PluginsDir, folder));
                    File.WriteAllText(Path.Combine(e.PluginsDir, folder, "index.js"), "export const VERSION = '1.0.0'");
                }
                e.Release("1.4.0");
                ZipFixture.MakePluginZip(e.ReleaseDir, "other-v2.0.0.zip", "other", "2.0.0");

                BackgroundReport report;
                using (new FileStream(Path.Combine(e.PluginsDir, "lobby-buddy", "index.js"), FileMode.Open, FileAccess.Read, FileShare.None))
                    report = await e.Controller().UpdateInBackgroundAsync();

                Assert.Equal(new[] { "lobby-buddy" }, report.Failed);
                Assert.Equal(new[] { "other" }, report.Updated);
                Assert.True(report.RetrySoon); // a busy file is worth another try soon
                Assert.Contains("2.0.0", File.ReadAllText(Path.Combine(e.PluginsDir, "other", "index.js")));
            }
        }

        [Fact]
        public async Task UpdateInBackground_Offline_RetriesSoon()
        {
            using (var e = new Env(localReleases: false))
            {
                e.Http.AllFail = true;
                e.InstalledRoomShuffle("1.3.0");
                BackgroundReport report = await e.Controller().UpdateInBackgroundAsync();
                Assert.True(report.RetrySoon);
                Assert.Empty(report.Updated);
            }
        }

        [Fact]
        public async Task UpdateInBackground_NoPengu_InstallsNothing()
        {
            using (var e = new Env(withPengu: false))
            {
                e.Release("1.4.0");
                BackgroundReport report = await e.Controller().UpdateInBackgroundAsync();
                Assert.True(report.PenguMissing);
                Assert.Empty(report.Updated);
                Assert.Empty(report.Failed);
            }
        }

        private const string RatesUrl = "https://github.com/XuehangXu0907/lobby-buddy-data/releases/download/data/winrates.json";
        private const string Rates = "{\"champions\":{\"1\":{\"win\":50.5,\"pick\":1.2}}}";

        [Fact]
        public async Task UpdateInBackground_WritesTheRatesIntoTheUpdatedPlugin()
        {
            using (var e = new Env())
            {
                e.InstalledRoomShuffle("1.3.0");
                e.Release("1.4.0");
                e.Http.Files[RatesUrl] = Encoding.UTF8.GetBytes(Rates);
                BackgroundReport report = await e.Controller().UpdateInBackgroundAsync();

                Assert.Equal(new[] { "lobby-buddy" }, report.Updated);
                Assert.Equal(Rates, File.ReadAllText(Path.Combine(e.PluginsDir, "lobby-buddy", "winrates.json")));
                Assert.Single(e.Http.Requests, RatesUrl);
            }
        }

        [Fact]
        public async Task UpdateInBackground_UpToDatePluginStillGetsTheRates_AndAFailureOnlyLogs()
        {
            using (var e = new Env())
            {
                e.Release("1.4.0");
                string folder = Path.Combine(e.PluginsDir, "lobby-buddy");
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder, "index.js_"), "export const VERSION = '1.4.0'");  // turned off
                e.Http.Files[RatesUrl] = Encoding.UTF8.GetBytes(Rates);

                BackgroundReport report = await e.Controller().UpdateInBackgroundAsync();
                Assert.Empty(report.Updated);
                Assert.Equal(Rates, File.ReadAllText(Path.Combine(folder, "winrates.json")));

                e.Http.FailWith[RatesUrl] = 503;
                report = await e.Controller().UpdateInBackgroundAsync();
                Assert.Empty(report.Failed);
                Assert.False(report.RetrySoon);
                Assert.Equal(Rates, File.ReadAllText(Path.Combine(folder, "winrates.json")));
            }
        }

        [Fact]
        public async Task UpdateInBackground_WritesTheRatesIntoALinkedFolder()
        {
            using (var e = new Env())
            {
                string dev = e.Dir.Sub("dev-lobby-buddy");
                File.WriteAllText(Path.Combine(dev, "index.js"), "export const VERSION = '1.3.0'");
                Directory.CreateDirectory(e.PluginsDir);
                TempDir.MakeJunction(Path.Combine(e.PluginsDir, "lobby-buddy"), dev);
                e.Release("1.4.0");
                e.Http.Files[RatesUrl] = Encoding.UTF8.GetBytes(Rates);

                await e.Controller().UpdateInBackgroundAsync();

                Assert.Contains("1.3.0", File.ReadAllText(Path.Combine(dev, "index.js")));
                Assert.Equal(Rates, File.ReadAllText(Path.Combine(dev, "winrates.json")));
            }
        }

        [Fact]
        public async Task Install_WritesTheRates()
        {
            using (var e = new Env())
            {
                e.Release("1.4.0");
                e.Http.Files[RatesUrl] = Encoding.UTF8.GetBytes(Rates);
                Controller c = e.Controller();
                ViewState state = await c.LoadAsync();
                await c.InstallOrUpdateAsync(state.CatalogRows.Single());
                Assert.Equal(Rates, File.ReadAllText(Path.Combine(e.PluginsDir, "lobby-buddy", "winrates.json")));
            }
        }

        [Fact]
        public async Task Install_BadZip_PassesThroughAndRemovesDownload()
        {
            using (var e = new Env())
            {
                ZipFixture.MakeRawZip(e.ReleaseDir, "lobby-buddy-v1.4.0.zip", ("wrong/index.js", "x"));
                Controller c = e.Controller();
                ViewState state = await c.LoadAsync();
                await Assert.ThrowsAsync<PluginManager.Plugins.BadPluginZipException>(() => c.InstallOrUpdateAsync(state.CatalogRows.Single()));
                Assert.Empty(Directory.GetFiles(e.Services.WorkDir));
            }
        }

        [Fact]
        public async Task Install_ReadOnlyPluginsFolder_ThrowsNeedsAdmin()
        {
            using (var e = new Env())
            {
                Directory.CreateDirectory(e.PluginsDir);
                e.Release("1.4.0");
                Controller c = e.Controller();
                ViewState state = await c.LoadAsync();
                PluginRow row = state.CatalogRows.Single();

                var sid = WindowsIdentity.GetCurrent().User;
                var rule = new FileSystemAccessRule(sid, FileSystemRights.Write, AccessControlType.Deny);
                var info = new DirectoryInfo(e.PluginsDir);
                DirectorySecurity acl = info.GetAccessControl();
                acl.AddAccessRule(rule);
                info.SetAccessControl(acl);
                try
                {
                    var ex = await Assert.ThrowsAsync<NeedsAdminException>(() => c.InstallOrUpdateAsync(row));
                    Assert.Equal(e.PluginsDir, ex.Path);
                }
                finally
                {
                    acl = info.GetAccessControl();
                    acl.RemoveAccessRule(rule);
                    info.SetAccessControl(acl);
                }
                Assert.Empty(Directory.GetFileSystemEntries(e.PluginsDir));
            }
        }

        [Fact]
        public void SetPenguDirRejectsNonPenguFolder()
        {
            using (var e = new Env())
            {
                Controller c = e.Controller();
                Assert.False(c.SetPenguDir(e.Dir.Sub("empty")));
                Assert.False(File.Exists(e.Services.SettingsPath));

                Assert.True(c.SetPenguDir(e.PenguDir));
                Assert.Equal(e.PenguDir, Settings.Load(e.Services.SettingsPath).PenguDir);
            }
        }

        [Fact]
        public async Task SetPenguActive_RunsPenguLoaderElevated()
        {
            using (var e = new Env())
            {
                e.Processes.OnRun = r => 0;
                Controller c = e.Controller();
                await c.LoadAsync();
                Assert.Equal(0, c.SetPenguActive(true, (IntPtr)1234));
                ProcessRequest req = e.Processes.Requests.Single();
                Assert.Equal(e.PenguDir + "\\Pengu Loader.exe", req.FileName);
                Assert.Equal("--install", req.Arguments);
                Assert.True(req.Elevate);
                Assert.Equal((IntPtr)1234, req.OwnerWindow);

                e.Processes.OnRun = r => { throw new TimeoutException(); };
                Assert.Equal(-2, c.SetPenguActive(false));

                e.Processes.OnRun = r => 0;
                e.Processes.CancelElevation = true;
                Assert.Throws<ElevationCancelledException>(() => c.SetPenguActive(true));
            }
        }

        [Fact]
        public async Task InstallPengu_PassesThePinAndTheOwnerWindowToTheHelper()
        {
            using (var e = new Env(withPengu: false))
            {
                byte[] setup = { 0x4D, 0x5A, 9, 9 };
                string sha = PluginManager.Releases.Downloader.Sha256Of(WriteBytes(e.Dir.Path, "probe.bin", setup));
                string catalog = Path.Combine(e.Dir.Path, "catalog.json");
                File.WriteAllText(catalog, "{\"schema\":1,\"pengu\":{\"version\":\"1.2.3\",\"setupUrl\":\"https://x/setup.exe\",\"sha256\":\"" + sha +
                    "\"},\"plugins\":[]}");
                e.Options.CatalogPath = catalog;
                e.Http.Files["https://x/setup.exe"] = setup;
                e.Processes.OnRun = r =>
                {
                    string resultPath = r.Arguments.Substring(r.Arguments.IndexOf("--result \"") + 10).TrimEnd('"');
                    File.WriteAllText(resultPath, PluginManager.Core.Json.Write(new PenguSetupResult { Ok = false, FailedStep = "setup", ExitCode = 1 }));
                    return 1;
                };
                Controller c = e.Controller();
                await c.LoadAsync();

                PenguSetupResult result = await c.InstallPenguAsync((IntPtr)55);

                Assert.False(result.Ok);
                ProcessRequest req = e.Processes.Requests.Single();
                Assert.Contains("--sha256 " + sha, req.Arguments);
                Assert.True(req.Elevate);
                Assert.Equal((IntPtr)55, req.OwnerWindow);
                Assert.False(File.Exists(Path.Combine(e.Services.WorkDir, "pengu-loader-v1.2.3-setup.exe")));
            }
        }

        private static string WriteBytes(string dir, string name, byte[] bytes)
        {
            string path = Path.Combine(dir, name);
            File.WriteAllBytes(path, bytes);
            return path;
        }

        [Fact]
        public async Task RunningBlockers_ListsRunningProcesses()
        {
            using (var e = new Env())
            {
                Assert.Empty(e.Controller().RunningBlockers());
                e.Processes.Running.Add("LeagueClientUx");
                Assert.Equal(new[] { "LeagueClientUx" }, e.Controller().RunningBlockers());
                await Task.CompletedTask;
            }
        }

        [Fact]
        public async Task ApplyManagerUpdate_DoesNothingWithoutUpdate()
        {
            using (var e = new Env())
            {
                e.Release("1.4.0");
                File.WriteAllText(e.Services.SelfExePath, "old");
                Controller c = e.Controller();
                await c.LoadAsync();
                await c.ApplyManagerUpdateAsync();
                Assert.Equal("old", File.ReadAllText(e.Services.SelfExePath));
                Assert.DoesNotContain(e.Http.Requests, u => u.Contains(SelfUpdate.AssetName));
            }
        }

        [Fact]
        public async Task ApplyManagerUpdate_ReplacesExe()
        {
            using (var e = new Env())
            {
                e.Release("1.4.0");
                e.Services.ManagerReleases = new GitHubReleaseSource(e.Http);
                e.Http.Strings[SelfApiUrl] = Release("v99.0.0");
                e.Http.Files["https://x/" + SelfUpdate.AssetName] = new byte[] { 1, 2, 3 };
                File.WriteAllText(e.Services.SelfExePath, "old");
                Controller c = e.Controller();
                await c.LoadAsync();
                await c.ApplyManagerUpdateAsync();
                Assert.Equal(new byte[] { 1, 2, 3 }, File.ReadAllBytes(e.Services.SelfExePath));
            }
        }
            // ---- Apps ----

        // Gives the app one release: a local file holding "0.2.0", with the given digest.
        private sealed class StubAppReleases : IReleaseSource
        {
            private readonly ReleaseInfo _release;

            public StubAppReleases(string file, string sha256)
            {
                SemVer version;
                SemVer.TryParse("0.2.0", out version);
                _release = new ReleaseInfo { Version = version, AssetName = "LobbyBuddy.exe", DownloadUrl = file, Sha256 = sha256 };
            }

            public Task<ReleaseInfo> GetLatestAsync(string repo, string assetPattern)
            {
                return Task.FromResult(repo == "XuehangXu0907/lobby-buddy-app" ? _release : null);
            }
        }

        private static StubAppReleases StubWith(Env e, string sha256)
        {
            string file = Path.Combine(e.Dir.Sub("stub"), "LobbyBuddy.exe");
            File.WriteAllText(file, "0.2.0");
            return new StubAppReleases(file, sha256);
        }

        [Fact]
        public async Task LoadAsync_ListsAppWithoutPengu()
        {
            using (var e = new Env(withPengu: false))
            {
                e.Release("1.4.0");
                e.AppRelease("0.2.0");
                ViewState state = await e.Controller().LoadAsync();
                AppRow app = Assert.Single(state.AppRows);
                Assert.Equal(("lobby-buddy-app", AppState.NotInstalled, true), (app.Key, app.State, app.CanInstall));
                Assert.False(state.CatalogRows.Single().CanInstall);
            }
        }

        [Fact]
        public async Task InstallOrUpdateAppAsync_PlacesExeAndStartMenuShortcut()
        {
            using (var e = new Env(withPengu: false))
            {
                e.AppRelease("0.2.0");
                Controller c = e.Controller();
                ViewState state = await c.LoadAsync();
                bool wasRunning = await c.InstallOrUpdateAppAsync(state.AppRows.Single());
                Assert.False(wasRunning);
                Assert.Equal("0.2.0", File.ReadAllText(e.AppExe));
                Assert.Contains((Path.Combine(e.AppsDir, "StartMenu", "Lobby Buddy.lnk"), e.AppExe), e.Shortcuts.Created);
                Assert.Empty(Directory.GetFiles(e.Services.WorkDir));
            }
        }

        [Fact]
        public async Task InstallOrUpdateAppAsync_WhileRunning_ReplacesAndReportsRunning()
        {
            using (var e = new Env())
            {
                e.InstallAppFile("0.1.0");
                e.AppRelease("0.2.0");
                e.Processes.AllModulePaths["LobbyBuddy"] = new List<string> { e.AppExe };
                Controller c = e.Controller();
                ViewState state = await c.LoadAsync();
                Assert.Equal(AppState.Outdated, state.AppRows.Single().State);
                Assert.True(await c.InstallOrUpdateAppAsync(state.AppRows.Single()));
                Assert.Equal("0.2.0", File.ReadAllText(e.AppExe));
                Assert.Equal("0.1.0", File.ReadAllText(e.AppExe + ".old"));
            }
        }

        // Two updates in one Windows session: the copy from before the first one still runs from .old.
        [Fact]
        public async Task InstallOrUpdateAppAsync_SecondUpdateWhileOldCopyRuns_Succeeds()
        {
            using (var e = new Env())
            {
                e.InstallAppFile("0.1.0");
                string old = e.AppExe + ".old";
                File.WriteAllText(old, "0.0.9");
                File.SetAttributes(old, FileAttributes.ReadOnly); // access denied on delete, as for a running exe
                try
                {
                    e.AppRelease("0.2.0");
                    e.Processes.AllModulePaths["LobbyBuddy"] = new List<string> { e.AppExe };
                    Controller c = e.Controller();
                    ViewState state = await c.LoadAsync();
                    Assert.True(await c.InstallOrUpdateAppAsync(state.AppRows.Single()));
                    Assert.Equal("0.2.0", File.ReadAllText(e.AppExe));
                    Assert.Equal("0.1.0", File.ReadAllText(e.AppExe + ".old2"));

                    AppRow row = (await c.LoadAsync()).AppRows.Single();
                    Assert.Equal(AppState.Current, row.State);
                    Assert.True(row.Installed.RestartPending);
                }
                finally { File.SetAttributes(old, FileAttributes.Normal); }
            }
        }

        [Fact]
        public async Task InstallOrUpdateAppAsync_ChecksumMismatch_LeavesOldVersion()
        {
            using (var e = new Env())
            {
                e.InstallAppFile("0.1.0");
                e.Services.Releases = StubWith(e, new string('0', 64));
                Controller c = e.Controller();
                ViewState state = await c.LoadAsync();
                await Assert.ThrowsAsync<ChecksumMismatchException>(() => c.InstallOrUpdateAppAsync(state.AppRows.Single()));
                Assert.Equal("0.1.0", File.ReadAllText(e.AppExe));
                Assert.False(File.Exists(e.AppExe + ".old"));
            }
        }

        [Fact]
        public async Task InstallOrUpdateAppAsync_NoDigest_ThrowsBeforeDownload()
        {
            using (var e = new Env())
            {
                e.Services.Releases = StubWith(e, null);
                Controller c = e.Controller();
                ViewState state = await c.LoadAsync();
                AppRow row = state.AppRows.Single();
                Assert.Equal(AppState.NoChecksum, row.State);
                e.Http.Requests.Clear();
                await Assert.ThrowsAsync<MissingChecksumException>(() => c.InstallOrUpdateAppAsync(row));
                Assert.Empty(e.Http.Requests);
                Assert.False(Directory.Exists(e.Services.WorkDir) && Directory.GetFiles(e.Services.WorkDir).Length > 0);
                Assert.False(File.Exists(e.AppExe));
            }
        }

        [Fact]
        public async Task RemoveApp_WhileRunning_Throws_KeepsFiles()
        {
            using (var e = new Env())
            {
                e.InstallAppFile("0.1.0");
                Controller c = e.Controller();
                ViewState state = await c.LoadAsync();
                // It started after the window loaded: the removal looks again.
                e.Processes.AllModulePaths["LobbyBuddy"] = new List<string> { e.AppExe };
                var ex = Assert.Throws<AppRunningException>(() => c.RemoveApp(state.AppRows.Single()));
                Assert.Equal("lobby-buddy-app", ex.App.Id);
                Assert.Empty(e.Bin.Sent);
            }
        }

        [Fact]
        public async Task RemoveApp_SendsFolderToBin()
        {
            using (var e = new Env())
            {
                e.InstallAppFile("0.1.0");
                Controller c = e.Controller();
                ViewState state = await c.LoadAsync();
                c.RemoveApp(state.AppRows.Single());
                Assert.Contains(Path.GetDirectoryName(e.AppExe), e.Bin.Sent);
            }
        }

        [Fact]
        public async Task OpenApp_StartsInstalledExe()
        {
            using (var e = new Env())
            {
                e.InstallAppFile("0.1.0");
                Controller c = e.Controller();
                ViewState state = await c.LoadAsync();
                c.OpenApp(state.AppRows.Single());
                Assert.Equal(new[] { e.AppExe }, e.Processes.Started);
            }
        }

        [Fact]
        public async Task SetAppStartWithWindows_CreatesAndDeletesStartupLink()
        {
            using (var e = new Env())
            {
                e.InstallAppFile("0.1.0");
                Controller c = e.Controller();
                ViewState state = await c.LoadAsync();
                string link = Path.Combine(e.AppsDir, "Startup", "Lobby Buddy.lnk");
                c.SetAppStartWithWindows(state.AppRows.Single(), true);
                Assert.True(File.Exists(link));
                Assert.True(c.RescanApps().Single().Installed.StartWithWindows);
                c.SetAppStartWithWindows(state.AppRows.Single(), false);
                Assert.False(File.Exists(link));
            }
        }

        [Fact]
        public async Task RescanApps_SeesTheAppStartAndStop()
        {
            using (var e = new Env())
            {
                e.InstallAppFile("0.1.0");
                e.AppRelease("0.2.0");
                Controller c = e.Controller();
                ViewState state = await c.LoadAsync();
                Assert.True(state.AppRows.Single().CanOpen);
                e.Processes.AllModulePaths["LobbyBuddy"] = new List<string> { e.AppExe };
                AppRow row = c.RescanApps().Single();
                Assert.False(row.CanOpen);
                Assert.Equal(AppState.Outdated, row.State);
                Assert.Same(row, state.AppRows.Single());
            }
        }

        [Fact]
        public async Task UpdateInBackgroundAsync_UpdatesAppWithoutPengu()
        {
            using (var e = new Env(withPengu: false))
            {
                e.InstallAppFile("0.1.0");
                e.AppRelease("0.2.0");
                BackgroundReport report = await e.Controller().UpdateInBackgroundAsync();
                Assert.Contains("lobby-buddy-app", report.Updated);
                Assert.True(report.PenguMissing);
                Assert.Equal("0.2.0", File.ReadAllText(e.AppExe));
            }
        }

        // The spec: the background check skips a release without a checksum "and logs why".
        [Fact]
        public async Task UpdateInBackgroundAsync_LogsWhyAnAppIsSkipped()
        {
            using (var logs = new TempDir())
            {
                Log.Init(logs.Path, "background.log");
                using (var e = new Env(withPengu: false))
                {
                    e.InstallAppFile("0.1.0");
                    e.Services.Releases = StubWith(e, null);
                    await e.Controller().UpdateInBackgroundAsync();
                }
                using (var e = new Env(withPengu: false))
                {
                    e.InstallAppFile("");
                    e.AppRelease("0.2.0");
                    await e.Controller().UpdateInBackgroundAsync();
                }
                string text = File.ReadAllText(Path.Combine(logs.Path, "background.log"));
                Assert.Contains("App lobby-buddy-app is not updated: its release 0.2.0 has no SHA-256 checksum.", text);
                Assert.Contains("App lobby-buddy-app is not updated: the installed version cannot be read; Update in the window replaces it.", text);
            }
        }

        [Fact]
        public async Task UpdateInBackgroundAsync_SkipsVersionUnknown()
        {
            using (var e = new Env(withPengu: false))
            {
                e.InstallAppFile("");
                e.AppRelease("0.2.0");
                BackgroundReport report = await e.Controller().UpdateInBackgroundAsync();
                Assert.Empty(report.Updated);
                Assert.Equal("", File.ReadAllText(e.AppExe));
            }
        }

        [Fact]
        public async Task UpdateAllAsync_UpdatesApps()
        {
            using (var e = new Env())
            {
                e.InstallAppFile("0.1.0");
                e.AppRelease("0.2.0");
                Controller c = e.Controller();
                await c.LoadAsync();
                await c.UpdateAllAsync();
                Assert.Equal("0.2.0", File.ReadAllText(e.AppExe));
            }
        }
    }
}
