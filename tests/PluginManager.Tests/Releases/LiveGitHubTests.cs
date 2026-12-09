using System.Threading.Tasks;
using PluginManager.Core;
using PluginManager.Platform;
using PluginManager.Releases;
using Xunit;

namespace PluginManager.Tests.Releases
{
    public class LiveGitHubTests
    {
        [Fact, Trait("Category", "Network")]
        public async Task LiveLatestLobbyBuddyRelease()
        {
            var http = new HttpClientHttp();
            ReleaseInfo r = await new GitHubReleaseSource(http).GetLatestAsync("XuehangXu0907/lobby-buddy", "lobby-buddy-v*.zip");
            Assert.NotNull(r);
            SemVer min;
            SemVer.TryParse("1.3.1", out min);
            Assert.True(r.Version.CompareTo(min) >= 0, "version " + r.Version);
            Assert.StartsWith("lobby-buddy-v", r.AssetName);
            Assert.NotNull(r.Sha256);
            using (var dir = new TempDir())
            {
                string path = await Downloader.FetchAsync(http, r, dir.Path);
                Assert.True(System.IO.File.Exists(path));
            }
        }
    }
}
