using System;
using System.Collections.Generic;
using System.IO;
using PluginManager.Platform;

namespace PluginManager.Pengu
{
    public class PenguLocator
    {
        private const string UninstallTail = @"Microsoft\Windows\CurrentVersion\Uninstall";
        private const string DebuggerPrefix = "rundll32";
        private const string CoreSuffix = "\\core.dll\"";

        private readonly IRegistry _registry;
        private readonly IProcesses _processes;
        private readonly IList<string> _usualDirs;

        public PenguLocator(IRegistry registry, IProcesses processes, IList<string> usualDirs)
        {
            _registry = registry;
            _processes = processes;
            _usualDirs = usualDirs;
        }

        public static IList<string> DefaultUsualDirs()
        {
            var list = new List<string>();
            AddIfSet(list, Environment.GetEnvironmentVariable("ProgramFiles"));
            AddIfSet(list, Environment.GetEnvironmentVariable("ProgramFiles(x86)"));
            string local = Environment.GetEnvironmentVariable("LOCALAPPDATA");
            if (!string.IsNullOrEmpty(local)) list.Add(Path.Combine(local, "Programs", "Pengu Loader"));
            list.Add(@"C:\Pengu Loader");
            list.Add(@"D:\Pengu Loader");
            list.Add(@"E:\Pengu Loader");
            return list;
        }

        private static void AddIfSet(List<string> list, string root)
        {
            if (!string.IsNullOrEmpty(root)) list.Add(Path.Combine(root, "Pengu Loader"));
        }

        public static bool IsPenguDir(string dir)
        {
            if (string.IsNullOrEmpty(dir)) return false;
            try
            {
                return File.Exists(Path.Combine(dir, "core.dll")) || File.Exists(Path.Combine(dir, "Pengu Loader.exe"));
            }
            catch (ArgumentException) { return false; }
        }

        /// <summary>Extracts the folder from a value like: rundll32 "D:\Pengu Loader\core.dll", #6000. Null if it does not match.</summary>
        public static string DirFromDebugger(string debuggerValue)
        {
            if (debuggerValue == null) return null;
            string v = debuggerValue.Trim();
            if (!v.StartsWith(DebuggerPrefix + " \"", StringComparison.OrdinalIgnoreCase)) return null;
            int start = DebuggerPrefix.Length + 2;
            int end = v.IndexOf(CoreSuffix, start, StringComparison.OrdinalIgnoreCase);
            if (end <= start) return null;
            return Clean(v.Substring(start, end - start));
        }

        public string Find(string savedDir)
        {
            foreach (string candidate in Candidates(savedDir))
            {
                string dir = Clean(candidate);
                if (IsPenguDir(dir)) return dir;
            }
            return null;
        }

        private IEnumerable<string> Candidates(string savedDir)
        {
            yield return DirFromDebugger(_registry.GetString(Hive.LocalMachine, PenguStatus.IfeoKey, "Debugger"));

            var roots = new[]
            {
                new KeyValuePair<Hive, string>(Hive.LocalMachine, @"SOFTWARE\" + UninstallTail),
                new KeyValuePair<Hive, string>(Hive.LocalMachine, @"SOFTWARE\WOW6432Node\" + UninstallTail),
                new KeyValuePair<Hive, string>(Hive.CurrentUser, @"SOFTWARE\" + UninstallTail)
            };
            foreach (var root in roots)
            {
                foreach (string sub in _registry.GetSubKeyNames(root.Key, root.Value))
                {
                    string key = root.Value + "\\" + sub;
                    string name = _registry.GetString(root.Key, key, "DisplayName");
                    if (name != null && name.StartsWith("Pengu Loader", StringComparison.OrdinalIgnoreCase))
                        yield return _registry.GetString(root.Key, key, "InstallLocation");
                }
            }

            string exe = _processes.MainModulePath("Pengu Loader");
            if (!string.IsNullOrEmpty(exe))
            {
                string folder = null;
                try { folder = Path.GetDirectoryName(exe); } catch (ArgumentException) { }
                yield return folder;
            }

            foreach (string dir in _usualDirs) yield return dir;
            yield return savedDir;
        }

        private static string Clean(string dir)
        {
            if (string.IsNullOrWhiteSpace(dir)) return null;
            dir = dir.Trim().Trim('"');
            if (dir.Length > 3) dir = dir.TrimEnd('\\', '/');
            return dir.Length == 0 ? null : dir;
        }
    }
}
