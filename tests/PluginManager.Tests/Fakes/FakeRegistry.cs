using System;
using System.Collections.Generic;
using System.Linq;
using PluginManager.Platform;

namespace PluginManager.Tests.Fakes
{
    public class FakeRegistry : IRegistry
    {
        private readonly Dictionary<string, string> _values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>When set, every read throws it (a registry that breaks under the caller).</summary>
        public Exception ThrowOnRead;

        public void Set(Hive hive, string subKey, string name, string value)
        {
            _values[Id(hive, subKey, name)] = value;
        }

        public string GetString(Hive hive, string subKey, string name)
        {
            if (ThrowOnRead != null) throw ThrowOnRead;
            string value;
            return _values.TryGetValue(Id(hive, subKey, name), out value) ? value : null;
        }

        public string[] GetSubKeyNames(Hive hive, string subKey)
        {
            if (ThrowOnRead != null) throw ThrowOnRead;
            string prefix = hive + "|" + subKey.TrimEnd('\\') + "\\";
            return _values.Keys
                .Where(k => k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                .Select(k => k.Substring(prefix.Length))
                .Select(rest => rest.Split('\\', '|')[0])
                .Where(n => n.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        private static string Id(Hive hive, string subKey, string name)
        {
            return hive + "|" + subKey.TrimEnd('\\') + "|" + name;
        }
    }
}
