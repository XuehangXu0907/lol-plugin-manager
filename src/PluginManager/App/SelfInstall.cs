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
                "Programs", AppInfo.ProductName, AppInfo.ExeName);
        }

        public static bool ShouldInstall(string currentExe, string installedExe)
        {
            return !string.Equals(Path.GetFullPath(currentExe), Path.GetFullPath(installedExe), StringComparison.OrdinalIgnoreCase);
        }

        public static void Install(string currentExe, string installedExe, IShortcuts shortcuts,
            string shortcutName, string programsDir, string desktopDir)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(installedExe));
            File.Copy(currentExe, installedExe, true);
            Directory.CreateDirectory(programsDir);
            Directory.CreateDirectory(desktopDir);
            shortcuts.Create(Path.Combine(programsDir, shortcutName + ".lnk"), installedExe, AppInfo.ProductName);
            shortcuts.Create(Path.Combine(desktopDir, shortcutName + ".lnk"), installedExe, AppInfo.ProductName);
        }
    }
}
