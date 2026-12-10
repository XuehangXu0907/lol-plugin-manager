# Background Plugin Updates Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** LoL Plugin Manager updates installed plugins in the background after sign-in and every 6 hours; Lobby Buddy notices a newer copy on disk and offers a safe reload.

**Architecture:** The manager exe gains a windowless `--background` mode started by a Startup-folder shortcut. It reuses `Controller.LoadAsync` and the existing install path, guarded by a named install mutex shared with the window. Lobby Buddy polls its own `index.js` through Pengu's plugin URL and reloads the client UI on request in Lobby/None only.

**Tech Stack:** C# .NET Framework 4.8 WinForms + xUnit (manager, repo `E:\VideoForCreate\pengu\lol-plugin-manager`); plain ES modules + `node --test` (Lobby Buddy, repo `E:\VideoForCreate\pengu\room-shuffle`, branch `public`).

**Spec:** `docs/superpowers/specs/2026-12-10-background-update-design.md`

## Global Constraints

- Background mode never shows a window or a dialog, never asks for administrator rights, never installs Pengu Loader, never self-updates.
- Never modify a linked plugin folder; never run against `D:\Pengu Loader` in tests (fakes under `E:\tmp` only).
- Startup shortcut file name: `LoL Plugin Manager.lnk` (ASCII), arguments `--background`.
- Schedule: first check 1 minute after start, then when 6 hours have passed by wall clock (UTC), polled every minute.
- Settings key `autoUpdate` (JSON), default on; any test flag (`--pengu-dir`, `--catalog`, `--release-dir`, `--no-self-install`) disables all Startup-shortcut and background-process management in the window.
- Lobby Buddy: disk check every 10 minutes (first one 5 s after load); reload only when the gameflow phase is `Lobby`, `None` or unknown.
- Strings: manager zh + en; Lobby Buddy en, zh-Hans, zh-Hant, ko.
- Commits as `XuehangXu0907 <x718389@gmail.com>`, ending with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. No push, tag or release without the user's word.

## Review Focus

1. The background process and the window both change plugin files at once → the second one waits or skips (install mutex); test: window action refused while the lock is held.
2. A PC that sleeps for days → a check runs within a minute of waking (wall-clock due test with a 3-day gap).
3. The clock moves backwards → treated as due, no endless wait (test).
4. Disable while the background process is mid-check → it exits after the check, and does not start again at sign-in (shortcut gone; loop also re-reads `autoUpdate`).
5. Reload clicked in champ select or a game → no reload, a "later" toast (test on the phase guard).

---

### Task 1: Settings, schedule and background check (manager)

**Files:**
- Modify: `src/PluginManager/App/Settings.cs` (add `[DataMember(Name = "autoUpdate")] public bool? AutoUpdate`; `public bool AutoUpdateOn => AutoUpdate != false`)
- Create: `src/PluginManager/App/BackgroundSchedule.cs`
- Create: `src/PluginManager/App/InstallLock.cs`
- Modify: `src/PluginManager/App/Controller.cs` (add `UpdateInBackgroundAsync`)
- Modify: `src/PluginManager/App/Log.cs` (`Init(string dir, string fileName = "log.txt")`)
- Test: `tests/PluginManager.Tests/App/SettingsTests.cs`, `BackgroundScheduleTests.cs`, `ControllerTests.cs`, `LogTests.cs`

**Interfaces:**
- Produces: `BackgroundSchedule.FirstDelay` (1 min), `.Interval` (6 h), `.Poll` (1 min), `static bool IsDue(DateTime startedUtc, DateTime? lastCheckUtc, DateTime nowUtc)`.
- Produces: `InstallLock : IDisposable` with `const string Name = @"Local\LoLPluginManager.Install"`, `static InstallLock TryTake()` (null when held elsewhere; an abandoned mutex counts as taken). Must be released on the thread that took it.
- Produces: `Task<BackgroundReport> Controller.UpdateInBackgroundAsync()`; `BackgroundReport { List<string> Updated; List<string> Failed; bool PenguMissing; }`.

