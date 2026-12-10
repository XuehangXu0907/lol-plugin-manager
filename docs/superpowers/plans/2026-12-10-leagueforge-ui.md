# Leagueforge UI Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Rename the manager to Leagueforge, give it its own icon, a dark gold game-style window, themed dialogs and a four-step first-run guide with a client-load check.

**Architecture:** Stay on WinForms (.NET Framework 4.8, one exe). Identity first (name, assembly, icon, shortcuts), then a small theme layer of owner-drawn controls (`ThemedButton`, `Card`, `ToggleSwitch`, `Pill`, `Emblem`) that the existing views adopt without changing control names, then the guide as a pure model (`Guide`) plus a view (`GuidePanel`) hosted by `MainForm`, and a read-only client check (`ClientCheck`). Controller/ViewState logic stays as it is.

**Tech Stack:** C# 7.3 / .NET Framework 4.8 WinForms + GDI+, xUnit (`dotnet test tests/PluginManager.Tests`), PowerShell UI Automation smoke test (`tests/e2e`), Edge headless for icon rendering. Lobby Buddy: ES modules, `node --test`.

**Spec:** `docs/superpowers/specs/2026-12-10-leagueforge-ui-design.md` (drafts in `docs/superpowers/specs/assets/`).

## Global Constraints

- Branch `leagueforge-ui` (from `background-update`). Commits as `XuehangXu0907 <x718389@gmail.com>`, ending with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. No push, merge, tag or release.
- Product name everywhere a person can see it: `Leagueforge` (both languages). The strings 插件管家 and "LoL Plugin Manager" must not appear in any user-visible text.
- Internal names do not change: data folder `%LOCALAPPDATA%\LoL Plugin Manager`, install folder `%LOCALAPPDATA%\Programs\LoL Plugin Manager`, installed file `PluginManager.exe`, mutex/event names `Local\LoLPluginManager.*`, temp prefixes, repo `XuehangXu0907/lol-plugin-manager`, catalog URL.
- Palette (from the spec): window gradient `#0C1B30` → `#06121F` → `#010A13`; caption `#010A13`, caption text `#A09B8C`; panel `#0D1B2C`; border `#3C2F12`; card edge `#785A28`; gold `#C8AA6E` (light `#F0E6D2`, dark `#785A28`); text `#F0E6D2`; muted `#8C8A82`; teal `#0AC8B9`; error `#FF5A6E`. Every text/background pair ≥ 4.5:1.
- Fonts as today: Microsoft YaHei UI (zh), Segoe UI (en). No Riot art, logos or fonts.
- Every existing UI Automation name stays (`root`, `update-all`, `restart-note`, `open-log`, `auto-update`, `pengu-*`, `others-header`, `banner-text`, `retry`, `self-update`, `<action>:<key>`, `prompt-*`).
- No new NuGet or runtime dependency. No WPF, no WebView2.
- Tests run only on fakes and temp folders; the smoke test only under `E:\tmp`; never against `D:\Pengu Loader`, the real Startup folder, real shortcuts, or the real `settings.json` (test flags must never write `guideDone`).
- Lobby Buddy changes go to `E:\VideoForCreate\pengu\room-shuffle`, branch `public`, not pushed.
- `tools/pengu-check.cmd` and `tools/pengu-fix.cmd` are untracked friend scripts: their texts get the new name in the working tree only; they stay uncommitted.

## Review Focus

1. A large display scale on a small screen (1366×768 at 125–150 %): the main window and every guide step open inside the screen and nothing is cut off at the right or bottom.
2. A friend on 1.0.0 who self-updates in place: their 插件管家 desktop and Start-menu shortcuts become `Leagueforge.lnk`, the old Startup shortcut is replaced, automatic updates keep running, nothing else on the desktop is touched.
3. Windows high-contrast mode or a light system theme: the owner-drawn window stays readable (no system colour mixed with our dark palette into unreadable text).
4. The guide interrupted: the UAC prompt declined, antivirus blocking the Pengu install, the window closed mid-install, or the League client open during step 2 — each ends in an explained state the friend can retry or skip.
5. Long text in owner-drawn controls: English button labels, long plugin descriptions and 18 pt text measure correctly (no clipped button text, no overlapping chips).

---

### Task 1: Name Leagueforge and the download file

**Files:**
- Modify: `src/PluginManager/AppInfo.cs`, `src/PluginManager/PluginManager.csproj`, `src/PluginManager/App/SelfInstall.cs`, `src/PluginManager/App/SelfUpdate.cs`, `src/PluginManager/UI/Strings.cs`, `src/PluginManager/Program.cs`, `src/PluginManager/UI/MainForm.cs` (comment only), `.github/workflows/build.yml`
- Test: `tests/PluginManager.Tests/UI/StringsTests.cs`, `UI/ViewTests.cs`, `App/SelfInstallTests.cs`, `App/SelfUpdateTests.cs`, new `App/IdentityTests.cs`

