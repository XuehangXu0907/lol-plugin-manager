# LoL Plugin Manager Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build 插件管家 / LoL Plugin Manager 1.0.0, a single-exe Windows app that installs and activates Pengu Loader and installs, updates, turns off/on and removes the user's own League client plugins listed in a catalog.

**Architecture:** C# WinForms on .NET Framework 4.8. Pure logic classes (catalog, versions, Pengu detection and status, plugin scan and file operations, releases, list model, controller) sit behind five small platform interfaces (registry, processes, HTTP, recycle bin, shortcuts) and are unit-tested with fakes and real temp folders. The WinForms layer only renders a `ViewState` and calls `Controller` actions. An elevated helper mode of the same exe installs and activates Pengu behind one UAC prompt.

**Tech Stack:** C# (`LangVersion latest`), `net48`, SDK-style projects built with the installed .NET SDK 10 (`dotnet build`, `dotnet test`; the SDK restores the .NET Framework reference assemblies), xUnit 2.9.2 for tests, framework assemblies only in the app (System.Net.Http, System.IO.Compression, System.IO.Compression.FileSystem, System.Runtime.Serialization, Microsoft.VisualBasic, Microsoft.CSharp), GitHub Actions `windows-latest`.

**Spec:** `docs/superpowers/specs/2026-12-09-plugin-manager-design.md`

## Global Constraints

- App project: `net48`, `OutputType WinExe`, `UseWindowsForms true`, `PlatformTarget AnyCPU`, `Prefer32Bit false`, `ApplicationManifest app.manifest` with `requestedExecutionLevel level="asInvoker"`, no NuGet packages. The test project may use xUnit packages.
- The file friends get is one `PluginManager.exe`; the generated `PluginManager.exe.config` is not shipped.
- Names: product `LoL Plugin Manager`, Chinese `插件管家`, repo `XuehangXu0907/lol-plugin-manager`, exe `PluginManager.exe`, namespace `PluginManager`, data folder `%LOCALAPPDATA%\LoL Plugin Manager`, install folder `%LOCALAPPDATA%\Programs\LoL Plugin Manager`.
- Version `1.0.0` in both `AppInfo.Version` and the csproj `<Version>`; catalog schema `1`.
- Catalog URL `https://raw.githubusercontent.com/XuehangXu0907/lol-plugin-manager/main/catalog.json`.
- Pengu pin: version `1.1.6`, `https://github.com/PenguLoader/PenguLoader/releases/download/v1.1.6/pengu-loader-v1.1.6-setup.exe`, SHA-256 measured in Task 2 (GitHub publishes no digest for this asset).
- Pengu plugin rules: entry `index.js`, turned off `index.js_`; single-file `x.js` / `x.js_`; `@author\name\index.js`; names starting with `.` or `_` are ignored by Pengu.
- IFEO: key `SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\LeagueClientUx.exe`, value `Debugger` = `rundll32 "<dir>\core.dll", #6000 ` (trailing space; compare trimmed, case-insensitive).
- Pengu uninstall entry (32-bit view): `SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\{3975A51B-215D-4331-A521-C54C85D1640F}_is1`, value `InstallLocation` ends with `\` on this machine.
- Setup flags `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP- /LOG="<file>"`. Activation `"<dir>\Pengu Loader.exe" --install` / `--uninstall`: exit 0 ok, -1 when the client or the Loader window is running.
- All registry reads open `RegistryView.Registry64`.
- Never write to `D:\Pengu Loader`, never run the Pengu setup or `--install` / `--uninstall` on this machine, never modify a reparse-point (linked) plugin folder, never push or publish.
- Comments and identifiers in English; UI copy exactly as in Task 11's table.
- Commits use the repo-local identity (already set: XuehangXu0907 <x718389@gmail.com>) and end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- Run all commands from the repo root `E:\VideoForCreate\pengu\lol-plugin-manager`. `dotnet test` runs every test; network tests carry `[Trait("Category", "Network")]`.

## Review Focus

1. The plugins folder is not writable (Pengu in a folder without the setup's everyone-full permission): the message names the folder and offers "以管理员身份重新打开"; nothing is half-installed. Test: Task 10 `Install_ReadOnlyPluginsFolder_ThrowsNeedsAdmin`.
2. The League client is open during an update (a plugin file is locked): busy message, the old version stays in place, no `_x.new` / `_x.old` left. Test: Task 5 `LockedFileDuringUpdate_KeepsOldVersion`.
3. GitHub unreachable, rate-limited (HTTP 403) or returning junk: installed plugins still listed with turn off/on and remove, the offline line shows, no crash. Tests: Task 10 `LoadAsync_Offline_StillListsInstalledPlugins`, `LoadAsync_RateLimited_TreatedAsOffline`.
4. A zip without `<folder>\index.js`, or with an entry escaping its folder: refused, plugins folder unchanged. Tests: Task 5 `RejectsZipWithoutPluginFolder`, `RejectsZipSlip`.
5. Leftovers from a crashed run (`_x.old` present and `x` missing; a stale `_x.new`): the next install restores or cleans them first. Test: Task 5 `RecoversFromCrashedSwap`.

---

### Task 1: Repo scaffold, versions and JSON

**Files:**
- Create: `.gitignore` (`bin/`, `obj/`, `.vs/`, `*.user`, `TestResults/`, `artifacts/`)
- Create: `LICENSE` (MIT, "Copyright (c) 2026 XuehangXu0907")
- Create: `PluginManager.sln` (both projects)
- Create: `src/PluginManager/PluginManager.csproj`, `src/PluginManager/app.manifest`, `src/PluginManager/AppInfo.cs`, `src/PluginManager/Program.cs` (placeholder `Main` returning 0, replaced in Task 11)
- Create: `src/PluginManager/Core/SemVer.cs`, `src/PluginManager/Core/Json.cs`
- Create: `tests/PluginManager.Tests/PluginManager.Tests.csproj`, `tests/PluginManager.Tests/TempDir.cs`
- Test: `tests/PluginManager.Tests/Core/SemVerTests.cs`, `tests/PluginManager.Tests/Core/JsonTests.cs`

**Interfaces:**
- Produces:
  - `public static class AppInfo` with `const string Version = "1.0.0"`, `Repo = "XuehangXu0907/lol-plugin-manager"`, `CatalogUrl` (Global Constraints), `ExeName = "PluginManager.exe"`, `ProductName = "LoL Plugin Manager"`, `ProductNameZh = "插件管家"`, `DataFolderName = "LoL Plugin Manager"`, `UserAgent = "lol-plugin-manager/1.0.0"`, `const int CatalogSchema = 1`.
  - `public sealed class SemVer : IComparable<SemVer>`: `int Major, Minor, Patch`; `static bool TryParse(string text, out SemVer version)` (accepts `1.2.3` and `v1.2.3` only); `int CompareTo(SemVer other)`; `override string ToString()` -> `"1.2.3"`; `static bool IsNewer(SemVer latest, SemVer current)` (null current -> true, null latest -> false).
  - `public static class Json`: `static T Parse<T>(string json)` (throws `FormatException` on bad JSON); `static string Write<T>(T value)`. `DataContractJsonSerializer` with `UseSimpleDictionaryFormat = true`, UTF-8.
  - Test helper `sealed class TempDir : IDisposable`: `string Path` (under `%TEMP%\plm-tests\<guid>`), `string Sub(params string[] parts)` (creates and returns the folder), `void Write(string relativePath, string content)` (creates parents), `static void MakeJunction(string link, string target)` (`cmd /c mklink /J`). `Dispose` removes junctions with `cmd /c rmdir` before deleting the rest, so a junction target outside the temp dir is never deleted.

csproj details: `AssemblyName PluginManager`, `RootNamespace PluginManager`, `Version 1.0.0`, `Nullable disable`, `<InternalsVisibleTo Include="PluginManager.Tests" />`, `<Reference Include=...>` for the six framework assemblies above. Test csproj: `net48`, `Microsoft.NET.Test.Sdk 17.12.0`, `xunit 2.9.2`, `xunit.runner.visualstudio 2.8.2`, project reference to the app. `app.manifest`: `asInvoker`, Windows 10 `supportedOS` id `{8e0f7a12-bfb3-4fe8-b9a5-48fd50a15a9a}`, `<dpiAware>true</dpiAware>`.

- [ ] **Step 1: Write the failing tests**

```csharp
public class SemVerTests {
    [Theory]
    [InlineData("1.3.0", 1, 3, 0)]
    [InlineData("v1.4.12", 1, 4, 12)]
    public void Parses(string text, int major, int minor, int patch) {
        Assert.True(SemVer.TryParse(text, out var v));
        Assert.Equal((major, minor, patch), (v.Major, v.Minor, v.Patch));
    }
    [Theory]
    [InlineData(null)] [InlineData("")] [InlineData("1.3")] [InlineData("1.3.0-beta")] [InlineData("x1.3.0")] [InlineData("1.3.0 ")]
    public void Rejects(string text) => Assert.False(SemVer.TryParse(text, out _));
    [Fact] public void ComparesNumerically() => Assert.True(V("1.10.0").CompareTo(V("1.9.9")) > 0);
    [Fact] public void IsNewerTreatsMissingCurrentAsOlder() => Assert.True(SemVer.IsNewer(V("1.0.0"), null));
    [Fact] public void ToStringDropsV() => Assert.Equal("1.4.0", V("v1.4.0").ToString());
}
public class JsonTests {
    // [DataContract] class Sample { [DataMember(Name="name")] Dictionary<string,string> Name; }
    [Fact] public void DictionaryIsAPlainObject() =>
        Assert.Equal("{\"name\":{\"en\":\"A\",\"zh\":\"甲\"}}", Json.Write(new Sample { Name = new Dictionary<string, string> { ["en"] = "A", ["zh"] = "甲" } }));
    [Fact] public void RoundTrips() => Assert.Equal("甲", Json.Parse<Sample>("{\"name\":{\"zh\":\"甲\"}}").Name["zh"]);
    [Fact] public void BadJsonThrowsFormatException() => Assert.Throws<FormatException>(() => Json.Parse<Sample>("{nope"));
}
```

- [ ] **Step 2: Run** `dotnet test` — Expected: build fails (`SemVer`, `Json` missing).
- [ ] **Step 3: Implement** `AppInfo`, `SemVer` (regex `^v?(\d+)\.(\d+)\.(\d+)$`), `Json`, the placeholder `Program`, csproj files, manifest, `.gitignore`, `LICENSE`, solution.
- [ ] **Step 4: Run** `dotnet test` — Expected: all pass. Also `dotnet build src/PluginManager` produces `src/PluginManager/bin/Debug/net48/PluginManager.exe`.
- [ ] **Step 5: Commit** — `git add -A` then `git commit -m "Scaffold LoL Plugin Manager: projects, SemVer, JSON helper"`.

---

### Task 2: Catalog

**Files:**
- Create: `catalog.json` (repo root), `src/PluginManager/Catalog/Catalog.cs`, `src/PluginManager/Catalog/CatalogLoader.cs`, `src/PluginManager/Platform/IHttp.cs`
- Modify: `src/PluginManager/PluginManager.csproj` (embed `..\..\catalog.json` with `LogicalName PluginManager.catalog.json`)
- Create: `tests/PluginManager.Tests/Fakes/FakeHttp.cs`
- Test: `tests/PluginManager.Tests/Catalog/CatalogLoaderTests.cs`

**Interfaces:**
- Consumes: `Json`, `SemVer`, `AppInfo.CatalogSchema`, `AppInfo.CatalogUrl`.
- Produces:
  - `[DataContract] public class Catalog { [DataMember(Name="schema")] int Schema; [DataMember(Name="pengu")] PenguPin Pengu; [DataMember(Name="plugins")] List<CatalogPlugin> Plugins; }`
  - `[DataContract] public class PenguPin { Version "version"; SetupUrl "setupUrl"; Sha256 "sha256" }` (strings)
  - `[DataContract] public class CatalogPlugin { Id "id"; Dictionary<string,string> Name "name"; Dictionary<string,string> Description "description"; Author "author"; Repo "repo"; Asset "asset"; Folder "folder"; List<string> Formerly "formerly"; string NameFor(string lang); string DescriptionFor(string lang); IReadOnlyList<string> FormerlyOrEmpty }` — `NameFor` falls back to `en`, then any value, then `Id`.
  - `public class CatalogException : Exception`
  - `public class CatalogLoad { Catalog Catalog; bool UsedBuiltIn; bool NewerSchemaSeen; string Error; }`
  - `public static class CatalogLoader { Catalog Parse(string json); Catalog LoadBuiltIn(); Task<CatalogLoad> LoadAsync(IHttp http, string overridePath); }`
  - `public interface IHttp { Task<string> GetStringAsync(string url); Task DownloadAsync(string url, string destinationPath); }` and `public class HttpFailureException : Exception { int StatusCode; }` (0 = no response).
  - Fake `FakeHttp : IHttp` with `Dictionary<string,string> Strings`, `Dictionary<string,byte[]> Files`, `Dictionary<string,int> FailWith` (url -> status), `bool AllFail`, `List<string> Requests`; unknown URL -> `HttpFailureException(404)`.

`Parse` throws `CatalogException` when: `schema < 1`; `pengu` missing; `pengu.version` not `SemVer`; `setupUrl` not starting with `https://`; `sha256` not 64 hex chars; any plugin lacks `id`; `repo` does not match `^[\w.-]+/[\w.-]+$`; `asset` does not end with `.zip`; `folder` or any `formerly` entry does not match `^[A-Za-z0-9][A-Za-z0-9._-]*$`; ids repeat. `Parse` accepts `schema` above `AppInfo.CatalogSchema` (the loader decides). `LoadAsync` order: `overridePath` file (no HTTP) -> remote `CatalogUrl` -> built-in. A remote catalog with `schema > AppInfo.CatalogSchema` is not used: `UsedBuiltIn = true`, `NewerSchemaSeen = true`. Any remote failure sets `UsedBuiltIn = true` and `Error`.

