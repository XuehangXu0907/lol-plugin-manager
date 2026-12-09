using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace PluginManager.Core
{
    public static class Json
    {
        private static DataContractJsonSerializer Create<T>()
        {
            return new DataContractJsonSerializer(typeof(T), new DataContractJsonSerializerSettings
            {
                UseSimpleDictionaryFormat = true
            });
        }

        public static T Parse<T>(string json)
        {
            try
            {
                using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json ?? string.Empty)))
                    return (T)Create<T>().ReadObject(stream);
            }
            catch (SerializationException ex)
            {
                throw new FormatException("Invalid JSON: " + ex.Message, ex);
            }
            catch (ArgumentException ex)
            {
                throw new FormatException("Invalid JSON: " + ex.Message, ex);
            }
        }

        public static string Write<T>(T value)
        {
            using (var stream = new MemoryStream())
            {
                Create<T>().WriteObject(stream, value);
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }
    }
}
