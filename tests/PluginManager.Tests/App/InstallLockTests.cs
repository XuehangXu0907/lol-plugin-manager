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
        public void LockThisUserMayNotOpen_CountsAsHeld()
        {
            string name = UniqueName();
            var security = new System.Security.AccessControl.MutexSecurity();
            security.AddAccessRule(new System.Security.AccessControl.MutexAccessRule(
                System.Security.Principal.WindowsIdentity.GetCurrent().User,
                System.Security.AccessControl.MutexRights.FullControl,
                System.Security.AccessControl.AccessControlType.Deny));
            bool created;
            using (new Mutex(false, name, out created, security))
            {
                Assert.True(created);
                // Same thread on purpose: an exception here fails the test instead of vanishing on a helper thread.
                Assert.Null(InstallLock.TryTake(name));
            }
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
