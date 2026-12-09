using System.IO;
using System.Linq;
using System.Threading.Tasks;
using PluginManager.Plugins;
using PluginManager.Tests.Fakes;
using Xunit;

namespace PluginManager.Tests.Plugins
{
    public class PluginOpsTests
    {
        private static readonly string[] None = new string[0];

        private static string Listing(string dir)
        {
            return string.Join("|", Directory.GetFileSystemEntries(dir, "*", SearchOption.AllDirectories)
                .Select(p => p.Substring(dir.Length)).OrderBy(p => p));
        }

        private static void AssertNoLeftovers(string plugins, string folder)
        {
            Assert.Empty(Directory.GetFileSystemEntries(plugins, "_" + folder + ".*"));
        }

        [Fact]
        public void InstallsIntoEmptyPluginsFolder()
        {
            using (var t = new TempDir())
            {
                string plugins = Path.Combine(t.Path, "plugins");
                string zip = ZipFixture.MakePluginZip(t.Path, "a.zip", "lobby-buddy", "1.4.0");
                PluginOps.InstallFromZip(plugins, "lobby-buddy", None, zip);
                Assert.Equal("1.4.0", PluginScanner.Scan(plugins).Single().Version);
                AssertNoLeftovers(plugins, "lobby-buddy");
            }
        }

        [Fact]
        public void UpdateReplacesFilesAndDropsRemovedOnes()
        {
            using (var t = new TempDir())
            {
                string plugins = Path.Combine(t.Path, "plugins");
                t.Write(@"plugins\lobby-buddy\index.js", "export const VERSION = '1.3.0'");
                t.Write(@"plugins\lobby-buddy\gone.js", "x");
                string zip = ZipFixture.MakePluginZip(t.Path, "a.zip", "lobby-buddy", "1.4.0", ("new.js", "y"));
                PluginOps.InstallFromZip(plugins, "lobby-buddy", None, zip);
                Assert.Equal("1.4.0", PluginScanner.Scan(plugins).Single().Version);
                Assert.False(File.Exists(Path.Combine(plugins, "lobby-buddy", "gone.js")));
                Assert.True(File.Exists(Path.Combine(plugins, "lobby-buddy", "new.js")));
                AssertNoLeftovers(plugins, "lobby-buddy");
            }
        }

        [Fact]
        public void UpdateKeepsPluginTurnedOff()
        {
            using (var t = new TempDir())
            {
                string plugins = Path.Combine(t.Path, "plugins");
                t.Write(@"plugins\lobby-buddy\index.js_", "export const VERSION = '1.3.0'");
                string zip = ZipFixture.MakePluginZip(t.Path, "a.zip", "lobby-buddy", "1.4.0");
                PluginOps.InstallFromZip(plugins, "lobby-buddy", None, zip);
                Assert.False(File.Exists(Path.Combine(plugins, "lobby-buddy", "index.js")));
                Assert.Contains("1.4.0", File.ReadAllText(Path.Combine(plugins, "lobby-buddy", "index.js_")));
            }
        }

        [Fact]
        public void MigratesFormerlyFolder()
        {
            using (var t = new TempDir())
            {
                string plugins = Path.Combine(t.Path, "plugins");
                t.Write(@"plugins\room-shuffle\index.js_", "export const VERSION = '1.3.0'");
                string zip = ZipFixture.MakePluginZip(t.Path, "a.zip", "lobby-buddy", "1.4.0");
                PluginOps.InstallFromZip(plugins, "lobby-buddy", new[] { "room-shuffle" }, zip);
                var p = PluginScanner.Scan(plugins).Single();
                Assert.Equal("lobby-buddy", p.Name);
                Assert.False(p.Enabled);
                Assert.Equal("1.4.0", p.Version);
                Assert.False(Directory.Exists(Path.Combine(plugins, "room-shuffle")));
            }
        }