**Interfaces:**
- Produces: `AppInfo.ProductName = "Leagueforge"`, `AppInfo.InstallFolderName = "LoL Plugin Manager"`, `AppInfo.DownloadName = "Leagueforge.exe"`, `AppInfo.UserAgent = "leagueforge/1.0.0"`; `AppInfo.ProductNameZh` removed; `AppInfo.ExeName` and `DataFolderName` unchanged. `SelfUpdate.AssetName == AppInfo.DownloadName`. Assembly name `Leagueforge` (the built file is `Leagueforge.exe`).

- [ ] **Step 1: Write the failing tests**

```csharp
// StringsTests
[Fact] public void TitleIsLeagueforgeInBothLanguages()  // Strings.Get("title") == "Leagueforge" for "zh" and "en"
[Fact] public void NoTextNamesTheOldProduct()           // no value of any key, either language, contains "插件管家" or "LoL Plugin Manager"
// ViewTests.WindowTitleShowsTheVersion data becomes ("en", "Leagueforge 1.0.0"), ("zh", "Leagueforge 1.0.0")
// SelfInstallTests
[Fact] public void InstalledPathKeepsTheOldFolderAndFile() // InstalledExePath() ends with @"Programs\LoL Plugin Manager\PluginManager.exe"
// SelfUpdateTests
[Fact] public void LooksForTheLeagueforgeAsset()        // SelfUpdate.AssetName == "Leagueforge.exe"
// IdentityTests
[Fact] public void AssemblyIsNamedLeagueforge()          // typeof(Controller).Assembly.GetName().Name == "Leagueforge"
[Fact] public void FileVersionInfoShowsLeagueforge()     // FileVersionInfo of that assembly: ProductName and FileDescription == "Leagueforge"
```

- [ ] **Step 2: Run them to see them fail**

Run: `dotnet test tests/PluginManager.Tests --filter "FullyQualifiedName~StringsTests|FullyQualifiedName~IdentityTests|FullyQualifiedName~SelfInstallTests|FullyQualifiedName~SelfUpdateTests|FullyQualifiedName~WindowTitle"`
Expected: FAIL (title is 插件管家 / LoL Plugin Manager; assembly is PluginManager; no `DownloadName`).

- [ ] **Step 3: Implement**

- `AppInfo` as in Interfaces. `SelfInstall.InstalledExePath()` builds `Programs\<InstallFolderName>\<ExeName>`.
- csproj: `<AssemblyName>Leagueforge</AssemblyName>`, `<Product>Leagueforge</Product>`, `<AssemblyTitle>Leagueforge</AssemblyTitle>`; `RootNamespace` stays `PluginManager` (the catalog resource keeps its LogicalName).
- `Strings`: `title` → `Leagueforge` / `Leagueforge`; `catalog.newer` → 插件列表需要新版 Leagueforge，请先更新 Leagueforge。 / The plugin list needs a newer Leagueforge. Please update it first.; `self.update` → Leagueforge 有新版本 {0} / Leagueforge {0} is available.
- `Program.cs`: log lines say `Leagueforge`; `SelfInstall.Install(..., AppInfo.ProductName, ...)` instead of `Strings.Get("title")`.
- `build.yml`: build, then copy `bin/Release/net48/Leagueforge.exe` to `PluginManager.exe` beside it (byte-identical, for 1.0.0 self-update); upload and attach both files.

- [ ] **Step 4: Run the whole suite**

Run: `dotnet test tests/PluginManager.Tests`
Expected: PASS. Any test that used the old title or `PluginManager.exe` as the assembly file is updated to the new facts, not deleted.

- [ ] **Step 5: Commit** — `git commit -m "Name the product Leagueforge; download file Leagueforge.exe"`

---

### Task 2: The Leagueforge icon

**Files:**
- Create: `assets/icon/leagueforge.svg`, `assets/icon/leagueforge-small.svg`, `assets/icon/build-icon.ps1`, `src/PluginManager/leagueforge.ico`, `src/PluginManager/UI/AppIcon.cs`
- Modify: `src/PluginManager/PluginManager.csproj`, `src/PluginManager/UI/MainForm.cs`, `src/PluginManager/UI/Prompt.cs`
- Test: new `tests/PluginManager.Tests/UI/IconTests.cs`

**Interfaces:**
- Produces: `UI.AppIcon.Shared` (`System.Drawing.Icon`, one instance, never disposed by callers); embedded resource `PluginManager.leagueforge.ico`.

- [ ] **Step 1: Write the failing tests**

```csharp
[Fact] public void ExeCarriesAnIcon()            // ExtractIconEx(typeof(Controller).Assembly.Location, -1, ...) >= 1
[Fact] public void EmbeddedIconHasEverySize()     // ICONDIR of the resource stream: widths {16,20,24,32,40,48,64,256}, 32 bpp
[Fact] public void WindowUsesTheAppIcon()         // new MainForm(null, new Options()).Icon is AppIcon.Shared
```

