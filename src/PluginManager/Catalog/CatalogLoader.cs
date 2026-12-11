using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using PluginManager.App;
using PluginManager.Core;
using PluginManager.Platform;

namespace PluginManager.Catalogs
{
    public static class CatalogLoader
    {
        private const string ResourceName = "PluginManager.catalog.json";
        private static readonly Regex RepoPattern = new Regex(@"^[\w.-]+/[\w.-]+$");
        private static readonly Regex NamePattern = new Regex(@"^[A-Za-z0-9][A-Za-z0-9._-]*$");
        private static readonly Regex Sha256Pattern = new Regex("^[0-9a-fA-F]{64}$");
        // A data file is a plain .json name, never a script or a path, so it can only ever add data next to the plugin.
        private static readonly Regex AppAssetPattern = new Regex(@"^[A-Za-z0-9][A-Za-z0-9._-]*\.exe$", RegexOptions.IgnoreCase);
        // A plain folder name; spaces are allowed inside, never at either end (Windows drops trailing spaces and dots).
        private static readonly Regex AppFolderPattern = new Regex(@"^[A-Za-z0-9](?:[A-Za-z0-9 ._-]*[A-Za-z0-9])?$");
        private static readonly Regex DataFilePattern = new Regex(@"^[A-Za-z0-9][A-Za-z0-9._-]*\.json$", RegexOptions.IgnoreCase);

        public static Catalog Parse(string json)
        {
            Catalog catalog;
            try
            {
                catalog = Json.Parse<Catalog>(json);
            }
            catch (FormatException ex)
            {
                throw new CatalogException("Catalog is not valid JSON: " + ex.Message, ex);
            }
            if (catalog == null) throw new CatalogException("Catalog is empty.");
            if (catalog.Schema < 1) throw new CatalogException("Catalog schema is missing or below 1.");

            PenguPin pengu = catalog.Pengu;
            if (pengu == null) throw new CatalogException("Catalog has no pengu section.");
            SemVer ignored;
            if (!SemVer.TryParse(pengu.Version, out ignored))
                throw new CatalogException("pengu.version is not a version: " + pengu.Version);
            if (pengu.SetupUrl == null || !pengu.SetupUrl.StartsWith("https://", StringComparison.Ordinal))
                throw new CatalogException("pengu.setupUrl must start with https://.");
            if (pengu.Sha256 == null || !Sha256Pattern.IsMatch(pengu.Sha256))
                throw new CatalogException("pengu.sha256 must be 64 hex characters.");

            if (catalog.Plugins == null) catalog.Plugins = new List<CatalogPlugin>();
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (CatalogPlugin p in catalog.Plugins)
            {
                if (p == null || string.IsNullOrWhiteSpace(p.Id)) throw new CatalogException("A plugin has no id.");
                if (!ids.Add(p.Id)) throw new CatalogException("Duplicate plugin id: " + p.Id);
                if (p.Repo == null || !RepoPattern.IsMatch(p.Repo))
                    throw new CatalogException("Plugin " + p.Id + ": bad repo.");
                if (p.Asset == null || !p.Asset.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                    throw new CatalogException("Plugin " + p.Id + ": asset must end with .zip.");
                if (p.Folder == null || !NamePattern.IsMatch(p.Folder))
                    throw new CatalogException("Plugin " + p.Id + ": bad folder.");
                foreach (string old in p.FormerlyOrEmpty)
                    if (old == null || !NamePattern.IsMatch(old))
                        throw new CatalogException("Plugin " + p.Id + ": bad formerly entry.");
                var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (CatalogDataFile data in p.DataOrEmpty)
                {
                    if (data == null || data.File == null || !DataFilePattern.IsMatch(data.File) || !files.Add(data.File))
                        throw new CatalogException("Plugin " + p.Id + ": bad data file.");
                    if (data.Url == null || !data.Url.StartsWith("https://", StringComparison.Ordinal))
                        throw new CatalogException("Plugin " + p.Id + ": data url must start with https://.");
                }
            }
            catalog.Apps = ValidApps(catalog.Apps, ids);
            return catalog;
        }

        // A bad app entry costs only that app: unlike a bad plugin, it never sends the whole downloaded catalog back
        // to the built-in copy. ids holds the plugin ids; app ids join it.
        private static List<CatalogApp> ValidApps(List<CatalogApp> apps, HashSet<string> ids)
        {
            var valid = new List<CatalogApp>();
            if (apps == null) return valid;
            foreach (CatalogApp app in apps)
            {
                string problem = AppProblem(app, ids);
                if (problem != null)
                {
                    Log.Info("Catalog: app " + (app == null ? "(null)" : app.Id) + " dropped: " + problem);
                    continue;
                }
                ids.Add(app.Id);
                valid.Add(app);
            }
            return valid;
        }

        private static string AppProblem(CatalogApp app, HashSet<string> ids)
        {
            if (app == null || string.IsNullOrWhiteSpace(app.Id)) return "no id";
            if (ids.Contains(app.Id)) return "id already used";
            if (app.Repo == null || !RepoPattern.IsMatch(app.Repo)) return "bad repo";
            if (app.Asset == null || !AppAssetPattern.IsMatch(app.Asset)) return "asset must be a plain .exe name";
            if (app.Folder == null || !AppFolderPattern.IsMatch(app.Folder)) return "bad folder";
            return null;
        }

        public static Catalog LoadBuiltIn()
        {
            Assembly asm = typeof(CatalogLoader).Assembly;
            using (Stream stream = asm.GetManifestResourceStream(ResourceName))
            {
                if (stream == null) throw new CatalogException("Built-in catalog resource is missing.");
                using (var reader = new StreamReader(stream, Encoding.UTF8))
                    return Parse(reader.ReadToEnd());
            }
        }

        public static async Task<CatalogLoad> LoadAsync(IHttp http, string overridePath)
        {
            if (!string.IsNullOrEmpty(overridePath) && File.Exists(overridePath))
            {
                try
                {
                    return new CatalogLoad { Catalog = Parse(File.ReadAllText(overridePath, Encoding.UTF8)) };
                }
                catch (Exception ex) when (ex is CatalogException || ex is IOException || ex is UnauthorizedAccessException)
                {
                    return BuiltInWith("Catalog override failed: " + ex.Message, false);
                }
            }

            try
            {
                string json = await http.GetStringAsync(AppInfo.CatalogUrl).ConfigureAwait(false);
                // Read only the schema number first: a newer catalog may have a shape this version cannot validate.
                int schema = ReadSchema(json);
                if (schema > AppInfo.CatalogSchema)
                    return BuiltInWith("Catalog schema " + schema + " is newer than this app supports.", true);
                return new CatalogLoad { Catalog = Parse(json) };
            }
            catch (Exception ex) when (ex is CatalogException || ex is HttpFailureException)
            {
                return BuiltInWith(ex.Message, false);
            }
        }

        private static int ReadSchema(string json)
        {
            try
            {
                SchemaOnly head = Json.Parse<SchemaOnly>(json);
                return head == null ? 0 : head.Schema;
            }
            catch (FormatException)
            {
                return 0; // Not readable as JSON; Parse reports the real error.
            }
        }

        [System.Runtime.Serialization.DataContract]
        private class SchemaOnly
        {
            [System.Runtime.Serialization.DataMember(Name = "schema")] public int Schema { get; set; }
        }

        private static CatalogLoad BuiltInWith(string error, bool newerSchema)
        {
            return new CatalogLoad
            {
                Catalog = LoadBuiltIn(),
                UsedBuiltIn = true,
                NewerSchemaSeen = newerSchema,
                Error = error
            };
        }
    }
}