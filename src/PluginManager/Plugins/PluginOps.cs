using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using PluginManager.Platform;

namespace PluginManager.Plugins
{
    /// <summary>File operations on the plugins folder. A failed operation leaves the old plugin as it was.</summary>
    public static class PluginOps
    {
        public static void InstallFromZip(string pluginsDir, string folder, IEnumerable<string> formerly, string zipPath)
        {
            try
            {
                Directory.CreateDirectory(pluginsDir);
                RecoverLeftovers(pluginsDir, folder);

                string target = Path.Combine(pluginsDir, folder);
                if (Directory.Exists(target) && Links.IsLink(target)) throw new LinkedPluginException(target);

                string unpack = Path.Combine(pluginsDir, "_" + folder + ".unpack");
                string fresh = Path.Combine(pluginsDir, "_" + folder + ".new");
                string old = Path.Combine(pluginsDir, "_" + folder + ".old");

                try
                {
                    Directory.CreateDirectory(unpack);
                    Extract(zipPath, unpack);
                    string inner = Path.Combine(unpack, folder);
                    if (!File.Exists(Path.Combine(inner, "index.js")))
                        throw new BadPluginZipException("missing " + folder + "/index.js");
                    Directory.Move(inner, fresh);
                    DeleteTree(unpack);
                }
                catch
                {
                    TryDeleteTree(unpack);
                    TryDeleteTree(fresh);
                    throw;
                }

                var former = new List<string>(formerly ?? new string[0]);
                string previous = null;
                if (Directory.Exists(target)) previous = target;
                else
                {
                    foreach (string f in former)
                    {
                        string p = Path.Combine(pluginsDir, f);
                        if (Directory.Exists(p) && !Links.IsLink(p) && PluginScanner.EntryFile(p) != null) { previous = p; break; }
                    }
                }
                bool wasOff = previous != null
                    && File.Exists(Path.Combine(previous, "index.js_"))
                    && !File.Exists(Path.Combine(previous, "index.js"));

                bool movedOld = false;
                try
                {
                    if (Directory.Exists(target))
                    {
                        Directory.Move(target, old);
                        movedOld = true;
                    }
                    Directory.Move(fresh, target);
                }
                catch
                {
                    if (movedOld && !Directory.Exists(target)) TryMove(old, target);
                    TryDeleteTree(fresh);
                    throw;
                }
                // The new version is in place; a leftover old copy is harmless and is removed on the next run.
                TryDeleteTree(old);

                if (wasOff)
                    File.Move(Path.Combine(target, "index.js"), Path.Combine(target, "index.js_"));

                foreach (string f in former)
                {
                    string p = Path.Combine(pluginsDir, f);
                    if (Directory.Exists(p) && !Links.IsLink(p)) DeleteTree(p);
                }
            }
            catch (UnauthorizedAccessException ex) { throw Map(pluginsDir, ex); }
            catch (IOException ex) { throw Map(pluginsDir, ex); }
        }

        public static void SetEnabled(InstalledPlugin plugin, bool enabled)
        {
            if (plugin.Linked || Links.IsLink(plugin.Path)) throw new LinkedPluginException(plugin.Path);
            string parent = Path.GetDirectoryName(plugin.Path.TrimEnd('\\', '/'));
            try
            {
                string on, off;
                if (plugin.Kind == PluginKind.SingleFile)
                {
                    bool isOn = plugin.Path.EndsWith(".js", StringComparison.OrdinalIgnoreCase);
                    on = isOn ? plugin.Path : plugin.Path.Substring(0, plugin.Path.Length - 1);
                    off = on + "_";
                }
                else
                {
                    on = Path.Combine(plugin.Path, "index.js");
                    off = Path.Combine(plugin.Path, "index.js_");
                }
                if (enabled && !File.Exists(on) && File.Exists(off)) File.Move(off, on);
                else if (!enabled && File.Exists(on) && !File.Exists(off)) File.Move(on, off);
            }
            catch (UnauthorizedAccessException ex) { throw Map(parent, ex); }
            catch (IOException ex) { throw Map(parent, ex); }
        }

        public static void Remove(InstalledPlugin plugin, IRecycleBin bin)
        {
            if (plugin.Linked || Links.IsLink(plugin.Path)) throw new LinkedPluginException(plugin.Path);
            bin.Send(plugin.Path);
        }

        /// <summary>Finishes or undoes an interrupted update of one folder.</summary>
        public static void RecoverLeftovers(string pluginsDir, string folder)
        {
            string target = Path.Combine(pluginsDir, folder);
            string old = Path.Combine(pluginsDir, "_" + folder + ".old");
            if (Directory.Exists(old) && !Directory.Exists(target)) Directory.Move(old, target);
            DeleteTree(Path.Combine(pluginsDir, "_" + folder + ".new"));
            DeleteTree(Path.Combine(pluginsDir, "_" + folder + ".unpack"));
            DeleteTree(old);
        }

        public static bool CanWrite(string dir)
        {
            try
            {
                string probe = Path.Combine(dir, "_plm-probe.tmp");
                File.WriteAllText(probe, "");
                File.Delete(probe);
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException)
            {
                return false;
            }
        }

        private static Exception Map(string pluginsDir, Exception inner)
        {
            if (CanWrite(pluginsDir)) return new PluginBusyException(pluginsDir, inner);
            return new PluginAccessDeniedException(pluginsDir, inner);
        }

        /// <summary>Extracts every entry, refusing any that would land outside the destination.</summary>
        private static void Extract(string zipPath, string destination)
        {
            string root = Path.GetFullPath(destination).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
            ZipArchive zip;
            try { zip = ZipFile.OpenRead(zipPath); }
            catch (InvalidDataException ex) { throw new BadPluginZipException("not a valid zip: " + ex.Message); }
            using (zip)
            {
                foreach (ZipArchiveEntry entry in zip.Entries)
                {
                    string full;
                    try { full = Path.GetFullPath(Path.Combine(destination, entry.FullName)); }
                    catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException)
                    {
                        throw new BadPluginZipException("invalid entry name: " + entry.FullName);
                    }
                    bool isDir = entry.FullName.EndsWith("/", StringComparison.Ordinal) || entry.FullName.EndsWith("\\", StringComparison.Ordinal);
                    if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                        throw new BadPluginZipException("entry escapes the plugin folder: " + entry.FullName);
                    if (isDir) { Directory.CreateDirectory(full); continue; }
                    Directory.CreateDirectory(Path.GetDirectoryName(full));
                    try { entry.ExtractToFile(full, true); }
                    catch (InvalidDataException ex) { throw new BadPluginZipException("damaged zip entry: " + entry.FullName + " (" + ex.Message + ")"); }
                }
            }
        }

        /// <summary>Deletes a folder tree. Links are removed without touching their targets; read-only files are cleared first.</summary>
        private static void DeleteTree(string path)
        {
            if (!Directory.Exists(path)) return;
            if (Links.IsLink(path)) { Directory.Delete(path, false); return; }
            foreach (string file in Directory.GetFiles(path))
            {
                File.SetAttributes(file, FileAttributes.Normal);
                File.Delete(file);
            }
            foreach (string sub in Directory.GetDirectories(path))
            {
                if (Links.IsLink(sub)) Directory.Delete(sub, false);
                else DeleteTree(sub);
            }
            Directory.Delete(path, false);
        }

        private static void TryDeleteTree(string path)
        {
            try { DeleteTree(path); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }

        private static void TryMove(string from, string to)
        {
            try { Directory.Move(from, to); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}
