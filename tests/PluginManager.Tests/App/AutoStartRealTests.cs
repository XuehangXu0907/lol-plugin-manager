using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using PluginManager.App;
using PluginManager.Platform;
using Xunit;

namespace PluginManager.Tests.App
{
    // The real path the window takes: WScript.Shell writes the shortcut from a thread-pool thread, the real exe
    // starts in --background mode (on a fake Pengu folder), IsRunning sees its mutex, and Disable stops it.
    // Only the shortcut folder is a temp folder instead of the real Startup folder.
    public class AutoStartRealTests
    {
        private static bool WaitFor(Func<bool> condition, TimeSpan timeout)
        {
            var clock = Stopwatch.StartNew();
            while (clock.Elapsed < timeout)
            {
                if (condition()) return true;
                Thread.Sleep(100);
            }
            return condition();
        }

        private static (string Target, string Arguments) ReadShortcut(string path)
        {
            dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            try
            {
                dynamic link = shell.CreateShortcut(path);
                try { return ((string)link.TargetPath, (string)link.Arguments); }
                finally { Marshal.FinalReleaseComObject(link); }
            }
            finally { Marshal.FinalReleaseComObject(shell); }
        }

        [Fact]
        public async Task RealShortcutAndBackgroundProcess_StartAndStop()
        {
            string exe = typeof(Controller).Assembly.Location;
            using (var dir = new TempDir())
            {
                string pengu = dir.Sub("pengu");
                File.WriteAllText(Path.Combine(pengu, "core.dll"), "");
                var process = new WindowsBackgroundProcess(exe,
                    "--pengu-dir \"" + pengu + "\" --release-dir \"" + dir.Sub("releases") + "\"");
                // A real background process of this user is running: leave it alone.
                if (process.IsRunning()) return;
                var autoStart = new AutoStart(new WindowsShortcuts(), Path.Combine(dir.Path, "Startup"), exe, process);
                try
                {
                    await Task.Run(() => autoStart.Enable());
                    var link = ReadShortcut(autoStart.ShortcutPath);
                    Assert.Equal(exe, link.Target, StringComparer.OrdinalIgnoreCase);
                    Assert.Equal("--background", link.Arguments);
                    Assert.True(WaitFor(process.IsRunning, TimeSpan.FromSeconds(15)), "the background process did not start");

                    await Task.Run(() => autoStart.Disable());
                    Assert.False(File.Exists(autoStart.ShortcutPath));
                    Assert.True(WaitFor(() => !process.IsRunning(), TimeSpan.FromSeconds(15)), "the background process did not stop");
                }
                finally
                {
                    AutoStart.StopAndWait(process, TimeSpan.FromSeconds(10), Thread.Sleep);
                }
            }
        }
    }
}
