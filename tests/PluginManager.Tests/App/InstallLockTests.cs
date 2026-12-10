using System;
using System.Threading;
using PluginManager.App;
using Xunit;

namespace PluginManager.Tests.App
{
    public class InstallLockTests
    {
        private static string UniqueName()
        {
            return @"Local\LoLPluginManager.Test." + Guid.NewGuid().ToString("N");
        }

        private static InstallLock TakeOnOtherThread(string name)
        {
            InstallLock taken = null;
            var thread = new Thread(() =>
            {
                taken = InstallLock.TryTake(name);
                taken?.Dispose();
            });
            thread.Start();
            thread.Join();
            return taken;
        }

        [Fact]
        public void Name_IsTheSharedInstallMutex()
        {
            Assert.Equal(@"Local\LoLPluginManager.Install", InstallLock.Name);
        }

        [Fact]
        public void HeldLock_RefusesAnotherHolder_UntilReleased()
        {
            string name = UniqueName();
            InstallLock first = InstallLock.TryTake(name);
            Assert.NotNull(first);
            Assert.Null(TakeOnOtherThread(name));

            first.Dispose();
            Assert.NotNull(TakeOnOtherThread(name));
        }

        [Fact]
        public void AbandonedLock_CountsAsTaken()
        {
            string name = UniqueName();
            // A thread that takes the lock and ends without releasing it abandons the mutex.
            var thread = new Thread(() => InstallLock.TryTake(name));
            thread.Start();
            thread.Join();

            using (InstallLock again = InstallLock.TryTake(name))
                Assert.NotNull(again);
        }
    }
}
