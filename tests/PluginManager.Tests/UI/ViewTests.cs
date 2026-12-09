using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using PluginManager.Catalogs;
using PluginManager.Model;
using PluginManager.Pengu;
using PluginManager.Plugins;
using PluginManager.UI;
using Xunit;

namespace PluginManager.Tests.UI
{
    // Controls are built without a window handle, so these run without a message loop.
    public class ViewTests
    {
        public ViewTests() { Strings.UseLanguage("en"); }

        private static List<Control> All(Control root)
        {
            var list = new List<Control>();
            foreach (Control c in root.Controls)
            {
                list.Add(c);
                list.AddRange(All(c));
            }
            return list;
        }

        private static List<string> ButtonNames(Control root)
        {
            return All(root).OfType<Button>().Select(b => b.Name).ToList();
        }

        private static PluginRow Row(RowState state, bool install, bool update, bool toggle, bool remove, bool enabled = true)
        {
            PluginManager.Core.SemVer latest;
            PluginManager.Core.SemVer.TryParse("1.4.0", out latest);
            return new PluginRow
            {
                Latest = new PluginManager.Releases.ReleaseInfo { Version = latest },
                Entry = new CatalogPlugin { Id = "lobby-buddy", Name = new Dictionary<string, string> { { "en", "Lobby Buddy" } } },
                Installed = state == RowState.NotInstalled ? null : new InstalledPlugin { Name = "lobby-buddy", Version = "1.3.0", Enabled = enabled },
                State = state,
                CanInstall = install,
                CanUpdate = update,
                CanToggle = toggle,
                CanRemove = remove
            };
        }

        [Fact]
        public void RowShowsOnlyAllowedButtonsNamedByActionAndKey()
        {
            var view = new PluginRowView(Row(RowState.NotInstalled, true, false, false, false));
            Assert.Equal(new[] { "install:lobby-buddy" }, ButtonNames(view));

            view = new PluginRowView(Row(RowState.Outdated, false, true, true, true));
            Assert.Equal(new[] { "update:lobby-buddy", "toggle:lobby-buddy", "remove:lobby-buddy" }, ButtonNames(view));

            view = new PluginRowView(Row(RowState.Linked, false, false, true, false));
            Assert.Equal(new[] { "toggle:lobby-buddy" }, ButtonNames(view));
        }

        [Fact]
        public void ToggleButtonTextFollowsEnabled()
        {
            var on = new PluginRowView(Row(RowState.Current, false, false, true, true, true));
            Assert.Equal("Turn off", All(on).OfType<Button>().Single(b => b.Name.StartsWith("toggle:")).Text);
            var off = new PluginRowView(Row(RowState.Current, false, false, true, true, false));
            Assert.Equal("Turn on", All(off).OfType<Button>().Single(b => b.Name.StartsWith("toggle:")).Text);
        }

        [Fact]
        public void VersionTextByState()
        {
            var outdated = Row(RowState.Outdated, false, true, true, true);
            Assert.Equal("1.3.0 → 1.4.0", PluginRowView.VersionText(outdated));
            Assert.Equal("1.3.0 up to date · Off", PluginRowView.VersionText(Row(RowState.Current, false, false, true, true, false)));
            Assert.Equal("", PluginRowView.VersionText(Row(RowState.NotInstalled, true, false, false, false)));
        }

        [Fact]
        public void PenguPanelWhenFoundHasToggleAndChange()
        {
            var panel = new PenguPanel();
            panel.Render(new PenguInfo { Dir = @"X:\Pengu Loader", Version = "1.1.6", Activated = false });
            Assert.Equal(new[] { "pengu-toggle", "pengu-change" }, ButtonNames(panel));
            var status = All(panel).OfType<Label>().Single(l => l.Name == "pengu-status");
            Assert.Equal("○ Off", status.Text);
            Assert.Equal("Turn on", All(panel).OfType<Button>().Single(b => b.Name == "pengu-toggle").Text);

            panel.Render(new PenguInfo { Dir = @"X:\Pengu Loader", Version = "1.1.6", Activated = true });
            Assert.Equal("● On", All(panel).OfType<Label>().Single(l => l.Name == "pengu-status").Text);
            Assert.Equal("Turn off", All(panel).OfType<Button>().Single(b => b.Name == "pengu-toggle").Text);
        }

        [Fact]
        public void PenguPanelWhenMissingHasOnlyInstallAndPickLink()
        {
            var panel = new PenguPanel();
            panel.Render(null);
            Assert.Equal(new[] { "pengu-install" }, ButtonNames(panel));
            Assert.Single(All(panel).OfType<LinkLabel>());
        }
    }
}