- [ ] **Step 2: Run to see them fail** — `dotnet test tests/PluginManager.Tests --filter FullyQualifiedName~IconTests`. Expected: FAIL (no icon resource, `AppIcon` missing).

- [ ] **Step 3: Draw and build the icon**

- `leagueforge.svg` (viewBox 0 0 100 100) is draft A's icon (`docs/superpowers/specs/assets/2026-12-10-leagueforge-mock.html`, symbol `iconA`): navy hexagon, gold gradient frame, thin inner ring, teal puzzle piece, with the knobs reduced so they read as a puzzle piece (knob radius about 5 instead of 7, set into the edge). `leagueforge-small.svg`: no inner ring, frame thicker, for 16/20/24 px.
- `build-icon.ps1 -Out src/PluginManager/leagueforge.ico`: renders each size with Edge headless (`--headless=new --screenshot --window-size=N,N --default-background-color=00000000`) from the right SVG, then writes an ICO: 32-bit BGRA DIB entries (with AND mask) for 16–64, a PNG entry for 256. The script is for regeneration; CI does not run it.
- csproj: `<ApplicationIcon>leagueforge.ico</ApplicationIcon>` and `<EmbeddedResource Include="leagueforge.ico" LogicalName="PluginManager.leagueforge.ico" />`.
- `AppIcon.Shared` loads the resource once. `MainForm` and `Prompt` set `Icon = AppIcon.Shared`.

- [ ] **Step 4: Run the suite** — `dotnet test tests/PluginManager.Tests`. Expected: PASS. Look at the 16, 32 and 256 px renders (`assets/icon/` build output is not committed) before committing.

- [ ] **Step 5: Commit** — `git commit -m "Leagueforge icon: gold hexagon with a teal puzzle piece"`

---

### Task 3: Shortcuts under the new name

**Files:**
- Create: `src/PluginManager/App/ShortcutMigration.cs`
- Modify: `src/PluginManager/Platform/IShortcuts.cs`, `src/PluginManager/App/AutoStart.cs`, `src/PluginManager/App/AppServices.cs`, `src/PluginManager/App/Controller.cs`, `tests/e2e/smoke.ps1`
- Test: new `tests/PluginManager.Tests/App/ShortcutMigrationTests.cs`, `App/ControllerTests.cs`, `Fakes/FakeShortcuts.cs`

**Interfaces:**
- Consumes: `AppInfo.ProductName` (Task 1).
- Produces:
  - `IShortcuts.ReadTarget(string linkPath) : string` — the target path, or null when it cannot be read.
  - `AutoStart.ShortcutName = "Leagueforge.lnk"`; `AutoStart.LegacyShortcutName = "LoL Plugin Manager.lnk"`.
  - `ShortcutMigration(IShortcuts shortcuts, string installedExe, string desktopDir, string programsDir, string startupDir)`, `void Run()`, and `static IList<string> Migrate(IShortcuts shortcuts, string installedExe, string folder, string newFileName, bool recreate)` returning the deleted paths.
  - `AppServices.ShortcutMigration` (null whenever `AutoStart` is null).
  - `Controller.EnsureAutoStart()` runs the migration first, then Enable/Disable as today.

Rules for `Migrate`: look at `*.lnk` in `folder` (missing folder: nothing); a link is ours when `ReadTarget` equals `installedExe` (full path, case-insensitive); delete every one of ours not named `newFileName`; when `recreate` and something was deleted and `newFileName` does not exist, create it (target `installedExe`, no arguments). Unreadable links and links to anything else are never touched. `Run()` migrates desktop and Programs to `Leagueforge.lnk` with `recreate: true`, and Startup to `AutoStart.ShortcutName` with `recreate: false` (AutoStart writes the new one).

- [ ] **Step 1: Write the failing tests** (temp folders with dummy `.lnk` files; `FakeShortcuts.Targets` maps link path → target and backs `ReadTarget`)

```csharp
[Fact] public void OldDesktopShortcutBecomesLeagueforge()  // 插件管家.lnk → ours; after Migrate: deleted, Leagueforge.lnk created → installedExe
[Fact] public void ShortcutToAnotherProgramIsLeftAlone()   // target C:\Other\x.exe: file still there, nothing created
[Fact] public void UnreadableShortcutIsLeftAlone()          // ReadTarget null: file still there
[Fact] public void NoOldShortcut_NothingCreated()           // friend deleted theirs: folder stays empty
[Fact] public void ExistingLeagueforgeShortcutIsNotDuplicated() // old + new both present: old deleted, Created is empty
[Fact] public void StartupShortcutIsDeletedNotRecreated()   // recreate false: LoL Plugin Manager.lnk deleted, nothing created
// ControllerTests
[Fact] public void EnsureAutoStart_MigratesShortcutsBeforeEnabling() // Startup has the old link: after EnsureAutoStart it is gone and FakeShortcuts created Leagueforge.lnk with --background
```

