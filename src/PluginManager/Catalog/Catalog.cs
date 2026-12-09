using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;

namespace PluginManager.Catalogs
{
    [DataContract]
    public class Catalog
    {
        [DataMember(Name = "schema")] public int Schema { get; set; }
        [DataMember(Name = "pengu")] public PenguPin Pengu { get; set; }
        [DataMember(Name = "plugins")] public List<CatalogPlugin> Plugins { get; set; }
    }

    [DataContract]
    public class PenguPin
    {
        [DataMember(Name = "version")] public string Version { get; set; }
        [DataMember(Name = "setupUrl")] public string SetupUrl { get; set; }
        [DataMember(Name = "sha256")] public string Sha256 { get; set; }
    }

    [DataContract]
    public class CatalogPlugin
    {
        [DataMember(Name = "id")] public string Id { get; set; }
        [DataMember(Name = "name")] public Dictionary<string, string> Name { get; set; }
        [DataMember(Name = "description")] public Dictionary<string, string> Description { get; set; }
        [DataMember(Name = "author")] public string Author { get; set; }
        [DataMember(Name = "repo")] public string Repo { get; set; }
        [DataMember(Name = "asset")] public string Asset { get; set; }
        [DataMember(Name = "folder")] public string Folder { get; set; }
        [DataMember(Name = "formerly")] public List<string> Formerly { get; set; }

        public IReadOnlyList<string> FormerlyOrEmpty
        {
            get { return (IReadOnlyList<string>)Formerly ?? new string[0]; }
        }

        public string NameFor(string lang)
        {
            return Pick(Name, lang) ?? Id;
        }

        public string DescriptionFor(string lang)
        {
            return Pick(Description, lang) ?? string.Empty;
        }

        private static string Pick(Dictionary<string, string> map, string lang)
        {
            if (map == null || map.Count == 0) return null;
            string value;
            if (lang != null && map.TryGetValue(lang, out value) && !string.IsNullOrEmpty(value)) return value;
            if (map.TryGetValue("en", out value) && !string.IsNullOrEmpty(value)) return value;
            return map.Values.FirstOrDefault(v => !string.IsNullOrEmpty(v));
        }
    }

    public class CatalogException : Exception
    {
        public CatalogException(string message) : base(message) { }
        public CatalogException(string message, Exception inner) : base(message, inner) { }
    }

    public class CatalogLoad
    {
        public Catalog Catalog { get; set; }
        public bool UsedBuiltIn { get; set; }
        public bool NewerSchemaSeen { get; set; }
        public string Error { get; set; }
    }
}