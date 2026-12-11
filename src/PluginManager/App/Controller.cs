using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Security;
using System.Threading.Tasks;
using PluginManager.Apps;
using PluginManager.Catalogs;
using PluginManager.Model;
using PluginManager.Pengu;
using PluginManager.Plugins;
using PluginManager.Platform;
using PluginManager.Releases;

namespace PluginManager.App
{
    /// <summary>UI-free brain of the manager: loads the state and runs every action. The window only renders ViewState.</summary>
    public class Controller
    {
        // Exit code reported when Pengu Loader's own process could not run to completion.
        private const int ProcessFailure = -2;

        private readonly AppServices _services;
        private readonly Options _options;
        private ViewState _state = new ViewState();

        public Controller(AppServices services, Options options)
        {
            _services = services;
            _options = options;
        }

        public async Task<ViewState> LoadAsync()
        {
            var state = new ViewState();
            Settings settings = Settings.Load(_services.SettingsPath);

            string dir = FindPenguDir(settings);
            Log.Info("Pengu Loader folder: " + (dir ?? "(not found)"));
            if (dir != null)
            {
                state.Pengu = ReadPengu(dir);
                state.PluginsDir = Path.Combine(dir, "plugins");
            }

            CatalogLoad load = await CatalogLoader.LoadAsync(_services.Http, _options.CatalogPath).ConfigureAwait(false);
            state.Catalog = load.Catalog;
            state.UsedBuiltInCatalog = load.UsedBuiltIn;
            state.NewerCatalogSchema = load.NewerSchemaSeen;
            Log.Info("Catalog: " + load.Catalog.Plugins.Count + " plugin(s)"
                + (load.UsedBuiltIn ? ", built-in copy" : "")
                + (load.Error != null ? ", note: " + load.Error : ""));

            List<InstalledPlugin> installed = Scan(state.PluginsDir);
            Log.Info("Installed plugins: " + installed.Count);

            Dictionary<string, InstalledApp> installedApps = ScanApps(load.Catalog);

            Task<ReleaseInfo> managerTask = QueryManagerAsync();
            IEnumerable<Task<ReleaseQuery>> pluginQueries = load.Catalog.Plugins.Select(p => QueryAsync(p.Id, p.Repo, p.Asset));
            IEnumerable<Task<ReleaseQuery>> appQueries = load.Catalog.AppsOrEmpty.Select(a => QueryAsync(a.Id, a.Repo, a.Asset));
            ReleaseQuery[] queries = await Task.WhenAll(pluginQueries.Concat(appQueries)).ConfigureAwait(false);
            state.ManagerUpdate = await managerTask.ConfigureAwait(false);

            var latest = new Dictionary<string, ReleaseInfo>(StringComparer.OrdinalIgnoreCase);
            foreach (ReleaseQuery q in queries)
            {
                if (q.Failed) state.Offline = true;
                if (q.Release != null) latest[q.Id] = q.Release;
            }
            // Catalog ids are unique across plugins and apps, so one dictionary serves both.
            state.AppRows = AppListModel.Rows(load.Catalog, installedApps, latest);

            bool penguFound = state.Pengu != null;
            state.CatalogRows = PluginListModel.CatalogRows(load.Catalog, installed, latest, penguFound);
            state.OtherRows = PluginListModel.OtherRows(load.Catalog, installed, penguFound);
            Log.Info("Rows: " + state.AppRows.Count + " app, " + state.CatalogRows.Count + " catalog, " + state.OtherRows.Count
                + " other; offline = " + state.Offline);
            state.AutoUpdate = settings.AutoUpdateOn;
            state.AutoUpdateAvailable = _services.AutoStart != null;

            _state = state;
            return state;
        }

        // An explicit --pengu-dir is used as-is when it is a Pengu folder; there is no fallback to the locator.
        private string FindPenguDir(Settings settings)
        {
            if (_options.PenguDirGiven)
                return PenguLocator.IsPenguDir(_options.PenguDir) ? _options.PenguDir : null;
            return new PenguLocator(_services.Registry, _services.Processes, _services.UsualPenguDirs).Find(settings.PenguDir);
        }

