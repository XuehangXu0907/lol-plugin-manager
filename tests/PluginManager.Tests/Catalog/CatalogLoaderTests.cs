using System.IO;
using System.Threading.Tasks;
using PluginManager.Catalogs;
using PluginManager.Tests.Fakes;
using Xunit;

namespace PluginManager.Tests.Catalogs
{
    public class CatalogLoaderTests
    {
        private static string ValidJsonWith(string field, string value, string id = "x", string sha = null,
            string setupUrl = "https://example.com/setup.exe", int schema = 1, string secondId = null)
        {
            string plugin(string pid, string f, string v)
            {
                string folder = f == "folder" ? v : "folder-" + pid;
                string asset = f == "asset" ? v : "p-v*.zip";
                string repo = f == "repo" ? v : "owner/" + pid;
                return "{\"id\":\"" + pid + "\",\"repo\":\"" + repo + "\",\"asset\":\"" + asset + "\",\"folder\":\"" + folder + "\"}";
            }
            string plugins = plugin(id, field, value) + (secondId == null ? "" : "," + plugin(secondId, null, null));
            return "{\"schema\":" + schema + ",\"pengu\":{\"version\":\"1.1.6\",\"setupUrl\":\"" + setupUrl +
                   "\",\"sha256\":\"" + (sha ?? new string('a', 64)) + "\"},\"plugins\":[" + plugins + "]}";
        }

        private static string Valid(string id = "x", int schema = 1) => ValidJsonWith(null, null, id, schema: schema);

        [Fact]
        public void BuiltInCatalogListsLobbyBuddy()
        {
            var c = CatalogLoader.LoadBuiltIn();
            Assert.Equal(1, c.Schema);
            Assert.Equal("1.1.6", c.Pengu.Version);
            Assert.Matches("^[0-9a-f]{64}$", c.Pengu.Sha256);
            var p = Assert.Single(c.Plugins);
            Assert.Equal(("lobby-buddy", "XuehangXu0907/lobby-buddy", "lobby-buddy-v*.zip"), (p.Folder, p.Repo, p.Asset));
            Assert.Equal(new[] { "room-shuffle" }, p.FormerlyOrEmpty);
            var data = Assert.Single(p.DataOrEmpty);
            Assert.Equal(("winrates.json", "https://github.com/XuehangXu0907/lobby-buddy-data/releases/download/data/winrates.json"),
                (data.File, data.Url));
            Assert.Equal("开黑助手", p.NameFor("zh"));
            Assert.Equal("Lobby Buddy", p.NameFor("en"));
            Assert.Equal("Lobby Buddy", p.NameFor("fr"));
        }

        private const string GoodApp =
            "{\"id\":\"lobby-buddy-app\",\"name\":{\"en\":\"Lobby Buddy app\",\"zh\":\"开黑助手独立版\"}," +
            "\"description\":{\"en\":\"d\",\"zh\":\"d\"},\"author\":\"XuehangXu0907\",\"repo\":\"XuehangXu0907/lobby-buddy-app\"," +
            "\"asset\":\"LobbyBuddy.exe\",\"folder\":\"Lobby Buddy\"}";

        private static string App(string id, string repo = "owner/app", string asset = "App.exe", string folder = "App")
        {
            return "{\"id\":\"" + id + "\",\"repo\":\"" + repo + "\",\"asset\":\"" + asset + "\",\"folder\":\"" + folder + "\"}";
        }

        // A valid catalog (plugin "x") with the given apps array appended.
        private static string WithApps(params string[] apps)
        {
            string json = Valid();
            return json.Substring(0, json.Length - 1) + ",\"apps\":[" + string.Join(",", apps) + "]}";
        }

        [Fact]
        public void Parse_ReadsApps()
        {
            Catalog c = CatalogLoader.Parse(WithApps(GoodApp));
            CatalogApp app = Assert.Single(c.AppsOrEmpty);
            Assert.Equal(("lobby-buddy-app", "LobbyBuddy.exe", "Lobby Buddy"), (app.Id, app.Asset, app.Folder));
            Assert.Equal("开黑助手独立版", app.NameFor("zh"));
            Assert.Equal("Lobby Buddy app", app.NameFor("en"));
        }

