using System.Collections.Generic;
using System.Linq;
using PluginManager.Apps;
using PluginManager.Catalogs;
using PluginManager.Core;
using PluginManager.Model;
using PluginManager.Releases;
using Xunit;

namespace PluginManager.Tests.Model
{
    public class AppListModelTests
    {
        private const string Id = "lobby-buddy-app";

        private static Catalog CatalogWithApp()
        {
            return new Catalog
            {
                Plugins = new List<CatalogPlugin>(),
                Apps = new List<CatalogApp>
                {
                    new CatalogApp { Id = Id, Repo = "XuehangXu0907/lobby-buddy-app", Asset = "LobbyBuddy.exe", Folder = "Lobby Buddy" }
                }
            };
        }

        private static ReleaseInfo Release(string version, bool sha)
        {
            SemVer v;
            Assert.True(SemVer.TryParse(version, out v));
            return new ReleaseInfo { Version = v, AssetName = "LobbyBuddy.exe", DownloadUrl = "https://x/LobbyBuddy.exe", Sha256 = sha ? new string('a', 64) : null };
        }

        // installed: null = not installed, "?" = installed with an unreadable version.
        private static AppRow Row(string installed, string latest, bool sha, bool running = false)
        {
            var installedById = new Dictionary<string, InstalledApp>();
            if (installed != null)
                installedById[Id] = new InstalledApp { ExePath = @"C:\x\LobbyBuddy.exe", Version = installed == "?" ? null : installed, Running = running };
            var latestById = new Dictionary<string, ReleaseInfo>();
            if (latest != null) latestById[Id] = Release(latest, sha);
            return Assert.Single(AppListModel.Rows(CatalogWithApp(), installedById, latestById));
        }

        [Theory]
        [InlineData(null, "0.2.0", true, AppState.NotInstalled, true, false)]
        [InlineData(null, "0.2.0", false, AppState.NoChecksum, false, false)]
        [InlineData(null, null, false, AppState.Unknown, false, false)]
        [InlineData("0.1.0", "0.2.0", true, AppState.Outdated, false, true)]
        [InlineData("0.1.0", "0.2.0", false, AppState.NoChecksum, false, false)]
        [InlineData("0.2.0", "0.2.0", false, AppState.Current, false, false)]
        [InlineData("0.3.0", "0.2.0", true, AppState.Current, false, false)]
        [InlineData("?", "0.2.0", true, AppState.VersionUnknown, false, true)]
        [InlineData("0.1.0", null, false, AppState.Unknown, false, false)]
        public void Rows_StateAndButtons(string installed, string latest, bool sha, AppState state, bool canInstall, bool canUpdate)
        {
            AppRow row = Row(installed, latest, sha);
            Assert.Equal((state, canInstall, canUpdate), (row.State, row.CanInstall, row.CanUpdate));
            Assert.Equal(Id, row.Key);
        }

        [Theory]
        [InlineData(null, false)]
        [InlineData("0.1.0", false)]
        [InlineData("0.1.0", true)]
        public void Rows_InstalledAndOffline_IsUnknownButOpenable(string installed, bool running)
        {
            AppRow row = Row(installed, null, false, running);
            bool isInstalled = installed != null;
            Assert.Equal(AppState.Unknown, row.State);
            Assert.Equal(isInstalled && !running, row.CanOpen);
            Assert.Equal(isInstalled, row.CanRemove);
            Assert.Equal(isInstalled, row.CanSetStartWithWindows);
        }

        [Fact]
        public void Rows_NoAppsInCatalog_IsEmpty()
        {
            Assert.Empty(AppListModel.Rows(new Catalog(), new Dictionary<string, InstalledApp>(), new Dictionary<string, ReleaseInfo>()));
        }

        [Fact]
        public void Updatable_OnlyOutdated()
        {
            var rows = new[] { Row("0.1.0", "0.2.0", true), Row("?", "0.2.0", true), Row("0.2.0", "0.2.0", true) };
            Assert.Equal(new[] { AppState.Outdated }, AppListModel.Updatable(rows).Select(r => r.State));
        }
    }
}
