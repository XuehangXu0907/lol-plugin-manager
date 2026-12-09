using System.Threading.Tasks;
using PluginManager.Platform;
using PluginManager.Releases;
using PluginManager.Tests.Fakes;
using Xunit;

namespace PluginManager.Tests.Releases
{
    public class GitHubReleaseSourceTests
    {
        private const string Latest = @"{""tag_name"":""v1.3.0"",""assets"":[{""name"":""room-shuffle-v1.3.0.zip"",
  ""browser_download_url"":""https://github.com/XuehangXu0907/lobby-buddy/releases/download/v1.3.0/room-shuffle-v1.3.0.zip"",
  ""digest"":""sha256:0F04EF4C8C3EBFA28733E5DDDD6855DDE87FF67D74A929DB92EEC767CC6DB16C""}]}";

        [Fact]
        public void ParsesLatestRelease()
        {
            ReleaseInfo r = GitHubReleaseSource.ParseLatest(Latest, "room-shuffle-v*.zip");
            Assert.Equal("1.3.0", r.Version.ToString());
            Assert.Equal("room-shuffle-v1.3.0.zip", r.AssetName);
            Assert.EndsWith("/v1.3.0/room-shuffle-v1.3.0.zip", r.DownloadUrl);
            Assert.Equal("0f04ef4c8c3ebfa28733e5dddd6855dde87ff67d74a929db92eec767cc6db16c", r.Sha256);
        }

        [Fact]
        public void NoMatchingAssetGivesNull()
        {
            Assert.Null(GitHubReleaseSource.ParseLatest(Latest, "lobby-buddy-v*.zip"));
        }

        [Fact]
        public void AssetWithoutDigestHasNullSha()
        {
            string json = @"{""tag_name"":""v1.0.0"",""assets"":[{""name"":""a-v1.0.0.zip"",""browser_download_url"":""https://x/a.zip""}]}";
            ReleaseInfo r = GitHubReleaseSource.ParseLatest(json, "a-v*.zip");
            Assert.NotNull(r);
            Assert.Null(r.Sha256);
        }

        [Fact]
        public void NonVersionTagGivesNull()
        {
            string json = @"{""tag_name"":""latest"",""assets"":[{""name"":""a-v1.0.0.zip"",""browser_download_url"":""https://x/a.zip""}]}";
            Assert.Null(GitHubReleaseSource.ParseLatest(json, "a-v*.zip"));
        }

        [Theory]
        [InlineData("lobby-buddy-v1.4.0.zip", true)]
        [InlineData("LOBBY-BUDDY-V1.4.0.ZIP", true)]
        [InlineData("lobby-buddy-v1.4.0.zip.sig", false)]
        public void MatchesPattern(string name, bool expected)
        {
            Assert.Equal(expected, GitHubReleaseSource.MatchesPattern(name, "lobby-buddy-v*.zip"));
        }

        [Fact]
        public async Task MalformedJsonThrowsHttpFailure()
        {
            var http = new FakeHttp();
            http.Strings["https://api.github.com/repos/o/r/releases/latest"] = "not json";
            var ex = await Assert.ThrowsAsync<HttpFailureException>(() => new GitHubReleaseSource(http).GetLatestAsync("o/r", "*.zip"));
            Assert.Equal(0, ex.StatusCode);
        }

        [Fact]
        public async Task GetLatestUsesApiUrl()
        {
            var http = new FakeHttp();
            http.Strings["https://api.github.com/repos/o/r/releases/latest"] = Latest;
            ReleaseInfo r = await new GitHubReleaseSource(http).GetLatestAsync("o/r", "room-shuffle-v*.zip");
            Assert.Equal("1.3.0", r.Version.ToString());
        }
    }
}
