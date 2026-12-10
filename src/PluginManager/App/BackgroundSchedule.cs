using System;

namespace PluginManager.App
{
    /// <summary>When the background mode checks for plugin updates. Wall-clock (UTC) based, so a PC that slept
    /// for days checks within one poll of waking up.</summary>
    public static class BackgroundSchedule
    {
        /// <summary>After sign-in, give the network a minute before the first check.</summary>
        public static readonly TimeSpan FirstDelay = TimeSpan.FromMinutes(1);

        public static readonly TimeSpan Interval = TimeSpan.FromHours(6);

        /// <summary>How often the loop wakes up to ask IsDue.</summary>
        public static readonly TimeSpan Poll = TimeSpan.FromMinutes(1);

        /// <summary>After a check that ran offline or hit a busy file (often right after waking, before the
        /// network is back), the next one comes this soon instead of after Interval.</summary>
        public static readonly TimeSpan RetryDelay = TimeSpan.FromMinutes(15);

        /// <summary>True when a check should run now. A clock that moved backwards counts as due.</summary>
        public static bool IsDue(DateTime startedUtc, DateTime? lastCheckUtc, DateTime nowUtc)
        {
            return IsDue(startedUtc, lastCheckUtc, nowUtc, Interval);
        }

        /// <param name="interval">Interval, or RetryDelay after a failed check.</param>
        public static bool IsDue(DateTime startedUtc, DateTime? lastCheckUtc, DateTime nowUtc, TimeSpan interval)
        {
            if (lastCheckUtc == null) return nowUtc - startedUtc >= FirstDelay || nowUtc < startedUtc;
            DateTime last = lastCheckUtc.Value;
            return nowUtc < last || nowUtc - last >= interval;
        }
    }
}
