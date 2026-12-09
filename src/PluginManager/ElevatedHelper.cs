using System;
using System.IO;
using System.Text;
using PluginManager.App;
using PluginManager.Core;
using PluginManager.Pengu;
using PluginManager.Platform;

namespace PluginManager
{
    /// <summary>The windowless administrator run: does the Pengu setup and reports through a result file.</summary>
    internal static class ElevatedHelper
    {
        // Exit codes: 0 = installed and on, 1 = a step failed, 2 = no result could be written.
        public const int Ok = 0;
        public const int Failed = 1;
        public const int NoResult = 2;

        public static int Run(Options options, string dataDir, IProcesses processes, IRegistry registry, ISetupStaging staging)
        {
            PenguSetupResult result;
            try
            {
                try { Directory.CreateDirectory(dataDir); } catch (Exception) { }
                Log.Init(dataDir);
                Log.Info("Elevated Pengu setup helper starting.");
                result = PenguSetup.RunHelper(options.ElevatedSetupPath, options.ElevatedSetupSha256, dataDir, processes, registry,
                    staging, Log.Info);
            }
            catch (Exception ex)
            {
                // Never let the elevated process die unhandled: report a failed result instead.
                Log.Error("Elevated Pengu setup helper failed.", ex);
                result = new PenguSetupResult { Ok = false, FailedStep = "helper", ExitCode = -2 };
            }

            try
            {
                if (string.IsNullOrEmpty(options.ResultPath)) return NoResult;
                Directory.CreateDirectory(Path.GetDirectoryName(options.ResultPath));
                File.WriteAllText(options.ResultPath, Json.Write(result), new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                Log.Error("Could not write the helper result.", ex);
                return NoResult;
            }
            return result.Ok ? Ok : Failed;
        }
    }
}
