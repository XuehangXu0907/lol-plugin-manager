using System;
using System.IO;
using PluginManager.App;
using PluginManager.Core;
using PluginManager.Platform;
using PluginManager.Pengu;
using PluginManager.Releases;
using PluginManager.Tests.Fakes;
using Xunit;

namespace PluginManager.Tests
{
    public class ProgramTests
    {
        private class ThrowingRegistry : IRegistry
        {
            public string GetString(Hive hive, string subKey, string name) { throw new InvalidOperationException("registry broke"); }
            public string[] GetSubKeyNames(Hive hive, string subKey) { throw new InvalidOperationException("registry broke"); }
        }

        // A downloaded "setup" and the options the normal-rights process would pass for it.
        private static Options HelperOptions(TempDir t, string resultPath)
        {
            string setup = Path.Combine(t.Sub("download"), "s.exe");
            File.WriteAllBytes(setup, new byte[] { 1, 2, 3 });
            return new Options { ElevatedSetupPath = setup, ElevatedSetupSha256 = Downloader.Sha256Of(setup), ResultPath = resultPath };
        }

        [Fact]
        public void HelperThatThrowsStillWritesAFailedResult()
        {
            using (var t = new TempDir())
            {
                var processes = new FakeProcesses();
                string result = Path.Combine(t.Path, "out", "result.json");

                int code = ElevatedHelper.Run(HelperOptions(t, result), t.Sub("data"), processes, new ThrowingRegistry(),
                    new FakeStaging(t.Sub("protected")));

                Assert.Equal(1, code);
                PenguSetupResult written = Json.Parse<PenguSetupResult>(File.ReadAllText(result));
                Assert.False(written.Ok);
                Assert.Equal("helper", written.FailedStep);
                Assert.Equal(-2, written.ExitCode);
            }
        }

        [Fact]
        public void FailedSetupReturnsOneAndMissingResultPathReturnsTwo()
        {
            using (var t = new TempDir())
            {
                var processes = new FakeProcesses { OnRun = r => 5 };
                string result = Path.Combine(t.Path, "result.json");
                var staging = new FakeStaging(t.Sub("protected"));
                Assert.Equal(1, ElevatedHelper.Run(HelperOptions(t, result), t.Sub("data"), processes, new FakeRegistry(), staging));
                PenguSetupResult written = Json.Parse<PenguSetupResult>(File.ReadAllText(result));
                Assert.Equal("setup", written.FailedStep);
                Assert.Equal(5, written.ExitCode);
                Assert.Equal(2, ElevatedHelper.Run(HelperOptions(t, null), t.Sub("data2"), processes, new FakeRegistry(), staging));
            }
        }

        [Fact]
        public void HelperRefusesASetupThatDoesNotMatchThePinAndLogsIt()
        {
            using (var t = new TempDir())
            {
                var processes = new FakeProcesses();
                string result = Path.Combine(t.Path, "result.json");
                Options options = HelperOptions(t, result);
                options.ElevatedSetupSha256 = new string('0', 64);
                string data = t.Sub("data");

                Assert.Equal(1, ElevatedHelper.Run(options, data, processes, new FakeRegistry(), new FakeStaging(t.Sub("protected"))));

                PenguSetupResult written = Json.Parse<PenguSetupResult>(File.ReadAllText(result));
                Assert.Equal("setup", written.FailedStep);
                Assert.Equal(PenguSetup.SetupHashMismatch, written.ExitCode);
                Assert.Empty(processes.Requests);
                Assert.Contains("the setup was not run", File.ReadAllText(Path.Combine(data, "log.txt")));
            }
        }
    }
}
