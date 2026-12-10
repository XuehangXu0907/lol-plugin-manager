using System.IO;
using PluginManager.App;
using PluginManager.Tests.Fakes;
using Xunit;

namespace PluginManager.Tests.App
{
    public class ShortcutMigrationTests
    {
        private class Env : System.IDisposable
        {
            public TempDir Dir = new TempDir();
            public FakeShortcuts Shortcuts = new FakeShortcuts();
            public string Folder;
            public string Exe;

            public Env()
            {
                Folder = Dir.Sub("Desktop");
                Exe = Path.Combine(Dir.Path, "Programs", "LoL Plugin Manager", "PluginManager.exe");
            }

            /// <summary>A .lnk file on disk whose target the fake reports (null target: unreadable).</summary>
            public string Link(string name, string target)
            {
                string path = Path.Combine(Folder, name);
                File.WriteAllText(path, "lnk");
                if (target != null) Shortcuts.Targets[path] = target;
                return path;
            }

            public void Dispose() { Dir.Dispose(); }
        }

        [Fact]
        public void OldDesktopShortcutBecomesLeagueforge()
        {
            using (var e = new Env())
            {
                string old = e.Link("插件管家.lnk", e.Exe.ToUpperInvariant());
                var deleted = ShortcutMigration.Migrate(e.Shortcuts, e.Exe, e.Folder, "Leagueforge.lnk", recreate: true);
                Assert.Equal(new[] { old }, deleted);
                Assert.False(File.Exists(old));
                Assert.Equal((Path.Combine(e.Folder, "Leagueforge.lnk"), e.Exe), Assert.Single(e.Shortcuts.Created));
            }
        }

        [Fact]
        public void ShortcutToAnotherProgramIsLeftAlone()
        {
            using (var e = new Env())
            {
                string other = e.Link("插件管家.lnk", @"C:\Other\x.exe");
                Assert.Empty(ShortcutMigration.Migrate(e.Shortcuts, e.Exe, e.Folder, "Leagueforge.lnk", recreate: true));
                Assert.True(File.Exists(other));
                Assert.Empty(e.Shortcuts.Created);
            }
        }

        [Fact]
        public void UnreadableShortcutIsLeftAlone()
        {
            using (var e = new Env())
            {
                string unreadable = e.Link("LoL Plugin Manager.lnk", null);
                Assert.Empty(ShortcutMigration.Migrate(e.Shortcuts, e.Exe, e.Folder, "Leagueforge.lnk", recreate: true));
                Assert.True(File.Exists(unreadable));
                Assert.Empty(e.Shortcuts.Created);
            }
        }

        [Fact]
        public void NoOldShortcut_NothingCreated()
        {
            using (var e = new Env())
            {
                Assert.Empty(ShortcutMigration.Migrate(e.Shortcuts, e.Exe, e.Folder, "Leagueforge.lnk", recreate: true));
                Assert.Empty(e.Shortcuts.Created);
                Assert.Empty(Directory.GetFiles(e.Folder));
            }
        }

        [Fact]
        public void MissingFolder_Nothing()
        {
            using (var e = new Env())
            {
                string missing = Path.Combine(e.Dir.Path, "NoSuchFolder");
                Assert.Empty(ShortcutMigration.Migrate(e.Shortcuts, e.Exe, missing, "Leagueforge.lnk", recreate: true));
                Assert.Empty(e.Shortcuts.Created);
                Assert.False(Directory.Exists(missing));
            }
        }

        [Fact]
        public void ExistingLeagueforgeShortcutIsNotDuplicated()
        {
            using (var e = new Env())
            {
                string old = e.Link("插件管家.lnk", e.Exe);
                string current = e.Link("Leagueforge.lnk", e.Exe);
                Assert.Equal(new[] { old }, ShortcutMigration.Migrate(e.Shortcuts, e.Exe, e.Folder, "Leagueforge.lnk", recreate: true));
                Assert.False(File.Exists(old));
                Assert.True(File.Exists(current));
                Assert.Empty(e.Shortcuts.Created);
            }
        }

        [Fact]
        public void StartupShortcutIsDeletedNotRecreated()
        {
            using (var e = new Env())
            {
                string old = e.Link("LoL Plugin Manager.lnk", e.Exe);
                Assert.Equal(new[] { old }, ShortcutMigration.Migrate(e.Shortcuts, e.Exe, e.Folder, "Leagueforge.lnk", recreate: false));
                Assert.False(File.Exists(old));
                Assert.Empty(e.Shortcuts.Created);
            }
        }

        [Fact]
        public void RunMigratesDesktopProgramsAndStartup()
        {
            using (var e = new Env())
            {
                string programs = e.Dir.Sub("Programs Menu");
                string startup = e.Dir.Sub("Startup");
                string desktopOld = e.Link("插件管家.lnk", e.Exe);
                string programsOld = Path.Combine(programs, "插件管家.lnk");
                File.WriteAllText(programsOld, "lnk");
                e.Shortcuts.Targets[programsOld] = e.Exe;
                string startupOld = Path.Combine(startup, "LoL Plugin Manager.lnk");
                File.WriteAllText(startupOld, "lnk");
                e.Shortcuts.Targets[startupOld] = e.Exe;

                new ShortcutMigration(e.Shortcuts, e.Exe, e.Folder, programs, startup).Run();

                Assert.False(File.Exists(desktopOld));
                Assert.False(File.Exists(programsOld));
                Assert.False(File.Exists(startupOld));
                Assert.Equal(new[] { (Path.Combine(e.Folder, "Leagueforge.lnk"), e.Exe), (Path.Combine(programs, "Leagueforge.lnk"), e.Exe) },
                    e.Shortcuts.Created.ToArray());
                // An update in place from 1.0.0 (no icon): the new shortcuts must not show the cached blank icon.
                Assert.Equal(new[] { e.Exe }, e.Shortcuts.IconRefreshes);
            }
        }

        [Fact]
        public void RunWithNothingToMigrateLeavesTheIconCacheAlone()
        {
            using (var e = new Env())
            {
                e.Link("Leagueforge.lnk", e.Exe);
                new ShortcutMigration(e.Shortcuts, e.Exe, e.Folder, e.Dir.Sub("Programs Menu"), e.Dir.Sub("Startup")).Run();
                Assert.Empty(e.Shortcuts.IconRefreshes);
            }
        }
    }
}
