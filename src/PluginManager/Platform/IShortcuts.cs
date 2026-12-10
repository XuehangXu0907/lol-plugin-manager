using System;
using System.Runtime.InteropServices;

namespace PluginManager.Platform
{
    public interface IShortcuts
    {
        void Create(string linkPath, string targetPath, string description, string arguments = "");

        /// <summary>The shortcut's target path, or null when it cannot be read.</summary>
        string ReadTarget(string linkPath);
    }

    public sealed class WindowsShortcuts : IShortcuts
    {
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
