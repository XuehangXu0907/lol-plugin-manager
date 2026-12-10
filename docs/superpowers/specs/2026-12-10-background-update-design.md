# Background plugin updates — design

Date: 2026-12-10. Status: approved by the user ("按设计做").

## Intent

Friends should get new Lobby Buddy releases without clicking anything. Today the plugin
can only toast "a new version is available"; the friend has to open LoL Plugin Manager
and press "Update all" (or run `install-update.cmd`). The user asked for automatic
updates ("能否实现自动更新") and chose the plugin manager over loading code remotely.

Why the manager: Pengu Loader 1.1.6 gives plugins no file access (its native bridge only
has LoadDataStore, SaveDataStore, OpenDevTools, OpenPluginsFolder, ReloadClient,
SetWindowTheme, SetWindowVibrancy), so a plugin cannot replace its own files.

## Goals

- Installed catalog plugins are updated to the latest GitHub release without the friend
  doing anything, no window, no UAC prompt.
- A new version reaches a friend whose PC sleeps instead of shutting down.
- In the client, the friend learns that a newer copy is on disk and can load it with one
  click when it is safe.
- The friend can turn automatic updates off in the manager window.

## Non-goals

- No background Pengu Loader install or repair, no background manager self-update
  (the window still does both when opened).
- No Windows notifications, no tray icon.
- No remote code loading.

## Anti-goals

- Never reload the client during champ select, a queue or a game.
- Never touch a linked plugin folder (a developer's working copy, as on the user's PC).
- Never ask for administrator rights in the background.

## Approaches considered

1. **Manager background update (chosen).** Proven install path (staging, file-lock retries,
   link refusal); files on disk are what runs. Needs the manager installed.
2. Remote loading: a tiny entry file imports the release from GitHub/CDN at every client
   start. No extra program, but untested in the client (may be blocked), depends on the
   network at each start, and what runs differs from what is on disk. Rejected by the user.
3. Per-user scheduled task instead of a resident process: no process between checks, but
   a scheduled task created by an unsigned exe looks like malware persistence to security
   software (one friend runs Webroot), and logon triggers need admin through schtasks.

## Design

### Manager

- **Background mode** `--background`: no window. Holds a named mutex so only one runs per
  user. Logs to `background.log` in the data folder (the window keeps its own log).
- **Start**: a shortcut `LoL Plugin Manager.lnk` in the user's Startup folder runs the
  installed exe with `--background` (ASCII file name: the Chinese `.lnk` name broke on a
  friend's PC through the ANSI code page).
- **Schedule**: first check about 1 minute after start, then a check whenever 6 hours
  have passed by wall clock (polled every few minutes, so it also fires after a PC wakes
  from sleep).
- **A check**: the same load as the window (catalog, installed plugins, latest releases),
  then install every row "Update all" would update. Linked plugins are skipped; a busy
  file, a network failure or access denied is logged and retried next check; one failing
  plugin does not stop the others.
- **No clash with the window**: plugin installs in either process take a shared named
  mutex; the background skips a check while the window holds it.
- **Window setting**: a checkbox "Update plugins automatically after sign-in"
  (zh: 开机后自动更新插件), stored as `autoUpdate` in `settings.json`, default on. Turning
  it on creates the Startup shortcut and starts the background process; turning it off
  removes the shortcut and signals the running background process to exit (named event).
  The first run of the new version turns it on.
- **After a self-update** the window restarts the background process, so the new code
  runs without waiting for the next sign-in.

### Lobby Buddy

- **Newer copy on disk**: every 10 minutes the plugin fetches its own `index.js` from
  Pengu's plugin URL (derived from `import.meta.url`, `cache: 'no-store'`) and reads
  `VERSION`. If it is newer than the running version: one toast per version
  ("Lobby Buddy {v} is downloaded. Reload to use it.") and the settings popover's
  version line shows "{v} downloaded · Reload".
- **Reload**: the Reload link calls `window.reloadClient()` only in the Lobby or None
  gameflow phase (or with no phase); otherwise it says to reload after the game.
- **"Newer on GitHub" toast** (unchanged check) now names LoL Plugin Manager first and
  keeps `install-update.cmd` as the alternative.

## Left to the builder

Exact poll interval inside the 6-hour schedule, mutex and event names, the fetch helper's
shape, toast wording in the four languages (en, zh-Hans, zh-Hant, ko), test layout.

## Testing and release

- Unit tests in both repos; manager e2e only on fake Pengu folders under `E:\tmp`
  (`make-fake-pengu.ps1`, then `smoke.ps1`), never `D:\Pengu Loader`.
- The on-disk detection is checked in the user's client only with their OK (their
  `plugins\lobby-buddy` is a junction to the dev repo).
- Releases (manager v1.1.0, Lobby Buddy 1.5.3) and pushes only on the user's word.