- [ ] **Step 2: Run to see them fail** — `dotnet test tests/PluginManager.Tests --filter "FullyQualifiedName~ShortcutMigration|FullyQualifiedName~EnsureAutoStart"`. Expected: compile failure (no `ReadTarget`, no `ShortcutMigration`).

- [ ] **Step 3: Implement** as in Interfaces. `WindowsShortcuts.ReadTarget` uses WScript.Shell `CreateShortcut(path).TargetPath`, returns null on any COM or IO error or an empty target. `AppServices.Real` builds the migration with the real Desktop, Programs and Startup folders and `SelfInstall.InstalledExePath()` only when it builds `AutoStart`. Migration errors are logged, never thrown.
- `smoke.ps1`: the Startup check records and compares both `LoL Plugin Manager.lnk` and `Leagueforge.lnk`.

- [ ] **Step 4: Run the suite** — `dotnet test tests/PluginManager.Tests`. Expected: PASS (including `AutoStartRealTests`, which now writes `Leagueforge.lnk` in its temp folder).

- [ ] **Step 5: Commit** — `git commit -m "Rename our shortcuts to Leagueforge and drop the old ones"`

---

### Task 4: Theme and owner-drawn controls

**Files:**
- Create: `src/PluginManager/UI/Theme.cs`, `UI/ThemedButton.cs`, `UI/Card.cs`, `UI/ToggleSwitch.cs`, `UI/Pill.cs`, `UI/Emblem.cs`, `UI/DarkTitleBar.cs`
- Test: new `tests/PluginManager.Tests/UI/ThemeTests.cs`

**Interfaces:**
- Produces:
  - `Theme` colours named as in Global Constraints (`WindowTop`, `WindowMid`, `WindowBottom`, `Caption`, `CaptionText`, `Panel`, `Border`, `CardEdge`, `Gold`, `GoldLight`, `GoldDark`, `Text`, `Muted`, `Teal`, `Error`); `static double Contrast(Color a, Color b)` (WCAG relative luminance); `static IReadOnlyList<(string Name, Color Fore, Color Back)> TextPairs`; `static void PaintWindow(Graphics g, Rectangle r)` (the gradient).
  - `ThemedButton : Button` with `ButtonKind Kind { Primary, Plain }`; owner-drawn (normal, hover, pressed, disabled, focus outline); `GetPreferredSize` from `TextRenderer.MeasureText` plus padding, at least the `MinimumSize` callers set.
  - `Card : TableLayoutPanel` with `Color Edge` (2 px left edge; default `Theme.CardEdge`), 1 px `Theme.Border` frame, `Theme.Panel` fill, double-buffered.
  - `ToggleSwitch : CheckBox` drawn as a switch (teal when on) followed by its text.
  - `Pill : Label` with `Color Accent` and `bool Outlined`; rounded outline or soft fill.
  - `Emblem : Control` with `EmblemKind Kind { Pengu, LobbyBuddy, Initials }` and `string Initials`; `static EmblemKind KindFor(string pluginKey)` (`lobby-buddy` → LobbyBuddy, else Initials); `static string InitialsOf(string displayName)` (first letters of up to two words, upper case; CJK: first character).
  - `DarkTitleBar.Apply(IntPtr hwnd)`: DWMWA_USE_IMMERSIVE_DARK_MODE (20, then 19), DWMWA_CAPTION_COLOR (35) `Theme.Caption`, DWMWA_TEXT_COLOR (36) `Theme.CaptionText`; ignores failures.
  - In Windows high-contrast mode (`SystemInformation.HighContrast`, overridable for tests with `internal static void UseHighContrast(bool? on)`) the owner-drawn controls and the window background fall back to system colours.

- [ ] **Step 1: Write the failing tests**

```csharp
[Fact] public void EveryTextPairMeetsFourPointFive()   // all Theme.TextPairs: Contrast >= 4.5 (name in the message)
[Fact] public void ContrastOfBlackOnWhiteIs21()        // Theme.Contrast(Color.Black, Color.White) == 21 (±0.01)
[Fact] public void ThemedButtonIsAButtonAndKeepsItsName() // new ThemedButton { Name = "update-all" } is Button, Name kept
[Fact] public void ThemedButtonGrowsWithItsText()      // PreferredSize.Width with "Install Pengu Loader" > with "OK"; 18 pt font > 9 pt
[Fact] public void ToggleSwitchIsACheckBox()
[Theory] // InitialsOf: ("Lobby Buddy","LB"), ("dev-link","D"), ("开黑助手","开"), ("","?")
public void EmblemInitials(string name, string initials)
[Fact] public void EmblemKindForLobbyBuddy()           // KindFor("lobby-buddy") == LobbyBuddy, KindFor("x") == Initials
[Fact] public void HighContrastFallsBackToSystemColours() // Theme.UseHighContrast(true) (internal, for tests): ThemedButton and Card colours come from SystemColors
```

