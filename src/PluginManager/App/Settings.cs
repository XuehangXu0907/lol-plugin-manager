using System;
using System.IO;
using System.Runtime.Serialization;
using PluginManager.Core;

namespace PluginManager.App
{
    [DataContract]
    public class Settings
    {
        [DataMember(Name = "penguDir")]
        public string PenguDir { get; set; }

        public static string DataDir()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppInfo.DataFolderName);
        }

        public static string DefaultPath()
        {
            return Path.Combine(DataDir(), "settings.json");
        }

        public static Settings Load(string path)
        {
            try
            {
                if (File.Exists(path))
                    return Json.Parse<Settings>(File.ReadAllText(path)) ?? new Settings();
            }
            catch (FormatException) { }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return new Settings();
        }

        public void Save(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, Json.Write(this));
        }
    }
}
