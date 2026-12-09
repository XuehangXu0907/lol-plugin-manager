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
        // Exit codes of the elevated helper: 0 = Pengu Loader installed and on, 1 = a step failed, 2 = no result could be written.
        private const int HelperOk = 0;
        private const int HelperFailed = 1;
        private const int HelperNoResult = 2;

        [STAThread]
        private static int Main(string[] args)
        {
            Options options = Options.Parse(args);
            if (options.ElevatedSetupPath != null) return RunElevatedHelper(options);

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

        // Runs with administrator rights, without a window: the result goes to a file the normal-rights manager reads.
        private static int RunElevatedHelper(Options options)
        {
            string dataDir = Settings.DataDir();
            try { Directory.CreateDirectory(dataDir); } catch (Exception) { }
            Log.Init(dataDir);
            Log.Info("Elevated Pengu setup helper starting.");

            PenguSetupResult result = PenguSetup.RunHelper(options.ElevatedSetupPath, dataDir,
                new WindowsProcesses(), new WindowsRegistry(), Log.Info);

            try
            {
                if (string.IsNullOrEmpty(options.ResultPath)) return HelperNoResult;
                Directory.CreateDirectory(Path.GetDirectoryName(options.ResultPath));
                File.WriteAllText(options.ResultPath, Json.Write(result), new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                Log.Error("Could not write the helper result.", ex);
                return HelperNoResult;
            }
            return result.Ok ? HelperOk : HelperFailed;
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