        private PenguInfo ReadPengu(string dir)
        {
            try
            {
                PenguInfo info = PenguStatus.Read(dir, _services.Registry);
                Log.Info("Pengu: version " + (info.Version ?? "?") + ", activated = " + info.Activated);
                return info;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException
                                       || ex is NotSupportedException || ex is SecurityException)
            {
                Log.Error("Could not read the Pengu Loader status.", ex);
                return new PenguInfo { Dir = dir };
            }
        }

        private static List<InstalledPlugin> Scan(string pluginsDir)
        {
            if (pluginsDir == null) return new List<InstalledPlugin>();
            try
            {
                return PluginScanner.Scan(pluginsDir);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Log.Error("Could not scan " + pluginsDir, ex);
                return new List<InstalledPlugin>();
            }
        }

        private class ReleaseQuery
        {
            public string Id;
            public ReleaseInfo Release;
            public bool Failed;
        }

        private async Task<ReleaseQuery> QueryAsync(string id, string repo, string asset)
        {
            var result = new ReleaseQuery { Id = id };
            try
            {
                result.Release = await _services.Releases.GetLatestAsync(repo, asset).ConfigureAwait(false);
                Log.Info("Latest " + id + ": " + (result.Release == null ? "(none)" : result.Release.Version.ToString()));
            }
            catch (HttpFailureException ex)
            {
                result.Failed = true;
                Log.Error("Release query for " + id + " failed.", ex);
            }
            return result;
        }

        // Each app's exe, read without the network; an update's leftover .old copy goes first when it no longer runs.
        private Dictionary<string, InstalledApp> ScanApps(Catalog catalog)
        {
            var found = new Dictionary<string, InstalledApp>(StringComparer.OrdinalIgnoreCase);
            foreach (CatalogApp app in catalog.AppsOrEmpty)
            {
                try
                {
                    AppOps.CleanupOld(AppOps.ExePath(_services.Apps, app));
                    InstalledApp installed = AppOps.Scan(_services.Apps, app, _services.Processes, _services.ReadExeVersion);
                    if (installed != null)
                    {
                        found[app.Id] = installed;
                        Log.Info("App " + app.Id + ": version " + (installed.Version ?? "?") + ", running = " + installed.Running);
                    }
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    Log.Error("Could not read app " + app.Id + ".", ex);
                }
            }
            return found;
        }

        /// <summary>Installs or updates an app. Returns whether it was running: its new version then starts the next
        /// time it is opened (it is never closed).</summary>
        public async Task<bool> InstallOrUpdateAppAsync(AppRow row)
        {
            CatalogApp app = row.Entry;
            if (row.Latest == null || string.IsNullOrEmpty(row.Latest.Sha256)) throw new MissingChecksumException(app);

            string exe = AppOps.ExePath(_services.Apps, app);
            Log.Info("Install app " + app.Id + " " + row.Latest.Version + " into " + exe);
            string download = null;
            try
            {
                download = await Downloader.FetchAsync(_services.Http, row.Latest, _services.WorkDir).ConfigureAwait(false);
                Log.Info("Downloaded " + download + "; SHA-256 matches");
                InstalledApp before = AppOps.Scan(_services.Apps, app, _services.Processes, _services.ReadExeVersion);
                bool wasRunning = before != null && before.Running;
                string placed = download;
                await Task.Run(() => AppOps.Place(placed, exe)).ConfigureAwait(false);
                AppOps.CreateStartMenuShortcut(_services.Apps, app, _services.Shortcuts);
                Log.Info("Installed app " + app.Id + " " + row.Latest.Version + (wasRunning ? " (running: new version starts next time)" : ""));
                return wasRunning;
            }
            catch (Exception ex)
            {
                Log.Error("Install of app " + app.Id + " failed.", ex);
                throw;
            }
            finally
            {
                TryDelete(download);
            }
        }

