# Leagueforge Apps Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Leagueforge installs, updates, opens and removes standalone apps from `catalog.json`, starting with the Lobby Buddy app. Apps work without Pengu Loader.

**Architecture:**
- **Catalog:** an optional `apps` list sits beside `plugins`.
- **Files:** a static `AppOps` places the exe under `%LOCALAPPDATA%\Programs\<folder>` and manages its shortcuts.
- **Rows:** `AppListModel` turns scan results and releases into `AppRow`s.
- **Controller:** `Controller` gains app actions, and `UpdateInBackgroundAsync` updates apps even without Pengu Loader.
- **Main window:** gets an Apps section.
- **Guide:** becomes Welcome → Choose → Pengu (only when needed) → Install → Done.

**Tech Stack:** C# on .NET Framework 4.8 WinForms, xunit 2, PowerShell UI Automation for the e2e smoke test.

**Spec:** `docs/superpowers/specs/2026-12-11-leagueforge-apps-design.md`. Read it before any task.

## Global Constraints

**Setup and commits**
- Work on a new branch `apps` from `main` (main has the spec commit de1e3a7). Do not push.
- Commit as the repo's configured user. Every commit message ends with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- No new NuGet packages. Comments and code are in English.

**Tests**
- Unit tests: `dotnet test -c Release --filter "Category!=Network"` from the repo root. One class: add `&FullyQualifiedName~<ClassName>` to the filter.
- Tests never touch the network, the real `D:\Pengu Loader`, the real `%LOCALAPPDATA%\Programs`, the real Start menu or the real Startup folder.
- The e2e smoke test uses only fake folders under `E:\tmp` and passes `--apps-dir`.

**Safety**
- Never place or run an app exe unless its SHA-256 matches the release digest. A release without a digest is never installable.
- Never close a running app. Removal is refused while it runs (from the exe or its `.old` copy).
- Apps never cause an administrator prompt.

**Catalog and text**
- `catalog.json` `schema` stays 1.
- Every new visible text goes into `UI/Strings.cs` with zh first, then en, using the exact copy given in the tasks.
- The Start-menu and Startup shortcut name is the catalog `folder` plus `.lnk` (`Lobby Buddy.lnk`), the same in every language.

## Review Focus

1. **A second update while the old copy still runs.** When `LobbyBuddy.exe.old` is still running and cannot be deleted, the update fails cleanly. The current exe stays in place and runnable, no `.new` file is left, and the failure is logged and retried later. Test: Task 3, `Place_WhenOldCopyIsLocked_KeepsCurrentExe`.
2. **A download whose hash does not match.** No file is placed and the installed version is untouched. Test: Task 5, `InstallOrUpdateAppAsync_ChecksumMismatch_LeavesOldVersion`.
3. **A remote catalog with a malformed app entry.** The plugins still load from that catalog (no fallback to the built-in copy) and only that app is dropped. Test: Task 1, `Parse_BadAppIsDroppedAndPluginsStillLoad`.
4. **The program folder deleted by hand.** The Start-menu and Startup shortcuts remain. The scan reports the app as not installed, and Install works again. Test: Task 3, `Scan_ShortcutsWithoutExe_IsNotInstalled`.
5. **Offline with the app installed.** The row shows the installed version, with Open and Remove available and Update unavailable. Test: Task 4, `Rows_InstalledAndOffline_IsUnknownButOpenable`.

---

### Task 1: Catalog apps

**Files:**
- Create: `src/PluginManager/Catalog/CatalogApp.cs`
- Modify: `src/PluginManager/Catalog/Catalog.cs`, `src/PluginManager/Catalog/CatalogLoader.cs`, `catalog.json` (repo root, embedded as the built-in catalog)
- Test: `tests/PluginManager.Tests/Catalog/CatalogLoaderTests.cs`

**Interfaces:**
- Produces:
  - `CatalogApp`, a `[DataContract]` with members `id`, `name`, `description` (both `Dictionary<string,string>`), `author`, `repo`, `asset` and `folder`. It has `string NameFor(string lang)` and `string DescriptionFor(string lang)`, with the same fallbacks as `CatalogPlugin` (move `Pick` to an internal static helper both use).
  - `Catalog.Apps`: `[DataMember(Name = "apps")] List<CatalogApp>`, plus `List<CatalogApp> AppsOrEmpty`.

