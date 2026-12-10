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

        /// <summary>Background plugin updates after sign-in. Null (never set) counts as on.</summary>
        [DataMember(Name = "autoUpdate")]
        public bool? AutoUpdate { get; set; }

        public bool AutoUpdateOn
        {
            get { return AutoUpdate != false; }
        }

        /// <summary>The first-run guide was skipped or finished, or setup was already complete. Null: never decided.</summary>
        [DataMember(Name = "guideDone", EmitDefaultValue = false)]
        public bool? GuideDone { get; set; }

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
