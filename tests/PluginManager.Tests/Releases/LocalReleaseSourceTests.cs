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
                Assert.Null(r.Sha256);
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