        [Fact]
        public void LeavesLinkedFormerlyFolderAlone()
        {
            using (var t = new TempDir())
            {
                string plugins = t.Sub("plugins");
                t.Write(@"dev\room-shuffle\index.js", "export const VERSION = '1.3.0'");
                TempDir.MakeJunction(Path.Combine(plugins, "room-shuffle"), Path.Combine(t.Path, "dev", "room-shuffle"));
                string zip = ZipFixture.MakePluginZip(t.Path, "a.zip", "lobby-buddy", "1.4.0");
                PluginOps.InstallFromZip(plugins, "lobby-buddy", new[] { "room-shuffle" }, zip);
                Assert.True(PluginManager.Platform.Links.IsLink(Path.Combine(plugins, "room-shuffle")));
                Assert.Equal("export const VERSION = '1.3.0'", File.ReadAllText(Path.Combine(t.Path, "dev", "room-shuffle", "index.js")));
                Assert.Equal("1.4.0", PluginScanner.ReadVersion(Path.Combine(plugins, "lobby-buddy", "index.js")));
            }
        }

        [Fact]
        public void RefusesLinkedTarget()
        {
            using (var t = new TempDir())
            {
                string plugins = t.Sub("plugins");
                t.Write(@"dev\lobby-buddy\index.js", "export const VERSION = '1.3.0'");
                TempDir.MakeJunction(Path.Combine(plugins, "lobby-buddy"), Path.Combine(t.Path, "dev", "lobby-buddy"));
                string zip = ZipFixture.MakePluginZip(t.Path, "a.zip", "lobby-buddy", "1.4.0");
                Assert.Throws<LinkedPluginException>(() => PluginOps.InstallFromZip(plugins, "lobby-buddy", None, zip));
                Assert.Equal("export const VERSION = '1.3.0'", File.ReadAllText(Path.Combine(t.Path, "dev", "lobby-buddy", "index.js")));
                AssertNoLeftovers(plugins, "lobby-buddy");
            }
        }

        [Fact]
        public void RejectsZipWithoutPluginFolder()
        {
            using (var t = new TempDir())
            {
                string plugins = t.Sub("plugins");
                t.Write(@"plugins\keep\index.js", "k");
                string before = Listing(plugins);
                string zip = ZipFixture.MakePluginZip(t.Path, "a.zip", "other", "1.4.0");
                Assert.Throws<BadPluginZipException>(() => PluginOps.InstallFromZip(plugins, "lobby-buddy", None, zip));
                Assert.Equal(before, Listing(plugins));
            }
        }

        [Fact]
        public void RejectsZipSlip()
        {
            using (var t = new TempDir())
            {
                string plugins = t.Sub("plugins");
                string zip = ZipFixture.MakeRawZip(t.Path, "a.zip",
                    ("lobby-buddy/index.js", "export const VERSION = '1.4.0'"), ("../evil.js", "x"), ("../../evil.js", "x"));
                Assert.Throws<BadPluginZipException>(() => PluginOps.InstallFromZip(plugins, "lobby-buddy", None, zip));
                Assert.False(File.Exists(Path.Combine(t.Path, "evil.js")));
                Assert.False(File.Exists(Path.Combine(plugins, "evil.js")));
                Assert.Empty(Directory.GetFileSystemEntries(plugins));
            }
        }

