# Leagueforge installs apps: the standalone Lobby Buddy

Date: 2026-12-11. Status: draft for the user's approval.

## Intent

The user sees Leagueforge as the one place their friends get everything they make, "类似于一个整合版的发布器"
(an all-in-one launcher). Today it only handles Pengu Loader plugins, so the standalone Lobby Buddy app
(XuehangXu0907/lobby-buddy-app, a single `LobbyBuddy.exe` per GitHub release) is missing from it: "league forge也要能看到".

The app exists for friends who cannot or will not install Pengu Loader. Asked whether such friends should also use
Leagueforge, only for the app, the user said yes ("要，可以只装独立版"). Friends who do use Pengu get from the app what
the plugin lacks: the in-game augment tier labels.

## Decisions the user made

- Leagueforge installs, updates and opens apps, not only plugins (all-in-one launcher).
- A friend without Pengu Loader can use Leagueforge for apps alone.
- Layout A: the main window has two sections, **Apps** and **Plugins**, instead of one mixed list.
- Earlier (12-10): Leagueforge stays a manager. It does not take over the app's own features.

## Goals

- The Lobby Buddy app shows in Leagueforge with its installed and latest version and the buttons **Install**,
  **Update**, **Open** and **Remove**.
- It is kept up to date like plugins: by **Update all**, and in the background after sign-in and every 6 hours.
- Without Pengu Loader, apps install, update and open as usual. Plugins say they need Pengu Loader first.
- The first-run guide lets a friend pick apps, plugins or both, and asks for Pengu Loader only when a plugin is picked.
- New apps can be added later through `catalog.json` alone, without a new Leagueforge release.

## Non-goals

- No change to the app itself. It does not learn that Leagueforge manages it.
- Leagueforge does not look for copies of the app installed elsewhere, such as a hand-downloaded `LobbyBuddy.exe` in
  Downloads. Installing through Leagueforge makes its own copy. The app's single-instance lock already stops two
  copies from running at once, and both share one settings folder.
- No installer framework (MSI, MSIX) and no entry under Windows "Installed apps".
- No apps from anywhere but a GitHub release named in the catalog.

## Anti-goals

- Never run or install an exe whose SHA-256 does not match the digest GitHub reports for that release asset. An app
  without a digest is not offered.
- Never close a running app. An update while the app runs takes effect when it is next started. A removal while it
  runs is refused with a plain message.
- No administrator prompt for apps.
- A friend without Pengu Loader must not be pushed through Pengu steps they did not ask for.

## Approaches considered

- **A. Separate Apps and Plugins sections (chosen by the user).** It is clear for friends without Pengu which rows
  work for them. New apps and plugins each have their own place. Costs more UI and code change.
- **B. One list with a kind tag on each row.** Smaller change and a shorter window, but every row must explain
  whether it needs Pengu, and a longer list gets harder to read.
- **C. Show the app only as a download link.** Rejected: it is not a launcher. Friends would update by hand.

## Design

### Catalog

`catalog.json` gets an optional `apps` array next to `plugins`. Older Leagueforge versions ignore it, because
DataContractJsonSerializer skips unknown members. `schema` stays 1. The built-in copy in the exe gets the same entry.

```json
"apps": [
  {
    "id": "lobby-buddy-app",
    "name": { "en": "Lobby Buddy app", "zh": "开黑助手独立版" },
    "description": {
      "en": "Augment tier labels in game, and lobby tools without Pengu Loader.",
      "zh": "游戏内海克斯等级标签，以及不需要 Pengu Loader 的开黑工具。"
    },
    "author": "XuehangXu0907",
    "repo": "XuehangXu0907/lobby-buddy-app",
    "asset": "LobbyBuddy.exe",
    "folder": "Lobby Buddy"
  }
]
```

The loader rejects the following. Unlike a bad plugin entry, which makes the whole downloaded catalog fall back
to the built-in copy, a bad app entry costs only that app:

- an `id` that repeats a plugin's or another app's id;
- an `asset` that is not a plain `*.exe` file name;
- a `folder` that is not a plain folder name;
- a `repo` that is not `owner/name`.

A rejected app is dropped and logged, and the rest of the catalog loads.

### Where an app lives

- Program: `%LOCALAPPDATA%\Programs\<folder>\<asset>`, here `%LOCALAPPDATA%\Programs\Lobby Buddy\LobbyBuddy.exe`. This
  is a per-user folder, as Leagueforge's own install uses, so no administrator prompt is needed.
- Shortcut: a Start-menu entry with a fixed name, the catalog `folder` ("Lobby Buddy"), the same in every
  language, so a language switch never leaves a stale shortcut (my call). The Startup shortcut uses the same name.
- App data: the app's own settings and logs (`%LOCALAPPDATA%\LobbyBuddy`) belong to the app. Leagueforge never
  touches them.

### Installed version and state

