using System;
using System.Drawing;
using System.IO;

namespace PluginManager.UI
{
    /// <summary>The Leagueforge icon (embedded leagueforge.ico): one shared instance for every window; never disposed.</summary>
    public static class AppIcon
    {
        private static readonly Lazy<Icon> Instance = new Lazy<Icon>(Load);

        public static Icon Shared
        {
            get { return Instance.Value; }
        }

        private static Icon Load()
        {
            using (Stream stream = typeof(AppIcon).Assembly.GetManifestResourceStream("PluginManager.leagueforge.ico"))
                return new Icon(stream);
        }
    }
}
