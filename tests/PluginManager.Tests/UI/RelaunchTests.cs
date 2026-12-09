using PluginManager.UI;
using Xunit;

namespace PluginManager.Tests.UI
{
    public class RelaunchTests
    {
        [Fact]
        public void PlainArgumentsAreLeftAlone()
        {
            Assert.Equal(@"--pengu-dir X:\p --no-self-install", Relaunch.Arguments(new[] { "--pengu-dir", @"X:\p", "--no-self-install" }));
        }

        [Fact]
        public void ArgumentsWithSpacesOrEmptyAreQuoted()
        {
            Assert.Equal("--pengu-dir \"X:\\My Folder\" \"\"", Relaunch.Arguments(new[] { "--pengu-dir", @"X:\My Folder", "" }));
        }

        [Fact]
        public void TrailingBackslashBeforeClosingQuoteIsDoubled()
        {
            Assert.Equal("\"X:\\My Folder\\\\\"", Relaunch.Arguments(new[] { "X:\\My Folder\\" }));
        }

        [Fact]
        public void EmbeddedQuotesAreEscaped()
        {
            Assert.Equal("\"a \\\"b\\\" c\"", Relaunch.Arguments(new[] { "a \"b\" c" }));
        }

        [Fact]
        public void NoArgumentsGiveAnEmptyString()
        {
            Assert.Equal("", Relaunch.Arguments(null));
            Assert.Equal("", Relaunch.Arguments(new string[0]));
        }
    }
}
