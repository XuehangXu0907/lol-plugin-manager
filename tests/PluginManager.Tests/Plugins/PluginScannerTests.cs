using System.IO;
using System.Linq;
using PluginManager.Plugins;
using Xunit;

namespace PluginManager.Tests.Plugins
{
    public class PluginScannerTests
    {
        [Fact]
        public void FolderPluginEnabledWithVersion()
        {
            using (var t = new TempDir())
            {
                t.Write(@"plugins\lobby-buddy\index.js", "export const VERSION = '1.3.0'");
                var list = PluginScanner.Scan(Path.Combine(t.Path, "plugins"));
                var p = Assert.Single(list);
                Assert.Equal("lobby-buddy", p.Name);
                Assert.Equal(PluginKind.Folder, p.Kind);
                Assert.True(p.Enabled);
                Assert.Equal("1.3.0", p.Version);
                Assert.False(p.Linked);
            }
        }

        [Fact]
        public void TurnedOffFolderPlugin()
        {
            using (var t = new TempDir())
            {
                t.Write(@"plugins\lobby-buddy\index.js_", "export const VERSION = '1.2.0'");
                var p = Assert.Single(PluginScanner.Scan(Path.Combine(t.Path, "plugins")));
                Assert.False(p.Enabled);
                Assert.Equal("1.2.0", p.Version);
            }
        }

        [Fact]
        public void NamespacedPlugin()
        {
            using (var t = new TempDir())
            {
                t.Write(@"plugins\@nomi\buff\index.js", "");
                var p = Assert.Single(PluginScanner.Scan(Path.Combine(t.Path, "plugins")));
                Assert.Equal("@nomi/buff", p.Name);
                Assert.Equal(PluginKind.Namespaced, p.Kind);
            }
        }

        [Fact]
        public void SingleFilePlugins()
        {
            using (var t = new TempDir())
            {
                t.Write(@"plugins\tweak.js", "");
                t.Write(@"plugins\old.js_", "");
                var list = PluginScanner.Scan(Path.Combine(t.Path, "plugins"));
                Assert.Equal(2, list.Count);
                var old = list.Single(p => p.Name == "old.js");
                Assert.False(old.Enabled);
                Assert.Equal(PluginKind.SingleFile, old.Kind);
                Assert.True(list.Single(p => p.Name == "tweak.js").Enabled);
            }
        }

        [Fact]
        public void IgnoresHiddenStagingAndEmptyFolders()
        {
            using (var t = new TempDir())
            {
                t.Write(@"plugins\_lobby-buddy.old\index.js", "");
                t.Write(@"plugins\.git\index.js", "");
                t.Sub("plugins", "empty");
                t.Write(@"plugins\notes.txt", "");
                Assert.Empty(PluginScanner.Scan(Path.Combine(t.Path, "plugins")));
            }
        }

        [Fact]
        public void JunctionIsLinked()
        {
            using (var t = new TempDir())
            {
                t.Write(@"dev\index.js", "");
                t.Sub("plugins");
                TempDir.MakeJunction(Path.Combine(t.Path, "plugins", "room-shuffle"), Path.Combine(t.Path, "dev"));
                var p = Assert.Single(PluginScanner.Scan(Path.Combine(t.Path, "plugins")));
                Assert.True(p.Linked);
            }
        }

        [Fact]
        public void MissingPluginsFolderGivesEmptyList()
        {
            using (var t = new TempDir())
                Assert.Empty(PluginScanner.Scan(Path.Combine(t.Path, "nope")));
        }

        [Theory]
        [InlineData("export const VERSION = \"2.0.1\"", "2.0.1")]
        [InlineData("const VERSION = '1.0.0'", null)]
        public void ReadVersion(string content, string expected)
        {
            using (var t = new TempDir())
            {
                t.Write("index.js", content);
                Assert.Equal(expected, PluginScanner.ReadVersion(Path.Combine(t.Path, "index.js")));
            }
        }
    }
}
