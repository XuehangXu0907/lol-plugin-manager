using System.IO;
using System.Threading.Tasks;
using PluginManager.Core;

namespace PluginManager.Releases
{
    // Test and offline source: release files in a folder, version taken from the '*' part of the name.
    public class LocalReleaseSource : IReleaseSource
    {
        private readonly string _dir;

        public LocalReleaseSource(string dir)
        {
            _dir = dir;
        }

        public Task<ReleaseInfo> GetLatestAsync(string repo, string assetPattern)
        {
            ReleaseInfo best = null;
            if (Directory.Exists(_dir))
            {
                foreach (string file in Directory.GetFiles(_dir))
                {
                    string name = Path.GetFileName(file);
                    if (!GitHubReleaseSource.MatchesPattern(name, assetPattern)) continue;
                    SemVer version;
                    if (!SemVer.TryParse(StarPart(name, assetPattern), out version)) continue;
                    if (best == null || version.CompareTo(best.Version) > 0)
                        best = new ReleaseInfo { Version = version, AssetName = name, DownloadUrl = Path.GetFullPath(file), Sha256 = null };
                }
            }
            return Task.FromResult(best);
        }

        // The text matched by the first '*'.
        private static string StarPart(string name, string pattern)
        {
            int star = pattern.IndexOf('*');
            if (star < 0) return null;
            int tail = pattern.Length - star - 1;
            int length = name.Length - star - tail;
            return length < 0 ? null : name.Substring(star, length);
        }
    }
}
