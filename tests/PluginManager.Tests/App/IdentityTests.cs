using System.Diagnostics;
using PluginManager.App;
using Xunit;

namespace PluginManager.Tests.App
{
    public class IdentityTests
    {
        [Fact]
        public void AssemblyIsNamedLeagueforge()
        {
            Assert.Equal("Leagueforge", typeof(Controller).Assembly.GetName().Name);
        }

        [Fact]
        public void FileVersionInfoShowsLeagueforge()
        {
            FileVersionInfo info = FileVersionInfo.GetVersionInfo(typeof(Controller).Assembly.Location);
            Assert.Equal("Leagueforge", info.ProductName);
            Assert.Equal("Leagueforge", info.FileDescription);
        }
    }
}
