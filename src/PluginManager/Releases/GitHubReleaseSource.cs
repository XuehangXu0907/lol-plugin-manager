using System;
using System.Runtime.Serialization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using PluginManager.Core;
using PluginManager.Platform;

namespace PluginManager.Releases
{
    public class GitHubReleaseSource : IReleaseSource
    {
        private readonly IHttp _http;

        public GitHubReleaseSource(IHttp http)
        {
            _http = http;
        }

        public async Task<ReleaseInfo> GetLatestAsync(string repo, string assetPattern)
        {
            string json = await _http.GetStringAsync("https://api.github.com/repos/" + repo + "/releases/latest").ConfigureAwait(false);
            return ParseLatest(json, assetPattern);
        }

        public static ReleaseInfo ParseLatest(string json, string assetPattern)
        {
            GitHubRelease release;
            try
            {
                release = Json.Parse<GitHubRelease>(json);
            }
            catch (FormatException ex)
            {
                throw new HttpFailureException(0, "GitHub returned an unreadable release.", ex);
            }
            if (release == null || release.Assets == null) return null;
            SemVer version;
            if (!SemVer.TryParse(release.TagName, out version)) return null;
            foreach (GitHubAsset asset in release.Assets)
            {
                if (asset == null || string.IsNullOrEmpty(asset.Name) || !MatchesPattern(asset.Name, assetPattern)) continue;
                return new ReleaseInfo
                {
                    Version = version,
                    AssetName = asset.Name,
                    DownloadUrl = asset.Url,
                    Sha256 = ParseDigest(asset.Digest)
                };
            }
            return null;
        }

        // Whole-name match; '*' is any run of characters; case-insensitive.
        public static bool MatchesPattern(string name, string pattern)
        {
            string regex = "^" + Regex.Escape(pattern).Replace("\\*", ".*") + "$";
            return Regex.IsMatch(name, regex, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Singleline);
        }

        private static string ParseDigest(string digest)
        {
            const string prefix = "sha256:";
            if (digest == null || !digest.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return null;
            string hex = digest.Substring(prefix.Length).Trim().ToLowerInvariant();
            return hex.Length == 0 ? null : hex;
        }

        [DataContract]
        private class GitHubRelease
        {
            [DataMember(Name = "tag_name")] public string TagName { get; set; }
            [DataMember(Name = "assets")] public GitHubAsset[] Assets { get; set; }
        }

        [DataContract]
        private class GitHubAsset
        {
            [DataMember(Name = "name")] public string Name { get; set; }
            [DataMember(Name = "browser_download_url")] public string Url { get; set; }
            [DataMember(Name = "digest")] public string Digest { get; set; }
        }
    }
}
