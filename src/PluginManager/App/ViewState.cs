using System;
using System.Collections.Generic;
using PluginManager.Catalogs;
using PluginManager.Model;
using PluginManager.Pengu;
using PluginManager.Releases;

namespace PluginManager.App
{
    /// <summary>Everything the window shows; produced by Controller.LoadAsync.</summary>
    public class ViewState
    {
        /// <summary>Null when Pengu Loader was not found.</summary>
        public PenguInfo Pengu { get; set; }
        public Catalog Catalog { get; set; }
        public List<PluginRow> CatalogRows { get; set; } = new List<PluginRow>();
        public List<PluginRow> OtherRows { get; set; } = new List<PluginRow>();
        public List<AppRow> AppRows { get; set; } = new List<AppRow>();
        public ReleaseInfo ManagerUpdate { get; set; }
        public bool Offline { get; set; }
        public bool UsedBuiltInCatalog { get; set; }
        public bool NewerCatalogSchema { get; set; }
        public string PluginsDir { get; set; }

        /// <summary>The "update plugins automatically" switch (settings autoUpdate; missing counts as on).</summary>
        public bool AutoUpdate { get; set; } = true;

        /// <summary>False under test flags: the switch is shown but cannot be changed.</summary>
        public bool AutoUpdateAvailable { get; set; }

        /// <summary>Loading failed: the window shows the install panel and a retry line instead of a blank list.</summary>
        public bool LoadFailed { get; set; }
    }

    /// <summary>The plugins folder needs administrator rights; Path is the folder that refused.</summary>
    public class NeedsAdminException : Exception
    {
        public string Path { get; }

        public NeedsAdminException(string path, Exception inner = null)
            : base("Administrator rights are needed for " + path, inner)
        {
            Path = path;
        }
    }
}
