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
        public Func<ProcessRequest, int> OnRun = r => 0;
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

        public int Run(ProcessRequest request)
        {
            Requests.Add(request);
            if (request.Elevate && CancelElevation) throw new ElevationCancelledException();
            return OnRun(request);
        }
    }
}
