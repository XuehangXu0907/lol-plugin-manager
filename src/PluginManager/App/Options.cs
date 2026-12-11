using System;

namespace PluginManager.App
{
    /// <summary>Command-line options. The test flags (--pengu-dir, --catalog, --release-dir) also disable self-install, with or without a value.</summary>
    public class Options
    {
        public string PenguDir { get; set; }
        public string CatalogPath { get; set; }
        public string ReleaseDir { get; set; }

        /// <summary>--apps-dir: apps and their shortcuts go into this folder (tests and the smoke run).</summary>
        public string AppsDir { get; set; }
        public string ElevatedSetupPath { get; set; }

        /// <summary>The pinned SHA-256 the elevated helper checks its own copy of the setup against.</summary>
        public string ElevatedSetupSha256 { get; set; }
        public string ResultPath { get; set; }
        public bool NoSelfInstall { get; set; }

        /// <summary>--background: no window; check for plugin updates now and then (started from the Startup shortcut).</summary>
        public bool Background { get; set; }

        /// <summary>--once (with --background): one check right away, then exit. For tests.</summary>
        public bool Once { get; set; }

        /// <summary>--guide: show the first-run guide whatever the setup and the saved setting. Does not disable self-install.</summary>
        public bool ForceGuide { get; set; }

        /// <summary>--guide-step welcome|choose|pengu|install|done: forces the guide and opens it at that step. For the smoke test,
        /// whose fake Pengu Loader folder is never on (turning it on would change the real IFEO value).</summary>
        public GuideStep? GuideStart { get; set; }

        /// <summary>--pengu-dir was present, with or without a value: the locator must not be used.</summary>
        public bool PenguDirGiven
        {
            get { return _penguDirGiven || !string.IsNullOrEmpty(PenguDir); }
            set { _penguDirGiven = value; }
        }

        private bool _penguDirGiven;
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
                if (Is(flag, "--background"))
                {
                    options.Background = true;
                    continue;
                }
                if (Is(flag, "--once"))
                {
                    options.Once = true;
                    continue;
                }
                if (Is(flag, "--guide"))
                {
                    options.ForceGuide = true;
                    continue;
                }
                if (Is(flag, "--guide-step"))
                {
                    GuideStep step;
                    if (i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal)
                        && Enum.TryParse(args[++i], true, out step) && Enum.IsDefined(typeof(GuideStep), step))
                    {
                        options.GuideStart = step;
                        options.ForceGuide = true;
                    }
                    continue;
                }
                bool takesValue = Is(flag, "--pengu-dir") || Is(flag, "--catalog") || Is(flag, "--release-dir")
                    || Is(flag, "--apps-dir") || Is(flag, "--elevated-pengu-setup") || Is(flag, "--sha256") || Is(flag, "--result");
                if (!takesValue) continue;

                // A test flag always disables self-install, even when its value is missing (a mistyped manual run
                // must never install itself or resolve to a real Pengu Loader folder).
                if (Is(flag, "--pengu-dir")) { options.PenguDirGiven = true; options.NoSelfInstall = true; }
                else if (Is(flag, "--catalog") || Is(flag, "--release-dir") || Is(flag, "--apps-dir")) options.NoSelfInstall = true;

                // A flag without a value (last argument, or followed by another flag) sets nothing else.
                if (i + 1 >= args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal)) continue;
                string value = args[++i];

                if (Is(flag, "--pengu-dir")) options.PenguDir = value;
                else if (Is(flag, "--catalog")) options.CatalogPath = value;
                else if (Is(flag, "--release-dir")) options.ReleaseDir = value;
                else if (Is(flag, "--apps-dir")) options.AppsDir = value;
                else if (Is(flag, "--elevated-pengu-setup")) options.ElevatedSetupPath = value;
                else if (Is(flag, "--sha256")) options.ElevatedSetupSha256 = value;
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