        public void OpenApp(AppRow row)
        {
            string exe = AppOps.ExePath(_services.Apps, row.Entry);
            Log.Info("Open app " + row.Entry.Id);
            _services.Processes.Start(exe);
        }

        /// <summary>Refused while the app runs: it is looked up again here, since it may have started after the load.</summary>
        public void RemoveApp(AppRow row)
        {
            InstalledApp installed = AppOps.Scan(_services.Apps, row.Entry, _services.Processes, _services.ReadExeVersion);
            if (installed != null && installed.Running) throw new AppRunningException(row.Entry);
            Log.Info("Remove app " + row.Entry.Id);
            AppOps.Remove(_services.Apps, row.Entry, _services.RecycleBin);
        }

        public void SetAppStartWithWindows(AppRow row, bool on)
        {
            Log.Info("App " + row.Entry.Id + ": start with Windows " + (on ? "on" : "off"));
            AppOps.SetStartWithWindows(_services.Apps, row.Entry, _services.Shortcuts, on);
        }

        /// <summary>Reads the apps' files and processes again (no network) and rebuilds the rows with the releases
        /// already known; for when the window is activated.</summary>
        public List<AppRow> RescanApps()
        {
            if (_state.Catalog == null) return _state.AppRows;
            var latest = new Dictionary<string, ReleaseInfo>(StringComparer.OrdinalIgnoreCase);
            foreach (AppRow row in _state.AppRows)
                if (row.Latest != null) latest[row.Key] = row.Latest;
            var installed = new Dictionary<string, InstalledApp>(StringComparer.OrdinalIgnoreCase);
            foreach (CatalogApp app in _state.Catalog.AppsOrEmpty)
            {
                try
                {
                    // An old copy that has stopped running goes, so the row no longer says the old version runs.
                    AppOps.CleanupOld(AppOps.ExePath(_services.Apps, app));
                    InstalledApp found = AppOps.Scan(_services.Apps, app, _services.Processes, _services.ReadExeVersion);
                    if (found != null) installed[app.Id] = found;
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    Log.Error("Could not read app " + app.Id + ".", ex);
                }
            }
            _state.AppRows = AppListModel.Rows(_state.Catalog, installed, latest);
            return _state.AppRows;
        }

        // A failed or unusable self-update check is only logged: it never makes the manager "offline".
        private async Task<ReleaseInfo> QueryManagerAsync()
        {
            if (_services.ManagerReleases == null) return null;
            try
            {
                ReleaseInfo release = await _services.ManagerReleases.GetLatestAsync(AppInfo.Repo, SelfUpdate.AssetName).ConfigureAwait(false);
                if (release != null && SelfUpdate.IsNewer(release))
                {
                    Log.Info("Manager update available: " + release.Version);
                    return release;
                }
                Log.Info("Manager is up to date.");
            }
            catch (HttpFailureException ex)
            {
                Log.Error("Manager update check failed.", ex);
            }
            return null;
        }

        public async Task InstallOrUpdateAsync(PluginRow row)
        {
            if (row.Entry == null || row.Latest == null) throw new InvalidOperationException("The row has nothing to install.");
            string pluginsDir = _state.PluginsDir;
            if (pluginsDir == null) throw new InvalidOperationException("Pengu Loader was not found.");

            Log.Info("Install " + row.Entry.Id + " " + row.Latest.Version + " into " + pluginsDir);
            string zip = null;
            try
            {
                zip = await Downloader.FetchAsync(_services.Http, row.Latest, _services.WorkDir).ConfigureAwait(false);
                Log.Info("Downloaded " + zip);
                string folder = row.Entry.Folder;
                IEnumerable<string> formerly = row.Entry.FormerlyOrEmpty;
                await Task.Run(() => PluginOps.InstallFromZip(pluginsDir, folder, formerly, zip)).ConfigureAwait(false);
                Log.Info("Installed " + row.Entry.Id + " " + row.Latest.Version);
            }
            catch (PluginAccessDeniedException ex)
            {
                Log.Error("Access denied for " + ex.Path, ex);
                throw new NeedsAdminException(ex.Path, ex);
            }
            catch (Exception ex)
            {
                Log.Error("Install of " + row.Entry.Id + " failed.", ex);
                throw;
            }
            finally
            {
                TryDelete(zip);
            }
            // The install replaced the whole folder, so its data files are written again.
            await RefreshDataAsync(row, pluginsDir).ConfigureAwait(false);
        }

