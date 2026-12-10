using System.Collections.Generic;

namespace PluginManager.App
{
    /// <summary>What one background check did: plugin keys updated and failed (busy, offline, access denied).</summary>
    public class BackgroundReport
    {
        public List<string> Updated { get; } = new List<string>();
        public List<string> Failed { get; } = new List<string>();
        public bool PenguMissing { get; set; }

        /// <summary>Offline, or a plugin's files were busy or its download failed: worth another try soon.</summary>
        public bool RetrySoon { get; set; }
    }
}
