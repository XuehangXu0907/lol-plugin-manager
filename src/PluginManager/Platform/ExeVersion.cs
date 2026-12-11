using System;
using System.Diagnostics;
using System.IO;

namespace PluginManager.Platform
{
    public static class ExeVersion
    {
        /// <summary>The file's ProductVersion up to the first '+' ("0.1.0+4d6877a" reads as "0.1.0"); null when the
        /// file is missing, has no version or cannot be read.</summary>
        public static string Read(string exePath)
        {
            string version;
            try
            {
                if (!File.Exists(exePath)) return null;
                version = FileVersionInfo.GetVersionInfo(exePath).ProductVersion;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException)
            {
                return null;
            }
            if (string.IsNullOrWhiteSpace(version)) return null;
            int plus = version.IndexOf('+');
            version = (plus >= 0 ? version.Substring(0, plus) : version).Trim();
            return version.Length == 0 ? null : version;
        }
    }
}
