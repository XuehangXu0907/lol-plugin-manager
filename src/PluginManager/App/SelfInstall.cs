using System;
using System.IO;
using PluginManager.Platform;

namespace PluginManager.App
{
    public static class SelfInstall
    {
        public static string InstalledExePath()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs", AppInfo.InstallFolderName, AppInfo.ExeName);
        }

        public static bool ShouldInstall(string currentExe, string installedExe)
        {
            return !string.Equals(Path.GetFullPath(currentExe), Path.GetFullPath(installedExe), StringComparison.OrdinalIgnoreCase);
        }

        public static void Install(string currentExe, string installedExe, IShortcuts shortcuts,
            string shortcutName, string programsDir, string desktopDir)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(installedExe));
            try
            {
                File.Copy(currentExe, installedExe, true);
            }
            catch (Exception ex) when (File.Exists(installedExe) && (ex is IOException || ex is UnauthorizedAccessException))
            {
                // The installed copy is running (the background mode): a running exe can be renamed but not
                // overwritten. SelfUpdate.CleanupOld removes the .old file at the next start.
                string old = installedExe + ".old";
                if (File.Exists(old)) File.Delete(old);
                File.Move(installedExe, old);
                File.Copy(currentExe, installedExe, true);
            }
            Directory.CreateDirectory(programsDir);
            Directory.CreateDirectory(desktopDir);
            shortcuts.Create(Path.Combine(programsDir, shortcutName + ".lnk"), installedExe, AppInfo.ProductName);
            shortcuts.Create(Path.Combine(desktopDir, shortcutName + ".lnk"), installedExe, AppInfo.ProductName);
            shortcuts.RefreshIcon(installedExe);
        }
    }
}
