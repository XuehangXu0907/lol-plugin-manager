using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using PluginManager.Catalogs;
using PluginManager.Core;
using PluginManager.Pengu;
using PluginManager.Platform;
using PluginManager.Releases;
using PluginManager.Tests.Fakes;
using Xunit;

namespace PluginManager.Tests.Pengu
{
    public class PenguSetupTests
    {
        private const string Setup = @"C:\work\pengu-loader-v1.2.3-setup.exe";

        // Fake environment: the "setup" registers the install location, "--install" writes the IFEO value.
        private class Env
        {
            public FakeProcesses Processes = new FakeProcesses();
            public FakeRegistry Registry = new FakeRegistry();
            public string Dir;
            public int SetupExit;
            public int InstallExit;
            public bool RegisterLocation = true;
            public bool WriteDebugger = true;

            public Env(TempDir t)
            {
                Dir = t.Sub("Pengu Loader");
                File.WriteAllText(Path.Combine(Dir, "core.dll"), "x");
                Processes.OnRun = r =>
                {
                    if (r.FileName == Setup)
                    {
                        if (RegisterLocation)
                            Registry.Set(Hive.LocalMachine, PenguSetup.UninstallKey, "InstallLocation", Dir + "\\");
                        return SetupExit;
                    }
                    if (r.Arguments == "--install")
                    {
                        if (WriteDebugger)
                            Registry.Set(Hive.LocalMachine, PenguStatus.IfeoKey, "Debugger", PenguStatus.ExpectedDebugger(Dir));
                        return InstallExit;
                    }
                    return 0;
                };
            }
        }

        [Fact]
        public void RunHelper_RunsSetupThenInstall()
        {
            using (var t = new TempDir())
            {
                var env = new Env(t);
                var lines = new List<string>();
                PenguSetupResult result = PenguSetup.RunHelper(Setup, t.Sub("logs"), env.Processes, env.Registry, lines.Add);

                Assert.True(result.Ok);
                Assert.Null(result.FailedStep);
                Assert.Equal(env.Dir, result.PenguDir);
                Assert.Equal(PenguStatus.ExpectedDebugger(env.Dir), result.Debugger);
                Assert.Equal(2, env.Processes.Requests.Count);
                Assert.Equal(Setup, env.Processes.Requests[0].FileName);
                Assert.Contains("/VERYSILENT", env.Processes.Requests[0].Arguments);
                Assert.Contains("/LOG=", env.Processes.Requests[0].Arguments);
                Assert.False(env.Processes.Requests[0].Elevate);
                Assert.Equal(env.Dir + "\\Pengu Loader.exe", env.Processes.Requests[1].FileName);
                Assert.Equal("--install", env.Processes.Requests[1].Arguments);
                Assert.False(env.Processes.Requests[1].Elevate);
                Assert.Contains(lines, l => l.Contains("exit code 0"));
                Assert.Contains(lines, l => l.Contains(PenguStatus.ExpectedDebugger(env.Dir)));
            }
        }

