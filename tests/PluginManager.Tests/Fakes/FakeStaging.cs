using System;
using System.Collections.Generic;
using System.IO;
using PluginManager.Platform;

namespace PluginManager.Tests.Fakes
{
    /// <summary>Stages into a folder under a TempDir instead of the admin-only Windows folder.</summary>
    public class FakeStaging : ISetupStaging
    {
        private readonly string _root;

        public List<string> Staged = new List<string>();
        public List<string> Removed = new List<string>();

        /// <summary>When set, Stage throws it.</summary>
        public Exception ThrowOnStage;

        /// <summary>Runs on the copy right after it is made (to change it, as a tampering test).</summary>
        public Action<string> AfterCopy;

        public FakeStaging(string root)
        {
            _root = root;
        }

        public string Stage(string setupPath)
        {
            if (ThrowOnStage != null) throw ThrowOnStage;
            string folder = Path.Combine(_root, "staged-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            string copy = Path.Combine(folder, Path.GetFileName(setupPath));
            File.Copy(setupPath, copy);
            if (AfterCopy != null) AfterCopy(copy);
            Staged.Add(copy);
            return copy;
        }

        public void Remove(string stagedPath)
        {
            Removed.Add(stagedPath);
            Directory.Delete(Path.GetDirectoryName(stagedPath), true);
        }
    }
}
