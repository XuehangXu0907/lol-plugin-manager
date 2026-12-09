using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace PluginManager.Core
{
    public sealed class SemVer : IComparable<SemVer>
    {
        private static readonly Regex Pattern = new Regex(@"^v?(\d+)\.(\d+)\.(\d+)$", RegexOptions.CultureInvariant);

        public int Major { get; }
        public int Minor { get; }
        public int Patch { get; }

        private SemVer(int major, int minor, int patch)
        {
            Major = major;
            Minor = minor;
            Patch = patch;
        }

        public static bool TryParse(string text, out SemVer version)
        {
            version = null;
            if (text == null) return false;
            // \d also matches non-ASCII digits and "$" tolerates a trailing newline, so check strictly.
            Match m = Pattern.Match(text);
            if (!m.Success || text.EndsWith("\n", StringComparison.Ordinal)) return false;
            int major, minor, patch;
            if (!int.TryParse(m.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out major)
                || !int.TryParse(m.Groups[2].Value, NumberStyles.None, CultureInfo.InvariantCulture, out minor)
                || !int.TryParse(m.Groups[3].Value, NumberStyles.None, CultureInfo.InvariantCulture, out patch))
                return false;
            version = new SemVer(major, minor, patch);
            return true;
        }

        public int CompareTo(SemVer other)
        {
            if (other == null) return 1;
            int c = Major.CompareTo(other.Major);
            if (c != 0) return c;
            c = Minor.CompareTo(other.Minor);
            return c != 0 ? c : Patch.CompareTo(other.Patch);
        }

        public static bool IsNewer(SemVer latest, SemVer current)
        {
            if (latest == null) return false;
            if (current == null) return true;
            return latest.CompareTo(current) > 0;
        }

        public override string ToString()
        {
            return Major + "." + Minor + "." + Patch;
        }
    }
}
