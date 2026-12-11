using System.Collections.Generic;
using PluginManager.App;
using PluginManager.Apps;
using PluginManager.Catalogs;
using PluginManager.Model;
using PluginManager.Pengu;
using PluginManager.Plugins;
using Xunit;

namespace PluginManager.Tests.App
{
    public class GuideTests
    {
        private static ViewState State(bool pengu, bool on, bool pluginInstalled, bool loadFailed = false, bool appInstalled = false)
        {
            var state = new ViewState { LoadFailed = loadFailed };
            state.AppRows.Add(new AppRow
            {
                Entry = new CatalogApp { Id = "lobby-buddy-app" },
                Installed = appInstalled ? new InstalledApp { ExePath = @"X:\LobbyBuddy.exe", Version = "0.1.0" } : null,
                State = appInstalled ? AppState.Current : AppState.NotInstalled
            });
            if (pengu) state.Pengu = new PenguInfo { Dir = @"X:\Pengu Loader", Version = "1.1.6", Activated = on };
            state.CatalogRows.Add(new PluginRow
            {
                Entry = new CatalogPlugin { Id = "lobby-buddy" },
                Installed = pluginInstalled ? new InstalledPlugin { Name = "lobby-buddy", Version = "1.5.2", Enabled = true } : null,
                State = pluginInstalled ? RowState.Current : RowState.NotInstalled
            });
            return state;
        }

        private static Options Flags(bool force, bool testFlags)
        {
            return new Options { ForceGuide = force, NoSelfInstall = testFlags };
        }

        [Theory]
        [InlineData(true, true, false, true, true, true, true, true)]      // forced: shows even under test flags and when done
        [InlineData(false, true, false, null, false, false, false, false)] // test flags: never on its own
        [InlineData(false, false, true, null, false, false, false, false)] // loading failed
        [InlineData(false, false, false, true, false, false, false, false)] // guide done
        [InlineData(false, false, false, null, false, false, false, true)] // no Pengu Loader
        [InlineData(false, false, false, null, true, false, true, true)]   // Pengu Loader off
        [InlineData(false, false, false, null, true, true, false, true)]   // no catalog plugin installed
        [InlineData(false, false, false, false, true, false, true, true)]  // guideDone false counts as not done
        [InlineData(false, false, false, null, true, true, true, false)]   // everything set
        public void ShowsOnlyWhenSetupIsIncomplete(bool force, bool testFlags, bool loadFailed, bool? done,
            bool pengu, bool on, bool plugin, bool expected)
        {
            Assert.Equal(expected, Guide.ShouldShow(State(pengu, on, plugin, loadFailed), done, Flags(force, testFlags)));
        }

        [Fact]
        public void OnlyCatalogPluginsCount()
        {
            ViewState state = State(true, true, false);
            state.OtherRows.Add(new PluginRow { Installed = new InstalledPlugin { Name = "other", Enabled = true }, State = RowState.Unknown });
            Assert.True(Guide.SetupIncomplete(state));
        }

        [Fact]
        public void OnlyRealRunsPersist()
        {
            Assert.True(Guide.ShouldPersist(new Options()));
            Assert.False(Guide.ShouldPersist(new Options { NoSelfInstall = true }));
        }

        // A friend on 1.0.0 whose setup is complete never sees the guide, even after turning Pengu Loader off later.
        [Fact]
        public void CompleteSetupMarksTheGuideDone()
        {
            Assert.True(Guide.ShouldMarkDone(State(true, true, true), null, new Options()));
            Assert.False(Guide.ShouldMarkDone(State(true, false, true), null, new Options()));
            Assert.False(Guide.ShouldMarkDone(State(true, true, true), true, new Options()));
            Assert.False(Guide.ShouldMarkDone(State(true, true, true), null, Flags(false, true)));
            Assert.False(Guide.ShouldMarkDone(State(true, true, true), null, Flags(true, false)));
            Assert.False(Guide.ShouldMarkDone(State(true, true, true, loadFailed: true), null, new Options()));
        }

        [Fact]
        public void Next_SkipsPenguWhenNotNeeded()
        {
            Assert.Equal(GuideStep.Choose, Guide.Next(GuideStep.Welcome, false));
            Assert.Equal(GuideStep.Install, Guide.Next(GuideStep.Choose, false));
            Assert.Equal(GuideStep.Done, Guide.Next(GuideStep.Install, false));
            Assert.Equal(GuideStep.Done, Guide.Next(GuideStep.Done, false));
        }

        [Fact]
        public void Next_VisitsPenguWhenNeeded()
        {
            Assert.Equal(GuideStep.Choose, Guide.Next(GuideStep.Welcome, true));
            Assert.Equal(GuideStep.Pengu, Guide.Next(GuideStep.Choose, true));
            Assert.Equal(GuideStep.Install, Guide.Next(GuideStep.Pengu, true));
            Assert.Equal(GuideStep.Done, Guide.Next(GuideStep.Install, true));
        }

        [Fact]
        public void Previous_SkipsPenguWhenNotNeeded()
        {
            Assert.Equal(GuideStep.Install, Guide.Previous(GuideStep.Done, false));
            Assert.Equal(GuideStep.Choose, Guide.Previous(GuideStep.Install, false));
            Assert.Equal(GuideStep.Welcome, Guide.Previous(GuideStep.Choose, false));
            Assert.Equal(GuideStep.Welcome, Guide.Previous(GuideStep.Welcome, false));
        }

        [Fact]
        public void Previous_VisitsPenguWhenNeeded()
        {
            Assert.Equal(GuideStep.Pengu, Guide.Previous(GuideStep.Install, true));
            Assert.Equal(GuideStep.Choose, Guide.Previous(GuideStep.Pengu, true));
        }

        [Theory]
        [InlineData(false, false, false, false, true)]  // nothing from the catalog installed
        [InlineData(false, false, false, true, false)]  // only the app, no Pengu Loader: done
        [InlineData(true, false, true, false, true)]    // a plugin with Pengu Loader off
        [InlineData(true, true, true, false, false)]    // a plugin with Pengu Loader on
        public void SetupIncompleteCountsAppsAndPlugins(bool pengu, bool on, bool plugin, bool app, bool expected)
        {
            Assert.Equal(expected, Guide.SetupIncomplete(State(pengu, on, plugin, appInstalled: app)));
        }

        [Theory]
        [InlineData(false, false, false, "lobby-buddy-app", false)] // only the app chosen
        [InlineData(false, false, false, "lobby-buddy", true)]      // a plugin chosen, no Pengu Loader
        [InlineData(true, false, false, "lobby-buddy", true)]       // a plugin chosen, Pengu Loader off
        [InlineData(true, true, false, "lobby-buddy", false)]       // a plugin chosen, Pengu Loader on
        [InlineData(true, false, true, "", true)]                   // nothing chosen, a plugin installed, Pengu Loader off
        [InlineData(false, false, false, "", false)]                // nothing chosen or installed
        public void PenguNeededOnlyForPlugins(bool pengu, bool on, bool plugin, string chosen, bool expected)
        {
            var keys = new List<string>();
            if (chosen.Length > 0) keys.Add(chosen);
            Assert.Equal(expected, Guide.PenguNeeded(State(pengu, on, plugin), keys));
        }
    }
}