        [Fact]
        public void LockedFileDuringUpdate_KeepsOldVersion()
        {
            using (var t = new TempDir())
            {
                string plugins = Path.Combine(t.Path, "plugins");
                t.Write(@"plugins\lobby-buddy\index.js", "export const VERSION = '1.3.0'");
                string zip = ZipFixture.MakePluginZip(t.Path, "a.zip", "lobby-buddy", "1.4.0");
                using (new FileStream(Path.Combine(plugins, "lobby-buddy", "index.js"), FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    Assert.Throws<PluginBusyException>(() => PluginOps.InstallFromZip(plugins, "lobby-buddy", None, zip));
                }
                Assert.Equal("1.3.0", PluginScanner.Scan(plugins).Single().Version);
                AssertNoLeftovers(plugins, "lobby-buddy");
            }
        }

        [Fact]
        public void RecoversFromCrashedSwap()
        {
            using (var t = new TempDir())
            {
                string plugins = t.Sub("plugins");
                t.Write(@"plugins\_lobby-buddy.old\index.js", "export const VERSION = '1.3.0'");
                t.Write(@"plugins\_lobby-buddy.new\index.js", "export const VERSION = '1.4.0'");
                PluginOps.RecoverLeftovers(plugins, "lobby-buddy");
                Assert.Equal("1.3.0", PluginScanner.Scan(plugins).Single().Version);
                AssertNoLeftovers(plugins, "lobby-buddy");
            }
        }

        [Fact]
        public void SetEnabledTogglesFolderAndSingleFilePlugins()
        {
            using (var t = new TempDir())
            {
                string plugins = Path.Combine(t.Path, "plugins");
                t.Write(@"plugins\a\index.js", "export const VERSION = '1.0.0'");
                t.Write(@"plugins\b.js", "export const VERSION = '1.0.0'");
                var list = PluginScanner.Scan(plugins);
                PluginOps.SetEnabled(list.Single(p => p.Name == "a"), false);
                PluginOps.SetEnabled(list.Single(p => p.Name == "b.js"), false);
                Assert.True(File.Exists(Path.Combine(plugins, "a", "index.js_")));
                Assert.True(File.Exists(Path.Combine(plugins, "b.js_")));
                list = PluginScanner.Scan(plugins);
                Assert.All(list, p => Assert.False(p.Enabled));
                PluginOps.SetEnabled(list.Single(p => p.Name == "a"), false); // no-op
                PluginOps.SetEnabled(list.Single(p => p.Name == "a"), true);
                PluginOps.SetEnabled(list.Single(p => p.Name == "b.js"), true);
                Assert.True(File.Exists(Path.Combine(plugins, "a", "index.js")));
                Assert.True(File.Exists(Path.Combine(plugins, "b.js")));
                Assert.All(PluginScanner.Scan(plugins), p => Assert.True(p.Enabled));
            }
        }

        [Fact]
        public void SetEnabledRefusesLinkedPlugin()
        {
            using (var t = new TempDir())
            {
                string plugins = t.Sub("plugins");
                t.Write(@"dev\a\index.js", "x");
                TempDir.MakeJunction(Path.Combine(plugins, "a"), Path.Combine(t.Path, "dev", "a"));
                var p = PluginScanner.Scan(plugins).Single();
                Assert.True(p.Linked);
                Assert.Throws<LinkedPluginException>(() => PluginOps.SetEnabled(p, false));
                Assert.True(File.Exists(Path.Combine(t.Path, "dev", "a", "index.js")));
            }
        }

        [Fact]
        public void RemoveSendsToRecycleBin()
        {
            using (var t = new TempDir())
            {
                string plugins = t.Sub("plugins");
                t.Write(@"plugins\a\index.js", "x");
                t.Write(@"dev\b\index.js", "x");
                TempDir.MakeJunction(Path.Combine(plugins, "b"), Path.Combine(t.Path, "dev", "b"));
                var list = PluginScanner.Scan(plugins);
                var bin = new FakeRecycleBin();
                PluginOps.Remove(list.Single(p => p.Name == "a"), bin);
                Assert.Equal(new[] { Path.Combine(plugins, "a") }, bin.Sent.ToArray());
                var bin2 = new FakeRecycleBin();
                Assert.Throws<LinkedPluginException>(() => PluginOps.Remove(list.Single(p => p.Name == "b"), bin2));
                Assert.Empty(bin2.Sent);
            }
        }

        [Fact]
        public void RecoverLeftoversRemovesOldFolderWithReadOnlyFile()
        {
            using (var t = new TempDir())
            {
                string plugins = t.Sub("plugins");
                t.Write(@"plugins\lobby-buddy\index.js", "export const VERSION = '1.3.0'");
                t.Write(@"plugins\_lobby-buddy.old\index.js", "old");
                string ro = Path.Combine(plugins, "_lobby-buddy.old", "index.js");
                File.SetAttributes(ro, FileAttributes.ReadOnly);
                PluginOps.RecoverLeftovers(plugins, "lobby-buddy");
                AssertNoLeftovers(plugins, "lobby-buddy");
                Assert.Equal("1.3.0", PluginScanner.Scan(plugins).Single().Version);
            }
        }

        [Fact]
        public void DeleteTreeNeverEntersAFolderWhoseLinkStatusCannotBeRead()
        {
            using (var t = new TempDir())
            {
                t.Write(Path.Combine("x", "a.txt"), "keep");
                t.Write(Path.Combine("x", "sub", "b.txt"), "keep");
                string x = Path.Combine(t.Path, "x");

                // Unknown counts as a link: the folder is only removed on its own, which fails while it has contents.
                Assert.ThrowsAny<IOException>(() => PluginOps.DeleteTree(x, p => null));
                Assert.Equal("keep", File.ReadAllText(Path.Combine(x, "a.txt")));
                Assert.Equal("keep", File.ReadAllText(Path.Combine(x, "sub", "b.txt")));

                // An empty folder with an unknown status is safe to remove.
                string empty = t.Sub("empty");
                PluginOps.DeleteTree(empty, p => null);
                Assert.False(Directory.Exists(empty));
            }
        }

        [Fact]
        public void UpdateWaitsOutABriefLock()
        {
            using (var t = new TempDir())
            {
                string plugins = Path.Combine(t.Path, "plugins");
                t.Write(@"plugins\lobby-buddy\index.js", "export const VERSION = '1.3.0'");
                string zip = ZipFixture.MakePluginZip(t.Path, "a.zip", "lobby-buddy", "1.4.0");
                // A scanner holds the file for 250 ms; the retries wait up to 900 ms.
                var held = new FileStream(Path.Combine(plugins, "lobby-buddy", "index.js"), FileMode.Open, FileAccess.Read, FileShare.None);
                Task release = Task.Delay(250).ContinueWith(_ => held.Dispose());
                try
                {
                    PluginOps.InstallFromZip(plugins, "lobby-buddy", None, zip);
                }
                finally
                {
                    release.Wait();
                }
                Assert.Equal("1.4.0", PluginScanner.Scan(plugins).Single().Version);
                AssertNoLeftovers(plugins, "lobby-buddy");
            }
        }

        [Fact]
        public void RetryRepeatsOnlyTransientIoErrors()
        {
            int calls = 0;
            PluginOps.Retry(() => { if (++calls < 3) throw new IOException("held by a scanner"); });
            Assert.Equal(3, calls);

            calls = 0;
            Assert.Throws<FileNotFoundException>(() => PluginOps.Retry(() => { calls++; throw new FileNotFoundException("gone"); }));
            Assert.Equal(1, calls);

            calls = 0;
            Assert.Throws<System.UnauthorizedAccessException>(() => PluginOps.Retry(() => { calls++; throw new System.UnauthorizedAccessException("denied"); }));
            Assert.Equal(1, calls);

            calls = 0;
            Assert.Throws<IOException>(() => PluginOps.Retry(() => { calls++; throw new IOException("still held"); }));
            Assert.Equal(4, calls);
        }

        [Fact]
        public void FormerlyFolderWithNestedJunctionIsRemovedWithoutTouchingTarget()
        {
            using (var t = new TempDir())
            {
                string plugins = t.Sub("plugins");
                t.Write(Path.Combine("plugins", "room-shuffle", "index.js_"), "export const VERSION = '1.3.0'");
                t.Write(Path.Combine("dev", "shared", "data.txt"), "keep");
                TempDir.MakeJunction(Path.Combine(plugins, "room-shuffle", "linked"), Path.Combine(t.Path, "dev", "shared"));
                string zip = ZipFixture.MakePluginZip(t.Path, "a.zip", "lobby-buddy", "1.4.0");
                PluginOps.InstallFromZip(plugins, "lobby-buddy", new[] { "room-shuffle" }, zip);
                Assert.False(Directory.Exists(Path.Combine(plugins, "room-shuffle")));
                Assert.Equal("keep", File.ReadAllText(Path.Combine(t.Path, "dev", "shared", "data.txt")));
                AssertNoLeftovers(plugins, "lobby-buddy");
                Assert.Equal("1.4.0", PluginScanner.Scan(plugins).Single().Version);
            }
        }
    }
}
