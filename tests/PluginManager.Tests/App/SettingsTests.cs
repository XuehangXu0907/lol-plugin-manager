using System.IO;
using PluginManager.App;
using Xunit;

namespace PluginManager.Tests.App
{
    public class SettingsTests
    {
        [Fact]
        public void SettingsRoundTripAndCorruptFileGivesDefaults()
        {
            using (var dir = new TempDir())
            {
                string path = Path.Combine(dir.Path, "sub", "settings.json");
                Assert.Null(Settings.Load(path).PenguDir);

                new Settings { PenguDir = @"D:\Pengu Loader" }.Save(path);
                Assert.Equal(@"D:\Pengu Loader", Settings.Load(path).PenguDir);

                File.WriteAllText(path, "{ not json");
                Assert.Null(Settings.Load(path).PenguDir);
            }
        }

        [Fact]
        public void GuideDoneRoundTrips()
        {
            using (var dir = new TempDir())
            {
                string path = Path.Combine(dir.Path, "settings.json");
                File.WriteAllText(path, "{\"autoUpdate\":true}");
                Assert.Null(Settings.Load(path).GuideDone);

                new Settings { AutoUpdate = true, GuideDone = true }.Save(path);
                Assert.Contains("\"guideDone\":true", File.ReadAllText(path));
                Assert.True(Settings.Load(path).GuideDone);
            }
        }

        [Fact]
        public void AutoUpdate_MissingKey_IsNullAndCountsAsOn()
        {
            using (var dir = new TempDir())
            {
                string path = Path.Combine(dir.Path, "settings.json");
                File.WriteAllText(path, "{\"penguDir\":\"D:\\\\Pengu Loader\"}");
                Settings s = Settings.Load(path);
                Assert.Equal(@"D:\Pengu Loader", s.PenguDir);
                Assert.Null(s.AutoUpdate);
                Assert.True(s.AutoUpdateOn);
            }
        }

        [Fact]
        public void AutoUpdate_FalseRoundTripsAndCountsAsOff()
        {
            using (var dir = new TempDir())
            {
                string path = Path.Combine(dir.Path, "settings.json");
                new Settings { AutoUpdate = false }.Save(path);
                Settings s = Settings.Load(path);
                Assert.False(s.AutoUpdate);
                Assert.False(s.AutoUpdateOn);
                Assert.Contains("\"autoUpdate\":false", File.ReadAllText(path));
            }
        }
    }
}