        [Fact]
        public void Parse_NoAppsMember_GivesEmptyList()
        {
            Assert.Empty(CatalogLoader.Parse(Valid()).AppsOrEmpty);
        }

        [Fact]
        public void Parse_BadAppIsDroppedAndPluginsStillLoad()
        {
            Catalog c = CatalogLoader.Parse(WithApps(
                App("zip-asset", asset: "LobbyBuddy.zip"),
                GoodApp,
                App("bad-folder", folder: "..\\\\x"),
                App("bad-repo", repo: "nope"),
                App("x")));
            Assert.Equal("x", Assert.Single(c.Plugins).Id);
            Assert.Equal("lobby-buddy-app", Assert.Single(c.AppsOrEmpty).Id);
        }

        [Fact]
        public void Parse_DuplicateAppId_KeepsTheFirst()
        {
            Catalog c = CatalogLoader.Parse(WithApps(App("a", folder: "First"), App("a", folder: "Second")));
            Assert.Equal("First", Assert.Single(c.AppsOrEmpty).Folder);
        }

        [Fact]
        public void BuiltInCatalogListsTheLobbyBuddyApp()
        {
            CatalogApp app = Assert.Single(CatalogLoader.LoadBuiltIn().AppsOrEmpty);
            Assert.Equal(("lobby-buddy-app", "XuehangXu0907/lobby-buddy-app"), (app.Id, app.Repo));
        }

        [Fact]
        public void NameFallsBackToIdWhenNoNames()
        {
            var p = new CatalogPlugin { Id = "abc" };
            Assert.Equal("abc", p.NameFor("zh"));
            Assert.Empty(p.FormerlyOrEmpty);
        }

        [Fact]
        public void AcceptsValidCatalogAndNewerSchema()
        {
            Assert.Equal("x", CatalogLoader.Parse(Valid()).Plugins[0].Id);
            Assert.Equal(2, CatalogLoader.Parse(Valid(schema: 2)).Schema);
        }

        [Theory]
        [InlineData("folder", "../x")]
        [InlineData("folder", "_x")]
        [InlineData("folder", ".x")]
        [InlineData("asset", "x.exe")]
        [InlineData("repo", "nope")]
        public void RejectsBadPluginFields(string field, string value) =>
            Assert.Throws<CatalogException>(() => CatalogLoader.Parse(ValidJsonWith(field, value)));

        [Fact]
        public void RejectsBadFormerlyEntry()
        {
            string json = Valid().Replace("\"folder\":\"folder-x\"", "\"folder\":\"folder-x\",\"formerly\":[\"../evil\"]");
            Assert.Throws<CatalogException>(() => CatalogLoader.Parse(json));
        }

        private static string WithData(string data) =>
            Valid().Replace("\"folder\":\"folder-x\"", "\"folder\":\"folder-x\",\"data\":[" + data + "]");

        [Fact]
        public void AcceptsDataFiles()
        {
            CatalogDataFile file = Assert.Single(CatalogLoader.Parse(WithData("{\"file\":\"rates.json\",\"url\":\"https://x/r.json\"}")).Plugins[0].DataOrEmpty);
            Assert.Equal(("rates.json", "https://x/r.json"), (file.File, file.Url));
            Assert.Empty(CatalogLoader.Parse(Valid()).Plugins[0].DataOrEmpty);
        }

        [Theory]
        [InlineData("{\"file\":\"index.js\",\"url\":\"https://x/r\"}")]
        [InlineData("{\"file\":\"../rates.json\",\"url\":\"https://x/r\"}")]
        [InlineData("{\"file\":\"sub/rates.json\",\"url\":\"https://x/r\"}")]
        [InlineData("{\"file\":\".json\",\"url\":\"https://x/r\"}")]
        [InlineData("{\"url\":\"https://x/r\"}")]
        [InlineData("{\"file\":\"rates.json\",\"url\":\"http://x/r\"}")]
        [InlineData("{\"file\":\"rates.json\"}")]
        [InlineData("{\"file\":\"a.json\",\"url\":\"https://x/1\"},{\"file\":\"A.json\",\"url\":\"https://x/2\"}")]
        [InlineData("null")]
        public void RejectsBadDataFiles(string data) =>
            Assert.Throws<CatalogException>(() => CatalogLoader.Parse(WithData(data)));

