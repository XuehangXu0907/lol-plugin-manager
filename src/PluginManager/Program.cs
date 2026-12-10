using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using PluginManager.App;
using PluginManager.Core;
using PluginManager.Pengu;
using PluginManager.Platform;
using PluginManager.UI;

namespace PluginManager
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            Options options = Options.Parse(args);
            if (options.ElevatedSetupPath != null)
                return ElevatedHelper.Run(options, Settings.DataDir(), new WindowsProcesses(), new WindowsRegistry(), new AdminOnlyStaging());

            if (options.Background) return BackgroundMain(options);

            string dataDir = Settings.DataDir();
            Log.Init(dataDir);
            Log.Info(AppInfo.ProductName + " " + AppInfo.Version + " starting.");
            Strings.UseLanguage(Strings.LanguageFor(CultureInfo.CurrentUICulture));

            string self = Assembly.GetExecutingAssembly().Location;
            SelfUpdate.CleanupOld(self);
            if (!options.NoSelfInstall && TrySelfInstall(self, options)) return 0;

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => ReportCrash(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => ReportCrash(e.ExceptionObject as Exception);

            Application.Run(new MainForm(new Controller(AppServices.Real(options), options), options));
            return 0;
        }

        // First run from anywhere else: copy to the installed place, add shortcuts and continue from there.
        // Returns true when the installed copy was started and this process should exit.
        private static bool TrySelfInstall(string self, Options options)
        {
            string installed = SelfInstall.InstalledExePath();
            if (!SelfInstall.ShouldInstall(self, installed)) return false;

            // The installed copy may be running in the background mode: ask it to exit first. The relaunched
            // window starts the new one (EnsureAutoStart).
            if (File.Exists(installed) && !AutoStart.StopAndWait(new WindowsBackgroundProcess(installed), TimeSpan.FromSeconds(10), Thread.Sleep))
                Log.Info("The background process did not exit in time; installing beside it.");

            try
            {
                SelfInstall.Install(self, installed, new WindowsShortcuts(), AppInfo.ProductName,
                    Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
                Log.Info("Installed to " + installed);
            }
            catch (Exception ex)
            {
                // The installed copy may be running or locked: keep working from this exe.
                Log.Error("Self-install failed; continuing from " + self, ex);
                return false;
            }

            try
            {
                Relaunch.Start(installed, options.RawArgs);
                return true;
            }
            catch (Exception ex)
            {
                Log.Error("Could not start the installed copy; continuing from " + self, ex);
                return false;
            }
        }

        // Windowless: no self-install, no dialogs, its own log file. Exits when the window asks it to stop or
        // automatic updates are turned off; --once runs one check and exits (tests).
        private static int BackgroundMain(Options options)
        {
            Log.Init(Settings.DataDir(), "background.log");
            Log.Info(AppInfo.ProductName + " " + AppInfo.Version + " background mode starting" + (options.Once ? " (once)." : "."));
            AppDomain.CurrentDomain.UnhandledException += (s, e) => Log.Error("Background: unhandled exception.", e.ExceptionObject as Exception);
            try
            {
                var controller = new Controller(AppServices.Real(options), options);
                Func<BackgroundOutcome> check = () => RunCheck(controller);
                if (options.Once) return new BackgroundRunner(() => DateTime.UtcNow, t => true, () => true, check).Run(once: true);

                using (var instance = new Mutex(false, BackgroundRunner.InstanceName))
                {
                    // After a self-update the old process may still be finishing a check: wait for it.
                    if (!TakeMutex(instance, TimeSpan.FromSeconds(60)))
                    {
                        Log.Info("Background: another background process is running; exiting.");
                        return 0;
                    }
                    try
                    {
                        using (var stop = new EventWaitHandle(false, EventResetMode.AutoReset, BackgroundRunner.StopEventName))
                        {
                            return new BackgroundRunner(() => DateTime.UtcNow, t => stop.WaitOne(t),
                                () => Settings.Load(Settings.DefaultPath()).AutoUpdateOn, check).Run(once: false);
                        }
                    }
                    finally
                    {
                        instance.ReleaseMutex();
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error("Background mode failed.", ex);
                return 1;
            }
        }

        private static bool TakeMutex(Mutex mutex, TimeSpan wait)
        {
            try
            {
                return mutex.WaitOne(wait);
            }
            catch (AbandonedMutexException)
            {
                return true;
            }
        }

        // Runs on the background mode's only thread, so the install lock is released by the thread that took it.
        private static BackgroundOutcome RunCheck(Controller controller)
        {
            using (InstallLock installLock = InstallLock.TryTake())
            {
                if (installLock == null)
                {
                    Log.Info("Background: the window is changing plugins; trying again in a minute.");
                    return BackgroundOutcome.Busy;
                }
                try
                {
                    BackgroundReport report = controller.UpdateInBackgroundAsync().GetAwaiter().GetResult();
                    if (!report.RetrySoon) return BackgroundOutcome.Done;
                    Log.Info("Background: trying again in " + BackgroundSchedule.RetryDelay.TotalMinutes + " minutes.");
                    return BackgroundOutcome.Retry;
                }
                catch (Exception ex)
                {
                    Log.Error("Background check failed; trying again in " + BackgroundSchedule.RetryDelay.TotalMinutes + " minutes.", ex);
                    return BackgroundOutcome.Retry;
                }
            }
        }

        private static void ReportCrash(Exception ex)
        {
            Log.Error("Unhandled exception.", ex);
            try
            {
                string message = Strings.Format("error.unexpected", ex == null ? string.Empty : ex.Message);
                if (Prompt.Ask(null, message, Strings.Get("open.log"))) Relaunch.OpenFolder(Settings.DataDir());
            }
            catch (Exception) { }
        }
    }
}
