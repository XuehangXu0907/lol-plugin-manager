using System;
using System.IO;
using PluginManager.App;
using PluginManager.Core;
using PluginManager.Platform;
using PluginManager.Pengu;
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

        [Fact]
        public void HelperThatThrowsStillWritesAFailedResult()
        {
            using (var t = new TempDir())
            {
                var processes = new FakeProcesses();
                string result = Path.Combine(t.Path, "out", "result.json");
                var options = new Options { ElevatedSetupPath = "setup.exe", ResultPath = result };

                int code = ElevatedHelper.Run(options, t.Sub("data"), processes, new ThrowingRegistry());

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
                Assert.Equal(1, ElevatedHelper.Run(new Options { ElevatedSetupPath = "s.exe", ResultPath = result }, t.Sub("data"), processes, new FakeRegistry()));
                Assert.Equal("setup", Json.Parse<PenguSetupResult>(File.ReadAllText(result)).FailedStep);
                Assert.Equal(2, ElevatedHelper.Run(new Options { ElevatedSetupPath = "s.exe" }, t.Sub("data2"), processes, new FakeRegistry()));
            }
        }
    }
}
