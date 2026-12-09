using System;
using PluginManager.App;
using PluginManager.Platform;
using PluginManager.Plugins;
using PluginManager.Releases;
using PluginManager.UI;
using Xunit;

namespace PluginManager.Tests.UI
{
    public class ErrorTextTests
    {
        public ErrorTextTests() { Strings.UseLanguage("en"); }

        [Fact]
        public void KnownExceptionsMapToTheirText()
        {
            Assert.Equal(Strings.Get("error.busy"), ErrorText.For(new PluginBusyException(@"X:\p", null)));
            Assert.Equal(Strings.Get("error.checksum"), ErrorText.For(new ChecksumMismatchException("a", "b")));
            Assert.Equal(Strings.Get("error.uac"), ErrorText.For(new ElevationCancelledException()));
            Assert.Equal(Strings.Format("error.admin", @"X:\plugins"), ErrorText.For(new NeedsAdminException(@"X:\plugins")));
            Assert.Equal(Strings.Format("error.linked", "room-shuffle"), ErrorText.For(new LinkedPluginException(@"X:\plugins\room-shuffle")));
            Assert.Equal(Strings.Format("error.badzip", "no index.js"), ErrorText.For(new BadPluginZipException("no index.js")));
            Assert.Equal(Strings.Format("error.network", "HTTP 503"), ErrorText.For(new HttpFailureException(503, "HTTP 503")));
        }

        [Fact]
        public void AnythingElseIsUnexpected()
        {
            Assert.Equal(Strings.Format("error.unexpected", "boom"), ErrorText.For(new InvalidOperationException("boom")));
        }

        [Fact]
        public void BlockersAreNamedForPeopleNotByProcessName()
        {
            Assert.Equal("Please close first: League client, Pengu Loader window",
                ErrorText.Blockers(new[] { "LeagueClientUx", "Pengu Loader" }));
            Assert.Equal("Please close first: League client", ErrorText.Blockers(new[] { "LeagueClientUx" }));
            Strings.UseLanguage("zh");
            try
            {
                Assert.Equal("请先关闭：英雄联盟客户端、Pengu Loader 窗口", ErrorText.Blockers(new[] { "LeagueClientUx", "Pengu Loader" }));
            }
            finally { Strings.UseLanguage("en"); }
        }

        [Fact]
        public void ChineseTextIsUsedWhenSelected()
        {
            Strings.UseLanguage("zh");
            Assert.Equal(Strings.Get("error.busy"), ErrorText.For(new PluginBusyException(@"X:\p", null)));
            Assert.Contains("文件", ErrorText.For(new PluginBusyException(@"X:\p", null)));
            Strings.UseLanguage("en");
        }
    }
}
