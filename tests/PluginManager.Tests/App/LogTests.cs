using System.IO;
using System.Text;
using PluginManager.App;
using Xunit;

namespace PluginManager.Tests.App
{
    public class LogTests
    {
        [Fact]
        public void LogTrimsLargeFileAtLineBoundary()
        {
            using (var dir = new TempDir())
            {
                var sb = new StringBuilder();
                for (int i = 0; sb.Length < 600 * 1024; i++) sb.Append("line ").Append(i.ToString("D5")).Append('\n');
                string path = Path.Combine(dir.Path, "log.txt");
                File.WriteAllText(path, sb.ToString());

                Log.Init(dir.Path);

                string text = File.ReadAllText(path);
                Assert.True(new FileInfo(path).Length <= 256 * 1024 + 20);
                Assert.StartsWith("line ", text);
                Assert.EndsWith("\n", text);
            }
        }

        [Fact]
        public void LogWritesLinesWithLevelAndException()
        {
            using (var dir = new TempDir())
            {
                Log.Init(dir.Path);
                Log.Info("hello");
                Log.Error("boom", new IOException("disk"));
                string text = File.ReadAllText(Path.Combine(dir.Path, "log.txt"));
                Assert.Matches(@"\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2} INFO hello", text);
                Assert.Contains("ERROR boom", text);
                Assert.Contains("System.IO.IOException: disk", text);
            }
        }
    }
}
