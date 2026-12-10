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

        /// <summary>True when a check should run now. A clock that moved backwards counts as due.</summary>
        public static bool IsDue(DateTime startedUtc, DateTime? lastCheckUtc, DateTime nowUtc)
        {
            if (lastCheckUtc == null) return nowUtc - startedUtc >= FirstDelay || nowUtc < startedUtc;
            DateTime last = lastCheckUtc.Value;
            return nowUtc < last || nowUtc - last >= Interval;
        }
    }
}
