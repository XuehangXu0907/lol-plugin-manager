using System.Collections.Generic;

namespace PluginManager.App
{
    /// <summary>What one background check did: plugin keys updated and failed (busy, offline, access denied).</summary>
    public class BackgroundReport
    {
        public List<string> Updated { get; } = new List<string>();
        public List<string> Failed { get; } = new List<string>();
        public bool PenguMissing { get; set; }
    }
}
