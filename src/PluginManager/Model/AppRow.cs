using PluginManager.Apps;
using PluginManager.Catalogs;
using PluginManager.Releases;

namespace PluginManager.Model
{
    /// <summary>NoChecksum: an install or update would be needed but the release has no SHA-256, so none is offered.
    /// VersionUnknown: installed, but its version cannot be read; Update is offered by hand only.</summary>
    public enum AppState { NotInstalled, Current, Outdated, VersionUnknown, NoChecksum, Unknown }

    /// <summary>One line of the Apps section: its state and which buttons it may show.</summary>
    public class AppRow
    {
        public CatalogApp Entry { get; set; }
        public InstalledApp Installed { get; set; }
        public ReleaseInfo Latest { get; set; }
        public AppState State { get; set; }
        public bool CanInstall { get; set; }
        public bool CanUpdate { get; set; }
        public bool CanOpen { get; set; }
        public bool CanRemove { get; set; }
        public bool CanSetStartWithWindows { get; set; }

        public string Key
        {
            get { return Entry.Id; }
        }

        public string DisplayName(string lang)
        {
            return Entry.NameFor(lang);
        }
    }
}
