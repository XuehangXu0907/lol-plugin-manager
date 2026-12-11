using System;
using System.Diagnostics;
using System.Linq;
using PluginManager.Platform;
using Xunit;

namespace PluginManager.Tests.Platform
{
    public class WindowsProcessesTests
    {
        // Reads the module list of a process of this user (the test host itself): read-only.
        [Fact]
        public void ModulesOfARunningProcessAreListed()
        {
            string name;
            using (Process self = Process.GetCurrentProcess()) name = self.ProcessName;
            ModuleList modules = new WindowsProcesses().ModulesOf(name);
            Assert.True(modules.Running);
            Assert.True(modules.Readable);
            Assert.Contains(modules.Paths, p => p.EndsWith(@"\kernel32.dll", StringComparison.OrdinalIgnoreCase));
        }

        [Fact]
        public void MainModulePaths_UnknownProcess_IsEmpty()
        {
            Assert.Empty(new WindowsProcesses().MainModulePaths("leagueforge-no-such-process-" + Guid.NewGuid().ToString("N")));
        }

        [Fact]
        public void MainModulePaths_ThisProcess_ContainsItsPath()
        {
            string name, path;
            using (Process self = Process.GetCurrentProcess())
            {
                name = self.ProcessName;
                path = self.MainModule.FileName;
            }
            Assert.Contains(path, new WindowsProcesses().MainModulePaths(name), StringComparer.OrdinalIgnoreCase);
        }

        [Fact]
        public void MissingProcessIsNotRunning()
        {
            ModuleList modules = new WindowsProcesses().ModulesOf("leagueforge-no-such-process-" + Guid.NewGuid().ToString("N"));
            Assert.False(modules.Running);
            Assert.Empty(modules.Paths);
        }
    }
}
