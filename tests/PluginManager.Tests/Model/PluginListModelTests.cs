using System.Collections.Generic;
using System.Linq;
using PluginManager.Catalogs;
using PluginManager.Core;
using PluginManager.Model;
using PluginManager.Plugins;
using PluginManager.Releases;
using Xunit;

namespace PluginManager.Tests.Model
{
    public class PluginListModelTests
    {
        private static Catalog MakeCatalog()
        {
            return new Catalog
            {
                Plugins = new List<CatalogPlugin>
                {
                    new CatalogPlugin
                    {
                        Id = "lobby-buddy",
                        Name = new Dictionary<string, string> { { "en", "Lobby Buddy" } },
                        Folder = "lobby-buddy",
                        Formerly = new List<string> { "room-shuffle" }
                    }
                }
            };
        }

        private static ReleaseInfo Release(string v)
        {
            SemVer s;
            SemVer.TryParse(v, out s);
            return new ReleaseInfo { Version = s };
        }

        private static Dictionary<string, ReleaseInfo> Latest(string v)
        {
            var d = new Dictionary<string, ReleaseInfo>();
            if (v != null) d["lobby-buddy"] = Release(v);
            return d;
        }

        private static InstalledPlugin Folder(string name, string version, bool enabled = true, bool linked = false)
        {
            return new InstalledPlugin { Name = name, Path = "plugins/" + name, Kind = PluginKind.Folder, Enabled = enabled, Linked = linked, Version = version };
        }

        private static PluginRow Row(IList<InstalledPlugin> installed, string latest, bool pengu = true)
        {
            return PluginListModel.CatalogRows(MakeCatalog(), installed, Latest(latest), pengu).Single();
        }

        private static void AssertButtons(PluginRow r, bool install, bool update, bool toggle, bool remove)
        {
            Assert.Equal(install, r.CanInstall);
            Assert.Equal(update, r.CanUpdate);
            Assert.Equal(toggle, r.CanToggle);
            Assert.Equal(remove, r.CanRemove);
        }

        [Fact]
        public void NotInstalledWithLatest_CanInstall()
        {
            var r = Row(new List<InstalledPlugin>(), "1.0.0");
            Assert.Equal(RowState.NotInstalled, r.State);
            AssertButtons(r, true, false, false, false);
            Assert.Equal("lobby-buddy", r.Key);
            Assert.Equal("Lobby Buddy", r.DisplayName("en"));
        }

        [Fact]
        public void NotInstalledOffline_NoButtons()
        {
            var r = Row(new List<InstalledPlugin>(), null);
            Assert.Equal(RowState.Unknown, r.State);
            AssertButtons(r, false, false, false, false);
        }

        [Fact]
        public void Linked_NoButtons()
        {
            var r = Row(new List<InstalledPlugin> { Folder("lobby-buddy", "0.1.0", true, true) }, "1.0.0");
            Assert.Equal(RowState.Linked, r.State);
            AssertButtons(r, false, false, false, false);
        }

        [Fact]
        public void Older_IsOutdated()
        {
            var r = Row(new List<InstalledPlugin> { Folder("lobby-buddy", "1.0.0") }, "1.1.0");
            Assert.Equal(RowState.Outdated, r.State);
            AssertButtons(r, false, true, true, true);
        }

        [Fact]
        public void MissingVersion_IsOutdated()
        {
            var r = Row(new List<InstalledPlugin> { Folder("lobby-buddy", null) }, "1.0.0");
            Assert.Equal(RowState.Outdated, r.State);
            AssertButtons(r, false, true, true, true);
        }

        [Fact]
        public void FoundUnderOldNameSameVersion_IsOutdated()
        {
            var r = Row(new List<InstalledPlugin> { Folder("room-shuffle", "1.0.0") }, "1.0.0");
            Assert.True(r.FoundUnderOldName);
            Assert.Equal(RowState.Outdated, r.State);
            AssertButtons(r, false, true, true, true);
        }

        [Fact]
        public void SameVersion_IsCurrent()
        {
            var r = Row(new List<InstalledPlugin> { Folder("lobby-buddy", "1.0.0") }, "1.0.0");
            Assert.False(r.FoundUnderOldName);
            Assert.Equal(RowState.Current, r.State);
            AssertButtons(r, false, false, true, true);
        }

        [Fact]
        public void InstalledOffline_IsUnknownButToggleable()
        {
            var r = Row(new List<InstalledPlugin> { Folder("lobby-buddy", "1.0.0") }, null);
            Assert.Equal(RowState.Unknown, r.State);
            AssertButtons(r, false, false, true, true);
        }

        [Fact]
        public void TurnedOffOutdated_CanUpdateAndToggle()
        {
            var r = Row(new List<InstalledPlugin> { Folder("lobby-buddy", "0.9.0", false) }, "1.0.0");
            Assert.Equal(RowState.Outdated, r.State);
            Assert.True(r.CanUpdate);
            Assert.True(r.CanToggle);
        }

        [Fact]
        public void NoPengu_NoButtons()
        {
            AssertButtons(Row(new List<InstalledPlugin>(), "1.0.0", false), false, false, false, false);
            AssertButtons(Row(new List<InstalledPlugin> { Folder("lobby-buddy", "0.9.0") }, "1.0.0", false), false, false, false, false);
        }

        [Fact]
        public void OtherRowsExcludeCatalogAndFormerlyNames()
        {
            var installed = new List<InstalledPlugin>
            {
                Folder("lobby-buddy", "1.0.0"),
                Folder("room-shuffle", "1.0.0"),
                new InstalledPlugin { Name = "@nomi/buff", Kind = PluginKind.Namespaced, Enabled = true },
                new InstalledPlugin { Name = "tweak.js", Kind = PluginKind.SingleFile, Enabled = true }
            };
            var others = PluginListModel.OtherRows(MakeCatalog(), installed, true);
            Assert.Equal(new[] { "@nomi/buff", "tweak.js" }, others.Select(o => o.Key).ToArray());
            Assert.All(others, o => Assert.Equal(RowState.Current, o.State));
            Assert.All(others, o => AssertButtons(o, false, false, true, true));
            Assert.Equal("tweak.js", others[1].DisplayName("en"));
        }

        [Fact]
        public void LinkedOtherHasNoButtons()
        {
            var installed = new List<InstalledPlugin>
            {
                new InstalledPlugin { Name = "dev", Kind = PluginKind.Folder, Enabled = true, Linked = true }
            };
            var o = PluginListModel.OtherRows(MakeCatalog(), installed, true).Single();
            Assert.Equal(RowState.Linked, o.State);
            AssertButtons(o, false, false, false, false);
        }

        [Fact]
        public void UpdatableReturnsOnlyUpdateRows()
        {
            var outdated = Row(new List<InstalledPlugin> { Folder("lobby-buddy", "0.9.0") }, "1.0.0");
            var current = Row(new List<InstalledPlugin> { Folder("lobby-buddy", "1.0.0") }, "1.0.0");
            var result = PluginListModel.Updatable(new[] { outdated, current });
            Assert.Single(result);
            Assert.Same(outdated, result[0]);
        }
    }
}
