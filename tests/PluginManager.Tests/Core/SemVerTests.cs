using PluginManager.Core;
using Xunit;

namespace PluginManager.Tests.Core
{
    public class SemVerTests
    {
        private static SemVer V(string s)
        {
            Assert.True(SemVer.TryParse(s, out var v));
            return v;
        }

        [Theory]
        [InlineData("1.3.0", 1, 3, 0)]
        [InlineData("v1.4.12", 1, 4, 12)]
        public void Parses(string text, int major, int minor, int patch)
        {
            Assert.True(SemVer.TryParse(text, out var v));
            Assert.Equal((major, minor, patch), (v.Major, v.Minor, v.Patch));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("1.3")]
        [InlineData("1.3.0-beta")]
        [InlineData("x1.3.0")]
        [InlineData("1.3.0 ")]
        [InlineData("1.3.0\n")]
        public void Rejects(string text) => Assert.False(SemVer.TryParse(text, out _));

        [Fact] public void ComparesNumerically() => Assert.True(V("1.10.0").CompareTo(V("1.9.9")) > 0);
        [Fact] public void IsNewerTreatsMissingCurrentAsOlder() => Assert.True(SemVer.IsNewer(V("1.0.0"), null));
        [Fact] public void IsNewerTreatsMissingLatestAsNotNewer() => Assert.False(SemVer.IsNewer(null, V("1.0.0")));
        [Fact] public void ToStringDropsV() => Assert.Equal("1.4.0", V("v1.4.0").ToString());
    }
}
