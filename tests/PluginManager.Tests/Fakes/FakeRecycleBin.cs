using System.Collections.Generic;
using PluginManager.Platform;

namespace PluginManager.Tests.Fakes
{
    public sealed class FakeRecycleBin : IRecycleBin
    {
        public List<string> Sent { get; } = new List<string>();
        public void Send(string path) { Sent.Add(path); }
    }
}
