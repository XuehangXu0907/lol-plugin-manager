using System;
using System.Collections.Generic;
using PluginManager.Platform;

namespace PluginManager.Tests.Fakes
{
    public class FakeShortcuts : IShortcuts
    {
        public List<(string Link, string Target)> Created { get; } = new List<(string Link, string Target)>();

        public List<string> Arguments { get; } = new List<string>();

        public List<string> IconRefreshes { get; } = new List<string>();

        /// <summary>What ReadTarget answers, by link path; a link missing here reads as unreadable (null).</summary>
        public Dictionary<string, string> Targets { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public void Create(string linkPath, string targetPath, string description, string arguments = "")
        {
            Created.Add((linkPath, targetPath));
            Arguments.Add(arguments);
        }

        public void RefreshIcon(string targetPath)
        {
            IconRefreshes.Add(targetPath);
        }

        public string ReadTarget(string linkPath)
        {
            string target;
            return Targets.TryGetValue(linkPath, out target) ? target : null;
        }
    }
}
