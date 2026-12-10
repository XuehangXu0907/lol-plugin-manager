using System;
using System.IO;
using System.Threading.Tasks;
using PluginManager.Core;
using PluginManager.Platform;
using PluginManager.Releases;

namespace PluginManager.App
{
    public static class SelfUpdate
    {
        public const string AssetName = AppInfo.DownloadName;

        public static bool IsNewer(ReleaseInfo release)
        {
            SemVer current;
            SemVer.TryParse(AppInfo.Version, out current);
            return SemVer.IsNewer(release.Version, current);
        }

        // Replaces currentExe by renaming (a running exe can be renamed but not overwritten).
        // Restarting is the caller's job.
        public static async Task ApplyAsync(IHttp http, ReleaseInfo release, string currentExe)
        {
            string fresh = currentExe + ".new";
            string old = currentExe + ".old";
            try
            {
                await http.DownloadAsync(release.DownloadUrl, fresh).ConfigureAwait(false);
                if (!string.IsNullOrEmpty(release.Sha256))
                {
                    string actual = Downloader.Sha256Of(fresh);
                    if (!string.Equals(actual, release.Sha256, StringComparison.OrdinalIgnoreCase))
                        throw new ChecksumMismatchException(release.Sha256, actual);
                }
            }
            catch
            {
                TryDelete(fresh);
                throw;
            }

            try
            {
                if (File.Exists(old)) File.Delete(old);
                File.Move(currentExe, old);
            }
            catch
            {
                TryDelete(fresh);
                throw;
            }

            try
            {
                File.Move(fresh, currentExe);
            }
            catch
            {
                File.Move(old, currentExe);
                throw;
            }
        }

        public static void CleanupOld(string currentExe)
        {
            TryDelete(currentExe + ".old");
        }

        private static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); }
            catch (Exception) { }
        }
    }
}
