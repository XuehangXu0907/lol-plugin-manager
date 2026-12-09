using System;

namespace PluginManager.App
{
    /// <summary>Command-line options. The test flags (--pengu-dir, --catalog, --release-dir) also disable self-install.</summary>
    public class Options
    {
        public string PenguDir { get; set; }
        public string CatalogPath { get; set; }
        public string ReleaseDir { get; set; }
        public string ElevatedSetupPath { get; set; }
        public string ResultPath { get; set; }
        public bool NoSelfInstall { get; set; }
        public string[] RawArgs { get; set; }

        public static Options Parse(string[] args)
        {
            args = args ?? new string[0];
            var options = new Options { RawArgs = args };
            for (int i = 0; i < args.Length; i++)
            {
                string flag = args[i];
                if (Is(flag, "--no-self-install"))
                {
                    options.NoSelfInstall = true;
                    continue;
                }
                bool takesValue = Is(flag, "--pengu-dir") || Is(flag, "--catalog") || Is(flag, "--release-dir")
                    || Is(flag, "--elevated-pengu-setup") || Is(flag, "--result");
                if (!takesValue) continue;

                // A flag without a value (last argument, or followed by another flag) is ignored.
                if (i + 1 >= args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal)) continue;
                string value = args[++i];

                if (Is(flag, "--pengu-dir")) { options.PenguDir = value; options.NoSelfInstall = true; }
                else if (Is(flag, "--catalog")) { options.CatalogPath = value; options.NoSelfInstall = true; }
                else if (Is(flag, "--release-dir")) { options.ReleaseDir = value; options.NoSelfInstall = true; }
                else if (Is(flag, "--elevated-pengu-setup")) options.ElevatedSetupPath = value;
                else options.ResultPath = value;
            }
            return options;
        }

        private static bool Is(string arg, string flag)
        {
            return string.Equals(arg, flag, StringComparison.OrdinalIgnoreCase);
        }
    }
}
