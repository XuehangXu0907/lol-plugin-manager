using System.Threading.Tasks;
using PluginManager.Releases;
using Xunit;

namespace PluginManager.Tests.Releases
{
    public class LocalReleaseSourceTests
    {
        [Fact]
        public async Task LocalSourcePicksHighestVersion()
        {
            using (var dir = new TempDir())
            {
                dir.Write("lobby-buddy-v1.3.0.zip", "a");
                dir.Write("lobby-buddy-v1.10.0.zip", "b");
                dir.Write("other.zip", "c");
                ReleaseInfo r = await new LocalReleaseSource(dir.Path).GetLatestAsync("ignored/repo", "lobby-buddy-v*.zip");
                Assert.Equal("1.10.0", r.Version.ToString());
                Assert.Equal("lobby-buddy-v1.10.0.zip", r.AssetName);
                Assert.Equal(System.IO.Path.Combine(dir.Path, "lobby-buddy-v1.10.0.zip"), r.DownloadUrl);
                // Local files are trusted test input: the source reports their own hash, so apps can install from them.
                Assert.Equal(Downloader.Sha256Of(System.IO.Path.Combine(dir.Path, "lobby-buddy-v1.10.0.zip")), r.Sha256);
            }
        }

        [Fact]
        public async Task Local_PlainAssetName_PicksNewestVersionedFile()
        {
            using (var dir = new TempDir())
            {
                dir.Write("LobbyBuddy-0.1.0.exe", "a");
                dir.Write("LobbyBuddy-0.2.0.exe", "b");
                dir.Write("LobbyBuddy.exe", "c");
                ReleaseInfo r = await new LocalReleaseSource(dir.Path).GetLatestAsync("ignored/repo", "LobbyBuddy.exe");
                Assert.Equal("0.2.0", r.Version.ToString());
                string file = System.IO.Path.Combine(dir.Path, "LobbyBuddy-0.2.0.exe");
                Assert.Equal(file, r.DownloadUrl);
                Assert.Equal(Downloader.Sha256Of(file), r.Sha256);
            }
        }

        [Fact]
        public async Task LocalSourceGivesNullWhenNothingMatches()
        {
            using (var dir = new TempDir())
            {
                dir.Write("other.zip", "c");
                Assert.Null(await new LocalReleaseSource(dir.Path).GetLatestAsync("r", "lobby-buddy-v*.zip"));
            }
        }
    }
}
