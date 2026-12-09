using System.IO;
using System.IO.Compression;
using System.Text;

namespace PluginManager.Tests
{
    public static class ZipFixture
    {
        /// <summary>Zip holding folder/index.js (with a VERSION line) plus extra files under folder/.</summary>
        public static string MakePluginZip(string dir, string zipName, string folder, string version,
            params (string path, string content)[] extra)
        {
            var entries = new System.Collections.Generic.List<(string, string)>
            {
                (folder + "/index.js", "export const VERSION = '" + version + "'")
            };
            foreach (var e in extra) entries.Add((folder + "/" + e.path, e.content));
            return MakeRawZip(dir, zipName, entries.ToArray());
        }

        public static string MakeRawZip(string dir, string zipName, params (string entry, string content)[] entries)
        {
            Directory.CreateDirectory(dir);
            string zipPath = Path.Combine(dir, zipName);
            if (File.Exists(zipPath)) File.Delete(zipPath);
            using (var fs = new FileStream(zipPath, FileMode.Create))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                foreach (var e in entries)
                {
                    ZipArchiveEntry entry = zip.CreateEntry(e.entry);
                    using (var w = new StreamWriter(entry.Open(), new UTF8Encoding(false))) w.Write(e.content);
                }
            }
            return zipPath;
        }
    }
}
