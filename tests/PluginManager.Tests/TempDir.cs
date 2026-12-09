using System;
using System.Diagnostics;
using System.IO;

namespace PluginManager.Tests
{
    public sealed class TempDir : IDisposable
    {
        public string Path { get; }

        public TempDir()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "plm-tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);
        }

        public string Sub(params string[] parts)
        {
            string full = System.IO.Path.Combine(Path, System.IO.Path.Combine(parts));
            Directory.CreateDirectory(full);
            return full;
        }

        public void Write(string relativePath, string content)
        {
            string full = System.IO.Path.Combine(Path, relativePath);
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(full));
            File.WriteAllText(full, content);
        }

        public static void MakeJunction(string link, string target)
        {
            RunCmd("mklink /J \"" + link + "\" \"" + target + "\"");
        }

        public void Dispose()
        {
            if (!Directory.Exists(Path)) return;
            // Remove junctions first so a target outside the temp dir is never deleted.
            foreach (string dir in Directory.GetDirectories(Path, "*", SearchOption.AllDirectories))
            {
                if (!Directory.Exists(dir)) continue;
                if ((File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0)
                    RunCmd("rmdir \"" + dir + "\"");
            }
            try { Directory.Delete(Path, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }

        private static void RunCmd(string args)
        {
            var psi = new ProcessStartInfo("cmd.exe", "/c " + args)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using (var p = Process.Start(psi))
            {
                p.StandardOutput.ReadToEnd();
                p.StandardError.ReadToEnd();
                p.WaitForExit();
                if (p.ExitCode != 0) throw new IOException("cmd /c " + args + " failed with " + p.ExitCode);
            }
        }
    }
}