- [ ] **Step 1: Write the failing tests.**
  - `Parse_ReadsApps`: a catalog with the spec's `apps` entry gives one app. Its `Id` is `"lobby-buddy-app"`, `Asset` is `"LobbyBuddy.exe"` and `Folder` is `"Lobby Buddy"`. `NameFor("zh")` is `"开黑助手独立版"` and `NameFor("en")` is `"Lobby Buddy app"`.
  - `Parse_NoAppsMember_GivesEmptyList`: `AppsOrEmpty` is empty.
  - `Parse_BadAppIsDroppedAndPluginsStillLoad`: one valid app plus four bad apps, and no exception. The plugins are unchanged, and `Apps` holds only the valid app. The bad apps are:
    - asset `"LobbyBuddy.zip"`;
    - folder `"..\\x"`;
    - repo `"nope"`;
    - id equal to a plugin's id.
  - `Parse_DuplicateAppId_KeepsTheFirst`.
  - `BuiltInCatalogListsTheLobbyBuddyApp`: `CatalogLoader.LoadBuiltIn().AppsOrEmpty` has a single entry with id `lobby-buddy-app` and repo `XuehangXu0907/lobby-buddy-app`.

- [ ] **Step 2: Run** `dotnet test -c Release --filter "Category!=Network&FullyQualifiedName~CatalogLoaderTests"`. Expected: the build fails because `Apps` is not defined.

- [ ] **Step 3: Implement.**
  - In `CatalogLoader.Parse`, after the plugin checks, keep only valid apps. An app is dropped, with `Log.Info("Catalog: app <id> dropped: <reason>")`, when:
    - its id is empty or already used by a plugin or an earlier app;
    - `repo` fails `RepoPattern`;
    - `asset` fails `^[A-Za-z0-9][A-Za-z0-9._-]*\.exe$` (case-insensitive);
    - `folder` fails `^[A-Za-z0-9](?:[A-Za-z0-9 ._-]*[A-Za-z0-9])?$`.
  - Plugin errors still throw, as today.
  - Add the spec's `apps` block (verbatim) to the root `catalog.json`.

- [ ] **Step 4: Run** the same command. Expected: PASS. Then run the full unit suite. Expected: PASS.

- [ ] **Step 5: Commit** with the message `Catalog: optional apps list`.

---

### Task 2: Process, version and local release support

**Files:**
- Create: `src/PluginManager/Platform/ExeVersion.cs`
- Modify: `src/PluginManager/Platform/IProcesses.cs`, `src/PluginManager/Releases/LocalReleaseSource.cs`, `tests/PluginManager.Tests/Fakes/FakeProcesses.cs`, `tests/PluginManager.Tests/Fakes/FakeShortcuts.cs`
- Test: `tests/PluginManager.Tests/Platform/WindowsProcessesTests.cs`, `tests/PluginManager.Tests/Platform/ExeVersionTests.cs` (new), `tests/PluginManager.Tests/Releases/LocalReleaseSourceTests.cs` (create, or extend the existing file for that class)

**Interfaces:**
- Produces:
  - `IList<string> IProcesses.MainModulePaths(string processName)`: the main-module paths of every process with that name. Unreadable ones are skipped, and it never throws.
  - `void IProcesses.Start(string fileName)`: starts the file without waiting and without elevation, with the working folder set to the file's folder.
  - `FakeProcesses.AllModulePaths`: a `Dictionary<string, List<string>>` with case-insensitive keys.
  - `FakeProcesses.Started`: a `List<string>`.
  - `FakeShortcuts.WriteFiles`: a `bool`, default false. When true, `Create` also writes an empty file at `linkPath`, creating its folder.
  - `static string ExeVersion.Read(string exePath)`: the file's ProductVersion up to the first `+`, trimmed. It returns null when the file is missing, has no version or cannot be read.
  - `LocalReleaseSource`: a pattern without `*` matches files named `<stem>-<version><ext>` (for `LobbyBuddy.exe`, `LobbyBuddy-0.2.0.exe`). Every release it returns now carries `Sha256 = Downloader.Sha256Of(file)`.

- [ ] **Step 1: Write the failing tests.**
  - `ExeVersion_ReadsThisAssembly`: `ExeVersion.Read(typeof(AppInfo).Assembly.Location) == AppInfo.Version`.
  - `ExeVersion_MissingOrTextFile_IsNull`.
  - `MainModulePaths_UnknownProcess_IsEmpty`.
  - `MainModulePaths_ThisProcess_ContainsItsPath`.
  - `Local_PlainAssetName_PicksNewestVersionedFile`: given `LobbyBuddy-0.1.0.exe` and `LobbyBuddy-0.2.0.exe`, the version is 0.2.0 and `Sha256` equals `Downloader.Sha256Of` of that file.
  - `Local_StarPattern_StillWorksAndHasSha256`.

- [ ] **Step 2: Run** the three test classes. Expected: FAIL (compile errors).

