using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using PluginManager.App;
using PluginManager.Apps;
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

        internal static List<Control> All(Control root)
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
            var view = new PluginRowView(Row(RowState.NotInstalled, true, false, false, false), System.Drawing.SystemFonts.DefaultFont);
            Assert.Equal(new[] { "install:lobby-buddy" }, ButtonNames(view));

            view = new PluginRowView(Row(RowState.Outdated, false, true, true, true), System.Drawing.SystemFonts.DefaultFont);
            Assert.Equal(new[] { "update:lobby-buddy", "toggle:lobby-buddy", "remove:lobby-buddy" }, ButtonNames(view));

            view = new PluginRowView(Row(RowState.Linked, false, false, true, false), System.Drawing.SystemFonts.DefaultFont);
            Assert.Equal(new[] { "toggle:lobby-buddy" }, ButtonNames(view));
        }

        [Fact]
        public void ToggleButtonTextFollowsEnabled()
        {
            var on = new PluginRowView(Row(RowState.Current, false, false, true, true, true), System.Drawing.SystemFonts.DefaultFont);
            Assert.Equal("Turn off", All(on).OfType<Button>().Single(b => b.Name.StartsWith("toggle:")).Text);
            var off = new PluginRowView(Row(RowState.Current, false, false, true, true, false), System.Drawing.SystemFonts.DefaultFont);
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
        public void UnreadableInstalledVersionSaysVersionUnknown()
        {
            PluginRow outdated = Row(RowState.Outdated, false, true, true, true);
            outdated.Installed.Version = null;
            Assert.Equal("Version unknown → 1.4.0", PluginRowView.VersionText(outdated));
            Strings.UseLanguage("zh");
            try { Assert.Equal("版本未知 → 1.4.0", PluginRowView.VersionText(outdated)); }
            finally { Strings.UseLanguage("en"); }

            // A plugin outside the catalog without a version shows only its on/off state.
            var other = new PluginRow { Installed = new InstalledPlugin { Name = "x", Enabled = false }, State = RowState.Current };
            Assert.Equal("Off", PluginRowView.VersionText(other));
            other.Installed.Enabled = true;
            Assert.Equal("", PluginRowView.VersionText(other));
        }

        // Leagueforge installs apps as well as plugins: the line under its name says so.
        [Theory]
        [InlineData("en", "Apps and plugins")]
        [InlineData("zh", "小工具和客户端插件")]
        public void SubtitleNamesAppsAndPlugins(string lang, string words)
        {
            Strings.UseLanguage(lang);
            try { Assert.Contains(words, Strings.Get("subtitle")); }
            finally { Strings.UseLanguage("en"); }
        }

        [Theory]
        [InlineData("en", "Leagueforge 1.3.0")]
        [InlineData("zh", "Leagueforge 1.3.0")]
        public void WindowTitleShowsTheVersion(string lang, string title)
        {
            Strings.UseLanguage(lang);
            try
            {
                using (var form = new MainForm(null, new Options()))
                    Assert.Equal(title, form.Text);
            }
            finally { Strings.UseLanguage("en"); }
        }

        [Theory]
        [InlineData("en", "Cancel")]
        [InlineData("zh", "取消")]
        public void PromptHasCancelAndEscCancels(string lang, string cancelText)
        {
            Strings.UseLanguage(lang);
            try
            {
                using (Form form = Prompt.Build("Please close first: League client", "Retry", true))
                {
                    var action = (Button)form.AcceptButton;
                    var cancel = (Button)form.CancelButton;
                    Assert.Equal("prompt-action", action.Name);
                    Assert.Equal(DialogResult.OK, action.DialogResult);
                    Assert.Equal("Retry", action.Text);
                    // Esc presses the form's CancelButton.
                    Assert.Equal("prompt-cancel", cancel.Name);
                    Assert.Equal(DialogResult.Cancel, cancel.DialogResult);
                    Assert.Equal(cancelText, cancel.Text);
                    Assert.Equal(new[] { "prompt-action", "prompt-cancel" }, ButtonNames(form));
                }
            }
            finally { Strings.UseLanguage("en"); }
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

        private static AppRow AppRowFor(AppState state, string installed = "0.1.0", bool running = false)
        {
            PluginManager.Core.SemVer latest;
            PluginManager.Core.SemVer.TryParse("0.2.0", out latest);
            bool isInstalled = state != AppState.NotInstalled;
            return new AppRow
            {
                Entry = new CatalogApp
                {
                    Id = "lobby-buddy-app",
                    Name = new Dictionary<string, string> { { "en", "Lobby Buddy app" }, { "zh", "开黑助手独立版" } },
                    Description = new Dictionary<string, string>
                    {
                        { "en", "Augment tier labels in game, and lobby tools without Pengu Loader." },
                        { "zh", "游戏内海克斯等级标签，以及不需要 Pengu Loader 的开黑工具。" }
                    },
                    Folder = "Lobby Buddy",
                    Asset = "LobbyBuddy.exe"
                },
                Installed = isInstalled ? new InstalledApp { ExePath = @"X:\LobbyBuddy.exe", Version = installed, Running = running } : null,
                Latest = new PluginManager.Releases.ReleaseInfo { Version = latest, Sha256 = new string('a', 64) },
                State = state,
                CanInstall = state == AppState.NotInstalled,
                CanUpdate = state == AppState.Outdated || state == AppState.VersionUnknown,
                CanOpen = isInstalled && !running,
                CanRemove = isInstalled,
                CanSetStartWithWindows = isInstalled
            };
        }

        [Fact]
        public void AppRowShowsOnlyAllowedButtons()
        {
            var font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            using (var view = new AppRowView(AppRowFor(AppState.Outdated), font))
            {
                Assert.Equal(new[] { "app-update:lobby-buddy-app", "app-open:lobby-buddy-app", "app-remove:lobby-buddy-app" }, ButtonNames(view));
                Assert.Single(All(view).OfType<ToggleSwitch>(), t => t.Name == "app-autostart:lobby-buddy-app");
                Assert.Single(All(view), c => c.Name == "app-version:lobby-buddy-app");
            }
            using (var view = new AppRowView(AppRowFor(AppState.Current, "0.2.0", running: true), font))
                Assert.Equal(new[] { "app-remove:lobby-buddy-app" }, ButtonNames(view));
            using (var view = new AppRowView(AppRowFor(AppState.NotInstalled), font))
            {
                Assert.Equal(new[] { "app-install:lobby-buddy-app" }, ButtonNames(view));
                Assert.Empty(All(view).OfType<ToggleSwitch>());
            }
        }

        [Fact]
        public void AppVersionText_SaysWhenTheRunningCopyIsTheOldVersion()
        {
            AppRow row = AppRowFor(AppState.Current, "0.2.0", running: true);
            row.Installed.RestartPending = true;
            Assert.Equal(Strings.Format("plugin.current", "0.2.0") + " · " + Strings.Get("app.running.old"), AppRowView.VersionText(row));
            Assert.Contains(AppRowView.VersionChips(row), c => c.Text == Strings.Get("app.running.old"));
            Assert.DoesNotContain(AppRowView.VersionChips(row), c => c.Text == Strings.Get("app.running"));
            Strings.UseLanguage("zh");
            try { Assert.Contains("下次打开", Strings.Get("app.running.old")); }
            finally { Strings.UseLanguage("en"); }
            Assert.Contains("next time", Strings.Get("app.running.old"));
        }

        // Activating the window looks at the apps again. Rebuilding the list would drop the click that activated the
        // window (its button is replaced under the mouse), so the list is rebuilt only when an app row changed.
        [Fact]
        public void ActivationRebuildsTheListOnlyWhenAnAppChanged()
        {
            ViewState state = StateWithRows();
            state.AppRows.Add(AppRowFor(AppState.Current, "0.2.0"));
            using (var form = new MainForm(null, new Options()))
            {
                form.Render(state);
                Control open = All(form).Single(c => c.Name == "app-open:lobby-buddy-app");
                form.ShowRescannedApps();
                Assert.Same(open, All(form).Single(c => c.Name == "app-open:lobby-buddy-app"));

                state.AppRows[0] = AppRowFor(AppState.Current, "0.2.0", running: true);
                form.ShowRescannedApps();
                Assert.DoesNotContain(All(form), c => c.Name == "app-open:lobby-buddy-app");
            }
        }

        [Fact]
        public void AppVersionText()
        {
            Assert.Equal("0.1.0 → 0.2.0", AppRowView.VersionText(AppRowFor(AppState.Outdated)));
            Assert.Equal(Strings.Format("plugin.current", "0.2.0"), AppRowView.VersionText(AppRowFor(AppState.Current, "0.2.0")));
            Assert.Equal(Strings.Format("plugin.outdated", Strings.Get("plugin.unknown"), "0.2.0"),
                AppRowView.VersionText(AppRowFor(AppState.VersionUnknown, null)));
            Assert.Equal(Strings.Get("app.nochecksum"), AppRowView.VersionText(AppRowFor(AppState.NoChecksum)));
            Assert.Equal(Strings.Format("plugin.installed.chip", "0.1.0"), AppRowView.VersionText(AppRowFor(AppState.Unknown)));
            Assert.Equal(Strings.Format("plugin.current", "0.2.0") + " · " + Strings.Get("app.running"),
                AppRowView.VersionText(AppRowFor(AppState.Current, "0.2.0", running: true)));
        }

        [Fact]
        public void MainFormListsAppsAbovePlugins()
        {
            ViewState state = StateWithRows();
            state.AppRows.Add(AppRowFor(AppState.Outdated));
            using (var form = new MainForm(null, new Options()))
            {
                form.Render(state);
                List<string> names = All(form).Single(c => c.Name == "plugin-list").Controls.Cast<Control>().Select(c => c.Name).ToList();
                int apps = names.IndexOf("apps-header"), app = names.IndexOf("app:lobby-buddy-app"), plugins = names.IndexOf("plugins-header");
                Assert.True(apps >= 0 && apps < app && app < plugins, string.Join(", ", names));
                Assert.Equal("Apps  1", All(form).Single(c => c.Name == "apps-header").Text);
            }
        }

        [Fact]
        public void NoAppsSectionWithoutApps()
        {
            using (var form = new MainForm(null, new Options()))
            {
                form.Render(StateWithRows());
                Assert.DoesNotContain(All(form), c => c.Name == "apps-header");
            }
        }

        [Fact]
        public void PluginsHeaderSaysNeedsPenguWhenMissing()
        {
            using (var form = new MainForm(null, new Options()))
            {
                form.Render(StateWithoutPengu());
                Assert.Contains(Strings.Get("plugins.needsPengu"), All(form).Single(c => c.Name == "plugins-header").Text);
                form.Render(StateWithRows());
                Assert.DoesNotContain(Strings.Get("plugins.needsPengu"), All(form).Single(c => c.Name == "plugins-header").Text);
            }
        }

        private static ViewState StateWithRows()
        {
            var state = new ViewState
            {
                Pengu = new PenguInfo { Dir = @"X:\Pengu Loader", Version = "1.1.6" },
                Offline = true
            };
            state.CatalogRows.Add(Row(RowState.Outdated, false, true, true, true));
            state.OtherRows.Add(new PluginRow
            {
                Installed = new InstalledPlugin { Name = "other", Enabled = true },
                State = RowState.Unknown,
                CanToggle = true,
                CanRemove = true
            });
            return state;
        }

        [Theory]
        [InlineData("zh", "Microsoft YaHei UI")]
        [InlineData("en", "Segoe UI")]
        public void RowNameUsesTheFormFontFamilyInBold(string lang, string family)
        {
            Strings.UseLanguage(lang);
            using (var form = new MainForm(null, new Options()))
            {
                form.Render(StateWithRows());
                Assert.Equal(family, form.Font.FontFamily.Name);
                Label name = All(form).OfType<PluginRowView>().First().Controls.OfType<FlowLayoutPanel>().First().Controls.OfType<Label>().First();
                Assert.Equal("Lobby Buddy", name.Text);
                Assert.Equal(form.Font.FontFamily.Name, name.Font.FontFamily.Name);
                Assert.Equal(form.Font.Size, name.Font.Size);
                Assert.True(name.Font.Bold);
            }
            Strings.UseLanguage("en");
        }

        private static ViewState StateWithoutPengu()
        {
            var state = new ViewState { Offline = true };
            state.CatalogRows.Add(WithDescription(Row(RowState.NotInstalled, false, false, false, false)));
            return state;
        }

        private static PluginRow WithDescription(PluginRow row)
        {
            row.Entry.Description = new Dictionary<string, string>
            {
                { "en", "Custom lobby team shuffle and balance, player ratings and KDA, find & invite players." },
                { "zh", "自定义房间一键分队、平衡，玩家评分和 KDA，搜索并邀请玩家。" }
            };
            return row;
        }

        // The control's bounds in ancestor's client coordinates.
        internal static System.Drawing.Rectangle BoundsIn(Control ancestor, Control c)
        {
            System.Drawing.Rectangle r = c.Bounds;
            for (Control p = c.Parent; p != ancestor; p = p.Parent) r.Offset(p.Left, p.Top);
            return r;
        }

        internal static bool InScrollingList(Control ancestor, Control c)
        {
            for (Control p = c.Parent; p != null && p != ancestor; p = p.Parent)
                if (p is FlowLayoutPanel && ((FlowLayoutPanel)p).AutoScroll) return true;
            return false;
        }

        // Guard for 150%+ display scaling: 18 pt text (twice the normal 9 pt) in a 96-DPI window must not
        // push any button or link past the right edge of the window's content.
        [Theory]
        [InlineData("en")]
        [InlineData("zh")]
        public void EveryButtonAndLinkStaysInsideTheWindowWithDoubleSizeText(string lang)
        {
            Strings.UseLanguage(lang);
            try
            {
                ViewState found = StateWithRows();
                WithDescription(found.CatalogRows[0]);
                found.AppRows.Add(AppRowFor(AppState.Outdated));
                ViewState missing = StateWithoutPengu();
                missing.AppRows.Add(AppRowFor(AppState.NotInstalled));
                foreach (ViewState state in new[] { found, missing })
                {
                    using (var form = new MainForm(null, new Options(), 18F))
                    {
                        form.Render(state);
                        form.PerformLayout();
                        Control root = form.Controls[0];
                        List<Control> clickable = All(root).Where(c => c is Button || c is LinkLabel || c is CheckBox).ToList();
                        Assert.NotEmpty(clickable);
                        foreach (Control c in clickable)
                        {
                            System.Drawing.Rectangle r = BoundsIn(root, c);
                            System.Drawing.Rectangle box = root.ClientRectangle;
                            string what = lang + ": " + (c.Name.Length > 0 ? c.Name : c.Text) + " at " + r + " is outside " + box;
                            // The plugin list scrolls vertically, so its rows only have to fit across.
                            if (InScrollingList(root, c)) Assert.True(r.Left >= box.Left && r.Right <= box.Right, what);
                            else Assert.True(box.Contains(r), what);
                        }
                    }
                }
            }
            finally
            {
                Strings.UseLanguage("en");
            }
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool ShowWindow(System.IntPtr hwnd, int command);

        // With large text the list has to scroll; the cards leave room for the vertical bar, so no horizontal one.
        // Scroll bars are only decided for a visible window: it is shown far off-screen and never activated.
        [Fact]
        public void LongListScrollsOnlyVertically()
        {
            ViewState state = StateWithRows();
            WithDescription(state.CatalogRows[0]);
            using (var form = new MainForm(null, new Options(), 18F))
            {
                form.ShowInTaskbar = false;
                form.StartPosition = FormStartPosition.Manual;
                form.Location = new System.Drawing.Point(-32000, -32000);
                ShowWindow(form.Handle, 4); // SW_SHOWNOACTIVATE
                form.Render(state);
                form.PerformLayout();
                ScrollList list = All(form).OfType<ScrollList>().Single();
                Assert.True(list.VerticalScroll.Visible, "the test needs a list that scrolls");
                Assert.False(list.HorizontalScroll.Visible, "client " + list.ClientSize + ", display " + list.DisplayRectangle);
            }
        }

        // The window disables its content while it works, and disabled labels paint in the system's disabled colour, not
        // their own: on the dark cards every visible text must still keep at least 3:1 contrast (measured 4.6-5.4:1).
        [Fact]
        public void TextStaysReadableWhileTheWindowIsBusy()
        {
            ViewState state = StateWithRows();
            WithDescription(state.CatalogRows[0]);
            state.AutoUpdateAvailable = true;
            using (var form = new MainForm(null, new Options()))
            {
                form.ShowInTaskbar = false;
                form.StartPosition = FormStartPosition.Manual;
                form.Location = new System.Drawing.Point(-32000, -32000);
                ShowWindow(form.Handle, 4); // SW_SHOWNOACTIVATE
                form.Render(state);
                form.SetBusy(true);
                var faint = new List<string>(UnreadableLabels(form));
                form.SetBusy(false);
                form.StartGuide(GuideStep.Pengu);
                form.SetBusy(true);
                faint.AddRange(UnreadableLabels(form));
                Assert.True(faint.Count == 0, string.Join("; ", faint));
            }
        }

        private static IEnumerable<string> UnreadableLabels(Control root)
        {
            foreach (Label label in All(root).OfType<Label>())
            {
                if (!label.Visible || string.IsNullOrEmpty(label.Text) || label.Width < 2 || label.Height < 2) continue;
                using (var bmp = new System.Drawing.Bitmap(label.Width, label.Height))
                {
                    label.DrawToBitmap(bmp, new System.Drawing.Rectangle(0, 0, label.Width, label.Height));
                    double ratio = TextContrast(bmp);
                    if (label.Enabled) yield return (label.Name.Length > 0 ? label.Name : label.Text) + " is not disabled";
                    if (ratio < 3.0) yield return (label.Name.Length > 0 ? label.Name : "'" + label.Text + "'") + " " + ratio.ToString("0.0") + ":1";
                }
            }
        }

        // Contrast between the label's background (its most common colour) and the pixel furthest from it.
        private static double TextContrast(System.Drawing.Bitmap bmp)
        {
            var counts = new Dictionary<int, int>();
            for (int y = 0; y < bmp.Height; y++)
                for (int x = 0; x < bmp.Width; x++)
                {
                    int argb = bmp.GetPixel(x, y).ToArgb();
                    int n;
                    counts.TryGetValue(argb, out n);
                    counts[argb] = n + 1;
                }
            double back = Luminance(System.Drawing.Color.FromArgb(counts.OrderByDescending(kv => kv.Value).First().Key));
            double best = 1.0;
            foreach (int argb in counts.Keys)
            {
                double l = Luminance(System.Drawing.Color.FromArgb(argb));
                best = System.Math.Max(best, (System.Math.Max(l, back) + 0.05) / (System.Math.Min(l, back) + 0.05));
            }
            return best;
        }

        private static double Luminance(System.Drawing.Color c)
        {
            System.Func<int, double> lin = v => { double s = v / 255.0; return s <= 0.03928 ? s / 12.92 : System.Math.Pow((s + 0.055) / 1.055, 2.4); };
            return 0.2126 * lin(c.R) + 0.7152 * lin(c.G) + 0.0722 * lin(c.B);
        }

        // 9 pt read as small in a large window; the window's text is 10.5 pt.
        [Fact]
        public void WindowTextIsTenAndAHalfPoints()
        {
            using (var form = new MainForm(null, new Options()))
                Assert.Equal(10.5F, form.Font.SizeInPoints);
        }

        [Fact]
        public void AutoUpdateCheckboxFollowsTheState()
        {
            Strings.UseLanguage("en");
            using (var form = new MainForm(null, new Options()))
            {
                ViewState state = StateWithRows();
                state.AutoUpdate = false;
                state.AutoUpdateAvailable = true;
                form.Render(state);
                CheckBox box = All(form).OfType<CheckBox>().Single(c => c.Name == "auto-update");
                Assert.Equal(Strings.Get("auto.update"), box.Text);
                Assert.False(box.Checked);
                Assert.True(box.Enabled);

                state.AutoUpdate = true;
                state.AutoUpdateAvailable = false;
                form.Render(state);
                Assert.True(box.Checked);
                Assert.False(box.Enabled);
            }
        }

        [Fact]
        public void FailedLoadShowsTheInstallPanelAndARetryLine()
        {
            Strings.UseLanguage("en");
            using (var form = new MainForm(null, new Options()))
            {
                form.RenderLoadFailure();
                List<string> buttons = ButtonNames(form);
                Assert.Contains("retry", buttons);
                Assert.Contains("pengu-install", buttons);
                Assert.Contains(All(form).OfType<Label>(), l => l.Text == Strings.Get("load.failed"));
                Assert.DoesNotContain(All(form).OfType<Label>(), l => l.Text == Strings.Get("offline"));
            }
        }

        [Fact]
        public void HeaderShowsTheProductName()
        {
            using (var form = new MainForm(null, new Options()))
            {
                form.Render(StateWithRows());
                Assert.Equal("Leagueforge", All(form).Single(c => c.Name == "app-title").Text);
                Assert.Equal(Strings.Get("subtitle"), All(form).Single(c => c.Name == "app-subtitle").Text);
            }
        }

        [Fact]
        public void RowMainActionIsPrimary()
        {
            using (var form = new MainForm(null, new Options()))
            {
                form.Render(StateWithRows());
                List<ThemedButton> buttons = All(form).OfType<ThemedButton>().ToList();
                Assert.Equal(ButtonKind.Primary, buttons.Single(b => b.Name == "update:lobby-buddy").Kind);
                Assert.Equal(ButtonKind.Plain, buttons.Single(b => b.Name == "toggle:lobby-buddy").Kind);
                Assert.Equal(ButtonKind.Plain, buttons.Single(b => b.Name == "remove:lobby-buddy").Kind);
                Assert.Equal(ButtonKind.Primary, buttons.Single(b => b.Name == "update-all").Kind);
            }
            var install = new PluginRowView(Row(RowState.NotInstalled, true, false, false, false), System.Drawing.SystemFonts.DefaultFont);
            Assert.Equal(ButtonKind.Primary, All(install).OfType<ThemedButton>().Single().Kind);
        }

        [Fact]
        public void EveryButtonIsThemed()
        {
            using (var form = new MainForm(null, new Options()))
            {
                form.Render(StateWithRows());
                Assert.All(All(form).OfType<Button>(), b => Assert.IsType<ThemedButton>(b));
                form.Render(StateWithoutPengu());
                Assert.All(All(form).OfType<Button>(), b => Assert.IsType<ThemedButton>(b));
            }
        }

        private static string[] Chips(PluginRow row)
        {
            return PluginRowView.VersionChips(row).Select(c => c.Text + (c.IsNew ? " [new]" : "")).ToArray();
        }

        [Fact]
        public void VersionChipsByState()
        {
            Assert.Equal(new[] { "Installed 1.3.0", "New 1.4.0 [new]" }, Chips(Row(RowState.Outdated, false, true, true, true)));
            Assert.Equal(new[] { "1.3.0 up to date" }, Chips(Row(RowState.Current, false, false, true, true)));
            Assert.Equal(new[] { "1.3.0 up to date", "Off" }, Chips(Row(RowState.Current, false, false, true, true, false)));
            Assert.Equal(new[] { "Development copy (link)" }, Chips(Row(RowState.Linked, false, false, true, false)));
            Assert.Equal(new[] { "Version unknown" }, Chips(Row(RowState.Unknown, false, false, true, true)));
            Assert.Empty(Chips(Row(RowState.NotInstalled, true, false, false, false)));

            PluginRow unreadable = Row(RowState.Outdated, false, true, true, true);
            unreadable.Installed.Version = null;
            Assert.Equal(new[] { "Version unknown", "New 1.4.0 [new]" }, Chips(unreadable));

            var other = new PluginRow { Installed = new InstalledPlugin { Name = "x", Enabled = true }, State = RowState.Current };
            Assert.Empty(Chips(other));
        }

        [Fact]
        public void RowShowsItsChipsAndKeepsTheVersionForScreenReaders()
        {
            var view = new PluginRowView(Row(RowState.Outdated, false, true, true, true), System.Drawing.SystemFonts.DefaultFont);
            List<Pill> pills = All(view).OfType<Pill>().ToList();
            Assert.Equal(new[] { "Installed 1.3.0", "New 1.4.0" }, pills.Select(p => p.Text).ToArray());
            Assert.True(pills[1].Outlined);
            Assert.Equal(Theme.Teal, pills[1].Accent);
            Assert.Equal("1.3.0 → 1.4.0", view.AccessibleDescription);
            Assert.Equal(EmblemKind.LobbyBuddy, All(view).OfType<Emblem>().Single().Kind);
        }

        [Fact]
        public void PenguStatusIsAPillInTeal()
        {
            var panel = new PenguPanel();
            panel.Render(new PenguInfo { Dir = @"X:\Pengu Loader", Version = "1.1.6", Activated = true });
            Pill status = All(panel).OfType<Pill>().Single(l => l.Name == "pengu-status");
            Assert.Equal(Theme.Teal, status.Accent);
            Assert.True(status.Outlined);
            Assert.Equal(EmblemKind.Pengu, All(panel).OfType<Emblem>().Single().Kind);

            panel.Render(new PenguInfo { Dir = @"X:\Pengu Loader", Version = "1.1.6", Activated = false });
            status = All(panel).OfType<Pill>().Single(l => l.Name == "pengu-status");
            Assert.Equal(Theme.Muted, status.Accent);
            Assert.Equal(ButtonKind.Primary, All(panel).OfType<ThemedButton>().Single(b => b.Name == "pengu-toggle").Kind);
        }

        [Fact]
        public void AutoUpdateIsAToggleSwitch()
        {
            using (var form = new MainForm(null, new Options()))
                Assert.IsType<ToggleSwitch>(All(form).Single(c => c.Name == "auto-update"));
        }

        [Fact]
        public void SectionHeadersCountThePlugins()
        {
            using (var form = new MainForm(null, new Options()))
            {
                form.Render(StateWithRows());
                Assert.Equal("Plugins  1", All(form).Single(c => c.Name == "plugins-header").Text);
                Assert.Equal(Strings.Get("others") + "  1", All(form).Single(c => c.Name == "others-header").Text);
            }
        }

        [Fact]
        public void BannersAreCardsWithAColouredEdge()
        {
            using (var form = new MainForm(null, new Options()))
            {
                form.Render(StateWithRows());
                Card offline = All(form).OfType<Card>().Single(c => c.Controls.OfType<Label>().Any(l => l.Name == "banner-text"));
                Assert.Equal(Theme.Teal, offline.Edge);
                form.RenderLoadFailure();
                Card failed = All(form).OfType<Card>().Single(c => c.Controls.OfType<Label>().Any(l => l.Name == "banner-text"));
                Assert.Equal(Theme.Error, failed.Edge);
            }
        }

        [Fact]
        public void RerenderingDisposesRemovedControlsAndDoesNotGrow()
        {
            Strings.UseLanguage("en");
            using (var form = new MainForm(null, new Options()))
            {
                ViewState state = StateWithRows();
                form.Render(state);
                int count = All(form).Count;
                List<Control> first = All(form);
                for (int i = 0; i < 5; i++) form.Render(state);
                Assert.Equal(count, All(form).Count);
                // Everything from the first render was removed and disposed.
                Assert.All(first.Where(c => c is PluginRowView || c is Button && c.Name.Contains(":")), c => Assert.True(c.IsDisposed));
                Assert.True(first.OfType<PluginRowView>().Any());
            }
        }
    }
}
