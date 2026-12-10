using System.Collections.Generic;
using PluginManager.Pengu;
using PluginManager.Platform;
using Xunit;

namespace PluginManager.Tests.Pengu
{
    public class ClientCheckTests
    {
        private const string Windows = @"C:\Windows";

        private static ModuleList Modules(params string[] paths)
        {
            return new ModuleList { Running = true, Readable = true, Paths = new List<string>(paths) };
        }

        [Fact]
        public void NotRunning()
        {
            Assert.Equal(ClientLoadState.NotRunning, ClientCheck.Classify(new ModuleList { Running = false }, Windows));
            Assert.Equal(ClientLoadState.NotRunning, ClientCheck.Classify(null, Windows));
        }

        [Fact]
        public void UnreadableModulesAreUnknown()
        {
            Assert.Equal(ClientLoadState.Unknown, ClientCheck.Classify(new ModuleList { Running = true, Readable = false }, Windows));
        }

        [Fact]
        public void CoreDllMeansLoaded()
        {
            Assert.Equal(ClientLoadState.Loaded,
                ClientCheck.Classify(Modules(@"C:\Riot Games\League of Legends\LeagueClientUx.exe", @"D:\Pengu Loader\CORE.DLL"), Windows));
        }

        [Fact]
        public void LeagueVersionDllMeansLoaded()
        {
            Assert.Equal(ClientLoadState.Loaded,
                ClientCheck.Classify(Modules(@"C:\Windows\System32\version.dll", @"C:\Riot Games\League of Legends\version.dll"), Windows));
        }

        [Fact]
        public void SystemVersionDllAloneIsNotLoaded()
        {
            Assert.Equal(ClientLoadState.NotLoaded,
                ClientCheck.Classify(Modules(@"C:\Riot Games\League of Legends\LeagueClientUx.exe", @"C:\Windows\System32\VERSION.dll"), Windows));
            Assert.Equal(ClientLoadState.NotLoaded,
                ClientCheck.Classify(Modules(@"c:\windows\SysWOW64\version.dll"), Windows + @"\"));
        }

        // A folder whose name only starts like the Windows folder is not inside it.
        [Fact]
        public void WindowsLookalikeFolderIsNotTheWindowsFolder()
        {
            Assert.Equal(ClientLoadState.Loaded, ClientCheck.Classify(Modules(@"C:\WindowsApps\League\version.dll"), Windows));
        }
    }
}
