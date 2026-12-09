# Plugin Manager for Pengu Loader: design

Date: 2026-12-09. Status: draft for the user's approval.
Name (the user's choice): 插件管家 / LoL Plugin Manager. Repo `lol-plugin-manager`, exe `PluginManager.exe`, code namespace `PluginManager`. Window title and shortcut: "插件管家" in Chinese Windows, "LoL Plugin Manager" otherwise.
This file moves into the manager's repo as `docs/superpowers/specs/2026-12-09-plugin-manager-design.md` once building starts.

## Intent

The user's friends play League of Legends on Windows (NA client) and are not technical. They should get the user's League client plugins (today: Lobby Buddy, formerly room-shuffle) from one download and a few clicks: no folders, no registry, no separate Pengu Loader setup. There is no plugin market for League client plugins, so the user wants a lightweight, CurseForge-like manager ("一个类似于轻量化的 curseforge 的插件整合，用来实现傻瓜式安装").

What success looks like: a friend who has never heard of Pengu Loader downloads one file, double-clicks it, clicks Install, answers one Windows admin prompt, restarts the client and has the plugin. Later, opening the manager shows "update available" and one click brings everything up to date.

## Decisions the user made

- The plugin list is the user's own list file in their GitHub repo; adding a plugin means adding an entry. For now it holds only the user's own plugins ("暂时只放我自己的").
- Updates happen when the friend opens the manager: it checks on open and offers one "Update all" button. No background task, no launcher shortcut.
- It is a single .exe (approach A below).
- Code signing comes later: v1 is unsigned (friends click "More info > Run anyway" once); apply to SignPath once the project is public, so the build runs in GitHub Actions from the start.

## Goals

1. One exe; double-click opens a window that lists the catalog's plugins with their state.
2. If Pengu Loader is missing, install it (official release, version pinned in the catalog, SHA-256 checked) and activate it, with one Windows admin prompt.
3. If Pengu is installed but not activated, activate it. If it is activated, allow turning it off (for troubleshooting a broken client).
4. Per plugin: install, update, turn off / on, remove.
5. On open: check plugin updates and the manager's own update; "Update all".
6. Chinese and English text.

## Non-goals (v1)

- Third-party / community plugins. The catalog format leaves room for them, but v1 only handles plugins packaged like Lobby Buddy.
- Updating Pengu Loader itself. Stable Pengu has been 1.1.6 since 2024-12-02; 1.2 is a different (Tauri) app in pre-release.
- Uninstalling Pengu Loader (Windows' Apps list does it; Pengu's uninstaller deactivates first).
- Background service, scheduled task, launcher shortcut, auto-start.
- Restarting the League client for the friend (the window says changes apply after a restart).
- Opening the manager from inside the League client.
- An uninstaller for the manager itself.
- Code signing, macOS, Windows 7/8.

## Anti-goals (would be a failure even if it works)

- Overwriting or deleting a linked plugin folder (junction or symlink). The user's own `D:\Pengu Loader\plugins\room-shuffle` is a junction to the dev repo.
- Running anything that is not the pinned official Pengu setup or a release of the user's own repos.
- A friend's client broken with no explanation: every failure shows a plain-language message and is written to a log file the friend can send.
- Publishing a repo or release, or touching `D:\Pengu Loader`, without the user's word.

## Facts it rests on

From Pengu Loader 1.1.6 source (github.com/PenguLoader/PenguLoader at tag v1.1.6):

- Setup (`scripts/setup.iss`): Inno Setup, `PrivilegesRequired=admin`, default dir `C:\Program Files\Pengu Loader`, `UsePreviousAppDir=yes`. `{app}` and `{app}\plugins` are created with `everyone-full` permissions, so a normal user can write plugins without admin. Standard Inno silent flags apply (`/VERYSILENT /SUPPRESSMSGBOXES /NORESTART`); the post-install launch is `skipifsilent`. Uninstall entry AppId `{3975A51B-215D-4331-A521-C54C85D1640F}`; its uninstaller runs `Pengu Loader.exe --uninstall` first.
- Release assets for v1.1.6: `pengu-loader-v1.1.6-setup.exe` (2,582,144 bytes) and `pengu-loader-v1.1.6.zip`.
- Activation (`loader/Program.cs`, `Main/Module.cs`, `Main/IFEO.cs`): `Pengu Loader.exe --install` / `--uninstall`. The exe's manifest is `requireAdministrator`. It shows a message box and returns -1 when the Loader window or the League client (core.dll in use) is running. IFEO mode writes `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\LeagueClientUx.exe` `Debugger` = `rundll32 "<dir>\core.dll", #6000 ` (note the trailing space). If the Pengu `config` file has `UseSymlink=true`, activation is instead a `version.dll` symlink in the League folder.
- Plugins (`Main/Plugins.cs`): `plugins\<name>\index.js`, `plugins\@author\<name>\index.js`, or `plugins\<file>.js`. Names starting with `.` or `_` are ignored. Pengu's own Plugins page turns a plugin off by renaming `index.js` to `index.js_` (or `x.js` to `x.js_`).
- Plugin files are read when the client UI loads; changes apply after a client restart.

Lobby Buddy (rename from room-shuffle in progress in another session, not yet pushed): repo `XuehangXu0907/lobby-buddy` (old URLs redirect), release assets `lobby-buddy-v<version>.zip` holding a `lobby-buddy\` folder whose `index.js` contains `export const VERSION = 'x.y.z'`. Its own installer deletes a plain old `plugins\room-shuffle` folder and leaves a junction alone. The rename was released on 2026-12-09 as v1.3.1, with two assets: `lobby-buddy-v1.3.1.zip` (folder `lobby-buddy\`) and `room-shuffle-v1.3.1.zip` (the same code in `room-shuffle\`, so the old 1.3.0 installer can still update). The catalog pattern `lobby-buddy-v*.zip` must not match the second one.

Platform: Windows 10/11 x64. .NET Framework 4.8 is built into Windows 10 1903+ and 11 (and Pengu's own loader is a .NET Framework app). GitHub is reachable for NA friends. Unauthenticated GitHub API calls are limited to 60 per hour per IP.

## Approaches considered

- A. Single exe, C# on .NET Framework 4.8 (chosen). One file of a few hundred KB, nothing else to install, a real window. Uses only framework assemblies. Cost: unsigned, so SmartScreen warns once; Windows 11 Smart App Control, where turned on, can block unsigned exes outright.
- B. A PowerShell window on top of `install-update.ps1`. No build step, readable source, but slow start, a console flash, a crude UI, and "PowerShell downloads and runs a program with ExecutionPolicy Bypass" is the pattern antivirus products block most.
- C. Electron or Tauri. Nicest UI, but Electron is 100+ MB and Tauri needs a Rust toolchain; too heavy for a list with buttons.
- Ruled out: a Pengu plugin as the manager. Since Pengu 1.1.2 plugins cannot write files, and it cannot install Pengu itself.

## Design

### Build and form

- C# WinForms app, target `net48`, SDK-style project built with `dotnet build` (the .NET SDK on this machine restores the .NET Framework reference assemblies). No third-party runtime DLLs; the output is one exe. Manifest `asInvoker`: opening it raises no admin prompt.
- Logic lives in plain classes behind small interfaces (file system, registry, processes, HTTP) so it can be unit-tested; the WinForms layer stays thin.
- A unit test project (net48) runs with `dotnet test`.
- A GitHub Actions workflow (windows-latest) builds, tests and, on a `v*` tag, attaches the exe to a GitHub release. It sits in the repo and is not pushed until the user says so.
- New git repo, local at `E:\VideoForCreate\pengu\lol-plugin-manager`, with the same repo-local git identity as the plugin repo (XuehangXu0907). The catalog file lives in this repo. (My call:) it becomes a public GitHub repo `XuehangXu0907/lol-plugin-manager` when the user says to publish, like Lobby Buddy; friends only get the manager from its public releases, so the catalog URL, the self-update check and the download link compiled into v1 all point at that public repo. Until then nothing is pushed.
- Registry reads use the 64-bit view (`RegistryView.Registry64`), since the IFEO key and Pengu's uninstall entry are 64-bit and a 32-bit process would be redirected.

### The window

```
+ 插件管家 1.0.0 -------------------------------------------+
| Pengu Loader 1.1.6   ● 已启用                     [停用]   |
| C:\Program Files\Pengu Loader                    [更改…]   |
+-----------------------------------------------------------+
| 开黑助手 Lobby Buddy                     1.3.0 → 1.4.0     |
| 自定义房间一键分队、评分、搜索邀请   [更新] [关闭] [删除]   |
+-----------------------------------------------------------+
| 其他插件（不在列表里）                                     |
| balance-buff-viewer          已关闭        [开启] [删除]   |
+-----------------------------------------------------------+
| [全部更新]            改动在重启英雄联盟客户端后生效        |
+-----------------------------------------------------------+
```

When Pengu is not found, the top row becomes one large "安装 Pengu Loader" button with a line saying the friend will see one Windows prompt and must close the League client first. A banner on top shows "插件管家有新版本 [更新]" when the manager itself is outdated. Language follows the Windows display language: any Chinese locale shows Simplified Chinese, anything else English.

### On open

1. Find Pengu Loader, in the order `install-update.ps1` uses: IFEO `Debugger` value, the uninstall entries (HKLM, HKLM WOW6432Node, HKCU), a running `Pengu Loader` process, the usual folders (including `C:\Program Files\Pengu Loader`), then the folder the friend picked earlier (saved in settings). "更改…" opens a folder picker. A folder counts when it holds `core.dll` or `Pengu Loader.exe`. A `--pengu-dir <path>` command-line option overrides everything (used for testing).
2. Read the catalog from the raw GitHub URL of `catalog.json` in the manager repo. If that fails, use the copy compiled into the exe. `--catalog <file>` overrides it (testing).
3. For each catalog plugin, read its latest GitHub release: version from the tag (`v1.4.0` -> `1.4.0`) and the asset matching its pattern.
4. Read the manager's own latest release.
5. Show the list. If GitHub cannot be reached, installed plugins still show with their state and a line says "连不上 GitHub，稍后再试".

### Pengu Loader states

- Not found: "安装 Pengu Loader". The manager downloads the setup from the catalog's pinned URL, checks its SHA-256, then restarts itself elevated (one UAC prompt) in a helper mode that runs the setup silently and then `Pengu Loader.exe --install`, and reports the result back. Before starting it checks that `LeagueClientUx.exe` and `Pengu Loader.exe` are not running and otherwise asks the friend to close them, with a Retry button.
- Found, not activated: "启用" runs `Pengu Loader.exe --install` (UAC from its own manifest), with the same running-process check.
- Activated: shows "已启用" and a "停用" button (confirm first) that runs `--uninstall`.
- "Activated" is read, never written, by the manager: IFEO `Debugger` equals the expected value (case-insensitive, trimmed) or, in symlink mode, `version.dll` in the League folder resolves to this `core.dll`. Pengu's own exe does every write.

### Plugin states and actions

Catalog plugins are looked up at `plugins\<folder>` and, failing that, at each name in `formerly` (for Lobby Buddy: `room-shuffle`).

| State | Shown | Buttons |
|---|---|---|
| Not installed | — | 安装 |
| Installed, older | `1.3.0 → 1.4.0` | 更新, 关闭, 删除 |
| Installed, current | `1.4.0 最新` | 关闭, 删除 |
| Turned off (`index.js_`) | `已关闭` | 开启, 删除 (and 更新 if older) |
| Linked folder (junction / symlink) | `开发版（链接）` | none |

- Installed version: read `export const VERSION = '(x.y.z)'` from `index.js` (or `index.js_`). That constant is the convention for the user's plugins. A folder without it counts as outdated, so 更新 reinstalls it. (My call:) a plugin found only under a `formerly` name always counts as outdated, even at the same version, so it is moved to the new folder name (the renamed Lobby Buddy may ship as 1.3.0 again).
- Install / update: download the zip to a temp folder, extract, require `<folder>\index.js`, copy to `plugins\_<folder>.new` (the leading underscore makes Pengu ignore it), rename the current folder to `plugins\_<folder>.old`, rename `.new` into place, delete `.old`. If any step fails, put `.old` back. A plugin that was turned off stays off after an update. A plain folder under a `formerly` name is removed after the new one is in place; a linked one is left alone.
- 关闭 / 开启: rename `index.js` <-> `index.js_` (single-file plugins: `x.js` <-> `x.js_`), the same as Pengu's own Plugins page, so both show the same state.
- 删除: confirm, then move the folder to the Recycle Bin.
- Plugins not in the catalog (folder, `@author\name`, single `.js`) are listed under "其他插件" with 关闭/开启 and 删除 only. Linked ones show without buttons.
- If a rename fails because a file is in use, the message asks the friend to close the League client and try again.
- "全部更新" updates every catalog plugin that has a newer release. The footer always says changes apply after the client restarts.

### Catalog format (`catalog.json` in the manager repo)

```json
{
  "schema": 1,
  "pengu": {
    "version": "1.1.6",
    "setupUrl": "https://github.com/PenguLoader/PenguLoader/releases/download/v1.1.6/pengu-loader-v1.1.6-setup.exe",
    "sha256": "<filled in at build time from the real file>"
  },
  "plugins": [
    {
      "id": "lobby-buddy",
      "name": { "en": "Lobby Buddy", "zh": "开黑助手" },
      "description": { "en": "…", "zh": "…" },
      "author": "XuehangXu0907",
      "repo": "XuehangXu0907/lobby-buddy",
      "asset": "lobby-buddy-v*.zip",
      "folder": "lobby-buddy",
      "formerly": ["room-shuffle"]
    }
  ]
}
```

A catalog with a higher `schema` than the exe knows is ignored in favour of the built-in copy, and the manager suggests updating itself.

### Manager self-update and first run

- Self-update: download the new exe next to the running one as `PluginManager.exe.new`, rename the running exe to `PluginManager.exe.old`, move the new one into place, restart; the next start deletes `.old`.
- First run: the manager copies itself to `%LOCALAPPDATA%\Programs\LoL Plugin Manager\PluginManager.exe`, creates a Start menu and a desktop shortcut, and runs from there, so a friend can find it again when Lobby Buddy says an update is out. (My call; the alternative is to run wherever it was downloaded.)

### Settings and log

`%LOCALAPPDATA%\LoL Plugin Manager\settings.json` (a Pengu folder the friend picked) and `log.txt` (actions, downloads, errors; trimmed to the last few hundred KB). A small "打开日志文件夹" link sits in the footer, for friends who need to send it to the user.

### Change in Lobby Buddy (another session's work)

Lobby Buddy's daily update toast should point to the manager ("打开插件管家更新" plus the manager's download link for friends who do not have it). That change belongs to the plugin's own session and repo; it is not built here.

## Testing

- Unit tests for: catalog parsing and schema handling; version compare; reading `VERSION`; Pengu detection with fake registry, process and file providers; activation check (IFEO value with trailing space, symlink mode); plugin scanning (folder, `@author`, single file, `index.js_`, junction, `.`/`_` names); install, update, the `.new`/`.old` swap and its rollback; turned-off plugins staying off; `formerly` migration; toggle; remove; the elevated helper's command lines with a fake process runner.
- End-to-end on this machine only against a fake Pengu folder (for example `E:\tmp\fake-pengu` with placeholder `core.dll` and `Pengu Loader.exe` files), always started with `--pengu-dir` and, where needed, `--catalog`: install a plugin release into it, turn it off and on, update from an older zip, remove, and a fake junction that must stay untouched. (My call:) a test-only option `--release-dir <folder>` makes the manager take plugin zips and versions from local files named like release assets instead of GitHub, so updates from an older zip can be tested without waiting for real releases; one run also installs the live `lobby-buddy-v1.3.1.zip` from GitHub with the built-in catalog to prove the download path.
- Order (my call): the manager's first release comes after Lobby Buddy's renamed release (done: v1.3.1 on 2026-12-09), so the built-in catalog needs no room-shuffle transition entry.
- Never on this machine: running the Pengu setup, `--install` or `--uninstall` (they would repoint the real Pengu activation). Those paths are covered by unit tests with a fake runner only and stay unverified until their first real run.
- First real run (the user's choice): one friend runs it while the user is online with them. For that the manager logs every step of the Pengu install (download, checksum, setup exit code, `--install` exit code, the IFEO value read back) and, when the Pengu step fails, shows a plain fallback: what failed, "把日志发给我" with the log folder opened, and the manual route (download Pengu from pengu.lol, click its switch). The repo gets a short first-run checklist (`docs/first-run-checklist.md`) for the user to follow on that call. Nothing ships to other friends before that run passes.

## Left to the builder

Exact layout, colours and icon; the test framework; JSON parsing with framework classes (`DataContractJsonSerializer` or `JavaScriptSerializer`); timeouts and retries; how the elevated helper reports back (exit code plus a result file is enough); log trimming.
