using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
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

            string dataDir = Settings.DataDir();
            Log.Init(dataDir);
            Log.Info("LoL Plugin Manager " + AppInfo.Version + " starting.");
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

            try
            {
                SelfInstall.Install(self, installed, new WindowsShortcuts(), Strings.Get("title"),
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