- [ ] **Step 3: Implement** the members listed above. `WindowsProcesses.MainModulePaths` uses `Process.GetProcessesByName`, reads `MainModule.FileName` inside try/catch, and disposes each process.

- [ ] **Step 4: Run** the three test classes, then the full suite. Expected: PASS. Any existing test that asserted `Sha256 == null` for a local release changes to expect the file's hash.

- [ ] **Step 5: Commit** with the message `Platform: process paths and start, exe version, local exe releases`.

---

### Task 3: App files

**Files:**
- Create: `src/PluginManager/Apps/AppLocations.cs`, `src/PluginManager/Apps/InstalledApp.cs`, `src/PluginManager/Apps/AppOps.cs`, `src/PluginManager/Apps/AppErrors.cs`
- Test: `tests/PluginManager.Tests/Apps/AppOpsTests.cs`

**Interfaces:**
- Consumes (Task 2): `IProcesses.MainModulePaths`, `FakeShortcuts.WriteFiles`.
- Produces:
  - `class AppLocations`, with `string AppsDir`, `string StartMenuDir` and `string StartupDir`.
  - `class InstalledApp`, with `string ExePath`, `string Version` (null when unreadable), `bool Running` and `bool StartWithWindows`.
  - `class AppRunningException : Exception`, built from and holding `CatalogApp App`.
  - `class MissingChecksumException : Exception`, built from and holding `CatalogApp App`.
  - `static class AppOps`:
    - `string ExePath(AppLocations loc, CatalogApp app)`: `<AppsDir>\<Folder>\<Asset>`.
    - `string StartMenuLink(AppLocations loc, CatalogApp app)`: `<StartMenuDir>\<Folder>.lnk`.
    - `string StartupLink(AppLocations loc, CatalogApp app)`: `<StartupDir>\<Folder>.lnk`.
    - `InstalledApp Scan(AppLocations loc, CatalogApp app, IProcesses processes, Func<string, string> readVersion)`: null when the exe is missing. `Running` is true when any `MainModulePaths(<asset without .exe>)` equals the exe path or the exe path plus `.old` (case-insensitive). `StartWithWindows` is `File.Exists(StartupLink)`.
    - `void Place(string downloadedExe, string exePath)`: creates the folder. With no exe there, it moves the download into place. Otherwise:
      1. Delete any `.old`.
      2. Rename the exe to `.old`.
      3. Move the download into place.
      4. If step 3 fails, rename `.old` back and rethrow.
    - `void CleanupOld(string exePath)`: tries to delete `.old` and never throws.
    - `void CreateStartMenuShortcut(AppLocations loc, CatalogApp app, IShortcuts shortcuts)`: the description is `app.NameFor("en")`.
    - `void SetStartWithWindows(AppLocations loc, CatalogApp app, IShortcuts shortcuts, bool on)`: on creates the Startup link to the exe; off deletes it if present.
    - `void Remove(AppLocations loc, CatalogApp app, IRecycleBin bin)`: sends the program folder and both links, each when it exists, to the bin.

- [ ] **Step 1: Write the failing tests.** Use `TempDir`, `FakeShortcuts { WriteFiles = true }`, `FakeRecycleBin`, `FakeProcesses`, and a `readVersion` that returns the file's text.
  - `Place_FreshInstall_MovesExe`.
  - `Place_Update_KeepsPreviousAsOld`: the exe text goes from "0.1.0" to "0.2.0", and `.old` holds "0.1.0".
  - `Place_WhenOldCopyIsLocked_KeepsCurrentExe`: hold `.old` open with `FileShare.None`. `Place` throws, the exe still holds "0.1.0", and no stray file is left beside it.
  - `Scan_Missing_IsNull`.
  - `Scan_ReadsVersionRunningAndStartup`: running from the exe path, then from `.old`, both count. A process at another path does not count.
  - `Scan_ShortcutsWithoutExe_IsNotInstalled`.
  - `SetStartWithWindows_OnThenOff`.
  - `Remove_SendsFolderAndLinksToBin`.

- [ ] **Step 2: Run** `AppOpsTests`. Expected: FAIL (compile errors).

- [ ] **Step 3: Implement** `AppOps` and the small types.

- [ ] **Step 4: Run** `AppOpsTests`, then the full suite. Expected: PASS.

- [ ] **Step 5: Commit** with the message `Apps: install folder, replace by rename, shortcuts, removal`.

---

### Task 4: App rows

**Files:**
- Create: `src/PluginManager/Model/AppRow.cs`, `src/PluginManager/Model/AppListModel.cs`
- Test: `tests/PluginManager.Tests/Model/AppListModelTests.cs`

