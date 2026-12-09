using System;
using System.IO;
using System.Security;
using PluginManager.Platform;
using Xunit;

namespace PluginManager.Tests.Platform
{
    // Only the error handling is tested; the real registry is never read from tests.
    public class WindowsRegistryTests
    {
        [Fact]
        public void UnreadableOrVanishedKeysReadAsMissing()
        {
            Assert.Null(WindowsRegistry.Guard<string>(() => { throw new SecurityException("locked"); }, null));
            Assert.Null(WindowsRegistry.Guard<string>(() => { throw new UnauthorizedAccessException("denied"); }, null));
            Assert.Empty(WindowsRegistry.Guard<string[]>(() => { throw new IOException("key deleted"); }, new string[0]));
            Assert.Equal("value", WindowsRegistry.Guard(() => "value", null));
        }

        [Fact]
        public void OtherErrorsAreNotHidden()
        {
            Assert.Throws<InvalidOperationException>(() =>
                WindowsRegistry.Guard<string>(() => { throw new InvalidOperationException("bug"); }, null));
        }
    }
}
