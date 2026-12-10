using System;
using System.IO;
using System.Text;

namespace PluginManager.App
{
    public static class Log
    {
        private const long MaxBytes = 512 * 1024;
        private const int KeepBytes = 256 * 1024;
        private static readonly object Gate = new object();

        public static string FilePath { get; private set; }

        /// <summary>The window logs to log.txt; the background mode to its own file, so two processes never share one.</summary>
        public static void Init(string dir, string fileName = "log.txt")
        {
            try
            {
                lock (Gate)
                {
                    Directory.CreateDirectory(dir);
                    FilePath = Path.Combine(dir, fileName);
                    Trim(FilePath);
                }
            }
            catch (Exception) { }
        }

        private static void Trim(string path)
        {
            if (!File.Exists(path) || new FileInfo(path).Length <= MaxBytes) return;
            byte[] all = File.ReadAllBytes(path);
            int start = all.Length - KeepBytes;
            // Start at a line boundary: skip to just after the next newline unless the cut is already on one.
            if (all[start - 1] != (byte)'\n')
            {
                int nl = Array.IndexOf(all, (byte)'\n', start);
                start = nl < 0 ? all.Length : nl + 1;
            }
            var tail = new byte[all.Length - start];
            Array.Copy(all, start, tail, 0, tail.Length);
            File.WriteAllBytes(path, tail);
        }

        public static void Info(string message)
        {
            Write("INFO", message, null);
        }

        public static void Error(string message, Exception e = null)
        {
            Write("ERROR", message, e);
        }

        private static void Write(string level, string message, Exception e)
        {
            try
            {
                lock (Gate)
                {
                    if (FilePath == null) return;
                    var sb = new StringBuilder();
                    sb.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")).Append(' ').Append(level).Append(' ').Append(message).Append('\n');
                    // The whole exception (inner exceptions and stack traces), indented under its line.
                    if (e != null)
                        foreach (string line in e.ToString().Split(new[] { "\r\n", "\n" }, StringSplitOptions.None))
                            sb.Append("    ").Append(line).Append('\n');
                    File.AppendAllText(FilePath, sb.ToString(), new UTF8Encoding(false));
                }
            }
            catch (Exception) { }
        }
    }
}
