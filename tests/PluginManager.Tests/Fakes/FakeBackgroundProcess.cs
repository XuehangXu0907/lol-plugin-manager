using System.Collections.Generic;
using PluginManager.App;

namespace PluginManager.Tests.Fakes
{
    public class FakeBackgroundProcess : IBackgroundProcess
    {
        public bool Running { get; set; }
        public List<string> Calls { get; } = new List<string>();

        public bool IsRunning() { return Running; }

        public void Start()
        {
            Calls.Add("start");
            Running = true;
        }

        public void Stop()
        {
            Calls.Add("stop");
            Running = false;
        }
    }
}
