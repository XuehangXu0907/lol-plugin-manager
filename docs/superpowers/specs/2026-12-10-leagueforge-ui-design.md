# Leagueforge: game-style look, first-run guide, icon and name — design

Date: 2026-12-10. Status: draft, waiting for the user's approval.

## Intent

The manager is for the user's friends, who are not technical ("需要傻瓜式的"). Today the
window is a plain Windows dialog: system grey, default buttons, the WinForms default icon
in the title bar, and half of a 982×896 window empty. Some friends saw no icon at all: the
exe has no icon resource (`PluginManager.csproj` has no `ApplicationIcon`), and on one
friend's PC the Chinese shortcut `插件管家.lnk` was saved as `????.lnk` (WScript.Shell
writes the name through the ANSI code page).

The user asked for:

- a look that is "偏游戏性 类似于 curseforge" — game-like, in the spirit of addon managers;
- guidance the first time a friend sets it up ("需要一些引导性 在第一次设置时");
- a real exe icon;
- an English name instead of 插件管家: **Leagueforge** ("叫Leagueforge就可以").

## Goals

- The window follows draft A (`assets/2026-12-10-leagueforge-draft-a.png`, left half;
  source `assets/2026-12-10-leagueforge-mock.html` with `?theme=a`): dark navy, thin gold
  borders, teal accents, plugin cards with emblems, a footer with "Update all" and the
  automatic-update switch.
- A first-run guide walks a new friend through Pengu Loader, plugin choice and the end
  state, one step per page (draft A, right half).
- The exe carries its own icon, so Explorer, the taskbar, the title bar and every shortcut
  show it.
- "Leagueforge" is the name everywhere a person can see it, in Chinese and English.
- Friends on 1.0.0 upgrade in place: settings, logs, installed plugins and the automatic
  start keep working.

## Non-goals

- No new plugin-management features: same actions, same rules (links untouched, staging,
  NeedsAdmin, retries).
- No animations, no store or browse page, no plugin screenshots, no tray icon.
- No renaming of internal identifiers: data folder `%LOCALAPPDATA%\LoL Plugin Manager`,
  install folder `%LOCALAPPDATA%\Programs\LoL Plugin Manager`, the installed file
  `PluginManager.exe` in it, mutex and event names, temp-folder prefixes, the GitHub repo
  `XuehangXu0907/lol-plugin-manager` and the catalog URL. (A repo rename may come later as
  its own decision; GitHub redirects old URLs.)

## Anti-goals

- No Riot art, logos or fonts (Beaufort, Spiegel). Colours only; the icon and emblems are
  our own drawings.
- The guide never starts a UAC prompt or an install without the friend pressing the button
  that says so, and can be skipped on every step.
- The smoke test's UI Automation names (`install:lobby-buddy`, `auto-update`, …) and the
  tested Controller/ViewState behaviour must not break.
- No text below a 4.5:1 contrast ratio against its background.

## Approaches

1. **WinForms with a custom dark theme (chosen).** Keep the existing form, controller and
   tests; paint panels, cards, buttons, pills and the switch ourselves (GDI+: gradients,
   thin borders, rounded or square corners all possible). Single exe, no new dependency.
   Cost: no animations; some system parts (folder picker, scrollbars) stay closer to
   Windows defaults.
2. WPF rewrite of the view: smoother result (vector scaling, templates, animations), still
   in .NET Framework 4.8 and a single exe, but the whole view layer and its tests are
   rewritten — roughly two to three times the work.
3. HTML in WebView2: most freedom, but needs the WebView2 runtime plus extra DLLs (no
   longer one file) and makes antivirus suspicion likelier for an unsigned exe.

Claude proposed 1 in chat; the user did not object and went on to choose the look.

## Decided by the user

- Look: draft A, gold ("金色"), over draft B (orange, CurseForge-like).
- Name: Leagueforge. Claude had suggested names without "League" (Hexforge, Riftkit,
  Plugsmith) so the tool would not look like an official Riot product; the user chose
  Leagueforge.
- First-run guidance and a new exe icon.

## Design

### Palette and type

From draft A (CSS in the mock is the reference):

| Token | Value | Use |
|---|---|---|
| window | gradient `#0C1B30` → `#06121F` → `#010A13` (top-left to bottom-right) | window background |
| caption | `#010A13` | title bar, footer (85 % over the window) |
| panel | `#0D1B2C` | cards |
| border | `#3C2F12`; left edge of cards `#785A28` | card borders |
| gold | `#C8AA6E` (light `#F0E6D2`, dark `#785A28`) | headings, primary-button border, links, gradient rule |
| text | `#F0E6D2` | names, body text |
| muted | `#8C8A82` (4.9:1 on panel) | descriptions, paths, counts |
| teal | `#0AC8B9` | "on" status, new-version chip, switch on, focus glow |
| error | builder's pick, red family, ≥ 4.5:1 on panel | error banners and texts |

Fonts stay as today: Microsoft YaHei UI (Chinese), Segoe UI (English); headings bold, a
step larger, in gold.

### Main window (draft A, left)

Top to bottom:

