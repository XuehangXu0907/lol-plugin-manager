using System;

namespace PluginManager.App
{
    /// <summary>The background mode's loop: wake up every poll, run a check when BackgroundSchedule says it is due,
    /// exit when asked to stop or when automatic updates were turned off.</summary>
    public class BackgroundRunner
    {
        /// <summary>Held by the running background process, so only one runs per user.</summary>
        public const string InstanceName = @"Local\LoLPluginManager.Background";

        /// <summary>Auto-reset event the window sets to make the background process exit.</summary>
        public const string StopEventName = @"Local\LoLPluginManager.Background.Stop";

        private readonly Func<DateTime> _utcNow;
        private readonly Func<TimeSpan, bool> _waitStop;
        private readonly Func<bool> _autoUpdateOn;
        private readonly Func<bool> _check;

        /// <param name="waitStop">Waits up to the given time; true when a stop was requested.</param>
        /// <param name="check">One update check; false when it could not run (the install lock was busy).</param>
        public BackgroundRunner(Func<DateTime> utcNow, Func<TimeSpan, bool> waitStop, Func<bool> autoUpdateOn, Func<bool> check)
        {
            _utcNow = utcNow;
            _waitStop = waitStop;
            _autoUpdateOn = autoUpdateOn;
            _check = check;
        }

        public int Run(bool once)
        {
            if (once)
            {
                _check();
                return 0;
            }

            DateTime started = _utcNow();
            DateTime? lastCheck = null;
            while (!_waitStop(BackgroundSchedule.Poll))
            {
                if (!_autoUpdateOn())
                {
                    Log.Info("Background: automatic updates are off; exiting.");
                    return 0;
                }
                DateTime now = _utcNow();
                if (!BackgroundSchedule.IsDue(started, lastCheck, now)) continue;
                if (_check()) lastCheck = now;
            }
            Log.Info("Background: stop requested; exiting.");
            return 0;
        }
    }
}