- [ ] **Step 2: Run to see them fail** — `dotnet test tests/PluginManager.Tests --filter FullyQualifiedName~ThemeTests`. Expected: compile failure.

- [ ] **Step 3: Implement** the controls as in Interfaces. The look follows draft A (`assets/2026-12-10-leagueforge-draft-a.png`, mock CSS `.a`): primary = gold border, `#1E2328` → `#10151C` fill, light bold text, faint teal glow; plain = `#4A4A46` border, muted text; square corners (2 px). Emblems: Pengu = gold ring with a "P"; LobbyBuddy = gold hexagon with two figures (light and gold); Initials = gold hexagon with the initials.

- [ ] **Step 4: Run the suite** — `dotnet test tests/PluginManager.Tests`. Expected: PASS.

- [ ] **Step 5: Commit** — `git commit -m "Theme: palette, owner-drawn buttons, cards, switch, pills and emblems"`

---

### Task 5: The main window in the gold theme

**Files:**
- Modify: `src/PluginManager/UI/MainForm.cs`, `UI/PenguPanel.cs`, `UI/PluginRowView.cs`, `UI/Strings.cs`
- Test: `tests/PluginManager.Tests/UI/ViewTests.cs`

**Interfaces:**
- Consumes: Task 4's controls, `AppIcon.Shared` (Task 2).
- Produces: header controls `app-title` (text "Leagueforge") and `app-subtitle`; `PluginRowView.VersionChips(PluginRow row) : IList<(string Text, bool IsNew)>`; strings `subtitle`, `plugins` ("插件" / "Plugins"), `plugin.installed.chip` ("已装 {0}" / "Installed {0}"), `plugin.new.chip` ("新版本 {0}" / "New {0}").

