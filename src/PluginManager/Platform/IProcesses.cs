using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;

namespace PluginManager.Platform
{
    public class ProcessRequest
    {
        public string FileName;
        public string Arguments;
        public bool Elevate;
        public int TimeoutMs = 300000;

        /// <summary>Window that owns the administrator prompt, so it opens in front of the app; zero for none.</summary>
        public IntPtr OwnerWindow;
    }

    /// <summary>The files a running process has loaded. Readable is false when Windows refused to list them.</summary>
    public class ModuleList
    {
        public bool Running;
        public bool Readable;
        public IList<string> Paths = new List<string>();
    }

    public class ElevationCancelledException : Exception
    {
        public ElevationCancelledException() : base("The administrator prompt was declined.") { }
    }

    public interface IProcesses
    {
        bool IsRunning(string processName);

        /// <summary>Path of the first matching process's executable, or null when unknown.</summary>
        string MainModulePath(string processName);

        /// <summary>The loaded modules of the first matching process. Read-only; never throws for an unreadable process.</summary>
        ModuleList ModulesOf(string processName);

        /// <summary>Main-module paths of every process with that name; unreadable ones are left out. Never throws.</summary>
        IList<string> MainModulePaths(string processName);

        /// <summary>Starts the file without waiting and without elevation, in the file's folder.</summary>
        void Start(string fileName);

        /// <summary>Runs and waits. Returns the exit code; throws ElevationCancelledException or TimeoutException.</summary>
        int Run(ProcessRequest request);
    }

    public class WindowsProcesses : IProcesses
    {
        public bool IsRunning(string processName)
        {
            Process[] list = Process.GetProcessesByName(processName);
            try { return list.Length > 0; }
            finally { foreach (Process p in list) p.Dispose(); }
        }

        public string MainModulePath(string processName)
        {
            Process[] list = Process.GetProcessesByName(processName);
            try
            {
                foreach (Process p in list)
                {
                    try { return p.MainModule.FileName; }
                    catch (Win32Exception) { }
                    catch (InvalidOperationException) { }
                }
                return null;
            }
            finally { foreach (Process p in list) p.Dispose(); }
        }

        public IList<string> MainModulePaths(string processName)
        {
            var paths = new List<string>();
            Process[] list = Process.GetProcessesByName(processName);
            try
            {
                foreach (Process p in list)
                {
                    try { paths.Add(p.MainModule.FileName); }
                    catch (Win32Exception) { }
                    catch (InvalidOperationException) { }
                }
                return paths;
            }
            finally { foreach (Process p in list) p.Dispose(); }
        }

        public void Start(string fileName)
        {
            var psi = new ProcessStartInfo(fileName)
            {
                UseShellExecute = true,
                WorkingDirectory = Path.GetDirectoryName(fileName)
            };
            using (Process.Start(psi)) { }
        }

        public ModuleList ModulesOf(string processName)
        {
            Process[] list = Process.GetProcessesByName(processName);
            try
            {
                if (list.Length == 0) return new ModuleList();
                var result = new ModuleList { Running = true };
                try
                {
                    foreach (ProcessModule module in list[0].Modules)
                    {
                        result.Paths.Add(module.FileName);
                        module.Dispose();
                    }
                    result.Readable = true;
                }
                // Access denied (a client started as administrator) or the process exited meanwhile.
                catch (Win32Exception) { result.Paths.Clear(); }
                catch (InvalidOperationException) { result.Paths.Clear(); }
                return result;
            }
            finally { foreach (Process p in list) p.Dispose(); }
        }

        public int Run(ProcessRequest request)
        {
            var psi = new ProcessStartInfo(request.FileName, request.Arguments ?? "");
            if (request.Elevate)
            {
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                // ShellExecute only passes a parent window when error dialogs are allowed; without one the
                // UAC prompt can open behind other windows after a long download.
                if (request.OwnerWindow != IntPtr.Zero)
                {
                    psi.ErrorDialog = true;
                    psi.ErrorDialogParentHandle = request.OwnerWindow;
                }
            }
            else
            {
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
            }

            Process process;
            try { process = Process.Start(psi); }
            catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
            {
                throw new ElevationCancelledException();
            }

            using (process)
            {
                if (!process.WaitForExit(request.TimeoutMs))
                {
                    try { process.Kill(); } catch (Exception) { }
                    throw new TimeoutException(request.FileName + " did not finish in " + request.TimeoutMs + " ms.");
                }
                return process.ExitCode;
            }
        }
    }
}