**Interfaces:**
- Consumes (Tasks 1 and 3): `CatalogApp`, `InstalledApp`, `ReleaseInfo`, `SemVer`.
- Produces:
  - `enum AppState { NotInstalled, Current, Outdated, VersionUnknown, NoChecksum, Unknown }`.
  - `class AppRow`:
    - data: `CatalogApp Entry`, `InstalledApp Installed`, `ReleaseInfo Latest`, `AppState State`;
    - flags: `bool CanInstall`, `CanUpdate`, `CanOpen`, `CanRemove` and `CanSetStartWithWindows`;
    - `string Key` (`Entry.Id`) and `string DisplayName(string lang)`.
  - `static List<AppRow> AppListModel.Rows(Catalog catalog, IDictionary<string, InstalledApp> installedById, IDictionary<string, ReleaseInfo> latestById)` returns rows in catalog order.
  - `static List<AppRow> AppListModel.Updatable(IEnumerable<AppRow> rows)` returns the rows whose `State == Outdated`.

- [ ] **Step 1: Write the failing tests**, one `[Theory]` row or `[Fact]` per line of this table. "sha" means `Latest.Sha256` is set, and "-" means `Latest` is null.

| installed | latest | State | CanInstall | CanUpdate |
|---|---|---|---|---|
| none | 0.2.0 sha | NotInstalled | true | false |
| none | 0.2.0 no sha | NoChecksum | false | false |
| none | - | Unknown | false | false |
| 0.1.0 | 0.2.0 sha | Outdated | false | true |
| 0.1.0 | 0.2.0 no sha | NoChecksum | false | false |
| 0.2.0 | 0.2.0 no sha | Current | false | false |
| 0.3.0 | 0.2.0 sha | Current | false | false |
| null version | 0.2.0 sha | VersionUnknown | false | true |
| 0.1.0 | - | Unknown | false | false |

  - Also add `Rows_InstalledAndOffline_IsUnknownButOpenable`. For every installed row:
    - `CanOpen == !Installed.Running`;
    - `CanRemove == true`;
    - `CanSetStartWithWindows == true`.
  - Also add `Updatable_OnlyOutdated`: a VersionUnknown row is not included.

- [ ] **Step 2: Run** `AppListModelTests`. Expected: FAIL.

- [ ] **Step 3: Implement** `AppRow` and `AppListModel`.

- [ ] **Step 4: Run** `AppListModelTests`. Expected: PASS.

- [ ] **Step 5: Commit** with the message `Model: app rows`.

---

### Task 5: Controller, services and options

**Files:**
- Modify:
  - `src/PluginManager/App/AppServices.cs`, `src/PluginManager/App/Options.cs`, `src/PluginManager/App/ViewState.cs`, `src/PluginManager/App/Controller.cs`
  - `tests/PluginManager.Tests/App/ControllerTests.cs` (the `Env` gets app locations, `Shortcuts` and `ReadExeVersion`)
- Test: `ControllerTests.cs`, `OptionsTests.cs`

**Interfaces:**
- Consumes: Tasks 1 to 4.
- Produces:
  - **AppServices:**
    - `IShortcuts Shortcuts`, `AppLocations Apps` and `Func<string, string> ReadExeVersion`.
    - In `Real()`, `Shortcuts` is `new WindowsShortcuts()` and `ReadExeVersion` is `Platform.ExeVersion.Read`.
    - Without `--apps-dir`, `Apps` uses `%LOCALAPPDATA%\Programs`, `SpecialFolder.Programs` and `SpecialFolder.Startup`.
    - With `--apps-dir D`, `Apps` uses `D`, `D\StartMenu` and `D\Startup`.
  - **Options:** `string AppsDir`, set by `--apps-dir <dir>`, which takes a value.
  - **ViewState:** `List<AppRow> AppRows`, never null.
  - **Controller:**
    - `LoadAsync` runs `AppOps.CleanupOld`, then `Scan` for each catalog app. It queries each app's latest release in the same `Task.WhenAll` as the plugins, keyed by app id. A `HttpFailureException` sets `Offline`, as for plugins. It fills `AppRows` whether or not Pengu Loader is found.
    - `Task<bool> InstallOrUpdateAppAsync(AppRow row)`:
      1. With no `Latest` or no `Latest.Sha256`, throw `MissingChecksumException` before any download.
      2. Otherwise run `Downloader.FetchAsync` into `WorkDir`.
      3. `wasRunning` = `Scan(...).Running`.
      4. `AppOps.Place`, then `CreateStartMenuShortcut`.
      5. Delete the download.
      6. Log the install and return `wasRunning`.
    - `void OpenApp(AppRow row)` calls `Processes.Start(exe)`.
    - `void RemoveApp(AppRow row)` re-scans first. If the app is running, it throws `AppRunningException`; otherwise it calls `AppOps.Remove`.
    - `void SetAppStartWithWindows(AppRow row, bool on)`.
    - `List<AppRow> RescanApps()` re-scans the installed state (no network), rebuilds `AppRows` with each row's cached `Latest`, and returns them.
    - `UpdateAllAsync` updates `AppListModel.Updatable(AppRows)` before the plugins.
    - `UpdateInBackgroundAsync`:
      1. Set `RetrySoon = state.Offline`.
      2. Update each updatable app, adding its id to `Updated` or `Failed`. A `HttpFailureException` sets `RetrySoon`.
      3. Only after that, handle `PluginsDir == null`: set `PenguMissing` and return, as today.