- [ ] Tests: settings without the key load `AutoUpdate == null`, `AutoUpdateOn == true`; `false` round-trips.
- [ ] Tests: `IsDue` false at start+59 s, true at start+60 s with no check; false at last+5 h 59 m; true at last+6 h; true at last+3 days; true when now < last.
- [ ] Tests: `UpdateInBackgroundAsync` with fakes: updates an outdated plugin; skips a linked outdated plugin (reported in neither list, logged); one failing plugin (busy) is in `Failed` and the next is still updated; Pengu missing → `PenguMissing`, nothing installed.
- [ ] Test: `Log.Init(dir, "background.log")` writes to that file.
- [ ] Implement; `dotnet test` green; commit "Background: settings, schedule and update check".

### Task 2: Background mode, Startup shortcut and window switch (manager)

**Files:**
- Modify: `src/PluginManager/App/Options.cs` (`--background` → `Background`, `--once` → `Once`; neither takes a value)
- Create: `src/PluginManager/App/BackgroundRunner.cs`
- Create: `src/PluginManager/App/AutoStart.cs`
- Modify: `src/PluginManager/Platform/IShortcuts.cs` (`Create(linkPath, targetPath, description, string arguments = "")`)
- Modify: `src/PluginManager/Program.cs` (background branch before self-install and UI)
- Modify: `src/PluginManager/App/Controller.cs` (`AutoUpdateOn`, `SetAutoUpdate(bool)`, `EnsureAutoStart()`)
- Modify: `src/PluginManager/App/AppServices.cs` (`AutoStart` service, null in tests and under test flags)
- Modify: `src/PluginManager/UI/MainForm.cs`, `UI/Strings.cs` (checkbox row, busy message, restart background after self-update, install lock around every action)
- Test: `OptionsTests.cs`, `BackgroundRunnerTests.cs`, `AutoStartTests.cs`, `ControllerTests.cs`, `UI/ViewTests.cs`, `UI/StringsTests.cs`, `Fakes/FakeShortcuts.cs`

**Interfaces:**
- `BackgroundRunner.InstanceName = @"Local\LoLPluginManager.Background"`, `StopEventName = @"Local\LoLPluginManager.Background.Stop"` (auto-reset event).
- `BackgroundRunner(Func<DateTime> utcNow, Func<TimeSpan, bool> waitStop, Func<bool> autoUpdateOn, Func<bool> check)`; `int Run(bool once)`: `once` runs one check now and returns; otherwise loops `waitStop(Poll)` until stopped or `autoUpdateOn()` is false, running `check` when `IsDue`. `check` returns false when the install lock was busy (then `lastCheck` is not advanced).
- `AutoStart(IShortcuts shortcuts, string startupDir, string exePath, IBackgroundProcess process)`; `IBackgroundProcess { bool IsRunning(); void Start(); void Stop(); }` (real one: instance mutex `TryOpenExisting`, `Relaunch.Start(exe, {"--background"})`, stop event `Set`). Methods `Enable()` (write shortcut, start if not running), `Disable()` (delete shortcut, stop), `Restart()` (stop, start; the new process waits up to 10 s for the instance mutex).
- Window: on first load `EnsureAutoStart()` (null → true and saved; on → Enable, off → Disable). Checkbox `auto-update` text `auto.update` = 开机后自动更新插件 / Update plugins automatically after sign-in. Action while the install lock is held → message `busy.background` = 后台正在更新插件，请过几秒再试。 / Plugins are being updated in the background. Try again in a few seconds.

- [ ] Tests: options parse `--background` and `--once`; test flags still disable self-install.
- [ ] Tests: runner `once` checks exactly once; loop runs first check only after `FirstDelay`, stops when `waitStop` returns true, stops when `autoUpdateOn` turns false, retries next poll after a busy check.
- [ ] Tests: `AutoStart.Enable` creates `<startup>\LoL Plugin Manager.lnk` → exe with `--background` and starts the process when not running; `Disable` deletes it and stops; `Restart` stops then starts.
- [ ] Tests: `EnsureAutoStart` with `autoUpdate` missing saves true and enables; with false disables; with `AutoStart` null does nothing.
- [ ] Test: the main form has an `auto-update` checkbox reflecting the setting; new strings exist in both languages.
- [ ] Implement; `dotnet test` green; build Release; commit "Background: --background mode, Startup shortcut and window switch".

