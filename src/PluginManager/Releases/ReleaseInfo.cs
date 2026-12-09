using PluginManager.Core;

namespace PluginManager.Releases
{
    public class ReleaseInfo
    {
        public SemVer Version { get; set; }
        public string AssetName { get; set; }
        // An https URL, or a rooted local path for LocalReleaseSource.
        public string DownloadUrl { get; set; }
        // Lowercase hex, or null when the source gives no checksum.
        public string Sha256 { get; set; }
    }
}
