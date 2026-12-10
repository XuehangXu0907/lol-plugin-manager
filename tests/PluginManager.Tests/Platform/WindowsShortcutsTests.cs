using System.IO;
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
                string link = Path.Combine(dir.Path, "插件管家.lnk");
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
