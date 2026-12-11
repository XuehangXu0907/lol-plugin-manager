using System;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Threading.Tasks;
using System.Xml;
using PluginManager.App;
using PluginManager.Catalogs;
using PluginManager.Platform;

namespace PluginManager.Plugins
{
    /// <summary>
    /// Keeps a catalog plugin's data files (see <see cref="CatalogDataFile"/>) current in its folder: the Lobby Buddy plugin
    /// reads its champion win rates there, because inside the League client it cannot read a GitHub release itself.
    /// A file is replaced only by a download that is valid JSON of at most <see cref="MaxBytes"/>, and only when it
    /// changed; the swap goes through a temporary file next to it, so the plugin never reads half a file.
    /// </summary>
    public static class PluginData
    {
        public const int MaxBytes = 1024 * 1024;

        public enum Outcome { Written, Unchanged, Failed }

        /// <summary>Downloads every data file of <paramref name="entry"/> into <paramref name="folder"/>. Never throws:
        /// a failure is logged and keeps the old file.</summary>
        public static async Task<Outcome[]> RefreshAsync(IHttp http, string workDir, CatalogPlugin entry, string folder)
        {
            var outcomes = new Outcome[entry.DataOrEmpty.Count];
            for (int i = 0; i < outcomes.Length; i++)
                outcomes[i] = await RefreshOneAsync(http, workDir, entry.Id, entry.DataOrEmpty[i], folder).ConfigureAwait(false);
            return outcomes;
        }

        private static async Task<Outcome> RefreshOneAsync(IHttp http, string workDir, string id, CatalogDataFile data, string folder)
        {
            string download = Path.Combine(workDir, "data-" + Guid.NewGuid().ToString("N") + ".json");
            string name = id + "/" + data.File;
            try
            {
                Directory.CreateDirectory(workDir);
                await http.DownloadAsync(data.Url, download).ConfigureAwait(false);
                byte[] bytes = File.ReadAllBytes(download);
                string problem = Check(bytes);
                if (problem != null)
                {
                    Log.Info("Plugin data " + name + " not used: " + problem + ".");
                    return Outcome.Failed;
                }
                string target = Path.Combine(folder, data.File);
                if (File.Exists(target) && File.ReadAllBytes(target).SequenceEqual(bytes)) return Outcome.Unchanged;

                string temp = target + ".new";
                File.WriteAllBytes(temp, bytes);
                if (File.Exists(target)) File.Replace(temp, target, null);
                else File.Move(temp, target);
                Log.Info("Plugin data " + name + " updated (" + bytes.Length + " bytes).");
                return Outcome.Written;
            }
            catch (Exception ex) when (ex is HttpFailureException || ex is IOException || ex is UnauthorizedAccessException)
            {
                Log.Info("Plugin data " + name + " not updated: " + ex.Message);
                TryDelete(Path.Combine(folder, data.File + ".new"));
                return Outcome.Failed;
            }
            finally
            {
                TryDelete(download);
            }
        }

        /// <summary>Null when the bytes may be written, else why not. Any JSON value counts; the plugin checks the content.</summary>
        internal static string Check(byte[] bytes)
        {
            if (bytes.Length == 0) return "empty";
            if (bytes.Length > MaxBytes) return "larger than " + MaxBytes + " bytes";
            try
            {
                using (XmlDictionaryReader reader = JsonReaderWriterFactory.CreateJsonReader(bytes, XmlDictionaryReaderQuotas.Max))
                    while (reader.Read()) { }
                return null;
            }
            catch (XmlException)
            {
                return "not JSON";
            }
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
