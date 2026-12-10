using System.IO;
using PluginManager.App;
using PluginManager.Tests.Fakes;
using Xunit;

namespace PluginManager.Tests.App
{
    public class AutoStartTests
    {
        private class Env : System.IDisposable
        {
            public TempDir Dir = new TempDir();
            public FakeShortcuts Shortcuts = new FakeShortcuts();
            public FakeBackgroundProcess Process = new FakeBackgroundProcess();
            public string StartupDir;
            public string Exe;
            public AutoStart AutoStart;

            public Env()
            {
                StartupDir = Path.Combine(Dir.Path, "Startup");
                Exe = Path.Combine(Dir.Path, "Programs", "PluginManager.exe");
                AutoStart = new AutoStart(Shortcuts, StartupDir, Exe, Process);
            }

            public void Dispose() { Dir.Dispose(); }
        }

        [Fact]
        public void Enable_WritesAsciiStartupShortcutWithBackgroundArgument_AndStarts()
        {
            using (var e = new Env())
            {
                e.AutoStart.Enable();
                string link = Path.Combine(e.StartupDir, "LoL Plugin Manager.lnk");
                Assert.Equal(link, e.AutoStart.ShortcutPath);
                Assert.Equal((link, e.Exe), Assert.Single(e.Shortcuts.Created));
                Assert.Equal("--background", Assert.Single(e.Shortcuts.Arguments));
                Assert.True(Directory.Exists(e.StartupDir));
                Assert.Equal(new[] { "start" }, e.Process.Calls);
            }
        }

        [Fact]
        public void Enable_WhenAlreadyRunning_DoesNotStartASecondOne()
        {
            using (var e = new Env())
            {
                e.Process.Running = true;
                e.AutoStart.Enable();
                Assert.Empty(e.Process.Calls);
                Assert.Single(e.Shortcuts.Created);
            }
        }

        [Fact]
        public void Disable_DeletesTheShortcutAndStops()
        {
            using (var e = new Env())
            {
                Directory.CreateDirectory(e.StartupDir);
                File.WriteAllText(e.AutoStart.ShortcutPath, "lnk");
                e.Process.Running = true;
                e.AutoStart.Disable();
                Assert.False(File.Exists(e.AutoStart.ShortcutPath));
                Assert.Equal(new[] { "stop" }, e.Process.Calls);
            }
        }

        [Fact]
        public void Disable_WithoutShortcut_StillStops()
        {
            using (var e = new Env())
            {
                e.AutoStart.Disable();
                Assert.Equal(new[] { "stop" }, e.Process.Calls);
            }
        }

        [Fact]
        public void Restart_StopsThenStarts()
        {
            using (var e = new Env())
            {
                e.Process.Running = true;
                e.AutoStart.Restart();
                Assert.Equal(new[] { "stop", "start" }, e.Process.Calls);
            }
        }
    }
}
