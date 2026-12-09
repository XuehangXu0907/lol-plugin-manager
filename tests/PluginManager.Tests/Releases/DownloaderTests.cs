using System.IO;
using System.Text;
using System.Threading.Tasks;
using PluginManager.Core;
using PluginManager.Platform;
using PluginManager.Releases;
using PluginManager.Tests.Fakes;
using Xunit;

namespace PluginManager.Tests.Releases
{
    public class DownloaderTests
    {
        private static ReleaseInfo Info(string name, string url, string sha)
        {
            SemVer v;
            SemVer.TryParse("1.0.0", out v);
            return new ReleaseInfo { Version = v, AssetName = name, DownloadUrl = url, Sha256 = sha };
        }

        [Fact]
        public async Task FetchVerifiesChecksum()
        {
            using (var dir = new TempDir())
            {
                var http = new FakeHttp();
                http.Files["https://x/a.zip"] = Encoding.UTF8.GetBytes("payload");
                var ex = await Assert.ThrowsAsync<ChecksumMismatchException>(
                    () => Downloader.FetchAsync(http, Info("a.zip", "https://x/a.zip", new string('0', 64)), dir.Path));
                Assert.Equal(new string('0', 64), ex.Expected);
                Assert.False(File.Exists(Path.Combine(dir.Path, "a.zip")));
            }
        }

        [Fact]
        public async Task FetchAcceptsMatchingChecksumInAnyCase()
        {
            using (var dir = new TempDir())
            {
                var http = new FakeHttp();
                byte[] bytes = Encoding.UTF8.GetBytes("payload");
                http.Files["https://x/a.zip"] = bytes;
                string tmp = Path.Combine(dir.Path, "ref.bin");
                File.WriteAllBytes(tmp, bytes);
                string sha = Downloader.Sha256Of(tmp);
                Assert.Equal(64, sha.Length);
                string dest = dir.Sub("out");
                string path = await Downloader.FetchAsync(http, Info("a.zip", "https://x/a.zip", sha.ToUpperInvariant()), dest);
                Assert.Equal(Path.Combine(dest, "a.zip"), path);
                Assert.True(File.Exists(path));
            }
        }

        [Fact]
        public async Task FetchCopiesLocalFile()
        {
            using (var dir = new TempDir())
            {
                dir.Write("src\\a.zip", "local");
                string dest = dir.Sub("out");
                var http = new FakeHttp();
                string path = await Downloader.FetchAsync(http, Info("a.zip", Path.Combine(dir.Path, "src", "a.zip"), null), dest);
                Assert.Equal("local", File.ReadAllText(path));
                Assert.Empty(http.Requests);
            }
        }

        [Theory]
        [InlineData("")]
        [InlineData("..")]
        [InlineData(".")]
        [InlineData("..\\evil.zip")]
        [InlineData("sub\\a.zip")]
        public async Task FetchRejectsUnsafeAssetName(string name)
        {
            using (var dir = new TempDir())
            {
                var http = new FakeHttp();
                var ex = await Assert.ThrowsAsync<HttpFailureException>(
                    () => Downloader.FetchAsync(http, Info(name, "https://x/a.zip", null), dir.Sub("out")));
                Assert.Equal(0, ex.StatusCode);
                Assert.Empty(http.Requests);
            }
        }
    }
}
