using System;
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
    public class GuidePanelTests
    {
        public GuidePanelTests() { Strings.UseLanguage("en"); }

        private static T Named<T>(Control root, string name) where T : Control
        {
            return ViewTests.All(root).OfType<T>().Single(c => c.Name == name);
        }

        private static ViewState State(bool pengu, bool on, bool installed, AppState? app = null)
        {
            var state = new ViewState { AutoUpdate = true, AutoUpdateAvailable = true };
            if (app != null) state.AppRows.Add(App(app.Value));
            PluginManager.Core.SemVer latest;
            PluginManager.Core.SemVer.TryParse("1.5.2", out latest);
            if (pengu) state.Pengu = new PenguInfo { Dir = @"X:\Pengu Loader", Version = "1.1.6", Activated = on };
            state.CatalogRows.Add(new PluginRow
            {
                Entry = new CatalogPlugin
                {
                    Id = "lobby-buddy",
                    Name = new Dictionary<string, string> { { "en", "Lobby Buddy" }, { "zh", "开黑助手" } },
                    Description = new Dictionary<string, string>
                    {
                        { "en", "Custom lobby team shuffle and balance, player ratings and KDA, find & invite players." },
                        { "zh", "自定义房间一键分队、平衡，玩家评分和 KDA，搜索并邀请玩家。" }
                    }
                },
                Installed = installed ? new InstalledPlugin { Name = "lobby-buddy", Version = "1.5.2", Enabled = true } : null,
                Latest = new PluginManager.Releases.ReleaseInfo { Version = latest },
                State = installed ? RowState.Current : RowState.NotInstalled,
                CanInstall = !installed && pengu
            });
            return state;
        }

        // The app installed (Current, 0.2.0) or not (NotInstalled, 0.2.0 available).
        private static AppRow App(AppState state)
        {
            PluginManager.Core.SemVer latest;
            PluginManager.Core.SemVer.TryParse("0.2.0", out latest);
            bool installed = state == AppState.Current;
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
                Installed = installed ? new InstalledApp { ExePath = @"X:\Lobby Buddy\LobbyBuddy.exe", Version = "0.2.0" } : null,
                Latest = new PluginManager.Releases.ReleaseInfo { Version = latest, Sha256 = new string('a', 64) },
                State = state,
                CanInstall = state == AppState.NotInstalled,
                CanOpen = installed,
                CanRemove = installed,
                CanSetStartWithWindows = installed
            };
        }

        private static GuidePanel Rendered(ViewState state, GuideStep step)
        {
            var panel = new GuidePanel();
            panel.Render(state, step, ClientLoadState.NotRunning);
            return panel;
        }

        [Fact]
        public void PenguStepOffersInstallWhenMissing()
        {
            using (GuidePanel panel = Rendered(State(false, false, false), GuideStep.Pengu))
            {
                Assert.Equal("Install Pengu Loader", Named<Button>(panel, "guide-next").Text);
                Assert.Equal(GuideAction.InstallPengu, panel.NextAction);
                Assert.False(Named<StepChip>(panel, "guide-step-pengu").Done);
            }
        }

        [Fact]
        public void PenguStepOffersTurnOnWhenOff()
        {
            using (GuidePanel panel = Rendered(State(true, false, true), GuideStep.Pengu))
            {
                Assert.Equal("Turn on Pengu Loader", Named<Button>(panel, "guide-next").Text);
                Assert.Equal(GuideAction.EnablePengu, panel.NextAction);
            }
        }

        [Fact]
        public void PenguStepIsDoneWhenOn()
        {
            using (GuidePanel panel = Rendered(State(true, true, false), GuideStep.Pengu))
            {
                Assert.Equal("Next", Named<Button>(panel, "guide-next").Text);
                Assert.Equal(GuideAction.Next, panel.NextAction);
                StepChip chip = Named<StepChip>(panel, "guide-step-pengu");
                Assert.True(chip.Done);
                Assert.True(chip.Current);
                Assert.Contains("✓", Named<Label>(panel, "guide-status").Text);
            }
        }

        [Fact]
        public void StepperMarksDoneCurrentAndLater()
        {
            using (GuidePanel panel = Rendered(State(true, false, false), GuideStep.Install))
            {
                Assert.True(Named<StepChip>(panel, "guide-step-welcome").Done);
                Assert.True(Named<StepChip>(panel, "guide-step-choose").Done);
                Assert.True(Named<StepChip>(panel, "guide-step-pengu").Done);
                StepChip current = Named<StepChip>(panel, "guide-step-install");
                Assert.True(current.Current);
                Assert.False(current.Done);
                StepChip later = Named<StepChip>(panel, "guide-step-done");
                Assert.False(later.Current);
                Assert.False(later.Done);
                Assert.Equal("Done", later.Text);
            }
        }

        [Fact]
        public void Choose_TicksAppWhenPenguMissing()
        {
            using (GuidePanel panel = Rendered(State(false, false, false, AppState.NotInstalled), GuideStep.Choose))
            {
                List<string> lines = ViewTests.All(panel).Where(c => c.Name.StartsWith("guide-choice:")).Select(c => c.Name).ToList();
                Assert.Equal(new[] { "guide-choice:lobby-buddy-app", "guide-choice:lobby-buddy" }, lines);
                Assert.True(Named<CheckBox>(panel, "guide-choice:lobby-buddy-app").Checked);
                Assert.False(Named<CheckBox>(panel, "guide-choice:lobby-buddy").Checked);
                Assert.Equal(new[] { "lobby-buddy-app" }, panel.SelectedKeys);
                Assert.False(panel.PenguNeeded);
                Assert.Equal("Choose what to install", Named<Label>(panel, "guide-title").Text);
                Assert.Equal(GuideAction.Next, panel.NextAction);
                Assert.Equal("Next", Named<Button>(panel, "guide-next").Text);
                Assert.True(Named<Button>(panel, "guide-next").Enabled);
            }
        }

        [Fact]
        public void Choose_TicksPluginWhenPenguFound()
        {
            ViewState state = State(true, false, false, AppState.NotInstalled);
            using (GuidePanel panel = Rendered(state, GuideStep.Choose))
            {
                CheckBox app = Named<CheckBox>(panel, "guide-choice:lobby-buddy-app");
                CheckBox plugin = Named<CheckBox>(panel, "guide-choice:lobby-buddy");
                Button next = Named<Button>(panel, "guide-next");
                Assert.False(app.Checked);
                Assert.True(plugin.Checked);
                Assert.Equal("Lobby Buddy", plugin.Text);
                Assert.Equal(new[] { "lobby-buddy" }, panel.SelectedKeys);
                Assert.True(panel.PenguNeeded);

                plugin.Checked = false;
                Assert.Empty(panel.SelectedKeys);
                Assert.False(next.Enabled);
                app.Checked = true;
                Assert.Equal(new[] { "lobby-buddy-app" }, panel.SelectedKeys);
                Assert.True(next.Enabled);

                // The friend's choice survives a reload, also one where Pengu Loader changed.
                state.Pengu.Activated = true;
                panel.Render(state, GuideStep.Choose, ClientLoadState.NotRunning);
                Assert.True(Named<CheckBox>(panel, "guide-choice:lobby-buddy-app").Checked);
                Assert.False(Named<CheckBox>(panel, "guide-choice:lobby-buddy").Checked);
                Assert.Equal(new[] { "lobby-buddy-app" }, panel.SelectedKeys);
            }
        }

        // Pengu Loader's own default stays when Pengu Loader appears later in the guide: the app stays ticked.
        [Fact]
        public void Choose_DefaultsAreKeptAfterPenguLoaderIsInstalled()
        {
            using (GuidePanel panel = Rendered(State(false, false, false, AppState.NotInstalled), GuideStep.Choose))
            {
                Named<CheckBox>(panel, "guide-choice:lobby-buddy").Checked = true;
                panel.Render(State(true, true, false, AppState.NotInstalled), GuideStep.Choose, ClientLoadState.NotRunning);
                Assert.Equal(new[] { "lobby-buddy-app", "lobby-buddy" }, panel.SelectedKeys);
            }
        }

        [Fact]
        public void PenguChipHiddenWhenOnlyAppChosen()
        {
            using (GuidePanel panel = Rendered(State(false, false, false, AppState.NotInstalled), GuideStep.Choose))
            {
                StepChip pengu = Named<StepChip>(panel, "guide-step-pengu");
                Assert.False(pengu.Visible);
                Assert.Equal(3, Named<StepChip>(panel, "guide-step-install").Number);

                Named<CheckBox>(panel, "guide-choice:lobby-buddy").Checked = true;
                Assert.True(panel.PenguNeeded);
                Assert.True(pengu.Visible);
                Assert.Equal(4, Named<StepChip>(panel, "guide-step-install").Number);
            }
        }

        // Once its step was shown, Pengu Loader stays in the steps after it is on, marked done.
        [Fact]
        public void PenguStepStaysOnceShown()
        {
            ViewState missing = State(false, false, false, AppState.NotInstalled);
            using (GuidePanel panel = Rendered(missing, GuideStep.Choose))
            {
                Named<CheckBox>(panel, "guide-choice:lobby-buddy").Checked = true;
                panel.Render(missing, GuideStep.Pengu, ClientLoadState.NotRunning);
                panel.Render(State(true, true, false, AppState.NotInstalled), GuideStep.Pengu, ClientLoadState.NotRunning);
                Assert.True(panel.PenguNeeded);
                StepChip pengu = Named<StepChip>(panel, "guide-step-pengu");
                Assert.True(pengu.Visible);
                Assert.True(pengu.Done);
            }
        }

        [Fact]
        public void Install_ListsOnlySelected()
        {
            ViewState state = State(true, true, false, AppState.NotInstalled);
            using (GuidePanel panel = Rendered(state, GuideStep.Choose))
            {
                panel.Render(state, GuideStep.Install, ClientLoadState.NotRunning);
                Assert.Single(ViewTests.All(panel), c => c.Name == "guide-item:lobby-buddy");
                Assert.DoesNotContain(ViewTests.All(panel), c => c.Name == "guide-item:lobby-buddy-app");
                Assert.Empty(ViewTests.All(panel).OfType<CheckBox>().Where(c => c.Name.StartsWith("guide-")));
                Assert.Equal(GuideAction.InstallSelected, panel.NextAction);
                Assert.Equal("Install selected", Named<Button>(panel, "guide-next").Text);
                Assert.False(Named<StepChip>(panel, "guide-step-install").Done);

                panel.Render(State(true, true, true, AppState.NotInstalled), GuideStep.Install, ClientLoadState.NotRunning);
                Assert.Contains("1.5.2", Named<Label>(panel, "guide-result:lobby-buddy").Text);
                Assert.Equal(GuideAction.Next, panel.NextAction);
                Assert.Equal("Next", Named<Button>(panel, "guide-next").Text);
                Assert.True(Named<StepChip>(panel, "guide-step-install").Done);
            }
        }

        [Fact]
        public void Done_ShowsOpenForInstalledApp_AndNoClientCheckWithoutPlugin()
        {
            using (GuidePanel panel = Rendered(State(false, false, false, AppState.Current), GuideStep.Done))
            {
                Assert.Single(ViewTests.All(panel), c => c.Name == "guide-app:lobby-buddy-app");
                Assert.DoesNotContain(ViewTests.All(panel), c => c.Name == "guide-client-check");
                Assert.Equal(GuideAction.Finish, panel.NextAction);

                var raised = new List<GuideAction>();
                panel.ActionRequested += a => raised.Add(a);
                Named<Button>(panel, "guide-open:lobby-buddy-app").PerformClick();
                Assert.Equal(new[] { GuideAction.OpenApp }, raised);
                Assert.Equal("lobby-buddy-app", panel.ActionKey);

                string key = null;
                bool? on = null;
                panel.AppStartWithWindowsChanged += (k, v) => { key = k; on = v; };
                CheckBox autostart = Named<CheckBox>(panel, "guide-autostart:lobby-buddy-app");
                Assert.IsType<ToggleSwitch>(autostart);
                Assert.False(autostart.Checked);
                autostart.Checked = true;
                Assert.Equal("lobby-buddy-app", key);
                Assert.True(on);
            }
        }

        // The switch paints its own background: inside a transparent row it showed ghosts of the text above it.
        [Fact]
        public void Done_AppSwitchPaintsOnTheCardColour()
        {
            using (GuidePanel panel = Rendered(State(false, false, false, AppState.Current), GuideStep.Done))
                Assert.Equal(Theme.Panel, Named<CheckBox>(panel, "guide-autostart:lobby-buddy-app").BackColor);
        }

        [Fact]
        public void Done_AppOnlyBodyDoesNotRepeatTheTitle()
        {
            using (GuidePanel panel = Rendered(State(false, false, false, AppState.Current), GuideStep.Done))
                Assert.DoesNotContain(Named<Label>(panel, "guide-title").Text, Named<Label>(panel, "guide-body").Text);
        }

        // The window disables all its content while it reloads, and the guide is rendered during that reload.
        [Fact]
        public void ChooseStepIsReadyWhenRenderedWhileTheWindowIsBusy()
        {
            using (var host = new Panel())
            {
                var panel = new GuidePanel();
                host.Controls.Add(panel);
                host.Enabled = false;
                panel.Render(State(true, true, false), GuideStep.Choose, ClientLoadState.NotRunning);
                host.Enabled = true;
                Assert.Equal(new[] { "lobby-buddy" }, panel.SelectedKeys);
                Assert.True(Named<Button>(panel, "guide-next").Enabled);
            }
        }

        [Fact]
        public void InstalledPluginIsShownAsInstalled()
        {
            using (GuidePanel panel = Rendered(State(true, true, true), GuideStep.Choose))
            {
                Assert.DoesNotContain(ViewTests.All(panel).OfType<CheckBox>(), c => c.Name == "guide-choice:lobby-buddy");
                Assert.Single(ViewTests.All(panel).OfType<Label>(), c => c.Name == "guide-choice:lobby-buddy");
                Assert.Empty(panel.SelectedKeys);
                Assert.Contains("1.5.2", Named<Label>(panel, "guide-result:lobby-buddy").Text);
                Assert.Equal(GuideAction.Next, panel.NextAction);
                Assert.True(Named<Button>(panel, "guide-next").Enabled);
                Assert.True(Named<StepChip>(panel, "guide-step-install").Done);
            }
        }

        [Fact]
        public void FailedInstallShowsItsErrorAndAWayOn()
        {
            using (GuidePanel panel = Rendered(State(true, true, false), GuideStep.Install))
            {
                Assert.False(Named<Button>(panel, "guide-continue").Visible);
                panel.InstallErrors = new Dictionary<string, string> { { "lobby-buddy", "Can't reach GitHub. Try again later." } };
                panel.Render(State(true, true, false), GuideStep.Install, ClientLoadState.NotRunning);
                Assert.Contains("Can't reach GitHub.", Named<Label>(panel, "guide-result:lobby-buddy").Text);
                Assert.Equal(GuideAction.InstallSelected, panel.NextAction);
                Button next = Named<Button>(panel, "guide-continue");
                Assert.True(next.Visible);
                Assert.Equal("Next", next.Text);
            }
        }

        [Fact]
        public void DoneStepFinishesAndMirrorsTheAutoUpdateSetting()
        {
            ViewState state = State(true, true, true);
            state.AutoUpdate = false;
            using (GuidePanel panel = Rendered(state, GuideStep.Done))
            {
                Assert.Equal("Finish", Named<Button>(panel, "guide-next").Text);
                Assert.Equal(GuideAction.Finish, panel.NextAction);
                CheckBox auto = Named<CheckBox>(panel, "guide-auto-update");
                Assert.IsType<ToggleSwitch>(auto);
                Assert.False(auto.Checked);
                Assert.True(auto.Enabled);
                Assert.Single(ViewTests.All(panel), c => c.Name == "guide-client-check");

                bool? changed = null;
                panel.AutoUpdateChanged += on => changed = on;
                auto.Checked = true;
                Assert.True(changed);
                Assert.True(panel.AutoUpdate);
            }
        }

        [Theory]
        [InlineData(ClientLoadState.NotRunning, "Open the League client")]
        [InlineData(ClientLoadState.Loaded, "loaded Pengu Loader")]
        [InlineData(ClientLoadState.NotLoaded, "did not load Pengu Loader")]
        [InlineData(ClientLoadState.Unknown, "Can't check")]
        public void ClientCheckShowsItsState(ClientLoadState client, string text)
        {
            var panel = new GuidePanel();
            using (panel)
            {
                panel.Render(State(true, true, true), GuideStep.Done, client);
                Assert.Contains(text, Named<Label>(panel, "guide-client-check").Text);
                Assert.Equal(client == ClientLoadState.NotLoaded, Named<LinkLabel>(panel, "guide-open-log").Visible);

                panel.SetClientState(ClientLoadState.Loaded);
                Assert.Contains("loaded Pengu Loader", Named<Label>(panel, "guide-client-check").Text);
                Assert.False(Named<LinkLabel>(panel, "guide-open-log").Visible);
            }
        }

        // The client is checked only while the last step is open, and the result reaches the step. The poll is waited
        // for on this thread: a WinForms timer belongs to the thread that started it, as the window's UI thread does.
        [Fact]
        public void ClientCheckRunsOnlyOnTheLastStep()
        {
            using (var form = new MainForm(null, new Options()))
            {
                int checks = 0;
                form.CheckClient = () => { checks++; return ClientLoadState.NotLoaded; };
                form.Render(State(true, true, true));
                form.StartGuide(GuideStep.Install);
                Assert.False(form.ClientCheckRunning);

                form.HandleGuideAction(GuideAction.Next);
                Assert.True(form.ClientCheckRunning);
                form.PollClientAsync().GetAwaiter().GetResult();
                Assert.True(checks >= 1);
                Assert.Contains("did not load Pengu Loader", Named<Label>(form, "guide-client-check").Text);

                form.HandleGuideAction(GuideAction.Back);
                Assert.False(form.ClientCheckRunning);
                form.HandleGuideAction(GuideAction.Next);
                Assert.True(form.ClientCheckRunning);
                form.HandleGuideAction(GuideAction.Finish);
                Assert.False(form.ClientCheckRunning);
            }
        }

        [Fact]
        public void RenderingDoesNotReportTheAutoUpdateSwitch()
        {
            using (GuidePanel panel = Rendered(State(true, true, true), GuideStep.Done))
            {
                bool raised = false;
                panel.AutoUpdateChanged += on => raised = true;
                ViewState off = State(true, true, true);
                off.AutoUpdate = false;
                panel.Render(off, GuideStep.Done, ClientLoadState.NotRunning);
                Assert.False(raised);
            }
        }

        [Fact]
        public void SkipIsOfferedOnEveryStepAndBackAfterTheFirst()
        {
            foreach (GuideStep step in Enum.GetValues(typeof(GuideStep)))
                using (GuidePanel panel = Rendered(State(false, false, false), step))
                {
                    Assert.Equal("Skip the guide", Named<Button>(panel, "guide-skip").Text);
                    Assert.Equal(step != GuideStep.Welcome, Named<Button>(panel, "guide-back").Visible);
                    if (step == GuideStep.Welcome) Assert.Equal("Start", Named<Button>(panel, "guide-next").Text);
                    Assert.False(string.IsNullOrEmpty(Named<Label>(panel, "guide-title").Text));
                    Assert.False(string.IsNullOrEmpty(Named<Label>(panel, "guide-body").Text));
                }
        }

        [Fact]
        public void ButtonsRaiseTheirActions()
        {
            using (GuidePanel panel = Rendered(State(false, false, false), GuideStep.Pengu))
            {
                var raised = new List<GuideAction>();
                panel.ActionRequested += a => raised.Add(a);
                Named<Button>(panel, "guide-skip").PerformClick();
                Named<Button>(panel, "guide-back").PerformClick();
                Named<Button>(panel, "guide-next").PerformClick();
                Assert.Equal(new[] { GuideAction.Skip, GuideAction.Back, GuideAction.InstallPengu }, raised);
            }
        }

        // The guide replaces the main content (the header stays) until it is skipped or finished.
        // The spec: Pengu Loader's progress and errors show in the step (not only in a dialog that is gone once closed).
        [Fact]
        public void PenguStepShowsTheLastErrorUntilItIsOn()
        {
            var panel = new GuidePanel();
            panel.PenguError = "Pengu Loader was not installed (step setup, code 5).";
            panel.Render(State(false, false, false), GuideStep.Pengu, ClientLoadState.NotRunning);
            Label status = Named<Label>(panel, "guide-status");
            Assert.Equal("Pengu Loader was not installed (step setup, code 5).", status.Text);
            Assert.Equal(Theme.Error, status.ForeColor);
            Assert.Equal("Install Pengu Loader", Named<Button>(panel, "guide-next").Text);

            panel.Render(State(true, false, false), GuideStep.Pengu, ClientLoadState.NotRunning);
            Assert.Equal(Theme.Error, Named<Label>(panel, "guide-status").ForeColor);
            Assert.Equal("Turn on Pengu Loader", Named<Button>(panel, "guide-next").Text);

            panel.Render(State(true, true, false), GuideStep.Pengu, ClientLoadState.NotRunning);
            Assert.Equal(Strings.Get("guide.pengu.ready"), Named<Label>(panel, "guide-status").Text);
        }

        [Fact]
        public void PenguFailureStaysInTheStepUntilTheStepChanges()
        {
            using (var form = new MainForm(null, new Options()))
            {
                // The Pengu Loader step comes after a plugin is ticked.
                form.Render(State(false, false, false));
                form.StartGuide(GuideStep.Choose);
                Named<CheckBox>(form, "guide-choice:lobby-buddy").Checked = true;
                form.HandleGuideAction(GuideAction.Next);
                Assert.True(Named<StepChip>(form, "guide-step-pengu").Current);
                form.PenguFailed("Pengu Loader was not installed (step verify, code 1).");
                Assert.Equal("Pengu Loader was not installed (step verify, code 1).", Named<Label>(form, "guide-status").Text);

                form.Render(State(true, false, false));
                Assert.Equal("Pengu Loader was not installed (step verify, code 1).", Named<Label>(form, "guide-status").Text);

                form.HandleGuideAction(GuideAction.Back);
                form.HandleGuideAction(GuideAction.Next);
                Assert.Equal(Strings.Get("guide.pengu.off"), Named<Label>(form, "guide-status").Text);
            }
        }

        [Fact]
        public void GuideReplacesTheMainContentUntilSkipped()
        {
            using (var form = new MainForm(null, new Options()))
            {
                form.Render(State(false, false, false));
                Assert.DoesNotContain(ViewTests.All(form), c => c.Name == "guide");
                form.StartGuide(GuideStep.Welcome);
                Assert.Single(ViewTests.All(form), c => c.Name == "guide");
                Assert.DoesNotContain(ViewTests.All(form), c => c.Name == "plugin-list");
                Assert.Single(ViewTests.All(form), c => c.Name == "app-title");

                form.HandleGuideAction(GuideAction.Next);
                Assert.True(Named<StepChip>(form, "guide-step-choose").Current);
                form.HandleGuideAction(GuideAction.Back);
                Assert.True(Named<StepChip>(form, "guide-step-welcome").Current);

                form.HandleGuideAction(GuideAction.Skip);
                Assert.DoesNotContain(ViewTests.All(form), c => c.Name == "guide");
                Assert.Single(ViewTests.All(form), c => c.Name == "plugin-list");
            }
        }

        // Guard for 150%+ display scaling, as the main window's layout test: with 18 pt text every button, check box
        // and link of every step stays inside the window (inside a scrolling area it only has to fit across).
        [Theory]
        [InlineData("en")]
        [InlineData("zh")]
        public void EveryStepFitsWithDoubleSizeText(string lang)
        {
            Strings.UseLanguage(lang);
            try
            {
                foreach (ViewState state in new[] { State(false, false, false, AppState.NotInstalled), State(true, false, false, AppState.NotInstalled), State(true, true, true, AppState.Current) })
                    foreach (GuideStep step in Enum.GetValues(typeof(GuideStep)))
                        using (var form = new MainForm(null, new Options(), 18F))
                        {
                            form.Render(state);
                            form.StartGuide(step);
                            form.PerformLayout();
                            Control root = form.Controls[0];
                            Control guide = ViewTests.All(root).Single(c => c.Name == "guide");
                            List<Control> clickable = ViewTests.All(guide).Where(c => c is Button || c is LinkLabel || c is CheckBox).ToList();
                            Assert.NotEmpty(clickable);
                            foreach (Control c in clickable)
                            {
                                System.Drawing.Rectangle r = ViewTests.BoundsIn(root, c);
                                System.Drawing.Rectangle box = root.ClientRectangle;
                                string what = lang + " " + step + ": " + c.Name + " at " + r + " is outside " + box;
                                if (ViewTests.InScrollingList(root, c)) Assert.True(r.Left >= box.Left && r.Right <= box.Right, what);
                                else Assert.True(box.Contains(r), what);
                            }
                        }
            }
            finally
            {
                Strings.UseLanguage("en");
            }
        }
    }
}