- [ ] **Step 1: Write the failing tests.**
  - **Test environment:** `Env` gets:
    - `AppsDir = Dir.Sub("apps")`;
    - `Services.Apps` set to that folder, `apps\StartMenu` and `apps\Startup`;
    - `Shortcuts = new FakeShortcuts { WriteFiles = true }`;
    - `ReadExeVersion = p => File.Exists(p) ? File.ReadAllText(p) : null`;
    - a helper `AppRelease(string version)` that writes `releases\LobbyBuddy-<version>.exe` with the text `<version>`;
    - a helper `InstallAppFile(string version)` that writes `apps\Lobby Buddy\LobbyBuddy.exe` with the text `<version>`.
  - **Load:**
    - `LoadAsync_ListsAppWithoutPengu`: with `Env(withPengu: false)` and `AppRelease("0.2.0")`, there is one `AppRows` row, in state `NotInstalled` with `CanInstall`. The plugin row has `CanInstall == false`.
  - **Install and update:**
    - `InstallOrUpdateAppAsync_PlacesExeAndStartMenuShortcut`: the exe text is "0.2.0". `Shortcuts.Created` contains `(apps\StartMenu\Lobby Buddy.lnk, exe)`. It returns false.
    - `InstallOrUpdateAppAsync_WhileRunning_ReplacesAndReportsRunning`: with `Processes.AllModulePaths["LobbyBuddy"] = [exe]`, it returns true. The exe holds "0.2.0" and `.old` holds "0.1.0".
    - `InstallOrUpdateAppAsync_ChecksumMismatch_LeavesOldVersion`: `Services.Releases` is a stub `IReleaseSource` whose release has `Sha256 = new string('0', 64)`. It throws `ChecksumMismatchException`. The exe still holds "0.1.0" and there is no `.old`.
    - `InstallOrUpdateAppAsync_NoDigest_ThrowsBeforeDownload`: it throws `MissingChecksumException`, `Http.Requests` is empty and nothing is copied to `WorkDir`.
  - **Remove, open and startup:**
    - `RemoveApp_WhileRunning_Throws_KeepsFiles`.
    - `RemoveApp_SendsFolderToBin`.
    - `OpenApp_StartsInstalledExe`: `Processes.Started` is `[exe]`.
    - `SetAppStartWithWindows_CreatesAndDeletesStartupLink`.
  - **Background and update all:**
    - `UpdateInBackgroundAsync_UpdatesAppWithoutPengu`: with no Pengu, installed 0.1.0 and release 0.2.0, `Updated` contains `lobby-buddy-app` and `PenguMissing` is true.
    - `UpdateInBackgroundAsync_SkipsVersionUnknown`: the installed exe text is empty, so its version reads null. Nothing is updated and no download is requested.
    - `UpdateAllAsync_UpdatesApps`.
  - **Options:**
    - `AppsDirFlagTakesAValue`.

- [ ] **Step 2: Run** `ControllerTests` and `OptionsTests`. Expected: FAIL.

- [ ] **Step 3: Implement** the members listed above.

- [ ] **Step 4: Run** `ControllerTests` and `OptionsTests`, then the full suite. Expected: PASS.

- [ ] **Step 5: Commit** with the message `Controller: install, update, open and remove apps; background updates without Pengu`.

---

### Task 6: Apps section in the main window

**Files:**
- Create: `src/PluginManager/UI/AppRowView.cs`
- Modify: `src/PluginManager/UI/MainForm.cs`, `src/PluginManager/UI/Strings.cs`, `src/PluginManager/UI/ErrorText.cs`
- Test: `tests/PluginManager.Tests/UI/ViewTests.cs`, `tests/PluginManager.Tests/UI/ErrorTextTests.cs`

