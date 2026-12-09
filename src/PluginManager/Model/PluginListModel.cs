using System;
using System.Collections.Generic;
using System.Linq;
using PluginManager.Catalogs;
using PluginManager.Core;
using PluginManager.Plugins;
using PluginManager.Releases;

namespace PluginManager.Model
{
    /// <summary>Decides every row's state and buttons; the UI renders exactly this.</summary>
    public static class PluginListModel
    {
        public static List<PluginRow> CatalogRows(Catalog catalog, IList<InstalledPlugin> installed,
            IDictionary<string, ReleaseInfo> latestById, bool penguFound)
        {
            var rows = new List<PluginRow>();
            foreach (var entry in catalog.Plugins)
            {
                var row = new PluginRow { Entry = entry };
                bool old;
                row.Installed = Match(entry, installed, out old);
                row.FoundUnderOldName = old;
                ReleaseInfo latest;
                row.Latest = FindLatest(latestById, entry.Id, out latest) ? latest : null;
                Decide(row, penguFound);
                rows.Add(row);
            }
            return rows;
        }

        public static List<PluginRow> OtherRows(Catalog catalog, IList<InstalledPlugin> installed, bool penguFound)
        {
            var rows = new List<PluginRow>();
            foreach (var plugin in installed.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase))
            {
                if (catalog.Plugins.Any(e => IsMatch(e, plugin))) continue;
                var row = new PluginRow { Installed = plugin };
                row.State = plugin.Linked ? RowState.Linked : RowState.Current;
                bool editable = penguFound && !plugin.Linked;
                row.CanToggle = editable;
                row.CanRemove = editable;
                rows.Add(row);
            }
            return rows;
        }

        public static List<PluginRow> Updatable(IEnumerable<PluginRow> rows)
        {
            return rows.Where(r => r.CanUpdate).ToList();
        }

        private static bool IsMatch(CatalogPlugin entry, InstalledPlugin plugin)
        {
            if (plugin.Kind != PluginKind.Folder) return false;
            return Same(entry.Folder, plugin.Name) || entry.FormerlyOrEmpty.Any(f => Same(f, plugin.Name));
        }

        private static bool Same(string a, string b)
        {
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        // The current folder name wins over any former name.
        private static InstalledPlugin Match(CatalogPlugin entry, IList<InstalledPlugin> installed, out bool underOldName)
        {
            underOldName = false;
            var folders = installed.Where(p => p.Kind == PluginKind.Folder).ToList();
            var current = folders.FirstOrDefault(p => Same(entry.Folder, p.Name));
            if (current != null) return current;
            foreach (var former in entry.FormerlyOrEmpty)
            {
                var found = folders.FirstOrDefault(p => Same(former, p.Name));
                if (found != null)
                {
                    underOldName = true;
                    return found;
                }
            }
            return null;
        }

        private static bool FindLatest(IDictionary<string, ReleaseInfo> latestById, string id, out ReleaseInfo latest)
        {
            latest = null;
            if (latestById == null) return false;
            if (latestById.TryGetValue(id, out latest) && latest != null) return true;
            foreach (var pair in latestById)
            {
                if (Same(pair.Key, id) && pair.Value != null)
                {
                    latest = pair.Value;
                    return true;
                }
            }
            return false;
        }

        private static void Decide(PluginRow row, bool penguFound)
        {
            bool latestKnown = row.Latest != null;
            var plugin = row.Installed;
            if (plugin == null)
            {
                row.State = latestKnown ? RowState.NotInstalled : RowState.Unknown;
                row.CanInstall = penguFound && latestKnown;
                return;
            }
            if (plugin.Linked)
            {
                row.State = RowState.Linked;
                return;
            }
            if (!latestKnown)
            {
                row.State = RowState.Unknown;
            }
            else
            {
                SemVer have;
                bool outdated = row.FoundUnderOldName
                    || !SemVer.TryParse(plugin.Version, out have)
                    || have.CompareTo(row.Latest.Version) < 0;
                row.State = outdated ? RowState.Outdated : RowState.Current;
            }
            row.CanUpdate = penguFound && row.State == RowState.Outdated;
            row.CanToggle = penguFound;
            row.CanRemove = penguFound;
        }
    }
}
