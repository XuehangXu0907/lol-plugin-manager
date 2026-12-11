namespace PluginManager.Apps
{
    /// <summary>An app's exe found in its install folder.</summary>
    public class InstalledApp
    {
        public string ExePath { get; set; }

        /// <summary>The exe's version, or null when it cannot be read.</summary>
        public string Version { get; set; }

        /// <summary>A process runs from the exe, or from the .old copy an update left behind.</summary>
        public bool Running { get; set; }

        /// <summary>The Startup folder has the app's shortcut.</summary>
        public bool StartWithWindows { get; set; }
    }
}