Layout (draft A, left): header (icon, title, subtitle, gold rule) → banners as `Card`s (edge teal for offline/catalog notices, gold for self-update, `Theme.Error` for load failure) → Pengu `Card` (emblem, label, `Pill` status: teal when on, muted when off; path; buttons; not installed: a big primary install button, note, pick link) → section title "插件 N" → one `Card` per row (emblem, name, description, chips, buttons: install/update `Primary`, toggle/remove `Plain`) → "others" section with dimmed cards → footer row 1: `update-all` Primary, `auto-update` ToggleSwitch, `open-log` gold link; row 2: `restart-note` muted. Window `ClientSize` 860×640 (96-DPI units, before the scale pass), `MinimumSize` `PxSize(720, 560)`, `FitToScreen` as today; gradient background; `DarkTitleBar.Apply` on `HandleCreated`. `VersionText` stays (it becomes the row's `AccessibleDescription`).

`VersionChips`: Current with a version → [("{0} 最新", false)]; Outdated → [(installed chip, false), (new chip, true)] (unreadable installed version → "版本未知"); Linked → [("开发版（链接）", false)]; Unknown → [("版本未知", false)]; plus ("已关闭", false) when installed, off and not linked.

- [ ] **Step 1: Write the failing tests**

```csharp
[Fact] public void HeaderShowsTheProductName()         // Render(StateWithRows()): control "app-title" has Text "Leagueforge"
[Fact] public void RowMainActionIsPrimary()            // update:lobby-buddy is ThemedButton Kind Primary; toggle:/remove: are Plain
[Fact] public void VersionChipsByState()               // the cases above, en strings
[Fact] public void PenguStatusIsAPillInTeal()          // pengu-status is Pill with Accent == Theme.Teal when Activated
[Fact] public void AutoUpdateIsAToggleSwitch()         // "auto-update" is ToggleSwitch
// Existing ViewTests keep passing, including EveryButtonAndLinkStaysInsideTheWindowWithDoubleSizeText (extend its control filter to ThemedButton/ToggleSwitch automatically: they are Button/CheckBox)
```

- [ ] **Step 2: Run to see them fail** — `dotnet test tests/PluginManager.Tests --filter FullyQualifiedName~ViewTests`. Expected: the new tests FAIL.

- [ ] **Step 3: Implement** the layout above. Keep every existing control name.

- [ ] **Step 4: Run the suite** — `dotnet test tests/PluginManager.Tests`. Expected: PASS. Then build Release, run `tests/e2e/make-fake-pengu.ps1 -Root E:\tmp\plm-lf5` and `tests/e2e/smoke.ps1 -Exe <Release>\Leagueforge.exe -Root E:\tmp\plm-lf5` (only when no League game is running); look at `E:\tmp\plm-shots\phase0.png` and `phase1.png` next to draft A.

- [ ] **Step 5: Commit** — `git commit -m "Main window in the Leagueforge gold theme"`

---

### Task 6: Themed message dialogs

**Files:**
- Create: `src/PluginManager/UI/MessageDialog.cs`
- Modify: `src/PluginManager/UI/Prompt.cs`, `UI/MainForm.cs`, `UI/Strings.cs`, `tests/e2e/smoke.ps1`
- Test: `tests/PluginManager.Tests/UI/ViewTests.cs` (prompt tests), new `UI/MessageDialogTests.cs`

**Interfaces:**
- Produces: `MessageDialog.Show(IWin32Window owner, string text, MessageKind kind)` with `MessageKind { Info, Warning }`; `MessageDialog.Confirm(IWin32Window owner, string text) : bool`; `internal static Form Build(string text, MessageKind kind, bool confirm, bool owned)`. Control names `dialog-message`, `dialog-ok`, `dialog-yes`, `dialog-no`. Strings `ok` (确定/OK), `yes` (是/Yes), `no` (否/No). `Prompt` keeps its names and API, restyled with the same builder pieces.

- [ ] **Step 1: Write the failing tests**

```csharp
[Fact] public void InfoDialogHasMessageAndOk()      // Build(..., Info, confirm:false): dialog-message text, dialog-ok is AcceptButton and CancelButton
[Fact] public void ConfirmDialogEscMeansNo()        // confirm: dialog-yes AcceptButton, dialog-no CancelButton (DialogResult.No)
[Fact] public void DialogsUseTheTheme()             // form BackColor == Theme.Panel; dialog-message ForeColor == Theme.Text; Icon is AppIcon.Shared
[Fact] public void WarningDialogShowsTheWarningMark() // a control named dialog-mark exists for Warning, not for Info
```

- [ ] **Step 2: Run to see them fail** — `dotnet test tests/PluginManager.Tests --filter "FullyQualifiedName~MessageDialogTests|FullyQualifiedName~Prompt"`. Expected: compile failure.

- [ ] **Step 3: Implement**; `MainForm.ShowMessage` and `Confirm` use `MessageDialog` (no `MessageBox` left in `MainForm`). `smoke.ps1`'s Remove step also accepts `dialog-yes` (beside `prompt-action` and the old MessageBox Yes).

- [ ] **Step 4: Run the suite** — `dotnet test tests/PluginManager.Tests`. Expected: PASS.

- [ ] **Step 5: Commit** — `git commit -m "Themed message and confirm dialogs"`

---

### Task 7: The first-run guide

**Files:**
- Create: `src/PluginManager/App/Guide.cs`, `src/PluginManager/UI/GuidePanel.cs`
- Modify: `src/PluginManager/App/Settings.cs`, `App/Options.cs`, `App/Controller.cs`, `UI/MainForm.cs`, `UI/Strings.cs`
- Test: new `tests/PluginManager.Tests/App/GuideTests.cs`, new `UI/GuidePanelTests.cs`, `App/OptionsTests.cs`, `App/SettingsTests.cs`, `App/ControllerTests.cs`

**Interfaces:**
- Consumes: Task 4 controls, Task 6 dialogs.
- Produces:
  - `Settings.GuideDone : bool?` (`[DataMember(Name = "guideDone")]`).
  - `Options.ForceGuide` (`--guide`, no value, does not set `NoSelfInstall` by itself).
  - `Guide`: `enum GuideStep { Welcome, Pengu, Plugins, Done }`; `static bool SetupIncomplete(ViewState s)` = Pengu missing or off, or no catalog row installed; `static bool ShouldShow(ViewState s, bool? guideDone, Options o)` = `o.ForceGuide` → true; `o.NoSelfInstall` → false; `s.LoadFailed` → false; `guideDone == true` → false; else `SetupIncomplete(s)`; `static bool ShouldPersist(Options o)` = `!o.NoSelfInstall`; `static GuideStep Next(GuideStep)`, `Previous(GuideStep)`.
  - `Controller.GuideDone() : bool?`, `Controller.MarkGuideDone()`.
  - `GuidePanel : TableLayoutPanel`: `Render(ViewState state, GuideStep step, ClientLoadState client)` (Task 8 adds `ClientLoadState`; until then pass `ClientLoadState.NotRunning` with the enum created here in `Pengu/ClientCheck.cs`), event `Action<GuideAction> ActionRequested` with `GuideAction { Next, Back, Skip, InstallPengu, EnablePengu, InstallSelected, Finish }`, `IList<string> SelectedPluginKeys`, `bool AutoUpdate`.
  - Names: `guide`, `guide-step-1`…`guide-step-4`, `guide-title`, `guide-body`, `guide-next`, `guide-back`, `guide-skip`, `guide-plugin:<key>`, `guide-auto-update`, `guide-client-check`.

Behaviour (spec, "First-run guide"): `MainForm` decides once, after the first successful load, whether to show the guide; while shown it replaces the main content (header stays). Step 2's main button is `InstallPengu` when Pengu is missing, `EnablePengu` when off, `Next` (✓ shown) when on. Step 3 lists catalog rows not installed yet, all checked; the button is disabled when none is checked; results show per plugin; the friend may go on after a failure. Step 4: `guide-auto-update` mirrors the setting (`Controller.SetAutoUpdate`), the client-check line, `Finish`. `Skip` and `Finish` call `MarkGuideDone` when `ShouldPersist`, then show the main content. All plugin and Pengu actions go through `MainForm.RunAsync` (install lock, busy state, error dialogs). Closing mid-guide writes nothing.

Strings (zh / en, meaning fixed, wording the builder's): step names 欢迎 / Pengu Loader / 选择插件 / 完成; welcome title and body (what Leagueforge does, about a minute); Pengu body, the UAC sentence quoting "是否允许此应用对你的设备进行更改？" and the antivirus hint; plugins title and body; done title and body (restart the client; Lobby Buddy's gear appears in the lobby); buttons 开始, 下一步, 上一步, 安装 Pengu Loader, 开启 Pengu Loader, 安装所选, 完成, 跳过引导.

- [ ] **Step 1: Write the failing tests**

```csharp
// GuideTests
[Theory] // ShouldShow matrix: forced → true; test flags (NoSelfInstall) → false; load failed → false; done → false;
         // no Pengu → true; Pengu off → true; Pengu on + no catalog plugin installed → true; everything set → false
[Fact] public void OnlyRealRunsPersist()           // ShouldPersist(new Options()) true; with NoSelfInstall false
[Fact] public void StepsGoForwardAndBack()        // Next(Welcome)==Pengu … Next(Done)==Done; Previous(Welcome)==Welcome
// OptionsTests
[Fact] public void GuideFlagForcesTheGuide()      // Parse("--guide").ForceGuide && !NoSelfInstall
// SettingsTests
[Fact] public void GuideDoneRoundTrips()          // save true, load true; missing → null
// ControllerTests
[Fact] public void MarkGuideDoneSavesTheSetting() // Env settings path: GuideDone() null → MarkGuideDone() → true
// GuidePanelTests
[Fact] public void PenguStepOffersInstallWhenMissing()   // step Pengu, state without Pengu: guide-next text "Install Pengu Loader"
[Fact] public void PenguStepOffersTurnOnWhenOff()
[Fact] public void PenguStepIsDoneWhenOn()               // guide-next text "Next", step 2 marked done
[Fact] public void PluginStepChecksEveryCatalogPlugin()  // guide-plugin:lobby-buddy checked; unchecking all disables guide-next
[Fact] public void EveryStepFitsWithDoubleSizeText()     // 18 pt, each step: every Button/CheckBox/LinkLabel inside the panel (as the main layout test)
[Fact] public void SkipIsOfferedOnEveryStep()            // guide-skip present on all four steps
```

- [ ] **Step 2: Run to see them fail** — `dotnet test tests/PluginManager.Tests --filter "FullyQualifiedName~Guide|FullyQualifiedName~OptionsTests|FullyQualifiedName~SettingsTests"`. Expected: compile failure.

- [ ] **Step 3: Implement** as above.

- [ ] **Step 4: Run the suite** — `dotnet test tests/PluginManager.Tests`. Expected: PASS.

- [ ] **Step 5: Commit** — `git commit -m "First-run guide: welcome, Pengu Loader, plugins, done"`

---

### Task 8: Client check on the last guide step

**Files:**
- Create/extend: `src/PluginManager/Pengu/ClientCheck.cs`
- Modify: `src/PluginManager/Platform/IProcesses.cs`, `App/Controller.cs`, `UI/GuidePanel.cs`, `UI/MainForm.cs`, `UI/Strings.cs`
- Test: new `tests/PluginManager.Tests/Pengu/ClientCheckTests.cs`, `Fakes/FakeProcesses.cs`, `App/ControllerTests.cs`, `UI/GuidePanelTests.cs`

**Interfaces:**
- Produces:
  - `ModuleList { bool Running; bool Readable; IList<string> Paths }`; `IProcesses.ModulesOf(string processName) : ModuleList` (first matching process; `Win32Exception`/`InvalidOperationException` while reading → `Readable = false`).
  - `ClientLoadState { NotRunning, Loaded, NotLoaded, Unknown }`; `ClientCheck.Classify(ModuleList modules, string windowsDir) : ClientLoadState`: not running → NotRunning; not readable → Unknown; a module file named `core.dll` → Loaded; a `version.dll` not under `windowsDir` → Loaded; otherwise NotLoaded (case-insensitive).
  - `Controller.CheckClient() : ClientLoadState` for `LeagueClientUx`.
  - Strings `client.notrunning`, `client.loaded`, `client.notloaded`, `client.unknown` (meanings from the spec; Unknown is neutral: cannot check).
  - Step 4 polls every 2 s with a `System.Windows.Forms.Timer` while it is visible (the check itself on a pool thread, one at a time); the timer stops when the step changes, the guide ends or the window closes. `client.notloaded` comes with an `open-log`-style link to the log folder.

- [ ] **Step 1: Write the failing tests**

```csharp
[Fact] public void NotRunning()                       // Running false → NotRunning
[Fact] public void UnreadableModulesAreUnknown()      // Running, Readable false → Unknown
[Fact] public void CoreDllMeansLoaded()               // D:\Pengu Loader\core.dll → Loaded
[Fact] public void LeagueVersionDllMeansLoaded()      // C:\Riot Games\League of Legends\version.dll → Loaded
[Fact] public void SystemVersionDllAloneIsNotLoaded() // C:\Windows\System32\VERSION.dll only → NotLoaded
// ControllerTests
[Fact] public void CheckClientReadsLeagueClientUx()   // FakeProcesses records "LeagueClientUx"
// GuidePanelTests
[Theory] // each ClientLoadState → guide-client-check shows its string
```

- [ ] **Step 2: Run to see them fail** — `dotnet test tests/PluginManager.Tests --filter "FullyQualifiedName~ClientCheck|FullyQualifiedName~CheckClient|FullyQualifiedName~GuidePanel"`. Expected: compile failure.

- [ ] **Step 3: Implement** as above. Read-only: no handle beyond the module list, nothing written.

- [ ] **Step 4: Run the suite** — `dotnet test tests/PluginManager.Tests`. Expected: PASS.

- [ ] **Step 5: Commit** — `git commit -m "Guide: show whether the League client loaded Pengu Loader"`

---

### Task 9: Lobby Buddy names Leagueforge

**Files (repo `E:\VideoForCreate\pengu\room-shuffle`, branch `public`):**
- Modify: `i18n.js` (`toastUpdate` in en, zh-Hans, zh-Hant, ko), `README.md`, `README.zh-CN.md`, `README.txt`, `index.test.js`

- [ ] **Step 1: Update the test** — `index.test.js`'s English `toastUpdate` expectation becomes: `'Lobby Buddy {v} is available. Leagueforge installs it automatically; without it, run install-update.cmd in the lobby-buddy folder.'` (with the version filled in as the test does today), and add a test that no locale's text in `i18n.js` contains 插件管家, 外掛管家 or "LoL Plugin Manager".
- [ ] **Step 2: Run** — `node --test` in that repo. Expected: FAIL on the two tests.
- [ ] **Step 3: Implement** — the four `toastUpdate` texts and the three READMEs name Leagueforge (link `https://github.com/XuehangXu0907/lol-plugin-manager` unchanged).
- [ ] **Step 4: Run** — `node --test`. Expected: all pass.
- [ ] **Step 5: Commit** in that repo — `git commit -m "Name Leagueforge instead of LoL Plugin Manager"`

---

### Task 10: Smoke test, docs and friend scripts

**Files:**
- Modify: `tests/e2e/smoke.ps1`, `README.md`, `docs/first-run-checklist.md`, `docs/release.md`; working tree only: `tools/pengu-check.cmd`, `tools/pengu-fix.cmd`

- [ ] **Step 1: Smoke phase 4 (guide)** — on a fresh empty folder under `-Root` with `--guide --pengu-dir <empty> --release-dir <releases> --no-self-install`: wait for `guide-next`; screenshot `guide-1.png`; `Check-Layout`; click `guide-next`; screenshot `guide-2.png`; check `guide-next` text is the install text and do **not** click it; click `guide-skip`; wait for `pengu-install`. On the phase-2 style folder (Pengu present, plugin missing) with `--guide`: step 2 shows done, go to step 3 (`guide-2b`/`guide-3.png`), click `guide-next` (installs from the local release dir), go to step 4 (`guide-4.png`, client-check line present), click `guide-next` (Finish), main window shows `remove:lobby-buddy`. Before and after the phase, the real `%LOCALAPPDATA%\LoL Plugin Manager\settings.json` hash is unchanged.
  The spec asks for screenshots at 100 % and 150 %: the smoke test can only capture this PC's current scale, so 150 % is covered by the 18 pt layout tests (main window, Task 5; every guide step, Task 7). Ledger this as a ruling.
- [ ] **Step 2: Run** — `make-fake-pengu.ps1` then `smoke.ps1` with the Release `Leagueforge.exe` (only when no League game is running). Expected: every check PASS, real install, IFEO and Startup unchanged. Look at every screenshot against draft A.
- [ ] **Step 3: Docs** — README (zh/en): name Leagueforge, download link `…/releases/latest/download/Leagueforge.exe`, the first-run guide, shortcuts named Leagueforge; `first-run-checklist.md`: name and the guide steps; `release.md`: the built file is `Leagueforge.exe`, CI attaches it and the `PluginManager.exe` copy for 1.0.0 installs, `UserAgent` is `leagueforge/<version>`. Friend scripts: their texts say Leagueforge (uncommitted).
- [ ] **Step 4: Run the whole suite once more** — `dotnet test tests/PluginManager.Tests`. Expected: PASS.
- [ ] **Step 5: Commit** — `git commit -m "Smoke test covers the guide; docs name Leagueforge"`