        [Fact]
        public void RejectsShortSha256() =>
            Assert.Throws<CatalogException>(() => CatalogLoader.Parse(ValidJsonWith(null, null, sha: "abcd")));

        [Fact]
        public void RejectsHttpSetupUrl() =>
            Assert.Throws<CatalogException>(() => CatalogLoader.Parse(ValidJsonWith(null, null, setupUrl: "http://example.com/s.exe")));

        [Fact]
        public void RejectsDuplicateIds() =>
            Assert.Throws<CatalogException>(() => CatalogLoader.Parse(ValidJsonWith(null, null, id: "x", secondId: "x")));

        [Fact]
        public void RejectsMissingPenguAndBadSchemaAndGarbage()
        {
            Assert.Throws<CatalogException>(() => CatalogLoader.Parse("{\"schema\":1,\"plugins\":[]}"));
            Assert.Throws<CatalogException>(() => CatalogLoader.Parse(Valid(schema: 0)));
            Assert.Throws<CatalogException>(() => CatalogLoader.Parse("not json"));
        }

        [Fact]
        public async Task UsesRemoteWhenValid()
        {
            var http = new FakeHttp();
            http.Strings[AppInfo.CatalogUrl] = Valid("x");
            var load = await CatalogLoader.LoadAsync(http, null);
            Assert.Equal("x", load.Catalog.Plugins[0].Id);
            Assert.False(load.UsedBuiltIn);
            Assert.Null(load.Error);
        }

        [Fact]
        public async Task FallsBackToBuiltInWhenOffline()
        {
            var http = new FakeHttp { AllFail = true };
            var load = await CatalogLoader.LoadAsync(http, null);
            Assert.True(load.UsedBuiltIn);
            Assert.NotNull(load.Error);
            Assert.Equal("lobby-buddy", load.Catalog.Plugins[0].Id);
        }

        [Fact]
        public async Task FallsBackWhenRemoteIsInvalid()
        {
            var http = new FakeHttp();
            http.Strings[AppInfo.CatalogUrl] = "{ broken";
            var load = await CatalogLoader.LoadAsync(http, null);
            Assert.True(load.UsedBuiltIn);
            Assert.NotNull(load.Error);
        }

        [Fact]
        public async Task IgnoresNewerSchema()
        {
            var http = new FakeHttp();
            http.Strings[AppInfo.CatalogUrl] = Valid("x", schema: 2);
            var load = await CatalogLoader.LoadAsync(http, null);
            Assert.True(load.UsedBuiltIn);
            Assert.True(load.NewerSchemaSeen);
            Assert.Equal("lobby-buddy", load.Catalog.Plugins[0].Id);
        }

        [Fact]
        public async Task IgnoresNewerSchemaWithIncompatibleShape()
        {
            var http = new FakeHttp();
            http.Strings[AppInfo.CatalogUrl] = "{\"schema\":2,\"plugins\":\"changed\"}";
            var load = await CatalogLoader.LoadAsync(http, null);
            Assert.True(load.UsedBuiltIn);
            Assert.True(load.NewerSchemaSeen);
            Assert.Equal("lobby-buddy", load.Catalog.Plugins[0].Id);
        }

        [Fact]
        public async Task OverridePathWins()
        {
            using (var dir = new TempDir())
            {
                dir.Write("catalog.json", Valid("local"));
                var http = new FakeHttp();
                var load = await CatalogLoader.LoadAsync(http, Path.Combine(dir.Path, "catalog.json"));
                Assert.Equal("local", load.Catalog.Plugins[0].Id);
                Assert.False(load.UsedBuiltIn);
                Assert.Empty(http.Requests);
            }
        }
    }
}