namespace PluginManager.Plugins
{
    public enum PluginKind { Folder, Namespaced, SingleFile }

    public class InstalledPlugin
    {
        /// <summary>Folder name, "@author/name", or the file name without a trailing "_".</summary>
        public string Name { get; set; }

        /// <summary>The plugin folder, or the file as it is on disk.</summary>
        public string Path { get; set; }

        public PluginKind Kind { get; set; }
        public bool Enabled { get; set; }
        public bool Linked { get; set; }
        public string Version { get; set; }
    }
}
