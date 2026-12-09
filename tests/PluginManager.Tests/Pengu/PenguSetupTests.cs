using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
        private const string SetupName = "pengu-loader-v1.2.3-setup.exe";
        private static readonly string Pin = new string('a', 64);

        private static string Sha256Hex(byte[] bytes)
        {
            using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }

        // Fake environment: a downloaded setup file and its pin; running the setup registers the install location,
        // "--install" writes the IFEO value. The helper stages into a TempDir folder instead of %SystemRoot%\Temp.
        private class Env
        {
            public FakeProcesses Processes = new FakeProcesses();
            public FakeRegistry Registry = new FakeRegistry();
            public FakeStaging Staging;
            public string Dir;
            public string SetupPath;
            public string Sha;
            public int SetupExit;
            public int InstallExit;
            public bool RegisterLocation = true;
            public bool WriteDebugger = true;

            public Env(TempDir t)
            {
                Dir = t.Sub("Pengu Loader");
                File.WriteAllText(Path.Combine(Dir, "core.dll"), "x");
                byte[] setupBytes = { 0x4D, 0x5A, 1, 2, 3 };
                SetupPath = Path.Combine(t.Sub("download"), SetupName);
                File.WriteAllBytes(SetupPath, setupBytes);
                Sha = Sha256Hex(setupBytes);
                Staging = new FakeStaging(t.Sub("protected"));
                Processes.OnRun = r =>
                {
                    if (Path.GetFileName(r.FileName) == SetupName)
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
                PenguSetupResult result = PenguSetup.RunHelper(env.SetupPath, env.Sha, t.Sub("logs"), env.Processes, env.Registry, env.Staging, lines.Add);

                Assert.True(result.Ok);
                Assert.Null(result.FailedStep);
                Assert.Equal(env.Dir, result.PenguDir);
                Assert.Equal(PenguStatus.ExpectedDebugger(env.Dir), result.Debugger);
                Assert.Equal(2, env.Processes.Requests.Count);
                // The setup runs from the helper's own protected copy, never from the downloaded file.
                Assert.Equal(env.Staging.Staged.Single(), env.Processes.Requests[0].FileName);
                Assert.NotEqual(env.SetupPath, env.Processes.Requests[0].FileName);
                Assert.Equal(env.Staging.Staged, env.Staging.Removed);
                Assert.False(File.Exists(env.Staging.Staged.Single()));
                Assert.Contains(lines, l => l.Contains("SHA-256 of the copy matches " + env.Sha));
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
                    PenguSetupResult result = PenguSetup.RunHelper(env.SetupPath, env.Sha, t.Sub("logs"), env.Processes, env.Registry, env.Staging, lines.Add);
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
                PenguSetupResult result = PenguSetup.RunHelper(env.SetupPath, env.Sha, t.Sub("logs"), env.Processes, env.Registry, env.Staging, s => { });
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
                PenguSetupResult result = PenguSetup.RunHelper(env.SetupPath, env.Sha, t.Sub("logs"), env.Processes, env.Registry, env.Staging, s => { });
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
                PenguSetupResult result = PenguSetup.RunHelper(env.SetupPath, env.Sha, t.Sub("logs"), env.Processes, env.Registry, env.Staging, s => { });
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
                PenguSetupResult result = PenguSetup.RunHelper(env.SetupPath, env.Sha, t.Sub("logs"), env.Processes, env.Registry, env.Staging, s => { });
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
                PenguSetupResult result = PenguSetup.RunHelper(env.SetupPath, env.Sha, t.Sub("logs"), env.Processes, env.Registry, env.Staging, lines.Add);
                Assert.False(result.Ok);
                Assert.Equal("setup", result.FailedStep);
                Assert.Equal(-2, result.ExitCode);
                Assert.Contains(lines, l => l.Contains("too slow"));
            }
        }

        [Fact]
        public void RunHelper_RefusesACopyThatDoesNotMatchThePin()
        {
            using (var t = new TempDir())
            {
                var env = new Env(t);
                // The file was swapped after the normal-rights check: the helper's copy has other bytes.
                env.Staging.AfterCopy = copy => File.WriteAllBytes(copy, new byte[] { 0x4D, 0x5A, 6, 6, 6 });
                var lines = new List<string>();
                PenguSetupResult result = PenguSetup.RunHelper(env.SetupPath, env.Sha, t.Sub("logs"), env.Processes, env.Registry, env.Staging, lines.Add);

                Assert.False(result.Ok);
                Assert.Equal("setup", result.FailedStep);
                Assert.Equal(PenguSetup.SetupHashMismatch, result.ExitCode);
                Assert.Equal(-3, result.ExitCode);
                Assert.Empty(env.Processes.Requests);
                Assert.Equal(env.Staging.Staged, env.Staging.Removed);
                Assert.Contains(lines, l => l.Contains("expected " + env.Sha) && l.Contains("not run"));
            }
        }

        [Fact]
        public void RunHelper_ComparesThePinIgnoringCaseAndRefusesAMissingPin()
        {
            using (var t = new TempDir())
            {
                var env = new Env(t);
                Assert.True(PenguSetup.RunHelper(env.SetupPath, env.Sha.ToUpperInvariant(), t.Sub("logs"), env.Processes, env.Registry, env.Staging, s => { }).Ok);

                var bare = new Env(t);
                PenguSetupResult result = PenguSetup.RunHelper(bare.SetupPath, null, t.Sub("logs"), bare.Processes, bare.Registry, bare.Staging, s => { });
                Assert.Equal(PenguSetup.SetupHashMismatch, result.ExitCode);
                Assert.Empty(bare.Processes.Requests);
            }
        }

        [Fact]
        public void RunHelper_StagingFailureRunsNothing()
        {
            using (var t = new TempDir())
            {
                var env = new Env(t);
                env.Staging.ThrowOnStage = new UnauthorizedAccessException("no access");
                var lines = new List<string>();
                PenguSetupResult result = PenguSetup.RunHelper(env.SetupPath, env.Sha, t.Sub("logs"), env.Processes, env.Registry, env.Staging, lines.Add);
                Assert.False(result.Ok);
                Assert.Equal("setup", result.FailedStep);
                Assert.Equal(PenguSetup.SetupStagingFailed, result.ExitCode);
                Assert.Empty(env.Processes.Requests);
                Assert.Contains(lines, l => l.Contains("protected folder") && l.Contains("no access"));
            }
        }

        [Fact]
        public void HelperRequestQuotesPathsPassesThePinAndElevates()
        {
            ProcessRequest r = PenguSetup.HelperRequest(@"C:\app\PluginManager.exe", @"C:\my work\setup.exe", Pin, @"C:\my work\result.json",
                (IntPtr)42);
            Assert.Equal(@"C:\app\PluginManager.exe", r.FileName);
            Assert.Equal("--elevated-pengu-setup \"C:\\my work\\setup.exe\" --sha256 " + Pin + " --result \"C:\\my work\\result.json\"", r.Arguments);
            Assert.True(r.Elevate);
            Assert.Equal(600000, r.TimeoutMs);
            Assert.Equal((IntPtr)42, r.OwnerWindow);

            // The helper reads back exactly what was sent.
            PluginManager.App.Options o = PluginManager.App.Options.Parse(new[]
                { "--elevated-pengu-setup", @"C:\my work\setup.exe", "--sha256", Pin, "--result", @"C:\my work\result.json" });
            Assert.Equal(@"C:\my work\setup.exe", o.ElevatedSetupPath);
            Assert.Equal(Pin, o.ElevatedSetupSha256);
            Assert.Equal(@"C:\my work\result.json", o.ResultPath);
        }

        [Fact]
        public void ProtectedFolderGrantsOnlyAdministratorsAndSystemAndInheritsNothing()
        {
            System.Security.AccessControl.DirectorySecurity s = AdminOnlyStaging.FolderSecurity();
            var admins = new System.Security.Principal.SecurityIdentifier(System.Security.Principal.WellKnownSidType.BuiltinAdministratorsSid, null);
            var system = new System.Security.Principal.SecurityIdentifier(System.Security.Principal.WellKnownSidType.LocalSystemSid, null);

            Assert.True(s.AreAccessRulesProtected);
            Assert.Equal(admins, s.GetOwner(typeof(System.Security.Principal.SecurityIdentifier)));
            var rules = s.GetAccessRules(true, true, typeof(System.Security.Principal.SecurityIdentifier))
                .Cast<System.Security.AccessControl.FileSystemAccessRule>().ToList();
            Assert.Equal(2, rules.Count);
            Assert.All(rules, r =>
            {
                Assert.Equal(System.Security.AccessControl.AccessControlType.Allow, r.AccessControlType);
                Assert.Equal(System.Security.AccessControl.FileSystemRights.FullControl, r.FileSystemRights);
                Assert.False(r.IsInherited);
            });
            Assert.Contains(rules, r => admins.Equals(r.IdentityReference));
            Assert.Contains(rules, r => system.Equals(r.IdentityReference));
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
                PenguSetupResult result = PenguSetup.InstallAndActivate(@"C:\app\pm.exe", Setup, Pin, t.Path, p, (IntPtr)7);
                Assert.True(result.Ok);
                Assert.Equal(@"D:\P", result.PenguDir);
                Assert.Equal("dbg", result.Debugger);
                Assert.Contains("--sha256 " + Pin, p.Requests[0].Arguments);
                Assert.Equal((IntPtr)7, p.Requests[0].OwnerWindow);
            }
        }

        [Fact]
        public void InstallAndActivate_MissingResultFile()
        {
            using (var t = new TempDir())
            {
                var p = new FakeProcesses { OnRun = r => 5 };
                PenguSetupResult result = PenguSetup.InstallAndActivate(@"C:\app\pm.exe", Setup, Pin, t.Path, p);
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
                PenguSetupResult result = PenguSetup.InstallAndActivate(@"C:\app\pm.exe", Setup, Pin, t.Path, p);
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
                PenguSetupResult result = PenguSetup.InstallAndActivate(@"C:\app\pm.exe", Setup, Pin, t.Path, p);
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
                    PenguSetup.InstallAndActivate(@"C:\app\pm.exe", Setup, Pin, t.Path, p));
            }
        }

        [Fact]
        public void SetActiveFalseRunsUninstallElevated()
        {
            var p = new FakeProcesses { OnRun = r => 0 };
            int code = PenguSetup.SetActive(@"D:\Pengu Loader", false, p, (IntPtr)9);
            Assert.Equal(0, code);
            Assert.Equal(@"D:\Pengu Loader\Pengu Loader.exe", p.Requests[0].FileName);
            Assert.Equal("--uninstall", p.Requests[0].Arguments);
            Assert.True(p.Requests[0].Elevate);
            Assert.Equal(60000, p.Requests[0].TimeoutMs);
            Assert.Equal((IntPtr)9, p.Requests[0].OwnerWindow);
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
