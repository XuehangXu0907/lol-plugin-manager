using System;
using System.IO;
using PluginManager.App;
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
    }
}
