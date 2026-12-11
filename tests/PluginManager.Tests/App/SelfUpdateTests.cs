using System.IO;
using System.Text;
using System.Threading.Tasks;
using PluginManager.App;
using PluginManager.Core;
using PluginManager.Releases;
using PluginManager.Tests.Fakes;
using Xunit;

namespace PluginManager.Tests.App
{
    public class SelfUpdateTests
    {
        [Fact]
        public void LooksForTheLeagueforgeAsset()
        {
            Assert.Equal("Leagueforge.exe", SelfUpdate.AssetName);
        }

        private static ReleaseInfo Info(string version, string sha)
        {
            SemVer v;
            SemVer.TryParse(version, out v);
            return new ReleaseInfo { Version = v, AssetName = SelfUpdate.AssetName, DownloadUrl = "https://x/PluginManager.exe", Sha256 = sha };
        }

        [Fact]
        public void SelfUpdateIsNewer()
        {
            // Relative to AppInfo.Version (1.3.0).
            Assert.True(SelfUpdate.IsNewer(Info("1.3.1", null)));
            Assert.True(SelfUpdate.IsNewer(Info("1.4.0", null)));
            Assert.False(SelfUpdate.IsNewer(Info("1.3.0", null)));
            Assert.False(SelfUpdate.IsNewer(Info("1.2.9", null)));
        }

        [Fact]
        public async Task ApplySwapsExeAndKeepsOld()
        {
            using (var dir = new TempDir())
            {
                string exe = Path.Combine(dir.Path, "PluginManager.exe");
                File.WriteAllText(exe, "old");
                var http = new FakeHttp();
                byte[] bytes = Encoding.UTF8.GetBytes("new");
                File.WriteAllBytes(Path.Combine(dir.Path, "tmp.bin"), bytes);
                http.Files["https://x/PluginManager.exe"] = bytes;
                string sha = Downloader.Sha256Of(Path.Combine(dir.Path, "tmp.bin")).ToUpperInvariant();

                await SelfUpdate.ApplyAsync(http, Info("1.0.1", sha), exe);

                Assert.Equal("new", File.ReadAllText(exe));
                Assert.Equal("old", File.ReadAllText(exe + ".old"));
                Assert.False(File.Exists(exe + ".new"));
                SelfUpdate.CleanupOld(exe);
                Assert.False(File.Exists(exe + ".old"));
            }
        }

        [Fact]
        public async Task ApplyWithBadChecksumLeavesExe()
        {
            using (var dir = new TempDir())
            {
                string exe = Path.Combine(dir.Path, "PluginManager.exe");
                File.WriteAllText(exe, "old");
                var http = new FakeHttp();
                http.Files["https://x/PluginManager.exe"] = Encoding.UTF8.GetBytes("new");

                await Assert.ThrowsAsync<ChecksumMismatchException>(
                    () => SelfUpdate.ApplyAsync(http, Info("1.0.1", new string('0', 64)), exe));

                Assert.Equal("old", File.ReadAllText(exe));
                Assert.False(File.Exists(exe + ".new"));
                Assert.False(File.Exists(exe + ".old"));
            }
        }

        [Fact]
        public async Task ApplyWithDownloadFailureLeavesExe()
        {
            using (var dir = new TempDir())
            {
                string exe = Path.Combine(dir.Path, "PluginManager.exe");
                File.WriteAllText(exe, "old");
                var http = new FakeHttp { AllFail = true };
                await Assert.ThrowsAnyAsync<System.Exception>(() => SelfUpdate.ApplyAsync(http, Info("1.0.1", null), exe));
                Assert.Equal("old", File.ReadAllText(exe));
                Assert.False(File.Exists(exe + ".new"));
            }
        }
    }
}
