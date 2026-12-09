using System.Collections.Generic;
using PluginManager.Pengu;
using PluginManager.Platform;
using PluginManager.Tests.Fakes;
using Xunit;

namespace PluginManager.Tests.Pengu
{
    public class PenguLocatorTests
    {
        private const string Uninstall32 = @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall";

        private static string MakePengu(TempDir t, string name)
        {
            string dir = t.Sub(name);
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "core.dll"), "");
            return dir;
        }

        private static PenguLocator Locator(FakeRegistry r, FakeProcesses p, params string[] usual)
        {
            return new PenguLocator(r, p, new List<string>(usual));
        }

        [Fact]
        public void FindsDirFromIfeoDebugger()
        {
            using (var t = new TempDir())
            {
                string a = MakePengu(t, "a");
                var r = new FakeRegistry();
                r.Set(Hive.LocalMachine, PenguStatus.IfeoKey, "Debugger", "rundll32 \"" + a + "\\core.dll\", #6000 ");
                Assert.Equal(a, Locator(r, new FakeProcesses()).Find(null));
            }
        }

        [Fact]
        public void SkipsIfeoToMissingFolderThenUsesUninstallEntry()
        {
            using (var t = new TempDir())
            {
                string b = MakePengu(t, "b");
                var r = new FakeRegistry();
                r.Set(Hive.LocalMachine, PenguStatus.IfeoKey, "Debugger", "rundll32 \"" + t.Path + "\\missing\\core.dll\", #6000 ");
                string key = Uninstall32 + @"\{3975A51B-215D-4331-A521-C54C85D1640F}_is1";
                r.Set(Hive.LocalMachine, key, "DisplayName", "Pengu Loader");
                r.Set(Hive.LocalMachine, key, "InstallLocation", b + "\\");
                Assert.Equal(b, Locator(r, new FakeProcesses()).Find(null));
            }
        }

        [Fact]
        public void UsesRunningProcessPath()
        {
            using (var t = new TempDir())
            {
                string c = MakePengu(t, "c");
                var p = new FakeProcesses();
                p.ModulePaths["Pengu Loader"] = c + "\\Pengu Loader.exe";
                Assert.Equal(c, Locator(new FakeRegistry(), p).Find(null));
            }
        }

        [Fact]
        public void UsesUsualDirsThenSavedDir()
        {
            using (var t = new TempDir())
            {
                string d = MakePengu(t, "d");
                string e = MakePengu(t, "e");
                var r = new FakeRegistry();
                var p = new FakeProcesses();
                Assert.Equal(d, Locator(r, p, t.Path + "\\missing", d).Find(e));
                Assert.Equal(e, Locator(r, p).Find(e));
                Assert.Null(Locator(r, p).Find(null));
            }
        }

        [Theory]
        [InlineData("rundll32 \"D:\\Pengu Loader\\core.dll\", #6000 ", "D:\\Pengu Loader")]
        [InlineData("rundll32 D:\\Pengu\\core.dll, #6000", null)]
        [InlineData(null, null)]
        public void DirFromDebugger(string value, string expected)
        {
            Assert.Equal(expected, PenguLocator.DirFromDebugger(value));
        }
    }
}
