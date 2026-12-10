using System;
using System.Runtime.InteropServices;

namespace PluginManager.Platform
{
    public interface IShortcuts
    {
        void Create(string linkPath, string targetPath, string description, string arguments = "");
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
    }
}
