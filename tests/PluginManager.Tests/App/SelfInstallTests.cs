using System.IO;
using PluginManager.App;
using PluginManager.Tests.Fakes;
using Xunit;

namespace PluginManager.Tests.App
{
    public class SelfInstallTests
    {
        [Fact]
        public void ShouldInstallIgnoresCase()
        {
            Assert.False(SelfInstall.ShouldInstall(@"C:\A\PluginManager.exe", @"c:\a\pluginmanager.exe"));
            Assert.True(SelfInstall.ShouldInstall(@"C:\Downloads\PluginManager.exe", @"c:\a\pluginmanager.exe"));
        }

        [Fact]
        public void InstalledPathKeepsTheOldFolderAndFile()
        {
            Assert.EndsWith(@"\Programs\LoL Plugin Manager\PluginManager.exe", SelfInstall.InstalledExePath());
        }

        [Fact]
        public void InstallCopiesAndCreatesShortcuts()
        {
            using (var dir = new TempDir())
            {
                string current = Path.Combine(dir.Path, "dl", "PluginManager.exe");
                Directory.CreateDirectory(Path.GetDirectoryName(current));
                File.WriteAllText(current, "exe");
                string installed = Path.Combine(dir.Path, "Programs", "LoL Plugin Manager", "PluginManager.exe");
                Directory.CreateDirectory(Path.GetDirectoryName(installed));
                File.WriteAllText(installed, "older");
                string programs = dir.Sub("StartMenu");
                string desktop = dir.Sub("Desktop");
                var shortcuts = new FakeShortcuts();

                SelfInstall.Install(current, installed, shortcuts, "插件管家", programs, desktop);

                Assert.Equal("exe", File.ReadAllText(installed));
                Assert.Equal(2, shortcuts.Created.Count);
                Assert.Equal((Path.Combine(programs, "插件管家.lnk"), installed), shortcuts.Created[0]);
                Assert.Equal((Path.Combine(desktop, "插件管家.lnk"), installed), shortcuts.Created[1]);
                // The exe at that path changed (1.0.0's had no icon): the shell must read its icon again.
                Assert.Equal(new[] { installed }, shortcuts.IconRefreshes);
            }
        }

        [Fact]
        public void InstallOverARunningExe_MovesItAsideAndCopies()
        {
            using (var dir = new TempDir())
            {
                string current = Path.Combine(dir.Path, "dl", "PluginManager.exe");
                Directory.CreateDirectory(Path.GetDirectoryName(current));
                File.WriteAllText(current, "new");
                string installed = Path.Combine(dir.Path, "Programs", "PluginManager.exe");
                Directory.CreateDirectory(Path.GetDirectoryName(installed));
                File.WriteAllText(installed, "running");

                // A running exe: no overwrite, but rename is allowed.
                using (new FileStream(installed, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
                    SelfInstall.Install(current, installed, new FakeShortcuts(), "x", dir.Sub("p"), dir.Sub("d"));

                Assert.Equal("new", File.ReadAllText(installed));
                Assert.Equal("running", File.ReadAllText(installed + ".old"));
            }
        }

        [Fact]
        public void InstallCreatesMissingFolder()
        {
            using (var dir = new TempDir())
            {
                string current = Path.Combine(dir.Path, "PluginManager.exe");
                File.WriteAllText(current, "exe");
                string installed = Path.Combine(dir.Path, "a", "b", "PluginManager.exe");
                SelfInstall.Install(current, installed, new FakeShortcuts(), "x", dir.Sub("p"), dir.Sub("d"));
                Assert.True(File.Exists(installed));
            }
        }
    }
}
