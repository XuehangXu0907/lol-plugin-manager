using System;
using System.IO;
using System.Security;
using Microsoft.Win32;

namespace PluginManager.Platform
{
    public enum Hive { LocalMachine, CurrentUser }

    public interface IRegistry
    {
        /// <summary>Returns the string value, or null when the key or value is missing or cannot be read.</summary>
        string GetString(Hive hive, string subKey, string name);

        /// <summary>Returns the sub key names, or an empty array when the key is missing or cannot be read.</summary>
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
            return Guard(() =>
            {
                using (RegistryKey key = Open(hive, subKey))
                    return key == null ? null : key.GetValue(name) as string;
            }, null);
        }

        public string[] GetSubKeyNames(Hive hive, string subKey)
        {
            return Guard(() =>
            {
                using (RegistryKey key = Open(hive, subKey))
                    return key == null ? new string[0] : key.GetSubKeyNames();
            }, new string[0]);
        }

        // A locked key (SecurityException, UnauthorizedAccessException) or one deleted while it is read
        // (IOException) reads as missing, as the interface promises: one bad key must not fail the whole load.
        internal static T Guard<T>(Func<T> read, T missing)
        {
            try { return read(); }
            catch (SecurityException) { return missing; }
            catch (UnauthorizedAccessException) { return missing; }
            catch (IOException) { return missing; }
        }
    }
}
