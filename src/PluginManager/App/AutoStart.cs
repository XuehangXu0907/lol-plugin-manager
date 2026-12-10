using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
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
        public const string ShortcutName = AppInfo.ProductName + ".lnk";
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

        /// <summary>Never under test flags, and never from an elevated window: an elevated background process
        /// would hold mutexes a later normal window may not open.</summary>
        public static bool ShouldManage(bool noSelfInstall, bool elevated)
        {
            return !noSelfInstall && !elevated;
        }

        /// <summary>True for a window UAC elevated (TokenElevationTypeFull). With UAC off every process runs at
        /// one level (TokenElevationTypeDefault), so that does not count.</summary>
        public static bool IsUacElevated(int elevationType)
        {
            return elevationType == TokenElevationTypeFull;
        }

        public static bool IsElevated()
        {
            try
            {
                using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
                {
                    int type;
                    int length;
                    if (!GetTokenInformation(identity.Token, TokenElevationTypeClass, out type, sizeof(int), out length))
                        return false;
                    return IsUacElevated(type);
                }
            }
            catch (Exception ex)
            {
                Log.Error("Could not read the elevation type.", ex);
                return false;
            }
        }

        private const int TokenElevationTypeClass = 18;
        private const int TokenElevationTypeFull = 2;

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool GetTokenInformation(IntPtr token, int infoClass, out int info, int length, out int returnLength);

        /// <summary>Asks the background process to exit and waits until it is gone; false after the timeout.</summary>
        public static bool StopAndWait(IBackgroundProcess process, TimeSpan timeout, Action<TimeSpan> sleep)
        {
            TimeSpan step = TimeSpan.FromMilliseconds(200);
            TimeSpan waited = TimeSpan.Zero;
            process.Stop();
            while (process.IsRunning())
            {
                if (waited >= timeout) return false;
                sleep(step);
                waited += step;
            }
            return true;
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
        private readonly string _extraArguments;

        /// <param name="extraArguments">Added after --background; tests pass --pengu-dir and friends.</param>
        public WindowsBackgroundProcess(string exe, string extraArguments = "")
        {
            _exe = exe;
            _extraArguments = extraArguments ?? string.Empty;
        }

        public bool IsRunning()
        {
            Mutex existing;
            try
            {
                if (!Mutex.TryOpenExisting(BackgroundRunner.InstanceName, out existing)) return false;
            }
            catch (UnauthorizedAccessException)
            {
                // It exists but belongs to a process this one may not open.
                return true;
            }
            existing.Dispose();
            return true;
        }

        public void Start()
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = _exe,
                Arguments = (AutoStart.BackgroundArgument + " " + _extraArguments).Trim(),
                WorkingDirectory = Path.GetDirectoryName(_exe),
                UseShellExecute = false
            });
        }

        public void Stop()
        {
            EventWaitHandle stop;
            try
            {
                if (!EventWaitHandle.TryOpenExisting(BackgroundRunner.StopEventName, out stop)) return;
            }
            catch (UnauthorizedAccessException ex)
            {
                Log.Error("Could not ask the background process to stop.", ex);
                return;
            }
            using (stop) stop.Set();
        }
    }
}