`catalog.json`:

```json
{
  "schema": 1,
  "pengu": {
    "version": "1.1.6",
    "setupUrl": "https://github.com/PenguLoader/PenguLoader/releases/download/v1.1.6/pengu-loader-v1.1.6-setup.exe",
    "sha256": "<measured in Step 1>"
  },
  "plugins": [
    {
      "id": "lobby-buddy",
      "name": { "en": "Lobby Buddy", "zh": "开黑助手" },
      "description": {
        "en": "Custom lobby team shuffle and balance, player ratings and KDA, find & invite players.",
        "zh": "自定义房间一键随机或平衡分队，显示评分和 KDA，搜索并邀请玩家。"
      },
      "author": "XuehangXu0907",
      "repo": "XuehangXu0907/lobby-buddy",
      "asset": "lobby-buddy-v*.zip",
      "folder": "lobby-buddy",
      "formerly": ["room-shuffle"]
    }
  ]
}
```

- [ ] **Step 1: Measure the Pengu setup hash.** Download only, never run it: `$d = New-Item -ItemType Directory "$env:TEMP\plm-pengu-hash-$(Get-Random)"; Invoke-WebRequest <setupUrl> -OutFile "$d\setup.exe" -UseBasicParsing; Get-FileHash "$d\setup.exe" -Algorithm SHA256; Get-AuthenticodeSignature "$d\setup.exe" | Format-List Status, SignerCertificate`. Expected: size 2,582,144 bytes and `Status : Valid`. If the signature is not `Valid`, stop and report instead of pinning. Put the lowercase hash in `catalog.json`; delete the folder.
- [ ] **Step 2: Write the failing tests**

```csharp
[Fact] public void BuiltInCatalogListsLobbyBuddy() {
    var c = CatalogLoader.LoadBuiltIn();
    Assert.Equal(1, c.Schema); Assert.Equal("1.1.6", c.Pengu.Version); Assert.Matches("^[0-9a-f]{64}$", c.Pengu.Sha256);
    var p = Assert.Single(c.Plugins);
    Assert.Equal(("lobby-buddy", "XuehangXu0907/lobby-buddy", "lobby-buddy-v*.zip"), (p.Folder, p.Repo, p.Asset));
    Assert.Equal(new[] { "room-shuffle" }, p.FormerlyOrEmpty);
    Assert.Equal("开黑助手", p.NameFor("zh")); Assert.Equal("Lobby Buddy", p.NameFor("en")); Assert.Equal("Lobby Buddy", p.NameFor("fr"));
}
[Theory]
[InlineData("folder", "../x")] [InlineData("folder", "_x")] [InlineData("folder", ".x")]
[InlineData("asset", "x.exe")] [InlineData("repo", "nope")]
public void RejectsBadPluginFields(string field, string value) => Assert.Throws<CatalogException>(() => CatalogLoader.Parse(ValidJsonWith(field, value)));
[Fact] public void RejectsShortSha256() / RejectsHttpSetupUrl() / RejectsDuplicateIds()
[Fact] public async Task UsesRemoteWhenValid()        // FakeHttp serves a valid catalog with plugin id "x" -> Catalog.Plugins[0].Id == "x", UsedBuiltIn false
[Fact] public async Task FallsBackToBuiltInWhenOffline() // AllFail -> UsedBuiltIn true, Error != null, Plugins[0].Id == "lobby-buddy"
[Fact] public async Task IgnoresNewerSchema()         // remote schema 2 -> UsedBuiltIn true, NewerSchemaSeen true
[Fact] public async Task OverridePathWins()           // file in TempDir -> FakeHttp.Requests empty
```

- [ ] **Step 3: Run** `dotnet test --filter FullyQualifiedName~CatalogLoaderTests` — Expected: build fails.
- [ ] **Step 4: Implement** `Catalog`, `CatalogLoader`, `IHttp`, `HttpFailureException`, `FakeHttp`, the embedded resource.
- [ ] **Step 5: Run** `dotnet test` — Expected: all pass.
- [ ] **Step 6: Commit** — message `"Catalog: format, validation, remote load with built-in fallback"` plus a line with the measured hash and signer.

