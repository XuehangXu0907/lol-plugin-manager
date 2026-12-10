using System.Collections.Generic;
using PluginManager.Platform;

namespace PluginManager.Tests.Fakes
{
    public class FakeShortcuts : IShortcuts
    {
        public List<(string Link, string Target)> Created { get; } = new List<(string Link, string Target)>();

        public List<string> Arguments { get; } = new List<string>();

        public void Create(string linkPath, string targetPath, string description, string arguments = "")
        {
            Created.Add((linkPath, targetPath));
            Arguments.Add(arguments);
        }
    }
}