        // One after another; stops at the first error, which passes through.
        public async Task UpdateAllAsync()
        {
            foreach (AppRow app in AppListModel.Updatable(_state.AppRows))
                await InstallOrUpdateAppAsync(app).ConfigureAwait(false);
            foreach (PluginRow row in PluginListModel.Updatable(_state.CatalogRows.Concat(_state.OtherRows)))
                await InstallOrUpdateAsync(row).ConfigureAwait(false);
        }

        /// <summary>The background mode's check: load like the window, then update every row "Update all" would
        /// (linked developer folders are never updatable). One failing plugin is logged; the others still update.</summary>
        public async Task<BackgroundReport> UpdateInBackgroundAsync()
        {
            var report = new BackgroundReport();
            ViewState state = await LoadAsync().ConfigureAwait(false);
            report.RetrySoon = state.Offline;

            // Apps need no Pengu Loader. A running app is updated too: its new version starts next time.
            foreach (AppRow app in state.AppRows)
            {
                if (app.Installed == null) continue;
                if (app.State == AppState.NoChecksum)
                    Log.Info("App " + app.Key + " is not updated: its release " + (app.Latest == null ? "?" : app.Latest.Version.ToString()) + " has no SHA-256 checksum.");
                else if (app.State == AppState.VersionUnknown)
                    Log.Info("App " + app.Key + " is not updated: the installed version cannot be read; Update in the window replaces it.");
            }
            foreach (AppRow app in AppListModel.Updatable(state.AppRows))
            {
                try
                {
                    await InstallOrUpdateAppAsync(app).ConfigureAwait(false);
                    report.Updated.Add(app.Key);
                }
                catch (Exception ex)
                {
                    Log.Error("Background: update of app " + app.Key + " failed; retrying at the next check.", ex);
                    report.Failed.Add(app.Key);
                    if (ex is HttpFailureException || ex is IOException) report.RetrySoon = true;
                }
            }

            if (state.PluginsDir == null)
            {
                report.PenguMissing = true;
                Log.Info("Background: Pengu Loader not found; no plugins to update.");
                return report;
            }

            foreach (PluginRow row in PluginListModel.Updatable(state.CatalogRows.Concat(state.OtherRows)))
            {
                try
                {
                    await InstallOrUpdateAsync(row).ConfigureAwait(false);
                    report.Updated.Add(row.Key);
                }
                catch (Exception ex)
                {
                    // InstallOrUpdateAsync has logged the details; the next check tries again.
                    Log.Error("Background: update of " + row.Key + " failed; retrying at the next check.", ex);
                    report.Failed.Add(row.Key);
                    if (ex is PluginBusyException || ex is HttpFailureException) report.RetrySoon = true;
                }
            }
            // Plugins that were not just updated (that wrote theirs) get their data files here; a failure only logs.
            foreach (PluginRow row in state.CatalogRows)
                if (row.Installed != null && !report.Updated.Contains(row.Key))
                    await RefreshDataAsync(row, state.PluginsDir).ConfigureAwait(false);
            Log.Info("Background check done: updated " + report.Updated.Count + ", failed " + report.Failed.Count + ".");
            return report;
        }

