using System.Collections.Generic;
using System.IO;
using PluginManager.Apps;
using PluginManager.Catalogs;
using PluginManager.Tests.Fakes;
using Xunit;

namespace PluginManager.Tests.Apps
{
    public class AppOpsTests
    {
        private static readonly CatalogApp App = new CatalogApp
        {
            Id = "lobby-buddy-app",
            Name = new Dictionary<string, string> { { "en", "Lobby Buddy app" } },
            Repo = "XuehangXu0907/lobby-buddy-app",
            Asset = "LobbyBuddy.exe",
            Folder = "Lobby Buddy"
        };

        // Fake exes hold their version as text.
        private static string ReadText(string path)
        {
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }

        private sealed class Env : System.IDisposable
        {
            public readonly TempDir Dir = new TempDir();
            public readonly AppLocations Loc;
            public readonly FakeShortcuts Shortcuts = new FakeShortcuts { WriteFiles = true };
            public readonly FakeProcesses Processes = new FakeProcesses();
            public readonly FakeRecycleBin Bin = new FakeRecycleBin();

            public Env()
            {
                Loc = new AppLocations
                {
                    AppsDir = Path.Combine(Dir.Path, "apps"),
                    StartMenuDir = Path.Combine(Dir.Path, "apps", "StartMenu"),
                    StartupDir = Path.Combine(Dir.Path, "apps", "Startup")
                };
            }

            public string Exe { get { return AppOps.ExePath(Loc, App); } }

            public string Download(string version)
            {
                string path = Path.Combine(Dir.Sub("work"), "LobbyBuddy-" + version + ".exe");
                File.WriteAllText(path, version);
                return path;
            }

