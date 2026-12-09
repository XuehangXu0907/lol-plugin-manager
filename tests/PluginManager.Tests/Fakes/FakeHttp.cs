using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using PluginManager.Platform;

namespace PluginManager.Tests.Fakes
{
    public class FakeHttp : IHttp
    {
        public Dictionary<string, string> Strings { get; } = new Dictionary<string, string>();
        public Dictionary<string, byte[]> Files { get; } = new Dictionary<string, byte[]>();
        public Dictionary<string, int> FailWith { get; } = new Dictionary<string, int>();
        public bool AllFail { get; set; }
        public List<string> Requests { get; } = new List<string>();

        public Task<string> GetStringAsync(string url)
        {
            Requests.Add(url);
            CheckFailure(url);
            string value;
            if (!Strings.TryGetValue(url, out value)) throw new HttpFailureException(404, "Not found: " + url);
            return Task.FromResult(value);
        }

        public Task DownloadAsync(string url, string destinationPath)
        {
            Requests.Add(url);
            CheckFailure(url);
            byte[] bytes;
            if (!Files.TryGetValue(url, out bytes)) throw new HttpFailureException(404, "Not found: " + url);
            Directory.CreateDirectory(Path.GetDirectoryName(destinationPath));
            File.WriteAllBytes(destinationPath, bytes);
            return Task.CompletedTask;
        }

        private void CheckFailure(string url)
        {
            if (AllFail) throw new HttpFailureException(0, "No connection.");
            int status;
            if (FailWith.TryGetValue(url, out status)) throw new HttpFailureException(status, "HTTP " + status);
        }
    }
}