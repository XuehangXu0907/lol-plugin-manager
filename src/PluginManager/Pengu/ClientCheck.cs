using System;
using PluginManager.Platform;

namespace PluginManager.Pengu
{
    /// <summary>Whether the running League client loaded Pengu Loader; Unknown when its modules cannot be read.</summary>
    public enum ClientLoadState { NotRunning, Loaded, NotLoaded, Unknown }

    /// <summary>Reads Pengu Loader's presence from the client's module list, as tools/pengu-check.cmd does.</summary>
    public static class ClientCheck
    {
        /// <summary>
        /// Loaded when a module is core.dll (Pengu's file), or a version.dll outside the Windows folder (Pengu's symlink
        /// mode links League's version.dll to core.dll). File names compare case-insensitively.
        /// </summary>
        public static ClientLoadState Classify(ModuleList modules, string windowsDir)
        {
            if (modules == null || !modules.Running) return ClientLoadState.NotRunning;
            if (!modules.Readable) return ClientLoadState.Unknown;
            string windows = string.IsNullOrEmpty(windowsDir) ? null : windowsDir.TrimEnd('\\', '/') + "\\";
            foreach (string path in modules.Paths)
            {
                if (string.IsNullOrEmpty(path)) continue;
                string name = FileName(path);
                if (string.Equals(name, "core.dll", StringComparison.OrdinalIgnoreCase)) return ClientLoadState.Loaded;
                if (string.Equals(name, "version.dll", StringComparison.OrdinalIgnoreCase)
                    && (windows == null || !path.StartsWith(windows, StringComparison.OrdinalIgnoreCase)))
                    return ClientLoadState.Loaded;
            }
            return ClientLoadState.NotLoaded;
        }

        private static string FileName(string path)
        {
            int slash = Math.Max(path.LastIndexOf('\\'), path.LastIndexOf('/'));
            return slash < 0 ? path : path.Substring(slash + 1);
        }
    }
}
