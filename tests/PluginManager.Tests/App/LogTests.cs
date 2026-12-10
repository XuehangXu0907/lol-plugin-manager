using System;
using System.IO;
using System.Linq;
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
        public void LogInitWithFileName_WritesThatFile()
        {
            using (var dir = new TempDir())
            {
                Log.Init(dir.Path, "background.log");
                Log.Info("from the background");
                Assert.Contains("from the background", File.ReadAllText(Path.Combine(dir.Path, "background.log")));
                Assert.False(File.Exists(Path.Combine(dir.Path, "log.txt")));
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

        [Fact]
        public void LogWritesInnerExceptionsAndStackTracesIndented()
        {
            using (var dir = new TempDir())
            {
                Exception thrown = null;
                try
                {
                    try { throw new IOException("disk"); }
                    catch (IOException inner) { throw new InvalidOperationException("outer", inner); }
                }
                catch (InvalidOperationException ex) { thrown = ex; }

                Log.Init(dir.Path);
                Log.Error("boom", thrown);
                string[] lines = File.ReadAllText(Path.Combine(dir.Path, "log.txt")).TrimEnd('\n').Split('\n');

                Assert.EndsWith("ERROR boom", lines[0]);
                string[] detail = lines.Skip(1).ToArray();
                Assert.True(detail.Length > 2);
                Assert.All(detail, l => Assert.StartsWith("    ", l));
                Assert.Contains(detail, l => l.Contains("System.InvalidOperationException: outer ---> System.IO.IOException: disk"));
                Assert.Contains(detail, l => l.TrimStart().StartsWith("at ") && l.Contains(nameof(LogWritesInnerExceptionsAndStackTracesIndented)));
            }
        }
    }
}