        // Downloads a catalog plugin's data files into its folder (see PluginData); never throws.
        private async Task RefreshDataAsync(PluginRow row, string pluginsDir)
        {
            if (row.Entry == null || row.Entry.DataOrEmpty.Count == 0) return;
            string folder = DataFolder(row, pluginsDir);
            if (folder == null) return;
            await PluginData.RefreshAsync(_services.Http, _services.WorkDir, row.Entry, folder).ConfigureAwait(false);
        }

        // The catalog folder, or the folder the plugin was found in under an old name; null when neither exists.
        private static string DataFolder(PluginRow row, string pluginsDir)
        {
            string folder = Path.Combine(pluginsDir, row.Entry.Folder);
            if (Directory.Exists(folder)) return folder;
            InstalledPlugin installed = row.Installed;
            return installed != null && installed.Kind == PluginKind.Folder && Directory.Exists(installed.Path) ? installed.Path : null;
        }

        public void SetEnabled(PluginRow row, bool enabled)
        {
            Log.Info((enabled ? "Enable " : "Disable ") + row.Key);
            try
            {
                PluginOps.SetEnabled(row.Installed, enabled);
            }
            catch (PluginAccessDeniedException ex)
            {
                Log.Error("Access denied for " + ex.Path, ex);
                throw new NeedsAdminException(ex.Path, ex);
            }
        }

        public void Remove(PluginRow row)
        {
            Log.Info("Remove " + row.Key);
            PluginOps.Remove(row.Installed, _services.RecycleBin);
        }

        public List<string> RunningBlockers()
        {
            return PenguSetup.RunningBlockers(_services.Processes);
        }

        /// <summary>ownerWindow owns the administrator prompt so it opens in front of the app.</summary>
        public async Task<PenguSetupResult> InstallPenguAsync(IntPtr ownerWindow = default(IntPtr))
        {
            PenguPin pin = _state.Catalog == null ? null : _state.Catalog.Pengu;
            if (pin == null) throw new InvalidOperationException("The catalog has no Pengu Loader release.");

            string setup = null;
            try
            {
                Log.Info("Downloading Pengu Loader " + pin.Version + " from " + pin.SetupUrl);
                setup = await PenguSetup.DownloadSetupAsync(_services.Http, pin, _services.WorkDir).ConfigureAwait(false);
                Log.Info("Downloaded " + setup + "; SHA-256 matches " + pin.Sha256);
            }
            catch (Exception ex) when (ex is HttpFailureException || ex is ChecksumMismatchException)
            {
                Log.Error("Pengu Loader download failed.", ex);
                throw;
            }

            try
            {
                PenguSetupResult result = await Task.Run(() =>
                    PenguSetup.InstallAndActivate(_services.SelfExePath, setup, pin.Sha256, _services.WorkDir, _services.Processes,
                        ownerWindow)).ConfigureAwait(false);
                Log.Info("Pengu setup result: ok = " + result.Ok + ", failedStep = " + (result.FailedStep ?? "-")
                    + ", exitCode = " + result.ExitCode + ", penguDir = " + (result.PenguDir ?? "-")
                    + ", debugger = " + (result.Debugger ?? "-"));
                if (result.Ok) SetPenguDir(result.PenguDir);
                return result;
            }
            finally
            {
                TryDelete(setup);
            }
        }

        // Returns Pengu Loader's exit code; -2 when the process timed out or could not start.
        public int SetPenguActive(bool active, IntPtr ownerWindow = default(IntPtr))
        {
            if (_state.Pengu == null) throw new InvalidOperationException("Pengu Loader was not found.");
            Log.Info((active ? "Activate" : "Deactivate") + " Pengu Loader in " + _state.Pengu.Dir);
            try
            {
                int exit = PenguSetup.SetActive(_state.Pengu.Dir, active, _services.Processes, ownerWindow);
                Log.Info("Pengu Loader exit code " + exit);
                return exit;
            }
            catch (Exception ex) when (ex is TimeoutException || ex is Win32Exception)
            {
                Log.Error("Pengu Loader could not be run.", ex);
                return ProcessFailure;
            }
        }

