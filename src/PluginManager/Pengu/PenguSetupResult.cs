using System.Runtime.Serialization;

namespace PluginManager.Pengu
{
    // Written by the elevated helper and read back by the normal-rights manager.
    [DataContract]
    public class PenguSetupResult
    {
        [DataMember(Name = "ok")] public bool Ok { get; set; }

        // One of: setup, locate, activate, verify, helper; null on success.
        [DataMember(Name = "failedStep")] public string FailedStep { get; set; }

        [DataMember(Name = "exitCode")] public int ExitCode { get; set; }
        [DataMember(Name = "penguDir")] public string PenguDir { get; set; }
        [DataMember(Name = "debugger")] public string Debugger { get; set; }
    }
}
