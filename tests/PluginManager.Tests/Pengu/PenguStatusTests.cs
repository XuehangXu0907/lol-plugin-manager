using System.Collections.Generic;
using PluginManager.Pengu;
using PluginManager.Platform;
using PluginManager.Tests.Fakes;
using Xunit;

namespace PluginManager.Tests.Pengu
{
    public class PenguStatusTests
    {
        [Fact]
        public void ActivatedWhenDebuggerMatchesIgnoringCaseAndTrailingSpace()
        {
            using (var t = new TempDir())
            {
                string dir = t.Sub("p");
                var r = new FakeRegistry();
                r.Set(Hive.LocalMachine, PenguStatus.IfeoKey, "Debugger", PenguStatus.ExpectedDebugger(dir).ToUpperInvariant() + " ");
                var info = PenguStatus.Read(dir, r);
                Assert.True(info.Activated);
                Assert.False(info.SymlinkMode);
                Assert.Equal(dir, info.Dir);
            }
        }

        [Fact]
        public void NotActivatedWhenDebuggerPointsElsewhereOrIsMissing()
        {
            using (var t = new TempDir())
            {
                string dir = t.Sub("p");
                var r = new FakeRegistry();
                Assert.False(PenguStatus.Read(dir, r).Activated);
                r.Set(Hive.LocalMachine, PenguStatus.IfeoKey, "Debugger", PenguStatus.ExpectedDebugger(dir + "x"));
                var info = PenguStatus.Read(dir, r);
                Assert.False(info.Activated);
                Assert.Equal(PenguStatus.ExpectedDebugger(dir + "x"), info.DebuggerValue);
            }
        }

        [Fact]
        public void SymlinkModeUsesVersionDllTarget()
        {
            using (var t = new TempDir())
            {
                string dir = t.Sub("p");
                t.Write("p\\config", "UseSymlink=true\nLeaguePath=" + t.Path + "\\L");
                var map = new Dictionary<string, string> { { t.Path + "\\L\\version.dll", dir.ToUpperInvariant() + "\\core.dll" } };
                var info = PenguStatus.Read(dir, new FakeRegistry(), p => map.ContainsKey(p) ? map[p] : null);
                Assert.True(info.SymlinkMode);
                Assert.True(info.Activated);
                var none = PenguStatus.Read(dir, new FakeRegistry(), p => null);
                Assert.True(none.SymlinkMode);
                Assert.False(none.Activated);
            }
        }

        [Fact]
        public void VersionComesFromVersionFile()
        {
            using (var t = new TempDir())
            {
                string dir = t.Sub("p");
                Assert.Null(PenguStatus.Read(dir, new FakeRegistry()).Version);
                t.Write("p\\version", "1.1.6+4d641f52\n");
                Assert.Equal("1.1.6", PenguStatus.Read(dir, new FakeRegistry()).Version);
            }
        }

        [Fact]
        public void ReadConfigSkipsCommentsAndTrims()
        {
            using (var t = new TempDir())
            {
                string dir = t.Sub("p");
                t.Write("p\\config", "; x\n# y\n Language = 中文 \n");
                var cfg = PenguStatus.ReadConfig(dir);
                Assert.Single(cfg);
                Assert.Equal("中文", cfg["Language"]);
            }
        }
    }
}
