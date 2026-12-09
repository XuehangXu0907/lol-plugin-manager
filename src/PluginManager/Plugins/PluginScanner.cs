using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using PluginManager.Platform;

namespace PluginManager.Plugins
{
    /// <summary>Lists plugins the way Pengu Loader 1.1.6 does.</summary>
    public static class PluginScanner
    {
        private static readonly Regex VersionPattern =
            new Regex(@"export\s+const\s+VERSION\s*=\s*['""](\d+\.\d+\.\d+)['""]", RegexOptions.Compiled);

        public static List<InstalledPlugin> Scan(string pluginsDir)
        {
            var result = new List<InstalledPlugin>();
            if (!Directory.Exists(pluginsDir)) return result;

            foreach (string dir in Directory.GetDirectories(pluginsDir))
            {
                string name = System.IO.Path.GetFileName(dir);
                if (Ignored(name)) continue;
                if (name.StartsWith("@", StringComparison.Ordinal))
                {
                    bool parentLinked = Links.IsLink(dir);
                    foreach (string sub in Directory.GetDirectories(dir))
                    {
                        string subName = System.IO.Path.GetFileName(sub);
                        if (Ignored(subName)) continue;
                        AddFolder(result, sub, name + "/" + subName, PluginKind.Namespaced, parentLinked);
                    }
                }
                else
                {
                    AddFolder(result, dir, name, PluginKind.Folder, false);
                }
            }

            foreach (string file in Directory.GetFiles(pluginsDir))
            {
                string name = System.IO.Path.GetFileName(file);
                if (Ignored(name)) continue;
                bool enabled = name.EndsWith(".js", StringComparison.OrdinalIgnoreCase);
                if (!enabled && !name.EndsWith(".js_", StringComparison.OrdinalIgnoreCase)) continue;
                result.Add(new InstalledPlugin
                {
                    Name = enabled ? name : name.Substring(0, name.Length - 1),
                    Path = file,
                    Kind = PluginKind.SingleFile,
                    Enabled = enabled,
                    Linked = Links.IsLink(file),
                    Version = ReadVersion(file)
                });
            }

            return result.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        /// <summary>Returns index.js, else index.js_, else null.</summary>
        public static string EntryFile(string folder)
        {
            string on = System.IO.Path.Combine(folder, "index.js");
            if (File.Exists(on)) return on;
            string off = System.IO.Path.Combine(folder, "index.js_");
            return File.Exists(off) ? off : null;
        }

        public static string ReadVersion(string entryFile)
        {
            try
            {
                Match m = VersionPattern.Match(File.ReadAllText(entryFile));
                return m.Success ? m.Groups[1].Value : null;
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        private static bool Ignored(string name)
        {
            return name.StartsWith(".", StringComparison.Ordinal) || name.StartsWith("_", StringComparison.Ordinal);
        }

        private static void AddFolder(List<InstalledPlugin> result, string dir, string name, PluginKind kind, bool parentLinked)
        {
            string entry = EntryFile(dir);
            if (entry == null) return;
            result.Add(new InstalledPlugin
            {
                Name = name,
                Path = dir,
                Kind = kind,
                Enabled = entry.EndsWith("index.js", StringComparison.Ordinal),
                Linked = parentLinked || Links.IsLink(dir),
                Version = ReadVersion(entry)
            });
        }
    }
}
