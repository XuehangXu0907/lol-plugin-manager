using System;
using System.Threading;

namespace PluginManager.App
{
    /// <summary>One process at a time changes plugin files: the window and the background mode both take this
    /// named mutex. A mutex belongs to the thread that took it, so Dispose must run on that same thread.</summary>
    public sealed class InstallLock : IDisposable
    {
        public const string Name = @"Local\LoLPluginManager.Install";

        private Mutex _mutex;

        private InstallLock(Mutex mutex)
        {
            _mutex = mutex;
        }

        /// <summary>The lock, or null when another process or thread holds it. Never waits.</summary>
        public static InstallLock TryTake(string name = Name)
        {
            Mutex mutex;
            try
            {
                mutex = new Mutex(false, name);
            }
            catch (UnauthorizedAccessException)
            {
                // Created by a process this one may not open (for example an elevated one): treat it as held.
                return null;
            }
            bool taken;
            try
            {
                taken = mutex.WaitOne(0);
            }
            catch (AbandonedMutexException)
            {
                // The previous holder ended without releasing it: the lock is ours now.
                taken = true;
            }
            if (taken) return new InstallLock(mutex);
            mutex.Dispose();
            return null;
        }

        public void Dispose()
        {
            if (_mutex == null) return;
            try { _mutex.ReleaseMutex(); }
            catch (ApplicationException) { }
            _mutex.Dispose();
            _mutex = null;
        }
    }
}
