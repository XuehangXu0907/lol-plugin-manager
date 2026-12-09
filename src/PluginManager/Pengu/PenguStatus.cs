using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using PluginManager.Platform;

namespace PluginManager.Pengu
{
    public static class PenguStatus
    {
        public const string IfeoKey = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\LeagueClientUx.exe";

        public static string ExpectedDebugger(string dir)
        {
            return "rundll32 \"" + dir + "\\core.dll\", #6000";
        }

        public static Dictionary<string, string> ReadConfig(string dir)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string path = Path.Combine(dir, "config");
            if (!File.Exists(path)) return result;
            foreach (string raw in File.ReadAllLines(path))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == ';' || line[0] == '#') continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                result[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
            }
            return result;
        }

        public static PenguInfo Read(string dir, IRegistry registry, Func<string, string> finalPath = null)
        {
            finalPath = finalPath ?? Links.FinalPath;
            var config = ReadConfig(dir);
            string symlink;
            bool symlinkMode = config.TryGetValue("UseSymlink", out symlink) &&
                (symlink.Equals("true", StringComparison.OrdinalIgnoreCase) || symlink == "1");
            string debugger = registry.GetString(Hive.LocalMachine, IfeoKey, "Debugger");

            bool activated;
            if (symlinkMode)
            {
                string league;
                string target = config.TryGetValue("LeaguePath", out league) && league.Length > 0
                    ? finalPath(Path.Combine(league, "version.dll")) : null;
                activated = target != null &&
                    string.Equals(target, Path.Combine(dir, "core.dll"), StringComparison.OrdinalIgnoreCase);
            }
            else
            {
                activated = debugger != null &&
                    string.Equals(debugger.Trim(), ExpectedDebugger(dir), StringComparison.OrdinalIgnoreCase);
            }

            return new PenguInfo
            {
                Dir = dir,
                Version = ReadVersion(dir),
                Activated = activated,
                SymlinkMode = symlinkMode,
                DebuggerValue = debugger
            };
        }

        private static string ReadVersion(string dir)
        {
            string versionFile = Path.Combine(dir, "version");
            if (File.Exists(versionFile))
            {
                string[] lines = File.ReadAllLines(versionFile);
                if (lines.Length > 0)
                {
                    string first = lines[0].Trim();
                    int plus = first.IndexOf('+');
                    if (plus >= 0) first = first.Substring(0, plus);
                    if (first.Length > 0) return first;
                }
            }
            string exe = Path.Combine(dir, "Pengu Loader.exe");
            if (File.Exists(exe))
            {
                FileVersionInfo v = FileVersionInfo.GetVersionInfo(exe);
                return v.FileMajorPart + "." + v.FileMinorPart + "." + v.FileBuildPart;
            }
            return null;
        }
    }
}
