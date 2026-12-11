using System;
using PluginManager.Catalogs;

namespace PluginManager.Apps
{
    /// <summary>The app runs, so its files cannot be removed; Leagueforge never closes it.</summary>
    public class AppRunningException : Exception
    {
        public CatalogApp App { get; }

        public AppRunningException(CatalogApp app) : base(app.Id + " is running.")
        {
            App = app;
        }
    }

    /// <summary>The release gives no SHA-256 for the exe, so it is never installed.</summary>
    public class MissingChecksumException : Exception
    {
        public CatalogApp App { get; }

        public MissingChecksumException(CatalogApp app) : base("The release of " + app.Id + " has no checksum.")
        {
            App = app;
        }
    }
}
