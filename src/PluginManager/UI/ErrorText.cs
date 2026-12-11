using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PluginManager.App;
using PluginManager.Apps;
using PluginManager.Platform;
using PluginManager.Plugins;
using PluginManager.Releases;

namespace PluginManager.UI
{
    /// <summary>Turns an exception from an action into the sentence the user reads.</summary>
    public static class ErrorText
    {
        public static string For(Exception ex)
        {
            if (ex is PluginBusyException) return Strings.Get("error.busy");
            var running = ex as AppRunningException;
            if (running != null) return Strings.Format("app.remove.running", running.App.NameFor(Strings.Lang));
            if (ex is MissingChecksumException) return Strings.Get("app.nochecksum");
            var admin = ex as NeedsAdminException;
            if (admin != null) return Strings.Format("error.admin", admin.Path);
            var linked = ex as LinkedPluginException;
            if (linked != null) return Strings.Format("error.linked", Path.GetFileName(linked.Path.TrimEnd('\\', '/')));
            var zip = ex as BadPluginZipException;
            if (zip != null) return Strings.Format("error.badzip", zip.Reason);
            if (ex is ChecksumMismatchException) return Strings.Get("error.checksum");
            if (ex is HttpFailureException) return Strings.Format("error.network", ex.Message);
            if (ex is ElevationCancelledException) return Strings.Get("error.uac");
            return Strings.Format("error.unexpected", ex.Message);
        }

        /// <summary>"Please close first: League client, Pengu Loader window" for the running blocker processes.</summary>
        public static string Blockers(IEnumerable<string> processNames)
        {
            return Strings.Format("blockers", string.Join(Strings.Get("list.separator"), processNames.Select(FriendlyName)));
        }

        private static string FriendlyName(string processName)
        {
            if (string.Equals(processName, "LeagueClientUx", StringComparison.OrdinalIgnoreCase)) return Strings.Get("blocker.league");
            if (string.Equals(processName, "Pengu Loader", StringComparison.OrdinalIgnoreCase)) return Strings.Get("blocker.pengu");
            return processName;
        }
    }
}
