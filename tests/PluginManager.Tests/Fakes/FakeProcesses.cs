using System;
using System.Collections.Generic;
using PluginManager.Platform;

namespace PluginManager.Tests.Fakes
{
    public class FakeProcesses : IProcesses
    {
        public HashSet<string> Running = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> ModulePaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public List<ProcessRequest> Requests = new List<ProcessRequest>();
        public Dictionary<string, ModuleList> Modules = new Dictionary<string, ModuleList>(StringComparer.OrdinalIgnoreCase);
        public List<string> ModuleRequests = new List<string>();
        public Func<ProcessRequest, int> OnRun = r => 0;
        /// <summary>Process name → main-module paths of every process with that name.</summary>
        public Dictionary<string, List<string>> AllModulePaths = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        public List<string> Started = new List<string>();
        public bool CancelElevation;

        public bool IsRunning(string processName)
        {
            return Running.Contains(processName);
        }

        public string MainModulePath(string processName)
        {
            string path;
            return ModulePaths.TryGetValue(processName, out path) ? path : null;
        }

        public IList<string> MainModulePaths(string processName)
        {
            List<string> paths;
            return AllModulePaths.TryGetValue(processName, out paths) ? new List<string>(paths) : new List<string>();
        }

        public void Start(string fileName)
        {
            Started.Add(fileName);
        }

        public ModuleList ModulesOf(string processName)
        {
            ModuleRequests.Add(processName);
            ModuleList modules;
            return Modules.TryGetValue(processName, out modules) ? modules : new ModuleList();
        }

        public int Run(ProcessRequest request)
        {
            Requests.Add(request);
            if (request.Elevate && CancelElevation) throw new ElevationCancelledException();
            return OnRun(request);
        }
    }
}