            public void Installed(string version)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Exe));
                File.WriteAllText(Exe, version);
            }

            public void Dispose() { Dir.Dispose(); }
        }

        [Fact]
        public void Paths_UseFolderAndAsset()
        {
            using (var e = new Env())
            {
                Assert.Equal(Path.Combine(e.Loc.AppsDir, "Lobby Buddy", "LobbyBuddy.exe"), e.Exe);
                Assert.Equal(Path.Combine(e.Loc.StartMenuDir, "Lobby Buddy.lnk"), AppOps.StartMenuLink(e.Loc, App));
                Assert.Equal(Path.Combine(e.Loc.StartupDir, "Lobby Buddy.lnk"), AppOps.StartupLink(e.Loc, App));
            }
        }

        [Fact]
        public void Place_FreshInstall_MovesExe()
        {
            using (var e = new Env())
            {
                string download = e.Download("0.2.0");
                AppOps.Place(download, e.Exe);
                Assert.Equal("0.2.0", File.ReadAllText(e.Exe));
                Assert.False(File.Exists(download));
                Assert.False(File.Exists(e.Exe + ".old"));
            }
        }

        [Fact]
        public void Place_Update_KeepsPreviousAsOld()
        {
            using (var e = new Env())
            {
                e.Installed("0.1.0");
                AppOps.Place(e.Download("0.2.0"), e.Exe);
                Assert.Equal("0.2.0", File.ReadAllText(e.Exe));
                Assert.Equal("0.1.0", File.ReadAllText(e.Exe + ".old"));
            }
        }

        // A running exe cannot be deleted: File.Delete says access denied, as it does for a read-only file.
        private static void StillRunning(string path)
        {
            File.SetAttributes(path, FileAttributes.ReadOnly);
        }

        private static void Exited(string path)
        {
            if (File.Exists(path)) File.SetAttributes(path, FileAttributes.Normal);
        }

        // The copy from before the last update still runs from .old: the update takes the next free .old name.
        [Fact]
        public void Place_WhenOldCopyStillRuns_UsesAnotherOldName()
        {
            using (var e = new Env())
            {
                e.Installed("0.2.0");
                File.WriteAllText(e.Exe + ".old", "0.1.0");
                StillRunning(e.Exe + ".old");
                try
                {
                    AppOps.Place(e.Download("0.3.0"), e.Exe);
                    Assert.Equal("0.3.0", File.ReadAllText(e.Exe));
                    Assert.Equal("0.1.0", File.ReadAllText(e.Exe + ".old"));
                    Assert.Equal("0.2.0", File.ReadAllText(e.Exe + ".old2"));
                }
                finally { Exited(e.Exe + ".old"); }
            }
        }

        [Fact]
        public void CleanupOld_DeletesEveryOldCopyThatNoLongerRuns()
        {
            using (var e = new Env())
            {
                e.Installed("0.3.0");
                File.WriteAllText(e.Exe + ".old", "0.1.0");
                File.WriteAllText(e.Exe + ".old2", "0.2.0");
                StillRunning(e.Exe + ".old");
                try
                {
                    AppOps.CleanupOld(e.Exe);
                    Assert.Equal(new[] { "LobbyBuddy.exe", "LobbyBuddy.exe.old" }, SortedNames(Path.GetDirectoryName(e.Exe)));
                }
                finally { Exited(e.Exe + ".old"); }
            }
        }

        // A process started from a copy that was renamed afterwards still reports the exe's own path. An old copy
        // that cleanup could not delete therefore means the copy that runs is the old version.
        [Fact]
        public void Scan_RunningWithAnOldCopyLeft_IsRestartPending()
        {
            using (var e = new Env())
            {
                e.Installed("0.2.0");
                e.Processes.AllModulePaths["LobbyBuddy"] = new List<string> { e.Exe };
                Assert.False(AppOps.Scan(e.Loc, App, e.Processes, ReadText).RestartPending);

                File.WriteAllText(e.Exe + ".old2", "0.1.0");
                InstalledApp app = AppOps.Scan(e.Loc, App, e.Processes, ReadText);
                Assert.True(app.Running && app.RestartPending);
                e.Processes.AllModulePaths["LobbyBuddy"] = new List<string> { e.Exe + ".old2" };
                Assert.True(AppOps.Scan(e.Loc, App, e.Processes, ReadText).Running);

                e.Processes.AllModulePaths["LobbyBuddy"] = new List<string>();
                Assert.False(AppOps.Scan(e.Loc, App, e.Processes, ReadText).RestartPending);
            }
        }

        [Fact]
        public void CleanupOld_DeletesOldAndNeverThrows()
        {
            using (var e = new Env())
            {
                e.Installed("0.2.0");
                File.WriteAllText(e.Exe + ".old", "0.1.0");
                using (new FileStream(e.Exe + ".old", FileMode.Open, FileAccess.Read, FileShare.None))
                    AppOps.CleanupOld(e.Exe);
                Assert.True(File.Exists(e.Exe + ".old"));
                AppOps.CleanupOld(e.Exe);
                Assert.False(File.Exists(e.Exe + ".old"));
            }
        }

        [Fact]
        public void Scan_Missing_IsNull()
        {
            using (var e = new Env())
                Assert.Null(AppOps.Scan(e.Loc, App, e.Processes, ReadText));
        }

        [Fact]
        public void Scan_ReadsVersionRunningAndStartup()
        {
            using (var e = new Env())
            {
                e.Installed("0.1.0");
                InstalledApp app = AppOps.Scan(e.Loc, App, e.Processes, ReadText);
                Assert.Equal((e.Exe, "0.1.0", false, false), (app.ExePath, app.Version, app.Running, app.StartWithWindows));

                e.Processes.AllModulePaths["LobbyBuddy"] = new List<string> { Path.Combine(e.Dir.Path, "Downloads", "LobbyBuddy.exe") };
                Assert.False(AppOps.Scan(e.Loc, App, e.Processes, ReadText).Running);
                e.Processes.AllModulePaths["LobbyBuddy"].Add(e.Exe.ToUpperInvariant());
                Assert.True(AppOps.Scan(e.Loc, App, e.Processes, ReadText).Running);
                e.Processes.AllModulePaths["LobbyBuddy"] = new List<string> { e.Exe + ".old" };
                Assert.True(AppOps.Scan(e.Loc, App, e.Processes, ReadText).Running);

                AppOps.SetStartWithWindows(e.Loc, App, e.Shortcuts, true);
                Assert.True(AppOps.Scan(e.Loc, App, e.Processes, ReadText).StartWithWindows);
            }
        }

        [Fact]
        public void Scan_UnreadableVersion_IsNullVersion()
        {
            using (var e = new Env())
            {
                e.Installed("0.1.0");
                Assert.Null(AppOps.Scan(e.Loc, App, e.Processes, p => null).Version);
            }
        }

        // The program folder was deleted by hand; the shortcuts remain.
        [Fact]
        public void Scan_ShortcutsWithoutExe_IsNotInstalled()
        {
            using (var e = new Env())
            {
                e.Installed("0.1.0");
                AppOps.CreateStartMenuShortcut(e.Loc, App, e.Shortcuts);
                AppOps.SetStartWithWindows(e.Loc, App, e.Shortcuts, true);
                Directory.Delete(Path.GetDirectoryName(e.Exe), true);
                Assert.Null(AppOps.Scan(e.Loc, App, e.Processes, ReadText));

                AppOps.Place(e.Download("0.2.0"), e.Exe);
                Assert.Equal("0.2.0", AppOps.Scan(e.Loc, App, e.Processes, ReadText).Version);
            }
        }

        [Fact]
        public void CreateStartMenuShortcut_PointsAtExe()
        {
            using (var e = new Env())
            {
                AppOps.CreateStartMenuShortcut(e.Loc, App, e.Shortcuts);
                Assert.Contains((AppOps.StartMenuLink(e.Loc, App), e.Exe), e.Shortcuts.Created);
            }
        }

        [Fact]
        public void SetStartWithWindows_OnThenOff()
        {
            using (var e = new Env())
            {
                AppOps.SetStartWithWindows(e.Loc, App, e.Shortcuts, true);
                Assert.Contains((AppOps.StartupLink(e.Loc, App), e.Exe), e.Shortcuts.Created);
                Assert.True(File.Exists(AppOps.StartupLink(e.Loc, App)));
                AppOps.SetStartWithWindows(e.Loc, App, e.Shortcuts, false);
                Assert.False(File.Exists(AppOps.StartupLink(e.Loc, App)));
                AppOps.SetStartWithWindows(e.Loc, App, e.Shortcuts, false);
            }
        }

        [Fact]
        public void Remove_SendsFolderAndLinksToBin()
        {
            using (var e = new Env())
            {
                e.Installed("0.1.0");
                AppOps.CreateStartMenuShortcut(e.Loc, App, e.Shortcuts);
                AppOps.Remove(e.Loc, App, e.Bin);
                Assert.Equal(new[] { Path.GetDirectoryName(e.Exe), AppOps.StartMenuLink(e.Loc, App) }, e.Bin.Sent);

                e.Bin.Sent.Clear();
                AppOps.SetStartWithWindows(e.Loc, App, e.Shortcuts, true);
                AppOps.Remove(e.Loc, App, e.Bin);
                Assert.Contains(AppOps.StartupLink(e.Loc, App), e.Bin.Sent);
            }
        }

        private static string[] SortedNames(string dir)
        {
            string[] names = Directory.GetFiles(dir);
            for (int i = 0; i < names.Length; i++) names[i] = Path.GetFileName(names[i]);
            System.Array.Sort(names, System.StringComparer.OrdinalIgnoreCase);
            return names;
        }
    }
}
