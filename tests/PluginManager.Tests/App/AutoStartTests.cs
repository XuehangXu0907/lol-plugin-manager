using System.IO;
using System.Linq;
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

        private class SlowStop : IBackgroundProcess
        {
            public int RunningChecksLeft;
            public int Stops;
            public bool IsRunning() { return RunningChecksLeft-- > 0; }
            public void Start() { }
            public void Stop() { Stops++; }
        }

        [Fact]
        public void StopAndWait_TrueOnceTheProcessIsGone()
        {
            var process = new SlowStop { RunningChecksLeft = 3 };
            var slept = new System.Collections.Generic.List<System.TimeSpan>();
            Assert.True(AutoStart.StopAndWait(process, System.TimeSpan.FromSeconds(10), slept.Add));
            Assert.Equal(1, process.Stops);
            Assert.Equal(3, slept.Count);
        }

        [Fact]
        public void StopAndWait_FalseAfterTheTimeout()
        {
            var process = new SlowStop { RunningChecksLeft = int.MaxValue };
            var slept = new System.Collections.Generic.List<System.TimeSpan>();
            Assert.False(AutoStart.StopAndWait(process, System.TimeSpan.FromSeconds(1), slept.Add));
            Assert.Equal(System.TimeSpan.FromSeconds(1), new System.TimeSpan(slept.Sum(t => t.Ticks)));
        }

        [Theory]
        [InlineData(false, false, true)]
        [InlineData(false, true, false)]
        [InlineData(true, false, false)]
        public void ShouldManage_NotUnderTestFlagsNorElevated(bool noSelfInstall, bool elevated, bool expected)
        {
            Assert.Equal(expected, AutoStart.ShouldManage(noSelfInstall, elevated));
        }

        // TOKEN_ELEVATION_TYPE: 1 Default (UAC off, or no admin rights), 2 Full (UAC elevated), 3 Limited.
        // Only a UAC-elevated window runs at a higher level than the background process would; with UAC off
        // everything runs at one level and automatic updates must still work.
        [Theory]
        [InlineData(1, false)]
        [InlineData(2, true)]
        [InlineData(3, false)]
        public void ElevatedMeansUacElevatedOnly(int elevationType, bool expected)
        {
            Assert.Equal(expected, AutoStart.IsUacElevated(elevationType));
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