---

### Task 3: Pengu detection and status

**Files:**
- Create: `src/PluginManager/Platform/IRegistry.cs` (+ `WindowsRegistry`), `src/PluginManager/Platform/IProcesses.cs` (+ `ProcessRequest`, `ElevationCancelledException`, `WindowsProcesses`), `src/PluginManager/Platform/Links.cs`
- Create: `src/PluginManager/Pengu/PenguLocator.cs`, `src/PluginManager/Pengu/PenguInfo.cs`, `src/PluginManager/Pengu/PenguStatus.cs`
- Create: `tests/PluginManager.Tests/Fakes/FakeRegistry.cs`, `tests/PluginManager.Tests/Fakes/FakeProcesses.cs`
- Test: `tests/PluginManager.Tests/Pengu/PenguLocatorTests.cs`, `tests/PluginManager.Tests/Pengu/PenguStatusTests.cs`

**Interfaces:**
- Produces:
  - `public enum Hive { LocalMachine, CurrentUser }`; `public interface IRegistry { string GetString(Hive hive, string subKey, string name); string[] GetSubKeyNames(Hive hive, string subKey); }` (missing key/value -> `null` / empty array). `WindowsRegistry` opens `RegistryKey.OpenBaseKey(hive, RegistryView.Registry64)`.
  - `public class ProcessRequest { string FileName; string Arguments; bool Elevate; int TimeoutMs = 300000; }`; `public interface IProcesses { bool IsRunning(string processName); string MainModulePath(string processName); int Run(ProcessRequest request); }`. `Run` waits and returns the exit code; throws `ElevationCancelledException` when the UAC prompt is declined (`Win32Exception.NativeErrorCode == 1223`) and `TimeoutException` on timeout. `WindowsProcesses.Run`: `Elevate` -> `UseShellExecute = true, Verb = "runas"`; otherwise `UseShellExecute = false, CreateNoWindow = true`. `MainModulePath` returns `null` on access errors.
  - `public static class Links { bool IsLink(string path); string FinalPath(string path); }` — `IsLink`: the path's attributes include `ReparsePoint`. `FinalPath`: `CreateFile` + `GetFinalPathNameByHandle`, `\\?\` stripped; for a missing path returns `null`.
  - `public class PenguLocator { PenguLocator(IRegistry registry, IProcesses processes, IList<string> usualDirs); static IList<string> DefaultUsualDirs(); static bool IsPenguDir(string dir); static string DirFromDebugger(string debuggerValue); string Find(string savedDir); }` — `Find` order: IFEO `Debugger` -> every `Uninstall` subkey (HKLM `SOFTWARE\Microsoft\...\Uninstall`, HKLM `SOFTWARE\WOW6432Node\Microsoft\...\Uninstall`, HKCU `SOFTWARE\Microsoft\...\Uninstall`) whose `DisplayName` starts with `Pengu Loader` -> `MainModulePath("Pengu Loader")` folder -> `usualDirs` -> `savedDir`. Each candidate must pass `IsPenguDir` (holds `core.dll` or `Pengu Loader.exe`). Returns the full path without a trailing `\`, or `null`. `DefaultUsualDirs`: `%ProgramFiles%\Pengu Loader`, `%ProgramFiles(x86)%\Pengu Loader`, `%LOCALAPPDATA%\Programs\Pengu Loader`, `C:\Pengu Loader`, `D:\Pengu Loader`, `E:\Pengu Loader`.
  - `public class PenguInfo { string Dir; string Version; bool Activated; bool SymlinkMode; string DebuggerValue; }`
  - `public static class PenguStatus { const string IfeoKey = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\LeagueClientUx.exe"; static string ExpectedDebugger(string dir); static Dictionary<string,string> ReadConfig(string dir); static PenguInfo Read(string dir, IRegistry registry, Func<string,string> finalPath = null); }` — `ExpectedDebugger(dir)` = `rundll32 "<dir>\core.dll", #6000`. Activated: when config `UseSymlink` is `true`/`1`, `finalPath(<LeaguePath>\version.dll)` equals `<dir>\core.dll` (ignore case; `finalPath` defaults to `Links.FinalPath`); otherwise the trimmed `Debugger` equals `ExpectedDebugger(dir)` ignoring case. `Version`: first line of `<dir>\version` up to `+` (`1.1.6+4d641f52` -> `1.1.6`), else `FileVersionInfo` of `Pengu Loader.exe` as `x.y.z`, else `null`. `ReadConfig`: `key=value` lines, trimmed, lines starting with `;` or `#` skipped.
  - Fakes: `FakeRegistry` (`Set(Hive, subKey, name, value)`, subkeys derived from stored paths); `FakeProcesses` (`HashSet<string> Running`, `Dictionary<string,string> ModulePaths`, `List<ProcessRequest> Requests`, `Func<ProcessRequest,int> OnRun` defaulting to 0, `bool CancelElevation`).

- [ ] **Step 1: Write the failing tests** (fake Pengu folders are `TempDir` subfolders holding an empty `core.dll`)

```csharp
[Fact] public void FindsDirFromIfeoDebugger()          // Debugger = $"rundll32 \"{a}\\core.dll\", #6000 " -> a
[Fact] public void SkipsIfeoToMissingFolderThenUsesUninstallEntry() // Debugger -> missing; WOW6432Node {3975A51B-215D-4331-A521-C54C85D1640F}_is1 DisplayName "Pengu Loader", InstallLocation b + "\\" -> b
[Fact] public void UsesRunningProcessPath()            // ModulePaths["Pengu Loader"] = c + "\\Pengu Loader.exe" -> c
[Fact] public void UsesUsualDirsThenSavedDir()         // usualDirs [missing, d] -> d; no usual -> savedDir e; nothing -> null
[Theory]
[InlineData("rundll32 \"D:\\Pengu Loader\\core.dll\", #6000 ", "D:\\Pengu Loader")]
[InlineData("rundll32 D:\\Pengu\\core.dll, #6000", null)]
[InlineData(null, null)]
public void DirFromDebugger(string value, string expected)
// PenguStatusTests
[Fact] public void ActivatedWhenDebuggerMatchesIgnoringCaseAndTrailingSpace()
[Fact] public void NotActivatedWhenDebuggerPointsElsewhereOrIsMissing()
[Fact] public void SymlinkModeUsesVersionDllTarget()   // config "UseSymlink=true\nLeaguePath=<L>" + finalPath maps <L>\version.dll -> <dir>\core.dll => Activated, SymlinkMode
[Fact] public void VersionComesFromVersionFile()       // "1.1.6+4d641f52" -> "1.1.6"; no file and no exe -> null
[Fact] public void ReadConfigSkipsCommentsAndTrims()   // "; x\n# y\n Language = 中文 " -> {"Language":"中文"}
```

- [ ] **Step 2: Run** `dotnet test --filter FullyQualifiedName~Pengu` — Expected: build fails.
- [ ] **Step 3: Implement** the interfaces, real implementations, fakes, `PenguLocator`, `PenguStatus`.
- [ ] **Step 4: Run** `dotnet test` — Expected: all pass.
- [ ] **Step 5: Commit** — `"Pengu: locate the Loader folder and read its activation and version"`.

---

### Task 4: Plugin scanning

**Files:**
- Create: `src/PluginManager/Plugins/InstalledPlugin.cs`, `src/PluginManager/Plugins/PluginScanner.cs`
- Test: `tests/PluginManager.Tests/Plugins/PluginScannerTests.cs`

**Interfaces:**
- Consumes: `Links.IsLink`.
- Produces:
  - `public enum PluginKind { Folder, Namespaced, SingleFile }`
  - `public class InstalledPlugin { string Name; string Path; PluginKind Kind; bool Enabled; bool Linked; string Version; }` — `Name` is the folder name, `@author/name`, or the file name without a trailing `_` (`old.js_` -> `old.js`). `Path` is the folder, or the file as it is on disk.
  - `public static class PluginScanner { List<InstalledPlugin> Scan(string pluginsDir); string EntryFile(string folder); string ReadVersion(string entryFile); }` — `EntryFile` returns `index.js`, else `index.js_`, else `null`. `ReadVersion` matches `export\s+const\s+VERSION\s*=\s*['"](\d+\.\d+\.\d+)['"]`. `Scan` skips names starting with `.` or `_`, folders without an entry file and non-`.js`/`.js_` files; a missing folder gives an empty list; sorted by `Name` ignoring case. `Linked` is set when the plugin folder (or its `@author` parent) is a reparse point.

- [ ] **Step 1: Write the failing tests** (all in a `TempDir` `plugins` folder)

```csharp
[Fact] public void FolderPluginEnabledWithVersion()     // lobby-buddy/index.js "export const VERSION = '1.3.0'" -> Name "lobby-buddy", Kind Folder, Enabled, Version "1.3.0", !Linked
[Fact] public void TurnedOffFolderPlugin()               // index.js_ only -> Enabled false, Version from index.js_
[Fact] public void NamespacedPlugin()                    // @nomi/buff/index.js -> Name "@nomi/buff", Kind Namespaced
[Fact] public void SingleFilePlugins()                   // tweak.js -> Enabled; old.js_ -> Name "old.js", Enabled false
[Fact] public void IgnoresHiddenStagingAndEmptyFolders() // _lobby-buddy.old/index.js, .git/index.js, empty/, notes.txt -> nothing listed
[Fact] public void JunctionIsLinked()                    // MakeJunction(plugins/room-shuffle, dev) with dev/index.js -> Linked true
[Fact] public void MissingPluginsFolderGivesEmptyList()
[Theory]
[InlineData("export const VERSION = \"2.0.1\"", "2.0.1")]
[InlineData("const VERSION = '1.0.0'", null)]
public void ReadVersion(string content, string expected)
```

- [ ] **Step 2: Run** `dotnet test --filter FullyQualifiedName~PluginScannerTests` — Expected: build fails.
- [ ] **Step 3: Implement** `InstalledPlugin`, `PluginScanner`.
- [ ] **Step 4: Run** `dotnet test` — Expected: all pass.
- [ ] **Step 5: Commit** — `"Plugins: scan the Pengu plugins folder the way Pengu does"`.

---

### Task 5: Plugin file operations

**Files:**
- Create: `src/PluginManager/Plugins/PluginOps.cs`, `src/PluginManager/Plugins/PluginErrors.cs`, `src/PluginManager/Platform/IRecycleBin.cs` (+ `WindowsRecycleBin`)
- Create: `tests/PluginManager.Tests/Fakes/FakeRecycleBin.cs`, `tests/PluginManager.Tests/ZipFixture.cs`
- Test: `tests/PluginManager.Tests/Plugins/PluginOpsTests.cs`

**Interfaces:**
- Consumes: `PluginScanner.EntryFile`, `Links.IsLink`, `InstalledPlugin`.
- Produces:
  - Exceptions: `LinkedPluginException(string path)`, `PluginBusyException(string path, Exception inner)`, `PluginAccessDeniedException(string path, Exception inner)`, `BadPluginZipException(string reason)`; each exposes `Path` or `Reason`.
  - `public interface IRecycleBin { void Send(string path); }`; `WindowsRecycleBin` uses `Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory/DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin)`.
  - `public static class PluginOps { void InstallFromZip(string pluginsDir, string folder, IEnumerable<string> formerly, string zipPath); void SetEnabled(InstalledPlugin plugin, bool enabled); void Remove(InstalledPlugin plugin, IRecycleBin bin); void RecoverLeftovers(string pluginsDir, string folder); bool CanWrite(string dir); }`
  - Test helper `ZipFixture.MakePluginZip(string dir, string zipName, string folder, string version, params (string path, string content)[] extra) -> string zipPath` (writes `<folder>/index.js` with `export const VERSION = '<version>'`), and `ZipFixture.MakeRawZip(string dir, string zipName, params (string entry, string content)[] entries)`.

`InstallFromZip` (the order matters, so it is fixed here):

```
1. RecoverLeftovers(pluginsDir, folder):
     if _<folder>.old exists and <folder> does not: move _<folder>.old -> <folder>
     delete _<folder>.new, _<folder>.unpack, _<folder>.old where present
2. target = pluginsDir\<folder>; if target exists and is a link -> LinkedPluginException(target)
3. extract the zip into _<folder>.unpack; any entry resolving outside it -> BadPluginZipException
   require _<folder>.unpack\<folder>\index.js, else BadPluginZipException("missing <folder>/index.js")
   move _<folder>.unpack\<folder> -> _<folder>.new; delete _<folder>.unpack
   (on any failure in this step delete _<folder>.unpack and _<folder>.new before rethrowing)
4. previous = target if it exists, else the first formerly folder that exists, is not a link and has an entry file
   wasOff = previous has index.js_ and no index.js
5. if target exists: move target -> _<folder>.old
   move _<folder>.new -> target; if that fails: move _<folder>.old back to target, delete _<folder>.new, rethrow
   delete _<folder>.old
6. if wasOff: rename target\index.js -> target\index.js_
7. for each formerly name: if the folder exists and is not a link, delete it recursively
Error mapping for steps 5-7: UnauthorizedAccessException or IOException ->
   CanWrite(pluginsDir) ? PluginBusyException : PluginAccessDeniedException
(CanWrite creates and deletes pluginsDir\_plm-probe.tmp.)
```

`SetEnabled`: folder plugins rename `index.js` <-> `index.js_`; single-file plugins rename `x.js` <-> `x.js_`; no-op when already in that state; linked -> `LinkedPluginException`; errors mapped as above. `Remove`: linked -> `LinkedPluginException` (bin untouched), else `bin.Send(plugin.Path)`.

- [ ] **Step 1: Write the failing tests**

```csharp
[Fact] public void InstallsIntoEmptyPluginsFolder()          // -> lobby-buddy/index.js VERSION 1.4.0; no "_lobby-buddy.*" left
[Fact] public void UpdateReplacesFilesAndDropsRemovedOnes()   // old 1.3.0 had gone.js -> after 1.4.0 gone.js missing
[Fact] public void UpdateKeepsPluginTurnedOff()               // old index.js_ -> new index.js_ has 1.4.0, no index.js
[Fact] public void MigratesFormerlyFolder()                   // room-shuffle (1.3.0, index.js_) -> lobby-buddy 1.4.0 turned off, room-shuffle gone
[Fact] public void LeavesLinkedFormerlyFolderAlone()          // junction room-shuffle -> still a junction, target files unchanged, lobby-buddy installed
[Fact] public void RefusesLinkedTarget()                      // junction lobby-buddy -> LinkedPluginException, target files unchanged
[Fact] public void RejectsZipWithoutPluginFolder()            // zip holds other/index.js -> BadPluginZipException, plugins listing unchanged
[Fact] public void RejectsZipSlip()                           // MakeRawZip entry "../evil.js" -> BadPluginZipException, no evil.js beside plugins
[Fact] public void LockedFileDuringUpdate_KeepsOldVersion()   // FileStream(lobby-buddy/index.js, FileShare.None) open during update ->
                                                             // PluginBusyException; after closing: index.js still 1.3.0, no "_lobby-buddy.*" left
[Fact] public void RecoversFromCrashedSwap()                  // _lobby-buddy.old (1.3.0) + stale _lobby-buddy.new, no lobby-buddy ->
                                                             // RecoverLeftovers -> lobby-buddy 1.3.0 back, both leftovers gone
[Fact] public void SetEnabledTogglesFolderAndSingleFilePlugins()
[Fact] public void SetEnabledRefusesLinkedPlugin()
[Fact] public void RemoveSendsToRecycleBin()                  // FakeRecycleBin.Sent == [path]; linked -> LinkedPluginException, Sent empty
```

- [ ] **Step 2: Run** `dotnet test --filter FullyQualifiedName~PluginOpsTests` — Expected: build fails.
- [ ] **Step 3: Implement** `PluginOps`, errors, `IRecycleBin`, fakes, `ZipFixture`.
- [ ] **Step 4: Run** `dotnet test` — Expected: all pass.
- [ ] **Step 5: Commit** — `"Plugins: install, update, turn off/on and remove with a safe folder swap"`.

---

### Task 6: Releases and downloads

**Files:**
- Create: `src/PluginManager/Platform/HttpClientHttp.cs`
- Create: `src/PluginManager/Releases/ReleaseInfo.cs`, `src/PluginManager/Releases/IReleaseSource.cs`, `src/PluginManager/Releases/GitHubReleaseSource.cs`, `src/PluginManager/Releases/LocalReleaseSource.cs`, `src/PluginManager/Releases/Downloader.cs`
- Test: `tests/PluginManager.Tests/Releases/GitHubReleaseSourceTests.cs`, `LocalReleaseSourceTests.cs`, `DownloaderTests.cs`, `LiveGitHubTests.cs`

**Interfaces:**
- Consumes: `IHttp`, `HttpFailureException`, `SemVer`, `Json`, `AppInfo.UserAgent`.
- Produces:
  - `public class ReleaseInfo { SemVer Version; string AssetName; string DownloadUrl; string Sha256; }` (`Sha256` lowercase hex or `null`).
  - `public interface IReleaseSource { Task<ReleaseInfo> GetLatestAsync(string repo, string assetPattern); }` — `null` when no asset matches or the tag is not a version; network problems throw `HttpFailureException`.
  - `public class GitHubReleaseSource : IReleaseSource { GitHubReleaseSource(IHttp http); static ReleaseInfo ParseLatest(string json, string assetPattern); static bool MatchesPattern(string name, string pattern); }` — URL `https://api.github.com/repos/{repo}/releases/latest`; reads `tag_name` and `assets[].name / browser_download_url / digest` (`"sha256:<hex>"`); malformed JSON -> `HttpFailureException(0)`. `MatchesPattern`: whole-name match, `*` = any run of characters, ignore case.
  - `public class LocalReleaseSource : IReleaseSource { LocalReleaseSource(string dir); }` — files in `dir` matching the pattern; version = the text matched by `*` parsed with `SemVer.TryParse`; highest wins; `DownloadUrl` = full local path; `Sha256` = `null`; `repo` ignored.
  - `public class ChecksumMismatchException : Exception { string Expected; string Actual; }`
  - `public static class Downloader { Task<string> FetchAsync(IHttp http, ReleaseInfo release, string destDir); string Sha256Of(string path); }` — a rooted local `DownloadUrl` is copied, anything else goes through `http.DownloadAsync`; result file is `destDir\<AssetName>`; when `Sha256` is set and differs, delete the file and throw `ChecksumMismatchException`.
  - `HttpClientHttp : IHttp` — one `HttpClient`, `User-Agent: lol-plugin-manager/1.0.0`, `Accept: application/vnd.github+json` for `api.github.com`; 15 s for strings, 5 min for downloads; non-success status -> `HttpFailureException(status)`; other network errors -> `HttpFailureException(0)`; turns on TLS 1.2 in its static constructor.

- [ ] **Step 1: Write the failing tests**

```csharp
const string Latest = @"{""tag_name"":""v1.3.0"",""assets"":[{""name"":""room-shuffle-v1.3.0.zip"",
  ""browser_download_url"":""https://github.com/XuehangXu0907/lobby-buddy/releases/download/v1.3.0/room-shuffle-v1.3.0.zip"",
  ""digest"":""sha256:0f04ef4c8c3ebfa28733e5dddd6855dde87ff67d74a929db92eec767cc6db16c""}]}";
[Fact] public void ParsesLatestRelease()        // pattern "room-shuffle-v*.zip" -> Version 1.3.0, AssetName, Sha256 "0f04ef4c...16c"
[Fact] public void NoMatchingAssetGivesNull()   // pattern "lobby-buddy-v*.zip" -> null
[Fact] public void AssetWithoutDigestHasNullSha() 
[Fact] public void NonVersionTagGivesNull()     // tag_name "latest"
[Theory]
[InlineData("lobby-buddy-v1.4.0.zip", true)] [InlineData("LOBBY-BUDDY-V1.4.0.ZIP", true)] [InlineData("lobby-buddy-v1.4.0.zip.sig", false)]
public void MatchesPattern(string name, bool expected) // pattern "lobby-buddy-v*.zip"
[Fact] public void LocalSourcePicksHighestVersion()  // lobby-buddy-v1.3.0.zip, lobby-buddy-v1.10.0.zip, other.zip -> 1.10.0
[Fact] public async Task FetchVerifiesChecksum()     // FakeHttp file bytes with wrong Sha256 -> ChecksumMismatchException, no file left
[Fact] public async Task FetchCopiesLocalFile()
[Fact, Trait("Category", "Network")] public async Task LiveLatestLobbyBuddyRelease()
    // new GitHubReleaseSource(new HttpClientHttp()).GetLatestAsync("XuehangXu0907/lobby-buddy", "lobby-buddy-v*.zip")
    // -> Version >= 1.3.1, AssetName starts with "lobby-buddy-v", Sha256 not null;
    //    Downloader.FetchAsync into a TempDir passes the checksum
    // (the v1.3.1 release also carries room-shuffle-v1.3.1.zip for the old installer; the pattern must not pick it)
```

- [ ] **Step 2: Run** `dotnet test --filter FullyQualifiedName~Releases` — Expected: build fails.
- [ ] **Step 3: Implement** the release types, sources, downloader and `HttpClientHttp`.
- [ ] **Step 4: Run** `dotnet test` — Expected: all pass, including the network test (this machine is online).
- [ ] **Step 5: Commit** — `"Releases: GitHub and local release sources, checked downloads"`.

---

### Task 7: Plugin list model

**Files:**
- Create: `src/PluginManager/Model/PluginRow.cs`, `src/PluginManager/Model/PluginListModel.cs`
- Test: `tests/PluginManager.Tests/Model/PluginListModelTests.cs`

**Interfaces:**
- Consumes: `Catalog`, `CatalogPlugin`, `InstalledPlugin`, `ReleaseInfo`, `SemVer`.
- Produces:
  - `public enum RowState { NotInstalled, Outdated, Current, Linked, Unknown }`
  - `public class PluginRow { CatalogPlugin Entry; InstalledPlugin Installed; ReleaseInfo Latest; RowState State; bool FoundUnderOldName; bool CanInstall; bool CanUpdate; bool CanToggle; bool CanRemove; string Key /* Entry.Id or Installed.Name */; string DisplayName(string lang); }`
  - `public static class PluginListModel { List<PluginRow> CatalogRows(Catalog catalog, IList<InstalledPlugin> installed, IDictionary<string, ReleaseInfo> latestById, bool penguFound); List<PluginRow> OtherRows(Catalog catalog, IList<InstalledPlugin> installed, bool penguFound); List<PluginRow> Updatable(IEnumerable<PluginRow> rows); }`

Rules for a catalog row (installed = folder plugin named `Folder`, else the first `Formerly` name found, `FoundUnderOldName` then true):

| Installed | Latest | State | Buttons |
|---|---|---|---|
| no | known | NotInstalled | Install |
| no | unknown | Unknown | none |
| linked | any | Linked | none |
| yes, version < latest, version missing, or `FoundUnderOldName` | known | Outdated | Update, Toggle, Remove |
| yes, version >= latest | known | Current | Toggle, Remove |
| yes | unknown | Unknown | Toggle, Remove |

`penguFound == false` turns every button off. Other rows: installed plugins not matched by any catalog `Folder` or `Formerly`; state `Current` (or `Linked`); Toggle and Remove unless linked.

- [ ] **Step 1: Write the failing tests** — one `[Fact]` per table line (`NotInstalledWithLatest_CanInstall`, `NotInstalledOffline_NoButtons`, `Linked_NoButtons`, `Older_IsOutdated`, `MissingVersion_IsOutdated`, `FoundUnderOldNameSameVersion_IsOutdated`, `SameVersion_IsCurrent`, `InstalledOffline_IsUnknownButToggleable`), plus `TurnedOffOutdated_CanUpdateAndToggle`, `NoPengu_NoButtons`, `OtherRowsExcludeCatalogAndFormerlyNames` (installed `lobby-buddy`, `room-shuffle`, `@nomi/buff`, `tweak.js` -> others are `@nomi/buff`, `tweak.js`), `LinkedOtherHasNoButtons`, `UpdatableReturnsOnlyUpdateRows`.
- [ ] **Step 2: Run** `dotnet test --filter FullyQualifiedName~PluginListModelTests` — Expected: build fails.
- [ ] **Step 3: Implement** `PluginRow`, `PluginListModel`.
- [ ] **Step 4: Run** `dotnet test` — Expected: all pass.
- [ ] **Step 5: Commit** — `"Model: plugin rows with state and allowed actions"`.

---

### Task 8: Pengu setup and activation

**Files:**
- Create: `src/PluginManager/Pengu/PenguSetup.cs`, `src/PluginManager/Pengu/PenguSetupResult.cs`
- Test: `tests/PluginManager.Tests/Pengu/PenguSetupTests.cs`

**Interfaces:**
- Consumes: `IProcesses`, `ProcessRequest`, `ElevationCancelledException`, `IRegistry`, `IHttp`, `PenguPin`, `PenguLocator.IsPenguDir`, `PenguStatus.Read`, `Downloader.Sha256Of`, `ChecksumMismatchException`, `Json`.
- Produces:
  - `[DataContract] public class PenguSetupResult { bool Ok "ok"; string FailedStep "failedStep"; int ExitCode "exitCode"; string PenguDir "penguDir"; string Debugger "debugger"; }` — `FailedStep` is one of `setup`, `locate`, `activate`, `verify`, `helper`, or `null`.
  - `public static class PenguSetup`:
    - `const string UninstallKey = @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\{3975A51B-215D-4331-A521-C54C85D1640F}_is1";`
    - `static readonly string[] BlockingProcesses = { "LeagueClientUx", "Pengu Loader" };`
    - `List<string> RunningBlockers(IProcesses processes)`
    - `Task<string> DownloadSetupAsync(IHttp http, PenguPin pin, string workDir)` -> `workDir\pengu-loader-v<version>-setup.exe`; hash differs -> delete, `ChecksumMismatchException`.
    - `string SetupArguments(string logPath)` -> `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP- /LOG="<logPath>"`
    - `ProcessRequest HelperRequest(string selfExe, string setupPath, string resultPath)` -> `FileName = selfExe`, `Arguments = --elevated-pengu-setup "<setupPath>" --result "<resultPath>"`, `Elevate = true`, timeout 10 min.
    - `PenguSetupResult RunHelper(string setupPath, string logDir, IProcesses processes, IRegistry registry, Action<string> log)` — runs inside the elevated process and calls `log` before and after every step with the command, exit code, located folder and the `Debugger` value read back: (1) setup, not elevated again, timeout 5 min, log `logDir\pengu-setup.log`; non-zero -> `setup`. (2) `InstallLocation` from `UninstallKey`, trailing `\` trimmed, must pass `IsPenguDir` -> else `locate`. (3) `"<dir>\Pengu Loader.exe"` with `--install`, not elevated again, timeout 60 s; non-zero -> `activate`. (4) `PenguStatus.Read(dir, registry).Activated` -> else `verify`. Success fills `PenguDir` and `Debugger`.
    - `PenguSetupResult InstallAndActivate(string selfExe, string setupPath, string workDir, IProcesses processes)` — runs `HelperRequest` with result path `workDir\pengu-setup-result.json`, reads it; a missing or unreadable file -> `Ok = false, FailedStep = "helper", ExitCode = <helper exit code>`. `ElevationCancelledException` passes through.
    - `int SetActive(string penguDir, bool active, IProcesses processes)` — `"<dir>\Pengu Loader.exe"` with `--install` or `--uninstall`, `Elevate = true` (its manifest needs admin), timeout 60 s; returns the exit code.

- [ ] **Step 1: Write the failing tests** (`FakeProcesses.OnRun` simulates the programs; for `--install` it writes the expected IFEO value into the `FakeRegistry`)

```csharp
[Fact] public void RunHelper_RunsSetupThenInstall()
    // log lines collected in a List<string> mention the setup exit code and the Debugger value
    // Requests[0].FileName == setupPath, Arguments contains "/VERYSILENT" and "/LOG=", !Elevate
    // Requests[1].FileName == dir + "\\Pengu Loader.exe", Arguments == "--install", !Elevate; result.Ok, PenguDir == dir
[Fact] public void RunHelper_SetupFails()            // OnRun returns 2 for the setup -> FailedStep "setup", ExitCode 2, one request only
[Fact] public void RunHelper_NoUninstallEntry()       // -> FailedStep "locate"
[Fact] public void RunHelper_InstallReturnsMinusOne() // -> FailedStep "activate", ExitCode -1
[Fact] public void RunHelper_NotActivatedAfterInstall() // OnRun returns 0 but writes no IFEO value -> FailedStep "verify"
[Fact] public void HelperRequestQuotesPathsAndElevates()
[Fact] public void InstallAndActivate_ReadsResultFile()   // OnRun writes a result JSON to the --result path
[Fact] public void InstallAndActivate_MissingResultFile() // -> FailedStep "helper"
[Fact] public void InstallAndActivate_CancelledUac()      // CancelElevation -> ElevationCancelledException
[Fact] public void SetActiveFalseRunsUninstallElevated()
[Fact] public void RunningBlockersListsRunningOnes()      // Running {"LeagueClientUx"} -> ["LeagueClientUx"]
[Fact] public async Task DownloadSetupRejectsWrongHash()  // FakeHttp bytes, pin with another hash -> ChecksumMismatchException, file deleted
```

- [ ] **Step 2: Run** `dotnet test --filter FullyQualifiedName~PenguSetupTests` — Expected: build fails.
- [ ] **Step 3: Implement** `PenguSetup`, `PenguSetupResult`.
- [ ] **Step 4: Run** `dotnet test` — Expected: all pass. No real setup or Pengu exe was started (only fakes).
- [ ] **Step 5: Commit** — `"Pengu: silent setup and activation through one elevated helper"`.

---

### Task 9: Settings, log, self-update and first-run install

**Files:**
- Create: `src/PluginManager/App/Settings.cs`, `src/PluginManager/App/Log.cs`, `src/PluginManager/App/SelfUpdate.cs`, `src/PluginManager/App/SelfInstall.cs`, `src/PluginManager/Platform/IShortcuts.cs` (+ `WindowsShortcuts`)
- Create: `tests/PluginManager.Tests/Fakes/FakeShortcuts.cs`
- Test: `tests/PluginManager.Tests/App/SettingsTests.cs`, `LogTests.cs`, `SelfUpdateTests.cs`, `SelfInstallTests.cs`

**Interfaces:**
- Consumes: `Json`, `ReleaseInfo`, `SemVer`, `AppInfo`, `IHttp`, `Downloader`.
- Produces:
  - `[DataContract] public class Settings { [DataMember(Name="penguDir")] string PenguDir; static string DataDir(); static string DefaultPath(); static Settings Load(string path); void Save(string path); }` — `DataDir()` = `%LOCALAPPDATA%\LoL Plugin Manager`; missing or corrupt file -> new `Settings`.
  - `public static class Log { string FilePath; void Init(string dir); void Info(string message); void Error(string message, Exception e = null); }` — file `dir\log.txt`, lines `yyyy-MM-dd HH:mm:ss INFO|ERROR message` (+ exception type and message); `Init` trims a file above 512 KB to its last 256 KB starting at a line boundary; logging never throws.
  - `public static class SelfUpdate { const string AssetName = "PluginManager.exe"; bool IsNewer(ReleaseInfo release); Task ApplyAsync(IHttp http, ReleaseInfo release, string currentExe); void CleanupOld(string currentExe); }` — `ApplyAsync`: download to `<exe>.new` (checksum when known), delete `<exe>.old`, move `<exe>` -> `<exe>.old`, move `<exe>.new` -> `<exe>`; restarting is the caller's job. On a checksum error the current exe is untouched and `.new` is removed.
  - `public interface IShortcuts { void Create(string linkPath, string targetPath, string description); }`; `WindowsShortcuts` uses the `WScript.Shell` COM object through `dynamic`.
  - `public static class SelfInstall { string InstalledExePath(); bool ShouldInstall(string currentExe, string installedExe); void Install(string currentExe, string installedExe, IShortcuts shortcuts, string shortcutName, string programsDir, string desktopDir); }` — `InstalledExePath()` = `%LOCALAPPDATA%\Programs\LoL Plugin Manager\PluginManager.exe`; `ShouldInstall` is false when both full paths are equal ignoring case; `Install` creates the folder, copies over any existing file, and creates `programsDir\<shortcutName>.lnk` and `desktopDir\<shortcutName>.lnk` pointing at `installedExe`.

- [ ] **Step 1: Write the failing tests**

```csharp
[Fact] public void SettingsRoundTripAndCorruptFileGivesDefaults()
[Fact] public void LogTrimsLargeFileAtLineBoundary()     // 600 KB of "line NNNNN\n" -> after Init: <= 256 KB + one line, first char starts a full "line"
[Fact] public void SelfUpdateIsNewer()                   // 1.0.1 true, 1.0.0 false, 0.9.9 false
[Fact] public async Task ApplySwapsExeAndKeepsOld()      // current "old" bytes, FakeHttp serves "new" -> exe "new", exe.old "old"; CleanupOld removes .old
[Fact] public async Task ApplyWithBadChecksumLeavesExe() // -> ChecksumMismatchException, exe still "old", no .new
[Fact] public void ShouldInstallIgnoresCase()            // "C:\\A\\PluginManager.exe" vs "c:\\a\\pluginmanager.exe" -> false
[Fact] public void InstallCopiesAndCreatesShortcuts()    // FakeShortcuts.Created == [(programs\插件管家.lnk, installed), (desktop\插件管家.lnk, installed)]
```

- [ ] **Step 2: Run** `dotnet test --filter FullyQualifiedName~PluginManager.Tests.App` — Expected: build fails.
- [ ] **Step 3: Implement** the four classes, `IShortcuts`, `WindowsShortcuts`, `FakeShortcuts`.
- [ ] **Step 4: Run** `dotnet test` — Expected: all pass.
- [ ] **Step 5: Commit** — `"App: settings, log, self-update and first-run install"`.

---

### Task 10: Options and controller

**Files:**
- Create: `src/PluginManager/App/Options.cs`, `src/PluginManager/App/AppServices.cs`, `src/PluginManager/App/ViewState.cs`, `src/PluginManager/App/Controller.cs`
- Test: `tests/PluginManager.Tests/App/OptionsTests.cs`, `tests/PluginManager.Tests/App/ControllerTests.cs`

**Interfaces:**
- Consumes: everything from Tasks 2-9.
- Produces:
  - `public class Options { string PenguDir; string CatalogPath; string ReleaseDir; string ElevatedSetupPath; string ResultPath; bool NoSelfInstall; string[] RawArgs; static Options Parse(string[] args); }` — flags `--pengu-dir <p>`, `--catalog <p>`, `--release-dir <p>`, `--elevated-pengu-setup <p>`, `--result <p>`, `--no-self-install`; a flag missing its value is ignored; `--pengu-dir`, `--catalog` or `--release-dir` also set `NoSelfInstall`.
  - `public class AppServices { IRegistry Registry; IProcesses Processes; IHttp Http; IRecycleBin RecycleBin; IReleaseSource Releases; IReleaseSource ManagerReleases; IList<string> UsualPenguDirs; string SelfExePath; string WorkDir; string SettingsPath; static AppServices Real(Options options); }` — `Real`: `Releases` = `LocalReleaseSource(ReleaseDir)` when set, else `GitHubReleaseSource`; `ManagerReleases` = `null` when `ReleaseDir` is set (no self-update check in tests), else `GitHubReleaseSource`; `WorkDir` = `%TEMP%\lol-plugin-manager`.
  - `public class ViewState { PenguInfo Pengu; Catalog Catalog; List<PluginRow> CatalogRows; List<PluginRow> OtherRows; ReleaseInfo ManagerUpdate; bool Offline; bool UsedBuiltInCatalog; bool NewerCatalogSchema; string PluginsDir; }` (`Pengu == null` when not found).
  - `public class NeedsAdminException : Exception { string Path; }`
  - `public class Controller { Controller(AppServices services, Options options); Task<ViewState> LoadAsync(); Task InstallOrUpdateAsync(PluginRow row); Task UpdateAllAsync(); void SetEnabled(PluginRow row, bool enabled); void Remove(PluginRow row); List<string> RunningBlockers(); Task<PenguSetupResult> InstallPenguAsync(); int SetPenguActive(bool active); bool SetPenguDir(string dir); Task ApplyManagerUpdateAsync(); }`

Behaviour: `LoadAsync` uses `Options.PenguDir` when given, else `PenguLocator.Find(settings.PenguDir)`; loads the catalog (`Options.CatalogPath` override); scans `<dir>\plugins`; asks `Releases` for every catalog plugin in parallel and `ManagerReleases` for `AppInfo.Repo` / `SelfUpdate.AssetName`; any `HttpFailureException` sets `Offline` and leaves that release unknown; builds rows with `PluginListModel`; logs every step. `InstallOrUpdateAsync` downloads with `Downloader.FetchAsync` into `WorkDir`, calls `PluginOps.InstallFromZip(PluginsDir, entry.Folder, entry.FormerlyOrEmpty, zip)`, deletes the zip, maps `PluginAccessDeniedException` to `NeedsAdminException`. `UpdateAllAsync` runs it for `PluginListModel.Updatable` rows one after another and stops at the first error. `InstallPenguAsync`: `DownloadSetupAsync` then `InstallAndActivate(SelfExePath, ...)`; logs the download, the checksum and the whole result. `SetPenguDir` saves only folders passing `IsPenguDir` and returns whether it did.

- [ ] **Step 1: Write the failing tests** (fake Pengu = `TempDir` folder with empty `core.dll`; `FakeRegistry` IFEO points at `D:\Pengu Loader`, so the fake is never "activated")

```csharp
[Fact] public void OptionsParseAllFlags()                      // and test flags imply NoSelfInstall; "--catalog" with no value ignored
[Fact] public async Task LoadAsync_ShowsOutdatedRowFromLocalReleases()   // plugins/room-shuffle 1.3.0; releases/lobby-buddy-v1.4.0.zip -> row Outdated, FoundUnderOldName
[Fact] public async Task LoadAsync_Offline_StillListsInstalledPlugins()  // GitHubReleaseSource over FakeHttp{AllFail} -> Offline, UsedBuiltInCatalog, row Unknown with CanToggle
[Fact] public async Task LoadAsync_RateLimited_TreatedAsOffline()        // FailWith api url -> 403 -> Offline
[Fact] public async Task LoadAsync_NoPengu_NoPluginButtons()             // no dir found -> Pengu null, all Can* false
[Fact] public async Task PenguDirOptionWinsOverIfeo()
[Fact] public async Task UpdateAll_InstallsNewVersion()                  // -> plugins/lobby-buddy/index.js has 1.4.0, room-shuffle gone
[Fact] public async Task Install_ReadOnlyPluginsFolder_ThrowsNeedsAdmin() // deny Write on plugins for the current user (FileSystemAccessRule), removed in finally
                                                                         // -> NeedsAdminException(Path = plugins), folder listing unchanged
[Fact] public void SetPenguDirRejectsNonPenguFolder()
```

- [ ] **Step 2: Run** `dotnet test --filter FullyQualifiedName~PluginManager.Tests.App` — Expected: build fails.
- [ ] **Step 3: Implement** `Options`, `AppServices`, `ViewState`, `NeedsAdminException`, `Controller`.
- [ ] **Step 4: Run** `dotnet test` — Expected: all pass.
- [ ] **Step 5: Commit** — `"Controller: load state and run plugin and Pengu actions"`.

---

### Task 11: Window, text and entry point

**Files:**
- Create: `src/PluginManager/UI/Strings.cs`, `src/PluginManager/UI/MainForm.cs`, `src/PluginManager/UI/PenguPanel.cs`, `src/PluginManager/UI/PluginRowView.cs`
- Modify: `src/PluginManager/Program.cs` (replace the placeholder)
- Test: `tests/PluginManager.Tests/UI/StringsTests.cs`

**Interfaces:**
- Consumes: `Controller`, `ViewState`, `PluginRow`, `Options`, `Settings`, `Log`, `SelfUpdate`, `SelfInstall`, `PenguSetup.RunHelper`, `AppServices.Real`.
- Produces:
  - `public static class Strings { string Lang; static string LanguageFor(CultureInfo culture); void UseLanguage(string lang); string Get(string key); string Format(string key, params object[] args); IEnumerable<string> Keys; }` — `LanguageFor`: two-letter name `zh` -> `"zh"`, else `"en"`. An unknown key returns the key itself.
  - `MainForm(Controller controller, Options options)`; buttons carry `Name` = `"<action>:<rowKey>"` (`install`, `update`, `toggle`, `remove`) and `"pengu-install"`, `"pengu-toggle"`, `"update-all"`, `"self-update"`, so UI Automation can find them by AutomationId.

Copy (key: zh / en):

| key | zh | en |
|---|---|---|
| title | 插件管家 | LoL Plugin Manager |
| pengu.label | Pengu Loader {0} | Pengu Loader {0} |
| pengu.active | ● 已启用 | ● On |
| pengu.inactive | ○ 未启用 | ○ Off |
| pengu.enable | 启用 | Turn on |
| pengu.disable | 停用 | Turn off |
| pengu.disable.confirm | 停用后所有插件都不会加载，确定吗？ | With Pengu Loader off, no plugin loads. Turn it off? |
| pengu.change | 更改… | Change… |
| pengu.install | 安装 Pengu Loader | Install Pengu Loader |
| pengu.install.note | 会弹出一次 Windows 确认。请先关闭英雄联盟客户端。 | Windows will ask once for permission. Close the League client first. |
| pengu.pick | 已经装了 Pengu Loader？选择它的文件夹 | Already have Pengu Loader? Choose its folder |
| pengu.done | Pengu Loader 已安装并启用。请重新打开英雄联盟客户端。 | Pengu Loader is installed and on. Reopen the League client. |
| folder.invalid | 这个文件夹里没有 Pengu Loader（找不到 core.dll）。 | This folder has no Pengu Loader (core.dll not found). |
| blockers | 请先关闭：{0} | Please close first: {0} |
| retry | 重试 | Retry |
| plugin.install | 安装 | Install |
| plugin.update | 更新 | Update |
| plugin.enable | 开启 | Turn on |
| plugin.disable | 关闭 | Turn off |
| plugin.remove | 删除 | Remove |
| plugin.remove.confirm | 把 {0} 移到回收站？ | Move {0} to the Recycle Bin? |
| plugin.current | {0} 最新 | {0} up to date |
| plugin.outdated | {0} → {1} | {0} → {1} |
| plugin.off | 已关闭 | Off |
| plugin.linked | 开发版（链接） | Development copy (link) |
| plugin.unknown | 版本未知 | Version unknown |
| others | 其他插件（不在列表里） | Other plugins (not in the list) |
| update.all | 全部更新 | Update all |
| restart.note | 改动在重启英雄联盟客户端后生效 | Changes apply after you restart the League client |
| offline | 连不上 GitHub，稍后再试 | Can't reach GitHub. Try again later. |
| catalog.newer | 插件列表需要新版插件管家，请先更新插件管家。 | The plugin list needs a newer LoL Plugin Manager. Please update it first. |
| self.update | 插件管家有新版本 {0} | LoL Plugin Manager {0} is available |
| self.update.button | 更新 | Update |
| open.log | 打开日志文件夹 | Open log folder |
| error.busy | 文件正在被使用。请关闭英雄联盟客户端后再试。 | A file is in use. Close the League client and try again. |
| error.admin | 没有权限写入 {0}。 | No permission to write to {0}. |
| error.admin.button | 以管理员身份重新打开 | Reopen as administrator |
| error.linked | {0} 是链接文件夹（开发用），不会改动它。 | {0} is a linked folder (for development) and is left alone. |
| error.badzip | 下载的插件包不对：{0} | The downloaded plugin package is wrong: {0} |
| error.checksum | 下载的文件校验失败，请重试。 | The download failed its check. Try again. |
| error.network | 下载失败：{0} | Download failed: {0} |
| error.uac | 你取消了 Windows 的确认，所以没有安装 Pengu Loader。 | You declined the Windows prompt, so Pengu Loader was not installed. |
| error.pengu.step | 安装 Pengu Loader 时在"{0}"这一步失败（代码 {1}）。 | Installing Pengu Loader failed at step "{0}" (code {1}). |
| error.pengu.manual | 请把日志发给给你这个工具的朋友。也可以手动安装：到 pengu.lol 下载 Pengu Loader，打开后点开关启用。 | Send the log to the friend who gave you this tool. To install by hand, download Pengu Loader from pengu.lol, open it and click its switch. |
| error.unexpected | 出错了：{0} | Something went wrong: {0} |

Layout (code only, no designer): client width 640, minimum height 440, font `Microsoft YaHei UI` 9 pt for `zh`, `Segoe UI` 9 pt for `en`. Top to bottom: banner (self-update, `catalog.newer` when `NewerCatalogSchema`, or the offline line; hidden when empty), `PenguPanel` (status line, folder line, buttons; when `Pengu == null` one large `pengu-install` button, the note, and a `pengu.pick` link opening a `FolderBrowserDialog`), a `FlowLayoutPanel` (top-down, auto-scroll) with catalog rows, then the `others` header and other rows when any, footer (`update-all` enabled when anything is updatable, the restart note, the `open.log` link). Each `PluginRowView` shows name, description (catalog rows), the version text by state, and only the buttons its `Can*` flags allow; `toggle` shows `plugin.enable` or `plugin.disable` by `Installed.Enabled`. Every action disables all buttons, runs, maps exceptions (`PluginBusyException` -> `error.busy`; `NeedsAdminException` -> `error.admin` with an `error.admin.button` choice that restarts the exe with the same `RawArgs` via `Verb = "runas"` and closes; `LinkedPluginException` -> `error.linked`; `BadPluginZipException` -> `error.badzip`; `ChecksumMismatchException` -> `error.checksum`; `HttpFailureException` -> `error.network`; `ElevationCancelledException` -> `error.uac`; a failed `PenguSetupResult` -> `error.pengu.step` + `error.pengu.manual` and opens the log folder; anything else -> `error.unexpected`), logs, then reloads. Before `pengu-install` and `pengu-toggle` it checks `RunningBlockers()` and shows `blockers` with `retry`. Removing and turning Pengu off ask first.

`Program.Main(string[] args)` (`[STAThread]`): parse `Options`; when `ElevatedSetupPath` is set: `Log.Init(Settings.DataDir())`, run `PenguSetup.RunHelper(setup, Settings.DataDir(), new WindowsProcesses(), new WindowsRegistry(), Log.Info)`, write its JSON to `ResultPath`, return 0 on `Ok` else 1. Otherwise: `Log.Init`, `SelfUpdate.CleanupOld(self)`; unless `NoSelfInstall`, when `SelfInstall.ShouldInstall(self, installed)`: `Install(...)` with the `title` string as shortcut name, start the installed exe with `RawArgs`, return 0. Then `Strings.UseLanguage(Strings.LanguageFor(CultureInfo.CurrentUICulture))`, visual styles, global exception handlers (`Log.Error` + message with `open.log`), `Application.Run(new MainForm(new Controller(AppServices.Real(options), options), options))`. A self-update applied from the window restarts the exe and closes the form.

- [ ] **Step 1: Write the failing tests**

```csharp
[Fact] public void EveryKeyHasBothLanguages()   // for each key: UseLanguage("zh") and ("en") give non-empty text different from the key
[Theory] [InlineData("zh-CN", "zh")] [InlineData("zh-TW", "zh")] [InlineData("en-US", "en")] [InlineData("fr-FR", "en")]
public void LanguageFor(string culture, string expected)
[Fact] public void FormatFillsArguments()       // UseLanguage("en"); Format("plugin.outdated", "1.3.0", "1.4.0") == "1.3.0 → 1.4.0"
```

- [ ] **Step 2: Run** `dotnet test --filter FullyQualifiedName~StringsTests` — Expected: build fails.
- [ ] **Step 3: Implement** `Strings`, `MainForm`, `PenguPanel`, `PluginRowView`, `Program`.
- [ ] **Step 4: Run** `dotnet test` — Expected: all pass. Then `dotnet build src/PluginManager` and start `src\PluginManager\bin\Debug\net48\PluginManager.exe --pengu-dir <a TempDir fake Pengu folder>`; the window opens with the Pengu row showing "○ 未启用" and the Lobby Buddy row; close it. Do not click Pengu buttons.
- [ ] **Step 5: Commit** — `"UI: main window, Chinese and English text, entry point and elevated helper"`.

---

### Task 12: CI, docs and end-to-end check on a fake Pengu folder

**Files:**
- Create: `.github/workflows/build.yml`, `README.md`, `docs/first-run-checklist.md`, `docs/release.md`
- Create: `tests/e2e/make-fake-pengu.ps1`, `tests/e2e/smoke.ps1`

**Interfaces:**
- Consumes: the built exe, its button AutomationIds (Task 11), `--pengu-dir`, `--release-dir`, `--catalog`, `--no-self-install`.

Details:
- `build.yml`: on `push`, `pull_request` and tags `v*`; `runs-on: windows-latest`; `permissions: contents: write`; `actions/checkout@v4`; `actions/setup-dotnet@v4` with `dotnet-version: 10.0.x`; `dotnet test -c Release --filter "Category!=Network"`; `dotnet build src/PluginManager -c Release`; upload `src/PluginManager/bin/Release/net48/PluginManager.exe` as an artifact; on a tag, `softprops/action-gh-release@v2` attaches that exe. The workflow is committed, not pushed.
- `README.md`: Chinese first, then English: what it does, download link `https://github.com/XuehangXu0907/lol-plugin-manager/releases/latest`, the first-run SmartScreen step ("更多信息 → 仍要运行"), what it changes on the PC (Pengu folder, its plugins folder, its own folder and two shortcuts), where the log is.
- `docs/first-run-checklist.md`: for the user's call with the first friend: send the link; friend runs it past SmartScreen; close the League client; click 安装 Pengu Loader and accept the Windows prompt; expect "● 已启用"; install Lobby Buddy; open the client and see Lobby Buddy; on any failure click 打开日志文件夹 and send `log.txt` and `pengu-setup.log`; also note the IFEO value shown in the log.
- `docs/release.md`: bump `AppInfo.Version` and the csproj `<Version>` together, update `catalog.json` if needed, tag `vX.Y.Z`, push the tag; Actions builds the exe. Nothing here is run in this plan.
- `make-fake-pengu.ps1 -Root <dir>`: refuses any `-Root` under `D:\Pengu Loader`; creates `<Root>\pengu\core.dll` and `Pengu Loader.exe` (empty files), `version` = `1.1.6+test`, `plugins\room-shuffle\index.js` (`VERSION = '1.3.0'`), `<Root>\dev\index.js` and the junction `plugins\dev-link` -> `<Root>\dev`, and `<Root>\releases\lobby-buddy-v1.4.0.zip` holding `lobby-buddy\index.js` (`VERSION = '1.4.0'`).
- `smoke.ps1 -Exe <path> -Root <dir>`: records `D:\Pengu Loader` file listing and the IFEO `Debugger` value; phase 1 starts the exe with `--pengu-dir <Root>\pengu --release-dir <Root>\releases`, drives it with `System.Windows.Automation` (find buttons by AutomationId, `InvokePattern`), and after each click checks the disk: `update:lobby-buddy` -> `plugins\lobby-buddy\index.js` has 1.4.0 and `plugins\room-shuffle` is gone; `toggle:lobby-buddy` -> `index.js_`; again -> `index.js`; `remove:lobby-buddy` (accepting the confirm dialog) -> folder gone; `dev-link` has no buttons and `<Root>\dev\index.js` is unchanged. Phase 2 starts the exe on a second fake folder (with `--no-self-install`, the built-in catalog and no `--release-dir`), clicks `install:lobby-buddy`, and checks `plugins\lobby-buddy\index.js` has a `VERSION` of at least `1.3.1` (a real GitHub download of `lobby-buddy-v*.zip` with digest check; released 2026-12-09). Finally it compares the `D:\Pengu Loader` listing and the IFEO value with the start; any difference fails the run. It never clicks `pengu-install` or `pengu-toggle`.

- [ ] **Step 1: Write** the workflow, README, the three docs and the three e2e files.
- [ ] **Step 2: Run** `dotnet test` — Expected: all pass.
- [ ] **Step 3: Run** `dotnet build src/PluginManager -c Release`, then `powershell -ExecutionPolicy Bypass -File tests\e2e\make-fake-pengu.ps1 -Root E:\tmp\plm-e2e` and `powershell -ExecutionPolicy Bypass -File tests\e2e\smoke.ps1 -Exe src\PluginManager\bin\Release\net48\PluginManager.exe -Root E:\tmp\plm-e2e` — Expected: every check prints `PASS`, the final line says `D:\Pengu Loader and IFEO unchanged`.
- [ ] **Step 4: Take a screenshot** of the window on the fake folder (phase 1 start state) for the user.
- [ ] **Step 5: Commit** — `"CI workflow, README, first-run checklist and end-to-end smoke test"`.
