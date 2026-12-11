using System.Collections.Generic;
using System.Runtime.Serialization;

namespace PluginManager.Catalogs
{
    /// <summary>A standalone app Leagueforge installs under %LOCALAPPDATA%\Programs: one exe from a GitHub release.</summary>
    [DataContract]
    public class CatalogApp
    {
        [DataMember(Name = "id")] public string Id { get; set; }
        [DataMember(Name = "name")] public Dictionary<string, string> Name { get; set; }
        [DataMember(Name = "description")] public Dictionary<string, string> Description { get; set; }
        [DataMember(Name = "author")] public string Author { get; set; }
        [DataMember(Name = "repo")] public string Repo { get; set; }

        /// <summary>The release asset and the installed file's name, a plain *.exe name.</summary>
        [DataMember(Name = "asset")] public string Asset { get; set; }

        /// <summary>Folder under %LOCALAPPDATA%\Programs; also the shortcuts' name in every language.</summary>
        [DataMember(Name = "folder")] public string Folder { get; set; }

        public string NameFor(string lang)
        {
            return LocalizedText.Pick(Name, lang) ?? Id;
        }

        public string DescriptionFor(string lang)
        {
            return LocalizedText.Pick(Description, lang) ?? string.Empty;
        }
    }
}