**Interfaces:**
- Consumes (Tasks 4 and 5): `AppRow`, `ViewState.AppRows` and the Controller app methods.
- Produces:
  - `AppRowView : Card`: the same look as `PluginRowView`, with `event Action<string, AppRow> ActionRequested`. The actions are `install`, `update`, `open`, `remove`, `autostart-on` and `autostart-off`.
  - Control names:
    - card `app:<id>`;
    - buttons `app-install:<id>`, `app-update:<id>`, `app-open:<id>` and `app-remove:<id>`, each present only when its `Can…` flag is true;
    - `app-autostart:<id>` (a `ToggleSwitch`, only when `CanSetStartWithWindows`);
    - `app-version:<id>`.
  - `static string AppRowView.VersionText(AppRow row)`.

**Strings** (key: zh / en):

| key | zh | en |
|---|---|---|
| `apps` | 应用 | Apps |
| `plugins.needsPengu` | 需要 Pengu Loader | needs Pengu Loader |
| `app.open` | 打开 | Open |
| `app.running` | 运行中 | Running |
| `app.autostart` | 开机启动 | Start with Windows |
| `app.version.unknown` | 版本未知 | version unknown |
| `app.nochecksum` | 这个版本没有校验码，不能安装 | This version has no checksum and cannot be installed |
| `app.updated.restart` | {0} 已更新，下次打开时生效。 | {0} is updated. The new version starts the next time you open it. |
| `app.remove.confirm` | 把 {0} 移到回收站？它的设置会保留。 | Move {0} to the Recycle Bin? Its settings stay. |
| `app.remove.running` | {0} 正在运行。请先右键托盘图标退出它。 | {0} is running. Exit it from its tray icon first. |
| `auto.update` (changed) | 开机后自动更新 | Update automatically after sign-in |

- [ ] **Step 1: Write the failing tests.**
  - `AppRowShowsOnlyAllowedButtons`: an Outdated row has update and remove buttons plus open, and no install button. A running row has no open button.
  - `AppVersionText`:
    - Outdated gives `"0.1.0 → 0.2.0"`;
    - Current gives `"0.2.0"`;
    - VersionUnknown gives the `app.version.unknown` text;
    - NoChecksum gives the `app.nochecksum` text;
    - Running appends `"  ·  "` and the `app.running` text.
  - `MainFormListsAppsAbovePlugins`: render a `ViewState` with one app row and one plugin row. In `plugin-list`, `apps-header` comes before `app:lobby-buddy-app`, which comes before `plugins-header`.
  - `NoAppsSectionWithoutApps`.
  - `PluginsHeaderSaysNeedsPenguWhenMissing`.
  - `ErrorTextForAppRunningAndMissingChecksum`.
  - Extend the existing double-size-text layout test with an app row.

- [ ] **Step 2: Run** `ViewTests` and `ErrorTextTests`. Expected: FAIL.

- [ ] **Step 3: Implement.**
  - **List:** `Render` adds the Apps header and its rows before the Plugins header. The Apps section is left out when there are no rows. The Plugins header gets `"  ·  " + Strings.Get("plugins.needsPengu")` when `state.Pengu == null`. `ApplyRowWidths` handles `AppRowView`.
  - **Update all:** `_updateAll.Enabled` also counts `AppListModel.Updatable(state.AppRows)`.
  - **Row actions:** `RunAppActionAsync` handles each action:
    - install or update: show `app.updated.restart` as Info when the controller returns true;
    - open;
    - remove: confirm with `app.remove.confirm` first;
    - autostart.
  - **Running state:** on `Activated`, when the window is not busy and no guide is showing, call `_controller.RescanApps()` and re-render.
  - **ErrorText:** maps `AppRunningException` to `app.remove.running` and `MissingChecksumException` to `app.nochecksum`, each with `ex.App.NameFor(Strings.Lang)`.

- [ ] **Step 4: Run** `ViewTests` and `ErrorTextTests`, then the full suite. Expected: PASS.

- [ ] **Step 5: Commit** with the message `UI: Apps section`.

---

### Task 7: First-run guide with Choose and Install steps

**Files:**
- Modify: `src/PluginManager/App/Guide.cs`, `src/PluginManager/App/Options.cs` (doc comment only), `src/PluginManager/UI/GuidePanel.cs`, `src/PluginManager/UI/MainForm.cs`, `src/PluginManager/UI/Strings.cs`
- Test: `tests/PluginManager.Tests/App/GuideTests.cs`, `tests/PluginManager.Tests/App/OptionsTests.cs`, `tests/PluginManager.Tests/UI/GuidePanelTests.cs`