        /// <summary>When the window opens: the first run of a version with automatic updates turns them on; then the
        /// Startup shortcut and the background process follow the setting. Never throws.</summary>
        public void EnsureAutoStart()
        {
            if (_services.AutoStart == null) return;
            if (_services.ShortcutMigration != null)
            {
                try { _services.ShortcutMigration.Run(); }
                catch (Exception ex) { Log.Error("Could not rename the old shortcuts.", ex); }
            }
            try
            {
                Settings settings = Settings.Load(_services.SettingsPath);
                if (settings.AutoUpdate == null)
                {
                    settings.AutoUpdate = true;
                    settings.Save(_services.SettingsPath);
                    Log.Info("Automatic updates turned on (first run).");
                }
                ApplyAutoStart(settings.AutoUpdateOn);
            }
            catch (Exception ex)
            {
                Log.Error("Could not set up automatic updates.", ex);
            }
        }

        /// <summary>Whether the running League client loaded Pengu Loader. Reads the client's module list only.</summary>
        public ClientLoadState CheckClient()
        {
            ModuleList modules = _services.Processes.ModulesOf("LeagueClientUx");
            return ClientCheck.Classify(modules, Environment.GetFolderPath(Environment.SpecialFolder.Windows));
        }

        /// <summary>The saved guideDone setting; null when it was never saved.</summary>
        public bool? GuideDone()
        {
            return Settings.Load(_services.SettingsPath).GuideDone;
        }

        /// <summary>The guide was skipped or finished (or setup was complete): it does not show again. Never throws on IO.</summary>
        public void MarkGuideDone()
        {
            try
            {
                Settings settings = Settings.Load(_services.SettingsPath);
                settings.GuideDone = true;
                settings.Save(_services.SettingsPath);
                Log.Info("First-run guide done.");
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Log.Error("Could not save settings.", ex);
            }
        }

        /// <summary>The window's switch: saves the setting, then adds or removes the Startup shortcut.</summary>
        public void SetAutoUpdate(bool on)
        {
            Settings settings = Settings.Load(_services.SettingsPath);
            settings.AutoUpdate = on;
            settings.Save(_services.SettingsPath);
            Log.Info("Automatic updates " + (on ? "on" : "off") + ".");
            if (_services.AutoStart != null) ApplyAutoStart(on);
        }

        /// <summary>After a self-update, so the background process runs the new exe. Never throws.</summary>
        public void RestartBackground()
        {
            if (_services.AutoStart == null) return;
            try
            {
                if (!Settings.Load(_services.SettingsPath).AutoUpdateOn) return;
                _services.AutoStart.Restart();
                Log.Info("Background process restarted.");
            }
            catch (Exception ex)
            {
                Log.Error("Could not restart the background process.", ex);
            }
        }

        private void ApplyAutoStart(bool on)
        {
            if (on) _services.AutoStart.Enable();
            else _services.AutoStart.Disable();
        }

        public bool SetPenguDir(string dir)
        {
            if (!PenguLocator.IsPenguDir(dir)) return false;
            try
            {
                Settings settings = Settings.Load(_services.SettingsPath);
                settings.PenguDir = dir;
                settings.Save(_services.SettingsPath);
                Log.Info("Saved Pengu Loader folder: " + dir);
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Log.Error("Could not save settings.", ex);
                return false;
            }
        }

        // Applies the update found by the last LoadAsync; restarting is the UI's job.
        public async Task ApplyManagerUpdateAsync()
        {
            ReleaseInfo release = _state.ManagerUpdate;
            if (release == null) return;
            Log.Info("Applying manager update " + release.Version + " to " + _services.SelfExePath);
            try
            {
                await SelfUpdate.ApplyAsync(_services.Http, release, _services.SelfExePath).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                Log.Error("Manager update failed.", ex);
                throw;
            }
        }

        private static void TryDelete(string path)
        {
            try { if (path != null && File.Exists(path)) File.Delete(path); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
