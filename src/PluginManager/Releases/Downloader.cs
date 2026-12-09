using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using PluginManager.Platform;

namespace PluginManager.Releases
{
    public class ChecksumMismatchException : Exception
    {
        public string Expected { get; }
        public string Actual { get; }

        public ChecksumMismatchException(string expected, string actual)
            : base("Checksum mismatch: expected " + expected + " but got " + actual + ".")
        {
            Expected = expected;
            Actual = actual;
        }
    }

    public static class Downloader
    {
        // Fetches the release asset into destDir\<AssetName> and verifies its SHA-256 when known.
        public static async Task<string> FetchAsync(IHttp http, ReleaseInfo release, string destDir)
        {
            string name = release.AssetName;
            if (string.IsNullOrEmpty(name) || name == "." || name == ".." || Path.GetFileName(name) != name)
                throw new HttpFailureException(0, "Unsafe asset name: " + name);

            Directory.CreateDirectory(destDir);
            string path = Path.Combine(destDir, name);
            if (Path.IsPathRooted(release.DownloadUrl))
                File.Copy(release.DownloadUrl, path, true);
            else
                await http.DownloadAsync(release.DownloadUrl, path).ConfigureAwait(false);

            if (!string.IsNullOrEmpty(release.Sha256))
            {
                string actual = Sha256Of(path);
                if (!string.Equals(actual, release.Sha256, StringComparison.OrdinalIgnoreCase))
                {
                    try { File.Delete(path); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                    throw new ChecksumMismatchException(release.Sha256, actual);
                }
            }
            return path;
        }

        // Lowercase hex SHA-256 of a file.
        public static string Sha256Of(string path)
        {
            using (var sha = SHA256.Create())
            using (FileStream stream = File.OpenRead(path))
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
        }
    }
}