**Interfaces:**
- Consumes: Tasks 4 to 6.
- Produces:
  - `enum GuideStep { Welcome, Choose, Pengu, Install, Done }`. `--guide-step` takes `welcome|choose|pengu|install|done`, and the old `plugins` is ignored like any unknown value.
  - **Guide navigation:**
    - `static GuideStep Guide.Next(GuideStep step, bool penguNeeded)` and `Guide.Previous(GuideStep step, bool penguNeeded)`: Pengu is skipped when `!penguNeeded`.
    - `static bool Guide.PenguNeeded(ViewState state, ICollection<string> chosenKeys)`: Pengu Loader is missing or off, and either a chosen key is a catalog plugin or any catalog plugin is installed.
  - **Guide.SetupIncomplete(state):**
    - true when no catalog app and no catalog plugin is installed;
    - true when a catalog plugin is installed while Pengu Loader is missing or off;
    - otherwise false.
  - **GuidePanel:**
    - `IList<string> SelectedKeys` (replaces `SelectedPluginKeys`): the ticked keys, apps first.
    - `bool PenguNeeded`.
    - `string ActionKey`: the app id for `GuideAction.OpenApp`.
    - `event Action<string, bool> AppStartWithWindowsChanged`.
    - `GuideAction` gains `OpenApp`.
    - Chips are named `guide-step-<lowercase step>`. The Pengu chip is visible only when `PenguNeeded`.
  - **Choose step:**
    - Lines are named `guide-choice:<key>`, apps first, then catalog plugins.
    - A tick box appears for an app in `NotInstalled` and for a plugin with no install but a known `Latest`. Installed items show `guide.plugin.installed` and have no box.
    - Default ticks: apps when `state.Pengu == null`, plugins when it is not null. The friend's changes survive re-renders.
    - Next is enabled when something is ticked or nothing is tickable.
  - **Install step:**
    - Lines `guide-item:<key>` for the selected keys, with results under `guide-result:<key>`.
    - The main button is `guide.install.selected` (InstallSelected) while any selected item is not installed; otherwise it is `guide.next`.
  - **Done step:**
    - The client check appears only when a catalog plugin is installed.
    - For each installed app there is a line `guide-app:<id>` with the button `guide-open:<id>` (OpenApp) and the switch `guide-autostart:<id>`.
  - **MainForm:**
    - Next and Back pass `_guide.PenguNeeded`.
    - `InstallSelectedAsync` installs the selected app keys through `InstallOrUpdateAppAsync`. A plugin key, when `_state.PluginsDir == null`, records `guide.install.needsPengu` as its error. Other plugin keys install as today.
    - OpenApp and the switch call the controller.
    - The client timer runs only on Done when a catalog plugin is installed.

**Strings** (key: zh / en):

| key | zh | en |
|---|---|---|
| `guide.step.choose` | 选择 | Choose |
| `guide.step.install` | 安装 | Install |
| `guide.choose.title` | 选择要装的 | Choose what to install |
| `guide.choose.body` | 应用不需要 Pengu Loader，装好就能用。插件在英雄联盟客户端里运行，需要 Pengu Loader，勾选插件后下一步会帮你装好它。 | Apps work on their own. Plugins run inside the League client and need Pengu Loader; if you pick a plugin, the next step sets it up. |
| `guide.install.title` | 安装所选 | Install your picks |
| `guide.install.body` | 下面这些会装到这台电脑上。 | These will be installed on this computer. |
| `guide.install.needsPengu` | 需要先装好并开启 Pengu Loader | Needs Pengu Loader installed and on first |
| `guide.done.app` | {0} 已装好，开始菜单里也能找到它。 | {0} is installed. You can also find it in the Start menu. |

- Remove `guide.step.plugins`, `guide.plugins.title` and `guide.plugins.body`.
- Update `guide.welcome.body` so it mentions apps and plugins. Its zh text: 这里可以安装和更新我做的英雄联盟小工具：独立运行的应用，以及在客户端里运行的插件。跟着几步走就好。 Its en text: Install and update my League tools here: apps that run on their own, and plugins that run inside the client. A few steps and you are set.

- [ ] **Step 1: Write the failing tests.**
  - **GuideTests:**
    - `Next_SkipsPenguWhenNotNeeded` / `Next_VisitsPenguWhenNeeded`, and the same pair for `Previous`;
    - a `SetupIncomplete` table with four cases: nothing installed; app only, no Pengu (false); plugin with Pengu off (true); plugin with Pengu on (false);
    - a `PenguNeeded` table.
  - **OptionsTests:** change to `--guide-step Install`; `plugins` is now ignored.
  - **GuidePanelTests:** update the chip names, then add:
    - `Choose_TicksAppWhenPenguMissing`;
    - `Choose_TicksPluginWhenPenguFound`;
    - `PenguChipHiddenWhenOnlyAppChosen`;
    - `Install_ListsOnlySelected`;
    - `Done_ShowsOpenForInstalledApp_AndNoClientCheckWithoutPlugin`.

