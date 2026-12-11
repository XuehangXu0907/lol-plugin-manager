using System;
using System.Collections.Generic;
using System.Linq;

namespace PluginManager.App
{
    public enum GuideStep { Welcome, Choose, Pengu, Install, Done }

    /// <summary>When the first-run guide shows, and whether its outcome is saved.</summary>
    public static class Guide
    {
        /// <summary>Nothing of the catalog installed, or a catalog plugin installed while Pengu Loader is missing or off.
        /// A friend with only an app and no Pengu Loader is set up.</summary>
        public static bool SetupIncomplete(ViewState state)
        {
            bool pluginInstalled = state.CatalogRows.Any(r => r.Installed != null);
            bool appInstalled = state.AppRows.Any(r => r.Installed != null);
            if (!pluginInstalled && !appInstalled) return true;
            return pluginInstalled && !PenguReady(state);
        }

        /// <summary>The Pengu Loader step is needed: Pengu Loader is missing or off, and a catalog plugin is chosen or
        /// already installed.</summary>
        public static bool PenguNeeded(ViewState state, ICollection<string> chosenKeys)
        {
            if (PenguReady(state)) return false;
            return state.CatalogRows.Any(r => r.Installed != null
                || (r.Key != null && chosenKeys.Contains(r.Key, StringComparer.OrdinalIgnoreCase)));
        }

        private static bool PenguReady(ViewState state)
        {
            return state.Pengu != null && state.Pengu.Activated;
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

        /// <summary>The step after this one; the Pengu Loader step only when it is needed.</summary>
        public static GuideStep Next(GuideStep step, bool penguNeeded)
        {
            if (step == GuideStep.Done) return step;
            GuideStep next = step + 1;
            return next == GuideStep.Pengu && !penguNeeded ? GuideStep.Install : next;
        }

        public static GuideStep Previous(GuideStep step, bool penguNeeded)
        {
            if (step == GuideStep.Welcome) return step;
            GuideStep previous = step - 1;
            return previous == GuideStep.Pengu && !penguNeeded ? GuideStep.Choose : previous;
        }
    }
}