        [Fact]
        public void RunHelper_UnreadableStatusFailsVerifyInsteadOfThrowing()
        {
            using (var t = new TempDir())
            {
                var env = new Env(t);
                var lines = new List<string>();
                // A locked config file makes PenguStatus.Read throw an IOException.
                using (new FileStream(Path.Combine(env.Dir, "config"), FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                {
                    PenguSetupResult result = PenguSetup.RunHelper(Setup, t.Sub("logs"), env.Processes, env.Registry, lines.Add);
                    Assert.False(result.Ok);
                    Assert.Equal("verify", result.FailedStep);
                    Assert.Equal(-2, result.ExitCode);
                    Assert.Contains(lines, l => l.StartsWith("verify: could not read"));
                }
            }
        }

        [Fact]
        public void RunHelper_SetupFails()
        {
            using (var t = new TempDir())
            {
                var env = new Env(t) { SetupExit = 2 };
                PenguSetupResult result = PenguSetup.RunHelper(Setup, t.Sub("logs"), env.Processes, env.Registry, s => { });
                Assert.False(result.Ok);
                Assert.Equal("setup", result.FailedStep);
                Assert.Equal(2, result.ExitCode);
                Assert.Single(env.Processes.Requests);
            }
        }

        [Fact]
        public void RunHelper_NoUninstallEntry()
        {
            using (var t = new TempDir())
            {
                var env = new Env(t) { RegisterLocation = false };
                PenguSetupResult result = PenguSetup.RunHelper(Setup, t.Sub("logs"), env.Processes, env.Registry, s => { });
                Assert.False(result.Ok);
                Assert.Equal("locate", result.FailedStep);
                Assert.Single(env.Processes.Requests);
            }
        }

        [Fact]
        public void RunHelper_InstallReturnsMinusOne()
        {
            using (var t = new TempDir())
            {
                var env = new Env(t) { InstallExit = -1 };
                PenguSetupResult result = PenguSetup.RunHelper(Setup, t.Sub("logs"), env.Processes, env.Registry, s => { });
                Assert.False(result.Ok);
                Assert.Equal("activate", result.FailedStep);
                Assert.Equal(-1, result.ExitCode);
            }
        }

        [Fact]
        public void RunHelper_NotActivatedAfterInstall()
        {
            using (var t = new TempDir())
            {
                var env = new Env(t) { WriteDebugger = false };
                PenguSetupResult result = PenguSetup.RunHelper(Setup, t.Sub("logs"), env.Processes, env.Registry, s => { });
                Assert.False(result.Ok);
                Assert.Equal("verify", result.FailedStep);
            }
        }

        [Fact]
        public void RunHelper_ProcessExceptionBecomesStepFailure()
        {
            using (var t = new TempDir())
            {
                var env = new Env(t);
                env.Processes.OnRun = r => { throw new TimeoutException("too slow"); };
                var lines = new List<string>();
                PenguSetupResult result = PenguSetup.RunHelper(Setup, t.Sub("logs"), env.Processes, env.Registry, lines.Add);
                Assert.False(result.Ok);
                Assert.Equal("setup", result.FailedStep);
                Assert.Equal(-2, result.ExitCode);
                Assert.Contains(lines, l => l.Contains("too slow"));
            }
        }

        [Fact]
        public void HelperRequestQuotesPathsAndElevates()
        {
            ProcessRequest r = PenguSetup.HelperRequest(@"C:\app\PluginManager.exe", @"C:\my work\setup.exe", @"C:\my work\result.json");
            Assert.Equal(@"C:\app\PluginManager.exe", r.FileName);
            Assert.Equal("--elevated-pengu-setup \"C:\\my work\\setup.exe\" --result \"C:\\my work\\result.json\"", r.Arguments);
            Assert.True(r.Elevate);
            Assert.Equal(600000, r.TimeoutMs);
        }

        [Fact]
        public void SetupArgumentsAreSilentAndLogged()
        {
            Assert.Equal("/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP- /LOG=\"C:\\l\\s.log\"", PenguSetup.SetupArguments(@"C:\l\s.log"));
        }

        [Fact]
        public void InstallAndActivate_ReadsResultFile()
        {
            using (var t = new TempDir())
            {
                var p = new FakeProcesses();
                p.OnRun = r =>
                {
                    string path = r.Arguments.Substring(r.Arguments.IndexOf("--result \"") + 10).TrimEnd('"');
                    File.WriteAllText(path, Json.Write(new PenguSetupResult { Ok = true, PenguDir = @"D:\P", Debugger = "dbg" }));
                    return 0;
                };
                PenguSetupResult result = PenguSetup.InstallAndActivate(@"C:\app\pm.exe", Setup, t.Path, p);
                Assert.True(result.Ok);
                Assert.Equal(@"D:\P", result.PenguDir);
                Assert.Equal("dbg", result.Debugger);
            }
        }

        [Fact]
        public void InstallAndActivate_MissingResultFile()
        {
            using (var t = new TempDir())
            {
                var p = new FakeProcesses { OnRun = r => 5 };
                PenguSetupResult result = PenguSetup.InstallAndActivate(@"C:\app\pm.exe", Setup, t.Path, p);
                Assert.False(result.Ok);
                Assert.Equal("helper", result.FailedStep);
                Assert.Equal(5, result.ExitCode);
            }
        }

        [Fact]
        public void InstallAndActivate_IgnoresStaleResultFile()
        {
            using (var t = new TempDir())
            {
                t.Write("pengu-setup-result.json", Json.Write(new PenguSetupResult { Ok = true }));
                var p = new FakeProcesses { OnRun = r => 1 };
                PenguSetupResult result = PenguSetup.InstallAndActivate(@"C:\app\pm.exe", Setup, t.Path, p);
                Assert.False(result.Ok);
                Assert.Equal("helper", result.FailedStep);
            }
        }

        [Fact]
        public void InstallAndActivate_TimeoutIsHelperFailure()
        {
            using (var t = new TempDir())
            {
                var p = new FakeProcesses { OnRun = r => { throw new TimeoutException(); } };
                PenguSetupResult result = PenguSetup.InstallAndActivate(@"C:\app\pm.exe", Setup, t.Path, p);
                Assert.False(result.Ok);
                Assert.Equal("helper", result.FailedStep);
                Assert.Equal(-2, result.ExitCode);
            }
        }

        [Fact]
        public void InstallAndActivate_CancelledUac()
        {
            using (var t = new TempDir())
            {
                var p = new FakeProcesses { CancelElevation = true };
                Assert.Throws<ElevationCancelledException>(() =>
                    PenguSetup.InstallAndActivate(@"C:\app\pm.exe", Setup, t.Path, p));
            }
        }

        [Fact]
        public void SetActiveFalseRunsUninstallElevated()
        {
            var p = new FakeProcesses { OnRun = r => 0 };
            int code = PenguSetup.SetActive(@"D:\Pengu Loader", false, p);
            Assert.Equal(0, code);
            Assert.Equal(@"D:\Pengu Loader\Pengu Loader.exe", p.Requests[0].FileName);
            Assert.Equal("--uninstall", p.Requests[0].Arguments);
            Assert.True(p.Requests[0].Elevate);
            Assert.Equal(60000, p.Requests[0].TimeoutMs);
        }

        [Fact]
        public void SetActiveTrueRunsInstall()
        {
            var p = new FakeProcesses();
            PenguSetup.SetActive(@"D:\P", true, p);
            Assert.Equal("--install", p.Requests[0].Arguments);
        }

        [Fact]
        public void RunningBlockersListsRunningOnes()
        {
            var p = new FakeProcesses();
            p.Running.Add("LeagueClientUx");
            Assert.Equal(new[] { "LeagueClientUx" }, PenguSetup.RunningBlockers(p));
        }

        [Fact]
        public async Task DownloadSetupRejectsWrongHash()
        {
            using (var t = new TempDir())
            {
                var http = new FakeHttp();
                http.Files["https://x/setup.exe"] = new byte[] { 1, 2, 3 };
                var pin = new PenguPin { Version = "1.2.3", SetupUrl = "https://x/setup.exe", Sha256 = new string('a', 64) };
                await Assert.ThrowsAsync<ChecksumMismatchException>(() => PenguSetup.DownloadSetupAsync(http, pin, t.Path));
                Assert.False(File.Exists(Path.Combine(t.Path, "pengu-loader-v1.2.3-setup.exe")));
            }
        }

        [Fact]
        public async Task DownloadSetupAcceptsMatchingHashIgnoringCase()
        {
            using (var t = new TempDir())
            {
                byte[] bytes = { 1, 2, 3 };
                string hash;
                using (var sha = SHA256.Create()) hash = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");
                var http = new FakeHttp();
                http.Files["https://x/setup.exe"] = bytes;
                var pin = new PenguPin { Version = "1.2.3", SetupUrl = "https://x/setup.exe", Sha256 = hash.ToUpperInvariant() };
                string work = Path.Combine(t.Path, "new-dir");
                string path = await PenguSetup.DownloadSetupAsync(http, pin, work);
                Assert.Equal(Path.Combine(work, "pengu-loader-v1.2.3-setup.exe"), path);
                Assert.True(File.Exists(path));
            }
        }
    }
}
