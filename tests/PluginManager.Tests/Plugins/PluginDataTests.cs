using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using PluginManager.Catalogs;
using PluginManager.Plugins;
using PluginManager.Tests.Fakes;
using Xunit;

namespace PluginManager.Tests.Plugins
{
    public class PluginDataTests
    {
        private const string Url = "https://example.com/data/rates.json";

        private static readonly CatalogPlugin Entry = new CatalogPlugin
        {
            Id = "lobby-buddy",
            Folder = "lobby-buddy",
            Data = new List<CatalogDataFile> { new CatalogDataFile { File = "rates.json", Url = Url } }
        };

        private static byte[] Bytes(string text) => Encoding.UTF8.GetBytes(text);

        [Fact]
        public async Task WritesTheFile_ThenOnlyWhenItChanged()
        {
            using (var dir = new TempDir())
            {
                var http = new FakeHttp();
                string folder = dir.Sub("plugins", "lobby-buddy");
                string work = Path.Combine(dir.Path, "work");
                string target = Path.Combine(folder, "rates.json");

                http.Files[Url] = Bytes("{\"champions\":{\"1\":{\"win\":50.1}}}");
                Assert.Equal(new[] { PluginData.Outcome.Written }, await PluginData.RefreshAsync(http, work, Entry, folder));
                Assert.Equal("{\"champions\":{\"1\":{\"win\":50.1}}}", File.ReadAllText(target));

                Assert.Equal(new[] { PluginData.Outcome.Unchanged }, await PluginData.RefreshAsync(http, work, Entry, folder));

                http.Files[Url] = Bytes("{\"champions\":{\"1\":{\"win\":51.2}}}");
                Assert.Equal(new[] { PluginData.Outcome.Written }, await PluginData.RefreshAsync(http, work, Entry, folder));
                Assert.Contains("51.2", File.ReadAllText(target));

                // Nothing is left behind: no download in the work folder, no temporary file next to the data.
                Assert.Empty(Directory.GetFiles(work));
                Assert.Equal(new[] { target }, Directory.GetFiles(folder));
            }
        }

        [Theory]
        [InlineData("")]
        [InlineData("not json")]
        [InlineData("{\"champions\":")]
        public async Task ABadDownloadKeepsTheOldFile(string body)
        {
            using (var dir = new TempDir())
            {
                var http = new FakeHttp();
                string folder = dir.Sub("lobby-buddy");
                File.WriteAllText(Path.Combine(folder, "rates.json"), "{\"old\":true}");
                http.Files[Url] = Bytes(body);

                Assert.Equal(new[] { PluginData.Outcome.Failed }, await PluginData.RefreshAsync(http, Path.Combine(dir.Path, "work"), Entry, folder));
                Assert.Equal("{\"old\":true}", File.ReadAllText(Path.Combine(folder, "rates.json")));
            }
        }

        [Fact]
        public async Task AnOversizedOrMissingDownloadKeepsTheOldFile()
        {
            using (var dir = new TempDir())
            {
                var http = new FakeHttp();
                string folder = dir.Sub("lobby-buddy");
                string work = Path.Combine(dir.Path, "work");
                File.WriteAllText(Path.Combine(folder, "rates.json"), "{\"old\":true}");

                http.Files[Url] = Bytes("{\"a\":\"" + new string('x', PluginData.MaxBytes) + "\"}");
                Assert.Equal(new[] { PluginData.Outcome.Failed }, await PluginData.RefreshAsync(http, work, Entry, folder));

                http.Files.Clear();
                Assert.Equal(new[] { PluginData.Outcome.Failed }, await PluginData.RefreshAsync(http, work, Entry, folder));

                http.AllFail = true;
                Assert.Equal(new[] { PluginData.Outcome.Failed }, await PluginData.RefreshAsync(http, work, Entry, folder));

                Assert.Equal("{\"old\":true}", File.ReadAllText(Path.Combine(folder, "rates.json")));
                Assert.Empty(Directory.GetFiles(work));
            }
        }

        [Fact]
        public async Task APluginWithoutDataDownloadsNothing()
        {
            using (var dir = new TempDir())
            {
                var http = new FakeHttp();
                Assert.Empty(await PluginData.RefreshAsync(http, dir.Path, new CatalogPlugin { Id = "x", Folder = "x" }, dir.Path));
                Assert.Empty(http.Requests);
            }
        }
    }
}
