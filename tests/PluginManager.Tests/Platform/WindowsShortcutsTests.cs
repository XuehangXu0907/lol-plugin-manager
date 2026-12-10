using System.IO;
using PluginManager.App;
using PluginManager.Platform;
using Xunit;

namespace PluginManager.Tests.Platform
{
    public class WindowsShortcutsTests
    {
        [Fact]
        public void ReadTargetReturnsWhatCreateWrote()
        {
            using (var dir = new TempDir())
            {
                string target = Path.Combine(dir.Path, "Programs", "PluginManager.exe");
                dir.Write(@"Programs\PluginManager.exe", "exe");
                // The name the app writes. WScript.Shell saves through the ANSI code page, so a Chinese name only
                // works on a Chinese system (an English one saves "????.lnk" and fails, as on a friend's PC and
                // the GitHub build machine); that is why the shortcuts are named Leagueforge.
                string link = Path.Combine(dir.Path, AutoStart.ShortcutName);
                var shortcuts = new WindowsShortcuts();
                shortcuts.Create(link, target, "test");
                Assert.Equal(target, shortcuts.ReadTarget(link), ignoreCase: true);
            }
        }

        [Fact]
        public void ReadTargetOfABrokenFileIsNull()
        {
            using (var dir = new TempDir())
            {
                dir.Write("broken.lnk", "not a shortcut");
                Assert.Null(new WindowsShortcuts().ReadTarget(Path.Combine(dir.Path, "broken.lnk")));
            }
        }
    }
}
