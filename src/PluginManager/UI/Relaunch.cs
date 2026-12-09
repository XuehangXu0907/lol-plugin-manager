using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

namespace PluginManager.UI
{
    /// <summary>Starts the manager's own exe again (after self-install, a self-update, or as administrator).</summary>
    public static class Relaunch
    {
        /// <summary>Rebuilds a command line from the original arguments, quoting those that need it.</summary>
        public static string Arguments(string[] args)
        {
            return args == null ? string.Empty : string.Join(" ", args.Select(Quote));
        }

        private static string Quote(string arg)
        {
            if (arg.Length > 0 && arg.IndexOfAny(new[] { ' ', '\t', '"' }) < 0) return arg;

            // Standard Windows rules: backslashes before a quote are doubled, the quote is escaped.
            var sb = new StringBuilder("\"");
            int backslashes = 0;
            foreach (char c in arg)
            {
                if (c == '\\')
                {
                    backslashes++;
                    continue;
                }
                if (c == '"') sb.Append('\\', backslashes * 2 + 1);
                else sb.Append('\\', backslashes);
                backslashes = 0;
                sb.Append(c);
            }
            sb.Append('\\', backslashes * 2);
            return sb.Append('"').ToString();
        }

        /// <summary>Starts exe with args; throws Win32Exception when it cannot start (or the administrator prompt is declined).</summary>
        /// <param name="ownerWindow">Owns the administrator prompt, so it opens in front of the app.</param>
        public static void Start(string exe, string[] args, bool asAdministrator = false, IntPtr ownerWindow = default(IntPtr))
        {
            var info = new ProcessStartInfo
            {
                FileName = exe,
                Arguments = Arguments(args),
                WorkingDirectory = Path.GetDirectoryName(exe),
                UseShellExecute = true
            };
            if (asAdministrator)
            {
                info.Verb = "runas";
                if (ownerWindow != IntPtr.Zero)
                {
                    info.ErrorDialog = true;
                    info.ErrorDialogParentHandle = ownerWindow;
                }
            }
            Process.Start(info);
        }

        /// <summary>Opens a folder in Explorer; never throws.</summary>
        public static void OpenFolder(string folder)
        {
            try
            {
                Directory.CreateDirectory(folder);
                Process.Start(new ProcessStartInfo { FileName = folder, UseShellExecute = true });
            }
            catch (Win32Exception) { }
            catch (IOException) { }
            catch (System.UnauthorizedAccessException) { }
        }
    }
}
