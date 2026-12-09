using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Threading.Tasks;
using PluginManager.Catalogs;
using PluginManager.Core;
using PluginManager.Platform;
using PluginManager.Releases;

namespace PluginManager.Pengu
{
    public static class PenguSetup
    {
        public const string UninstallKey =
            @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\{3975A51B-215D-4331-A521-C54C85D1640F}_is1";

        public static readonly string[] BlockingProcesses = { "LeagueClientUx", "Pengu Loader" };

        public const string ResultFileName = "pengu-setup-result.json";

        // Exit code reported for a step whose process could not run to completion.
        private const int ProcessFailure = -2;

        /// <summary>The helper's copy of the setup does not match the pinned SHA-256, so it was not run.</summary>
        public const int SetupHashMismatch = -3;

        /// <summary>The helper could not copy the setup into its protected folder (or hash that copy).</summary>
        public const int SetupStagingFailed = -4;

        public static List<string> RunningBlockers(IProcesses processes)
        {
            var list = new List<string>();
            foreach (string name in BlockingProcesses)
                if (processes.IsRunning(name)) list.Add(name);
            return list;
        }

        public static async Task<string> DownloadSetupAsync(IHttp http, PenguPin pin, string workDir)
        {
            Directory.CreateDirectory(workDir);
            string path = Path.Combine(workDir, "pengu-loader-v" + pin.Version + "-setup.exe");
            await http.DownloadAsync(pin.SetupUrl, path).ConfigureAwait(false);
            string actual = Downloader.Sha256Of(path);
            if (!string.Equals(actual, pin.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                try { File.Delete(path); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                throw new ChecksumMismatchException(pin.Sha256, actual);
            }
            return path;
        }

        public static string SetupArguments(string logPath)
        {
            return "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP- /LOG=\"" + logPath + "\"";
        }

        // The pinned SHA-256 goes along so the elevated helper can check its own copy of the setup.
        public static ProcessRequest HelperRequest(string selfExe, string setupPath, string sha256, string resultPath,
            IntPtr ownerWindow = default(IntPtr))
        {
            return new ProcessRequest
            {
                FileName = selfExe,
                Arguments = "--elevated-pengu-setup \"" + setupPath + "\" --sha256 " + sha256 + " --result \"" + resultPath + "\"",
                Elevate = true,
                TimeoutMs = 600000,
                OwnerWindow = ownerWindow
            };
        }

        // Runs inside the elevated helper process. Never throws: every failure becomes a result.
        public static PenguSetupResult RunHelper(string setupPath, string expectedSha256, string logDir,
            IProcesses processes, IRegistry registry, ISetupStaging staging, Action<string> log)
        {
            // 1. Silent setup, run from a copy that only administrators can change, after checking that copy.
            //    The download was checked by the normal-rights process in the user's %TEMP%; it could have been
            //    swapped while the UAC prompt was open.
            string staged;
            try
            {
                staged = staging.Stage(setupPath);
                log("setup: copied to " + staged);
            }
            catch (Exception ex) when (IsFileError(ex))
            {
                log("setup: could not copy the setup into a protected folder: " + ex.Message);
                return Fail("setup", SetupStagingFailed);
            }

            int exit;
            try
            {
                string actual;
                try { actual = Downloader.Sha256Of(staged); }
                catch (Exception ex) when (IsFileError(ex))
                {
                    log("setup: could not read the copy: " + ex.Message);
                    return Fail("setup", SetupStagingFailed);
                }
                if (string.IsNullOrEmpty(expectedSha256) || !string.Equals(actual, expectedSha256, StringComparison.OrdinalIgnoreCase))
                {
                    log("setup: SHA-256 of the copy is " + actual + ", expected " + (string.IsNullOrEmpty(expectedSha256) ? "(none given)" : expectedSha256)
                        + "; the setup was not run");
                    return Fail("setup", SetupHashMismatch);
                }
                log("setup: SHA-256 of the copy matches " + actual);

                string logPath = Path.Combine(logDir, "pengu-setup.log");
                if (!TryRun(processes, new ProcessRequest
                    {
                        FileName = staged,
                        Arguments = SetupArguments(logPath),
                        Elevate = false,
                        TimeoutMs = 300000
                    }, "setup", log, out exit) || exit != 0)
                    return Fail("setup", exit);
            }
            finally
            {
                try { staging.Remove(staged); }
                catch (Exception ex) when (IsFileError(ex)) { log("setup: could not remove the copy: " + ex.Message); }
            }

            // 2. Where did it install?
            string dir = registry.GetString(Hive.LocalMachine, UninstallKey, "InstallLocation");
            if (dir != null) dir = dir.Trim().TrimEnd('\\');
            log("locate: InstallLocation = " + (dir ?? "(missing)"));
            if (!PenguLocator.IsPenguDir(dir)) return Fail("locate", 0);

            // 3. Activate.
            if (!TryRun(processes, new ProcessRequest
                {
                    FileName = dir + "\\Pengu Loader.exe",
                    Arguments = "--install",
                    Elevate = false,
                    TimeoutMs = 60000
                }, "activate", log, out exit) || exit != 0)
                return Fail("activate", exit);

            // 4. Verify.
            PenguInfo info;
            try
            {
                info = PenguStatus.Read(dir, registry);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                log("verify: could not read the Pengu Loader status: " + ex.Message);
                return Fail("verify", ProcessFailure);
            }
            log("verify: Debugger = " + (info.DebuggerValue ?? "(missing)") + ", activated = " + info.Activated);
            if (!info.Activated) return Fail("verify", 0);

            return new PenguSetupResult { Ok = true, PenguDir = dir, Debugger = info.DebuggerValue };
        }

        public static PenguSetupResult InstallAndActivate(string selfExe, string setupPath, string sha256, string workDir,
            IProcesses processes, IntPtr ownerWindow = default(IntPtr))
        {
            string resultPath = Path.Combine(workDir, ResultFileName);
            try { File.Delete(resultPath); } catch (IOException) { } catch (UnauthorizedAccessException) { }

            int exit;
            try { exit = processes.Run(HelperRequest(selfExe, setupPath, sha256, resultPath, ownerWindow)); }
            catch (TimeoutException) { return Fail("helper", ProcessFailure); }

            try
            {
                PenguSetupResult result = Json.Parse<PenguSetupResult>(File.ReadAllText(resultPath));
                if (result != null) return result;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (FormatException) { }
            return Fail("helper", exit);
        }

        public static int SetActive(string penguDir, bool active, IProcesses processes, IntPtr ownerWindow = default(IntPtr))
        {
            return processes.Run(new ProcessRequest
            {
                FileName = penguDir + "\\Pengu Loader.exe",
                Arguments = active ? "--install" : "--uninstall",
                Elevate = true,
                TimeoutMs = 60000,
                OwnerWindow = ownerWindow
            });
        }

        private static bool IsFileError(Exception ex)
        {
            return ex is IOException || ex is UnauthorizedAccessException || ex is System.Security.SecurityException
                || ex is InvalidOperationException || ex is ArgumentException || ex is NotSupportedException;
        }

        private static bool TryRun(IProcesses processes, ProcessRequest request, string step, Action<string> log,
            out int exitCode)
        {
            log(step + ": running " + request.FileName + " " + request.Arguments);
            try
            {
                exitCode = processes.Run(request);
                log(step + ": exit code " + exitCode);
                return true;
            }
            catch (Exception ex) when (ex is TimeoutException || ex is Win32Exception || ex is IOException ||
                                       ex is InvalidOperationException)
            {
                exitCode = ProcessFailure;
                log(step + ": failed: " + ex.Message);
                return false;
            }
        }

        private static PenguSetupResult Fail(string step, int exitCode)
        {
            return new PenguSetupResult { Ok = false, FailedStep = step, ExitCode = exitCode };
        }
    }
}