- **Installed:** the exe exists at that path. Its version is the file's ProductVersion up to `+`, so
  `0.1.0+4d6877a` reads as 0.1.0. The app stamps ProductVersion from its `<Version>`, and its release tag is
  `v<Version>` (checked on v0.1.0); the app's release steps keep the two equal. An unreadable version shows as
  "version unknown" and offers Update by hand. The background check updates an app only when its installed
  version reads and is older, so an unreadable one never re-downloads every 6 hours (my call).
- **Latest:** the GitHub release's version and the asset's SHA-256 digest, read by the existing release source.
  A release whose asset has no digest shows the row with "this version has no checksum and cannot be installed",
  with no Install or Update; the background check skips it and logs why (my call). Plugins keep today's rule.
- **Running:** a process runs from that exact path.
- **Row states:** not installed, up to date, update available, and running (shown beside the version, e.g.
  "Running").

### Install, update, open, remove

- **Install:**
  1. Download into Leagueforge's work folder.
  2. Check the SHA-256 against the digest. A missing digest is a failure.
  3. Move the exe into place.
  4. Create the Start-menu shortcut.
- **Update:** the same download and check. Then replace the exe by renaming, the way Leagueforge updates itself: a
  running exe can be renamed but not overwritten, and the `.old` copy is deleted at a later check. If the app was
  running, the row says the new version starts the next time the app is opened.
- **Open:** start the exe. While it runs, the button is disabled and the row says "Running". The app is a tray
  app: a second start would only show the app's "already running" warning.
- **Remove:** refused while the app runs ("exit Lobby Buddy from its tray icon first"). Otherwise the program
  folder and its Start-menu and Startup shortcuts go to the Recycle Bin, as plugin removal does.
- **Start with Windows:** a per-app switch, off by default (my call: a tray app helps only while it runs, and
  friends forget to start it). It adds or removes a shortcut in the Startup folder. The row shows the switch only
  while the app is installed.

### Main window

The list gets an **Apps** section above **Plugins** (and above **Other plugins**). The Pengu Loader card stays at
the top: the user chose layout A with it there. The Apps section is left out when the catalog has no apps (an
older built-in copy, say).

```
Leagueforge 1.3.0
┌ Pengu Loader            not installed   [Install Pengu Loader] ┐
Apps  1
┌ Lobby Buddy app   0.1.0 → 0.2.0                [Update][Remove] ┐
│ Augment tier labels in game, lobby tools without Pengu Loader    │
│ [○] Start with Windows                                  [Open]   │
Plugins  1   needs Pengu Loader
┌ Lobby Buddy   (install Pengu Loader first)                       ┐
```

- Without Pengu Loader, plugin rows stay visible with "needs Pengu Loader" and no install button, as today.
- **Update all** also updates apps.
- The footer switch "Update plugins automatically after sign-in" becomes "Update automatically after sign-in", and
  it covers apps too.

### Background updates

- `UpdateInBackgroundAsync` updates apps whether or not Pengu Loader is there. Plugins update only when it is
  there, as today.
- An app that runs is still updated by the rename. Its new version starts next time.
- A failure is logged and retried at the next check, as for plugins.

### First-run guide

- **Steps:** Welcome → **Choose** → Pengu Loader → **Install** → Done (my call):
  - **Choose:** apps and plugins, each with a tick box; the button is Next.
  - **Pengu Loader:** today's step, only when a plugin is ticked and Pengu Loader is missing or off. Back
    returns to Choose, where the plugin can be unticked.
  - **Install:** today's plugin step without tick boxes: the ticked apps and plugins, Install, a result line under
    each, and a retry for failures.
  - The step chips show the Pengu step only when it applies (four or five chips).
- **Default ticks:** the Lobby Buddy app is ticked when Pengu Loader is not found, and the plugin when it is (my
  call). The friend can change either.
- **When the guide shows:** when nothing from the catalog is installed, or when a plugin is installed while Pengu
  Loader is missing or off. A friend with only the app installed and no Pengu is done.
- **Done step:**
  - The League client check shows only when a plugin was installed.
  - With an app installed, the step offers **Open** and the Start-with-Windows switch for it.
- **Leagueforge 1.0-1.2 friends:** they have `guideDone` saved and do not see the guide again. They find the app
  in the new Apps section.

### Strings

Every new text comes in both of Leagueforge's languages (zh, en).

### Release

- Leagueforge 1.3.0.
- The `apps` entry goes into `catalog.json` on main when 1.3.0 is released. Older versions ignore it.
- The Leagueforge README gets an Apps section and new pictures.
- The app's README names Leagueforge as the easy way to install and update it.

## Left to the builder

- **Code layout:** how app rows fit in the model and the views, e.g. a separate `AppRow` beside `PluginRow` or a
  shared base, and how the guide's choice list holds both kinds.
- **Running detection:** how to tell that a process runs from the app's path. An existing helper reads a
  process's main module path.
- **Old copies:** when the `.old` copy is deleted.
- **Offline:** what an Apps row shows when GitHub cannot be reached; it behaves like a plugin row.
- **Tests:** follow the existing patterns, fake HTTP and fake folders, never the real `D:\Pengu Loader`. Running
  the real app in a test is not needed.
