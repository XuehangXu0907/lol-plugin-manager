using PluginManager.App;
using Xunit;

namespace PluginManager.Tests.App
{
    public class OptionsTests
    {
        [Fact]
        public void OptionsParseAllFlags()
        {
            Options o = Options.Parse(new[]
            {
                "--pengu-dir", @"X:\p", "--catalog", @"X:\c.json", "--release-dir", @"X:\r",
                "--elevated-pengu-setup", @"X:\s.exe", "--result", @"X:\out.json", "--no-self-install"
            });
            Assert.Equal(@"X:\p", o.PenguDir);
            Assert.Equal(@"X:\c.json", o.CatalogPath);
            Assert.Equal(@"X:\r", o.ReleaseDir);
            Assert.Equal(@"X:\s.exe", o.ElevatedSetupPath);
            Assert.Equal(@"X:\out.json", o.ResultPath);
            Assert.True(o.NoSelfInstall);
            Assert.Equal(11, o.RawArgs.Length);
        }

        [Fact]
        public void TestFlagsImplyNoSelfInstall()
        {
            Assert.True(Options.Parse(new[] { "--pengu-dir", "a" }).NoSelfInstall);
            Assert.True(Options.Parse(new[] { "--catalog", "a" }).NoSelfInstall);
            Assert.True(Options.Parse(new[] { "--release-dir", "a" }).NoSelfInstall);
            Assert.False(Options.Parse(new string[0]).NoSelfInstall);
            Assert.False(Options.Parse(new[] { "--result", "a" }).NoSelfInstall);
        }

        [Fact]
        public void FlagWithoutValueIsIgnored()
        {
            Options last = Options.Parse(new[] { "--catalog" });
            Assert.Null(last.CatalogPath);
            Assert.False(last.NoSelfInstall);

            Options before = Options.Parse(new[] { "--pengu-dir", "--no-self-install" });
            Assert.Null(before.PenguDir);
            Assert.True(before.NoSelfInstall);
        }

        [Fact]
        public void NullArgsGiveDefaults()
        {
            Options o = Options.Parse(null);
            Assert.Null(o.PenguDir);
            Assert.Empty(o.RawArgs);
        }
    }
}
