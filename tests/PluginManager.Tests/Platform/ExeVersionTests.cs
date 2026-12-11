using System.IO;
using PluginManager.Platform;
using Xunit;

namespace PluginManager.Tests.Platform
{
    public class ExeVersionTests
    {
        [Fact]
        public void ExeVersion_ReadsThisAssembly()
        {
            Assert.Equal(AppInfo.Version, ExeVersion.Read(typeof(AppInfo).Assembly.Location));
        }

        [Fact]
        public void ExeVersion_MissingOrTextFile_IsNull()
        {
            using (var dir = new TempDir())
            {
                dir.Write("App.exe", "0.2.0");
                Assert.Null(ExeVersion.Read(Path.Combine(dir.Path, "App.exe")));
                Assert.Null(ExeVersion.Read(Path.Combine(dir.Path, "Missing.exe")));
            }
        }
    }
}
