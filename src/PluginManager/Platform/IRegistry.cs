using System;
using Microsoft.Win32;

namespace PluginManager.Platform
{
    public enum Hive { LocalMachine, CurrentUser }

    public interface IRegistry
    {
        /// <summary>Returns the string value, or null when the key or value is missing.</summary>
        string GetString(Hive hive, string subKey, string name);

        /// <summary>Returns the sub key names, or an empty array when the key is missing.</summary>
        string[] GetSubKeyNames(Hive hive, string subKey);
    }

    public class WindowsRegistry : IRegistry
    {
        private static RegistryKey Open(Hive hive, string subKey)
        {
            RegistryHive h = hive == Hive.LocalMachine ? RegistryHive.LocalMachine : RegistryHive.CurrentUser;
            using (RegistryKey baseKey = RegistryKey.OpenBaseKey(h, RegistryView.Registry64))
                return baseKey.OpenSubKey(subKey, false);
        }

        public string GetString(Hive hive, string subKey, string name)
        {
            using (RegistryKey key = Open(hive, subKey))
            {
                if (key == null) return null;
                object value = key.GetValue(name);
                return value as string;
            }
        }

        public string[] GetSubKeyNames(Hive hive, string subKey)
        {
            using (RegistryKey key = Open(hive, subKey))
                return key == null ? new string[0] : key.GetSubKeyNames();
        }
    }
}
