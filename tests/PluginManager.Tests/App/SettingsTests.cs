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
    }
}
