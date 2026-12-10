using System;
using System.Runtime.InteropServices;

namespace PluginManager.Platform
{
    public interface IShortcuts
    {
        void Create(string linkPath, string targetPath, string description, string arguments = "");

        /// <summary>The shortcut's target path, or null when it cannot be read.</summary>
        string ReadTarget(string linkPath);

        /// <summary>Tells the shell that the exe at <paramref name="targetPath"/> changed, so Explorer reads its icon
        /// again instead of showing a cached one (1.0.0's exe had none). Never throws.</summary>
        void RefreshIcon(string targetPath);
    }

    public sealed class WindowsShortcuts : IShortcuts
    {
        private const int ShcneUpdateItem = 0x00002000;
        private const int ShcneAssocChanged = 0x08000000;
        private const uint ShcnfIdList = 0x0000;
        private const uint ShcnfPathW = 0x0005;

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern void SHChangeNotify(int eventId, uint flags, string item1, IntPtr item2);

        public void RefreshIcon(string targetPath)
        {
            try
            {
                SHChangeNotify(ShcneUpdateItem, ShcnfPathW, targetPath, IntPtr.Zero);
                // Invalidates the shell's icon cache, as installers do after replacing an exe's icon.
                SHChangeNotify(ShcneAssocChanged, ShcnfIdList, null, IntPtr.Zero);
            }
            catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException)
            {
                PluginManager.App.Log.Error("Could not ask the shell to refresh the icon.", ex);
            }
        }

        public void Create(string linkPath, string targetPath, string description, string arguments = "")
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            dynamic shell = Activator.CreateInstance(shellType);
            try
            {
                dynamic link = shell.CreateShortcut(linkPath);
                try
                {
                    link.TargetPath = targetPath;
                    link.Arguments = arguments ?? string.Empty;
                    link.WorkingDirectory = System.IO.Path.GetDirectoryName(targetPath);
                    link.Description = description;
                    link.IconLocation = targetPath + ",0";
                    link.Save();
                }
                finally { Marshal.FinalReleaseComObject(link); }
            }
            finally { Marshal.FinalReleaseComObject(shell); }
        }

        public string ReadTarget(string linkPath)
        {
            try
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                dynamic shell = Activator.CreateInstance(shellType);
                try
                {
                    dynamic link = shell.CreateShortcut(linkPath);
                    try
                    {
                        string target = link.TargetPath;
                        return string.IsNullOrEmpty(target) ? null : target;
                    }
                    finally { Marshal.FinalReleaseComObject(link); }
                }
                finally { Marshal.FinalReleaseComObject(shell); }
            }
            catch (Exception)
            {
                // COM, IO or a broken shortcut: treat as unreadable, and so as not ours.
                return null;
            }
        }
    }
}
