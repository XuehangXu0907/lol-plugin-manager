using System.Linq;

namespace PluginManager.App
{
    public enum GuideStep { Welcome, Pengu, Plugins, Done }

    /// <summary>When the first-run guide shows, and whether its outcome is saved.</summary>
    public static class Guide
    {
        /// <summary>Pengu Loader missing or off, or no plugin of the catalog in use installed.</summary>
        public static bool SetupIncomplete(ViewState state)
        {
            if (state.Pengu == null || !state.Pengu.Activated) return true;
            return !state.CatalogRows.Any(r => r.Installed != null);
        }

        public static bool ShouldShow(ViewState state, bool? guideDone, Options options)
        {
            if (options.ForceGuide) return true;
            // Test runs keep their settings in the real data folder: the guide never shows or saves there on its own.
            if (options.NoSelfInstall) return false;
            if (state.LoadFailed) return false;
            if (guideDone == true) return false;
            return SetupIncomplete(state);
        }

        /// <summary>Skip and Finish save guideDone only in real runs.</summary>
        public static bool ShouldPersist(Options options)
        {
            return !options.NoSelfInstall;
        }

        /// <summary>Setup is already complete (a friend coming from 1.0.0): save guideDone so the guide never shows later.</summary>
        public static bool ShouldMarkDone(ViewState state, bool? guideDone, Options options)
        {
            return ShouldPersist(options) && !options.ForceGuide && guideDone != true && !state.LoadFailed && !SetupIncomplete(state);
        }

        /// <summary>Where the guide opens: the welcome step, or the step --guide-step names.</summary>
        public static GuideStep FirstStep(Options options)
        {
            return options.GuideStart ?? GuideStep.Welcome;
        }

        public static GuideStep Next(GuideStep step)
        {
            return step == GuideStep.Done ? step : step + 1;
        }

        public static GuideStep Previous(GuideStep step)
        {
            return step == GuideStep.Welcome ? step : step - 1;
        }
    }
}
