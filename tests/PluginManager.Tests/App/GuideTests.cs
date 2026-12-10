using PluginManager.App;
using PluginManager.Catalogs;
using PluginManager.Model;
using PluginManager.Pengu;
using PluginManager.Plugins;
using Xunit;

namespace PluginManager.Tests.App
{
    public class GuideTests
    {
        private static ViewState State(bool pengu, bool on, bool pluginInstalled, bool loadFailed = false)
        {
            var state = new ViewState { LoadFailed = loadFailed };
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
        public void StepsGoForwardAndBack()
        {
            Assert.Equal(GuideStep.Pengu, Guide.Next(GuideStep.Welcome));
            Assert.Equal(GuideStep.Plugins, Guide.Next(GuideStep.Pengu));
            Assert.Equal(GuideStep.Done, Guide.Next(GuideStep.Plugins));
            Assert.Equal(GuideStep.Done, Guide.Next(GuideStep.Done));
            Assert.Equal(GuideStep.Plugins, Guide.Previous(GuideStep.Done));
            Assert.Equal(GuideStep.Welcome, Guide.Previous(GuideStep.Pengu));
            Assert.Equal(GuideStep.Welcome, Guide.Previous(GuideStep.Welcome));
        }
    }
}