- **Header**: app icon (about 46 px), "Leagueforge" in gold, subtitle
  (zh "英雄联盟客户端插件 · 一键安装，自动更新", en "Plugins for the League client ·
  one-click install, automatic updates"), and a thin gold gradient rule under it.
- **Pengu Loader card**: emblem, "Pengu Loader 1.1.6", a status pill (teal "● 已开启",
  muted "○ 已关闭", or not installed), the folder path, and today's buttons.
- **Plugins** section title with a count, then one card per catalog plugin: emblem, name,
  description, chips for the installed version and a new version (teal), and today's
  buttons. The row's main action (Install / Update) is the primary button; the others are
  plain.
- **Other plugins (not in the list)**: dimmed cards, as today.
- **Banners** (offline, built-in catalog, manager update, needs admin, load failure) become
  cards with a coloured left edge (teal for information, gold for an action, red for
  errors). Their texts and buttons stay.
- **Footer**: "Update all" (primary), the automatic-update switch drawn as a toggle (still
  a CheckBox for UI Automation and the tests), and "打开日志文件夹" as a gold link.
- The window opens at about 860×640 logical pixels and scrolls when the list grows.

Buttons stay real `Button` controls (owner-drawn), so keyboard use and UI Automation keep
working: primary = gold border, dark gradient, light bold text; plain = grey border, muted
text; hover brightens the border; disabled dims; keyboard focus shows a visible outline.

Emblems: Pengu Loader gets a ringed "P"; Lobby Buddy the two-figure hexagon from the draft;
any other catalog plugin a hexagon with its initials. Drawing technique is the builder's.

### Dialogs and title bar

- Message boxes (information, warning, yes/no) and `Prompt` use the same palette. The folder
  picker stays the Windows one.
- The standard Windows title bar stays (snap, minimise, close), switched to dark with
  `DwmSetWindowAttribute` (immersive dark mode; on Windows 11 also caption colour `#010A13`
  and text colour `#A09B8C`). Systems that refuse keep the default bar.

### First-run guide (draft A, right)

**When it shows**: at window start, when the setting `guideDone` is not true and setup is
incomplete — Pengu Loader missing or off, or no catalog plugin installed. A friend on 1.0.0
whose setup is complete never sees it (`guideDone` is saved as true). Under the test flags
it shows only when its own conditions hold (the smoke test needs to reach it).

**Where**: in the main window, replacing the main content, with a stepper on top
(✓ done, current highlighted in gold, later steps muted) and a bar at the bottom with
"跳过引导", "上一步" and the step's main button.

**Steps**:

1. **欢迎** — what Leagueforge does (installs Pengu Loader and the plugins, keeps them up to
   date), about one minute. Button: 开始.
2. **Pengu Loader** — what it is (the free tool the client loads plugins through). Before
   the button: Windows will ask once "是否允许此应用对你的设备进行更改？", press 是; if
   antivirus asks, allow it. Button: 安装 Pengu Loader (or 开启 when installed but off).
   Progress and errors show in the step, with today's error texts. When it is installed
   and on, the step shows ✓ and the button becomes 下一步.
3. **选择插件** — the catalog plugins with check boxes, Lobby Buddy checked. Button:
   安装所选 (today's install path); each plugin shows its result.
4. **完成** — the automatic-update switch (on, the same setting as the footer's) and what
   happens next: restart the League client; Lobby Buddy's gear appears in the lobby.
   Button: 完成 → main window.

"跳过引导" and 完成 save `guideDone` = true. Closing the window mid-guide saves nothing,
so the guide comes back next time if setup is still incomplete.

**Client check on step 4 (Claude's addition; the user can strike it)**: while step 4 is
open, every two seconds Leagueforge looks for `LeagueClientUx.exe` and reads its module
list, as `tools/pengu-check.cmd` does (working tree, not committed): Pengu is loaded when a
module `core.dll` is present, or a `version.dll` outside the Windows folder (Pengu's symlink
mode). The step shows: client not running → "打开客户端后，这里会显示插件是否加载成功";
loaded → "✓ 客户端已加载 Pengu Loader"; not loaded → "客户端没有加载 Pengu Loader：完全退出
客户端再打开" plus a way to the log folder. Read-only. Why: the first friend's setup showed
Pengu as activated while the client never loaded it, and nobody could tell from the window.

### Icon

- Draft A's icon (`assets/2026-12-10-leagueforge-icons.png`, left): navy hexagon, gold
  gradient frame, thin inner ring, teal puzzle piece. Refine the puzzle piece (the knobs are
  too large in the draft). At 16–24 px drop the inner ring and thicken the frame.
- The `.ico` holds 16, 20, 24, 32, 40, 48, 64 and 256 px (256 PNG-compressed).
- Commit the source (SVG) and the script that renders it to the `.ico`, so it can be
  regenerated. CI does not need to run it.
- `ApplicationIcon` in the csproj; the window's title bar and taskbar use the same icon.
  Shortcuts take it from the exe.

### Name: Leagueforge

- **Text**: `Strings` "title" becomes "Leagueforge" in both languages; every string that
  names 插件管家 / LoL Plugin Manager names Leagueforge. Window title "Leagueforge 1.1.0".
  Assembly metadata (Product, Title, FileDescription) "Leagueforge", which Explorer and Task
  Manager show. Log lines say Leagueforge.
- **Shortcuts**: desktop and Start menu `Leagueforge.lnk`; the Startup shortcut becomes
  `Leagueforge.lnk` (was `LoL Plugin Manager.lnk`). At window start, in the Desktop, Start
  menu Programs and Startup folders, remove any `.lnk` whose target is the installed exe
  and whose name is not the new one (covers `插件管家.lnk`, a broken `????.lnk` and the old
  Startup shortcut). Shortcuts pointing anywhere else are never touched.
- **Download file**: the assembly is named Leagueforge, so the release asset and the friend
  link become `…/releases/latest/download/Leagueforge.exe`. Each release also attaches the
  same file as `PluginManager.exe`, because 1.0.0 looks for that asset to update itself.
  1.1.0 and later look for `Leagueforge.exe`. The installed copy keeps its path (see
  Non-goals).
- **Docs**: README (zh/en), `docs/first-run-checklist.md`, `docs/release.md`, the release
  workflow, and the texts of `tools/pengu-check.cmd` / `pengu-fix.cmd`.
- **Lobby Buddy** (repo `room-shuffle`, branch `public`): its update toast and READMEs name
  Leagueforge instead of 插件管家 / LoL Plugin Manager.

### DPI and accessibility

- Painting uses the existing `UiScale` factor; check at 100 % and 150 %.
- Tab order, Enter and Space on buttons, Esc on dialogs keep working.
- UI Automation names stay as they are.

### Testing

- Existing tests stay green; view tests are adapted where a control's type changes.
- New unit tests: when the guide shows (incomplete vs complete setup, `guideDone`), skip and
  完成 persist, closing mid-guide does not; shortcut clean-up removes only shortcuts that
  point at our exe (fake shortcuts); every string naming the product says Leagueforge; the
  built exe has an icon resource with the listed sizes; palette text/background pairs meet
  4.5:1; the module check classifies loaded / not loaded / not running from fake module
  lists.
- Smoke test: a new phase on an empty fake Pengu folder opens with the guide, skips it and
  finds `guideDone` saved; screenshots of the main window and each guide step at 100 % and
  150 % go to `E:\tmp\plm-shots` for review.
- The release workflow uploads `Leagueforge.exe` and `PluginManager.exe`.

### Version and branch

Ships as 1.1.0 together with the background updates: branch `leagueforge-ui`, started from
`background-update`. Merge, push and release only on the user's word.

## Settled after the builder check (Claude's calls)

- **Client check states**: four, not three. When the module list cannot be read (access
  denied, e.g. a client started as administrator), the step says neutrally that it cannot
  check, never "not loaded".
- **When the guide shows**: "no catalog plugin installed" counts only plugins of the
  catalog in use (online or built-in). It runs in the window after self-install and the
  relaunch, so it shows once. Skipping saves `guideDone`, so a friend who keeps Pengu off
  on purpose sees it again only if they closed it instead of skipping.
- **Tests and the guide**: under any test flag the guide neither reads nor writes
  `guideDone` (settings live in the real data folder) and does not show, unless the new
  flag `--guide` forces it on. Existing smoke phases are unaffected; the new phase passes
  `--guide`.
- **Shortcut clean-up**: `IShortcuts` gains a way to read a shortcut's target
  (WScript.Shell). The clean-up runs only at window start, before `EnsureAutoStart`, which
  then creates `Leagueforge.lnk` in Startup if automatic updates are on. A shortcut whose
  target cannot be read is left alone. (A `????.lnk` probably was never saved, since `?` is
  not allowed in file names; nothing to find then.)
- **Install path and updates**: `SelfInstall.InstalledExePath()` builds the folder from
  `AppInfo.ProductName` today; the install folder name becomes its own constant
  (`LoL Plugin Manager`) so the rename does not move it. 1.1.0 downloads the
  `Leagueforge.exe` asset and installs it at the unchanged path. The `PluginManager.exe`
  asset is byte-identical (same checksum). Nothing finds the manager by process or file
  name: the background process, the install lock and relaunch use paths and mutex names.
- **Window size**: about 860×640 by default, minimum about 720×560; content flows and
  scrolls, at 150 % too.
- **Step 3**: every catalog plugin starts checked (the catalog is the user's own list);
  the button is disabled when none is checked. After a partial failure the friend can retry
  or go on to step 4; the main window can retry later. The step shows even with one plugin.
- **Closing during an install** behaves as the window does today.
- **UI Automation names** for the guide's controls are the builder's choice, in the style
  of the existing ones.
- **Version**: the bump to 1.1.0 happens at release time (`docs/release.md`), not on this
  branch; the title shows `AppInfo.Version`.

## Left to the builder

Exact sizes and spacing, hover details, how custom controls are structured, the emblem
drawing technique, scrollbar styling, the icon tool chain, and the exact guide wording in
Chinese and English within the meaning above.
