using System.Collections.Generic;
using System.Linq;
using PluginManager.Apps;
using PluginManager.Catalogs;
using PluginManager.Core;
using PluginManager.Releases;

namespace PluginManager.Model
{
    public static class AppListModel
    {
        /// <summary>One row per catalog app, in catalog order.</summary>
        public static List<AppRow> Rows(Catalog catalog, IDictionary<string, InstalledApp> installedById,
            IDictionary<string, ReleaseInfo> latestById)
        {
            var rows = new List<AppRow>();
            foreach (CatalogApp app in catalog.AppsOrEmpty)
            {
                InstalledApp installed;
                ReleaseInfo latest;
                installedById.TryGetValue(app.Id, out installed);
                latestById.TryGetValue(app.Id, out latest);
                var row = new AppRow { Entry = app, Installed = installed, Latest = latest };
                Decide(row);
                rows.Add(row);
            }
            return rows;
        }

        /// <summary>What "Update all" and the background check update: never an app whose version cannot be read.</summary>
        /// <summary>What the Apps section shows of these rows, as one text: equal texts render the same.</summary>
        public static string Signature(IEnumerable<AppRow> rows)
        {
            var text = new System.Text.StringBuilder();
            foreach (AppRow row in rows ?? Enumerable.Empty<AppRow>())
            {
                InstalledApp i = row.Installed;
                text.Append(row.Key).Append('|').Append(row.State).Append('|')
                    .Append(i == null ? "-" : (i.Version ?? "?") + "|" + i.Running + "|" + i.RestartPending + "|" + i.StartWithWindows)
                    .Append('|').Append(row.Latest == null ? "-" : row.Latest.Version.ToString())
                    .Append('|').Append(row.CanInstall).Append(row.CanUpdate).Append(row.CanOpen).Append(row.CanRemove)
                    .Append(row.CanSetStartWithWindows).Append('\n');
            }
            return text.ToString();
        }

        public static List<AppRow> Updatable(IEnumerable<AppRow> rows)
        {
            return rows.Where(r => r.State == AppState.Outdated).ToList();
        }

        private static void Decide(AppRow row)
        {
            ReleaseInfo latest = row.Latest;
            bool hasChecksum = latest != null && !string.IsNullOrEmpty(latest.Sha256);
            InstalledApp installed = row.Installed;
            if (installed == null)
            {
                if (latest == null) row.State = AppState.Unknown;
                else row.State = hasChecksum ? AppState.NotInstalled : AppState.NoChecksum;
                row.CanInstall = row.State == AppState.NotInstalled;
                return;
            }

            row.CanOpen = !installed.Running;
            row.CanRemove = true;
            row.CanSetStartWithWindows = true;
            if (latest == null)
            {
                row.State = AppState.Unknown;
                return;
            }
            SemVer have;
            if (!SemVer.TryParse(installed.Version, out have))
                row.State = hasChecksum ? AppState.VersionUnknown : AppState.NoChecksum;
            else if (have.CompareTo(latest.Version) < 0)
                row.State = hasChecksum ? AppState.Outdated : AppState.NoChecksum;
            else
                row.State = AppState.Current;
            row.CanUpdate = row.State == AppState.Outdated || row.State == AppState.VersionUnknown;
        }
    }
}
