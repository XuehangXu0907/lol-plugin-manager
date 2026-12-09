using PluginManager.Catalogs;
using PluginManager.Plugins;
using PluginManager.Releases;

namespace PluginManager.Model
{
    public enum RowState { NotInstalled, Outdated, Current, Linked, Unknown }

    /// <summary>One line of the plugin list: its state and which buttons it may show.</summary>
    public class PluginRow
    {
        public CatalogPlugin Entry { get; set; }
        public InstalledPlugin Installed { get; set; }
        public ReleaseInfo Latest { get; set; }
        public RowState State { get; set; }
        public bool FoundUnderOldName { get; set; }
        public bool CanInstall { get; set; }
        public bool CanUpdate { get; set; }
        public bool CanToggle { get; set; }
        public bool CanRemove { get; set; }

        /// <summary>Entry.Id for catalog rows, Installed.Name for other rows.</summary>
        public string Key
        {
            get { return Entry != null ? Entry.Id : Installed.Name; }
        }

        public string DisplayName(string lang)
        {
            return Entry != null ? Entry.NameFor(lang) : Installed.Name;
        }
    }
}
