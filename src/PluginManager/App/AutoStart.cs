using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using PluginManager.Platform;

namespace PluginManager.App
{
    /// <summary>The running background process, seen from the window.</summary>
    public interface IBackgroundProcess
    {
        bool IsRunning();
        void Start();
        void Stop();
    }

    /// <summary>Automatic updates on or off: a shortcut in the user's Startup folder starts the background mode at
    /// sign-in, and the window starts or stops the one running now.</summary>
    public class AutoStart
    {
        /// <summary>ASCII on purpose: a Chinese .lnk name was saved through the ANSI code page on a friend's PC.</summary>
        public const string ShortcutName = "LoL Plugin Manager.lnk";
        public const string BackgroundArgument = "--background";

        private readonly IShortcuts _shortcuts;
        private readonly string _startupDir;
        private readonly string _exePath;
        private readonly IBackgroundProcess _process;

        public AutoStart(IShortcuts shortcuts, string startupDir, string exePath, IBackgroundProcess process)
        {
            _shortcuts = shortcuts;
            _startupDir = startupDir;
            _exePath = exePath;
            _process = process;
        }

        /// <summary>The real one: the installed exe when it exists, else this exe.</summary>
        public static AutoStart ForThisUser()
        {
            string installed = SelfInstall.InstalledExePath();
            string exe = File.Exists(installed) ? installed : System.Reflection.Assembly.GetExecutingAssembly().Location;
            return new AutoStart(new WindowsShortcuts(), Environment.GetFolderPath(Environment.SpecialFolder.Startup), exe,
                new WindowsBackgroundProcess(exe));
        }

        public string ShortcutPath
        {
            get { return Path.Combine(_startupDir, ShortcutName); }
        }

        /// <summary>Writes (or refreshes) the Startup shortcut and starts the background process if none runs.</summary>
        public void Enable()
        {
            Directory.CreateDirectory(_startupDir);
            _shortcuts.Create(ShortcutPath, _exePath, AppInfo.ProductName, BackgroundArgument);
            if (!_process.IsRunning()) _process.Start();
        }

        public void Disable()
        {
            if (File.Exists(ShortcutPath)) File.Delete(ShortcutPath);
            _process.Stop();
        }

        /// <summary>After a self-update: the running process still has the old code.</summary>
        public void Restart()
        {
            _process.Stop();
            _process.Start();
        }
    }

    public sealed class WindowsBackgroundProcess : IBackgroundProcess
    {
        private readonly string _exe;

        public WindowsBackgroundProcess(string exe)
        {
            _exe = exe;
        }

        public bool IsRunning()
        {
            Mutex existing;
            if (!Mutex.TryOpenExisting(BackgroundRunner.InstanceName, out existing)) return false;
            existing.Dispose();
            return true;
        }

        public void Start()
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = _exe,
                Arguments = AutoStart.BackgroundArgument,
                WorkingDirectory = Path.GetDirectoryName(_exe),
                UseShellExecute = false
            });
        }

        public void Stop()
        {
            EventWaitHandle stop;
            if (!EventWaitHandle.TryOpenExisting(BackgroundRunner.StopEventName, out stop)) return;
            using (stop) stop.Set();
        }
    }
}