### Task 3: End-to-end on a fake Pengu folder, docs (manager)

**Files:**
- Modify: `tests/e2e/smoke.ps1` (new step: outdated fake plugin, run `--background --once --pengu-dir <fake> --release-dir <releases>`, wait for exit, assert the plugin's version is the release's and `background.log` exists in the data folder)
- Modify: `README.md` (zh + en: automatic updates, the Startup shortcut it adds, how to turn it off), `docs/first-run-checklist.md` (one line)

- [ ] Run `tests/e2e/make-fake-pengu.ps1` then `smoke.ps1`; all steps pass.
- [ ] Commit "Background: e2e step and docs".

### Task 4: Disk version watch and reload (Lobby Buddy)

**Files:**
- Create: `disk-version.js`, `disk-version.test.js`
- Modify: `index.js` (start the watch, toast once per version, reload guard), `settings-ui.js` (reload link), `i18n.js`, `settings-ui.test.js`, `index.test.js`, `i18n.test.js`
- Modify: `README.md`, `README.zh-CN.md`, `README.txt` (updates come from LoL Plugin Manager automatically)

**Interfaces:**
- `disk-version.js`: `DISK_CHECK_MS = 600000`, `DISK_FIRST_MS = 5000`, `DISK_KEY = 'lobby-buddy/disk-check'`; `readVersion(source) → string|null` (matches `export const VERSION = 'x.y.z'`); `async diskVersion({ fetchFn, url, now }) → string|null` (fetches `url + '?t=' + now()` with `cache: 'no-store'`, failures → null + warn); `startDiskWatch({ fetchFn, url, current, onNewer, store, setTimeoutFn, now })` calls `onNewer(v)` once per version newer than `current` (via `isNewer` from `update-check.js`) and stores `{ version, ok }` in `store` under `DISK_KEY` when that pair changes (read back from Pengu's datastore file to verify in the real client).
- `index.js`: `SELF_URL = new URL('./index.js', import.meta.url).href`; `export function canReload(phase)` true for `null`, `'None'`, `'Lobby'`; `onReload()` calls `window.reloadClient()` when `canReload(phase)`, else toasts `reloadLater`. `notifyUpdate` does not toast a GitHub version that is not newer than the downloaded one.
- `settings-ui.js`: `buildSettingsHtml(values, version, update, downloaded)` shows `<a class="rs-set-reload" href="#">` with `reloadLink` and hides the GitHub link when `downloaded` is at least `update.latest`; `startSettingsButton` gets `getDownloaded` and `onReload`.
- i18n (four languages): `toastDownloaded` ({v}), `reloadLink` ({v}), `reloadLater`; `toastUpdate` names LoL Plugin Manager first and keeps `install-update.cmd`.

- [ ] Tests: `readVersion` on a real `index.js` text and on junk; `diskVersion` adds the cache-buster and returns null on a failed fetch; the watch calls `onNewer` once for 1.5.3 seen twice, again for 1.5.4, never for an equal or older version, and stores `{version, ok}` only on change.
- [ ] Tests: `canReload` for null/None/Lobby true, ChampSelect/Matchmaking/InProgress false; popover shows the reload link and hides the GitHub link when downloaded ≥ latest; every new key exists in all four languages.
- [ ] Implement; `node --test` green; commit "Auto update: notice a newer copy on disk and reload in the lobby".

### Task 5: Check in the real client (only with the user's OK)

- [ ] With the user's OK, reload the client UI in Lobby/None, then read `D:\Pengu Loader\datastore` for `lobby-buddy/disk-check` (`ok: true`, running version).
- [ ] Temporarily set `VERSION` in the working tree one patch higher, wait ≤ 10 min, read the datastore again (version changed), restore `VERSION`.