- [ ] **Step 2: Run** the three test classes. Expected: FAIL.

- [ ] **Step 3: Implement** the changes above.

- [ ] **Step 4: Run** the three test classes, then the full suite. Expected: PASS.

- [ ] **Step 5: Commit** with the message `Guide: choose apps and plugins, Pengu Loader only when needed`.

---

### Task 8: End-to-end smoke test

**Files:**
- Modify: `tests/e2e/smoke.ps1`, `tests/e2e/make-fake-pengu.ps1`

**Interfaces:**
- Consumes: the control names from Tasks 6 and 7, and the `--apps-dir` flag.

**Changes:**
- **Fake releases:** `make-fake-pengu.ps1` also copies the built exe into `releases` as `LobbyBuddy-<ver>.exe`. `<ver>` is that exe's ProductVersion up to `+`, so the installed copy reads as that version.
- **Isolation:** every `Start-App` passes `--apps-dir <Root>\apps-<phase>`.
- **Existing guide phase:** phase 4b opens `--guide-step install` and waits for `guide-item:lobby-buddy` instead of `guide-plugin:lobby-buddy`.
- **New phase, app only:**
  1. Start with `--guide --pengu-dir <empty folder>`, plus `--release-dir` and `--no-self-install`.
  2. Step from Welcome to Choose. Check that `guide-choice:lobby-buddy-app` is ticked and the Pengu chip is hidden.
  3. Click Next, then Install. Wait for `<apps>\Lobby Buddy\LobbyBuddy.exe` and `<apps>\StartMenu\Lobby Buddy.lnk`.
  4. Go on to Done and check that `guide-open:lobby-buddy-app` exists.
  5. Save the shots `guide-app-choose.png`, `guide-app-install.png` and `guide-app-done.png`.
  6. Finish and check that `app:lobby-buddy-app` shows the version.
  7. Save `main-apps.png`.
- **Never click Open:** never click `app-open` or `guide-open`. The fake app is a copy of Leagueforge, and starting it without `--no-self-install` would install it for real.

- [ ] **Step 1: Run the smoke test.** Build with `dotnet build src/PluginManager -c Release`, then run:
  - `powershell -ExecutionPolicy Bypass -File tests\e2e\make-fake-pengu.ps1 -Root E:\tmp\plm-e2e`
  - `powershell -ExecutionPolicy Bypass -File tests\e2e\smoke.ps1 -Exe src\PluginManager\bin\Release\net48\PluginManager.exe -Root E:\tmp\plm-e2e`

  Expected: every check prints `PASS`, and the last line says `D:\Pengu Loader and IFEO unchanged`. Also check that the real `%LOCALAPPDATA%\Programs\Lobby Buddy` was not created by the run.

- [ ] **Step 2: Commit** with the message `e2e: apps and the new guide steps`.

---

### Task 9: Version 1.3.0 and README

**Files:**
- Modify:
  - `src/PluginManager/AppInfo.cs`: `Version` `"1.3.0"` and `UserAgent` `"leagueforge/1.3.0"`;
  - `src/PluginManager/PluginManager.csproj`: `<Version>1.3.0</Version>`;
  - the tests that pin 1.2.0 (`SelfUpdateTests` and the `ViewTests` title `"Leagueforge 1.3.0"`);
  - `README.md`.
- Create: `docs/images/` holding the README pictures.

- [ ] **Step 1: Bump the version** in those files. Run the full unit suite. Expected: PASS.

- [ ] **Step 2: Update the README**, in the Chinese and English sections:
  - **Opening:** Leagueforge installs apps and plugins.
  - **New section "应用 / Apps":** what the Lobby Buddy app is, that it needs no Pengu Loader, Open, Start with Windows, and that it updates while it runs and the new version takes effect the next time it starts.
  - **Guide:** the guide section now lists five steps, with Pengu Loader only when a plugin is picked.
  - **Pictures:** under the matching sections, add pictures cropped from the Task 8 smoke shots: `main-apps.png`, `guide-app-choose.png` and `guide-app-done.png`. The shots show only fake folders. Store them as `docs/images/leagueforge-apps.png`, `leagueforge-guide-choose.png` and `leagueforge-guide-done.png`.

- [ ] **Step 3: Commit** with the message `Version 1.3.0; README: apps`.

## Not in this plan (needs the user's word at release time)

- Merging `apps` into `main` and pushing. `catalog.json` on main then serves the `apps` entry; older versions ignore it.
- Tagging `v1.3.0`, the GitHub release and its notes.
- The app repository's README line about installing it with Leagueforge.
