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
                "--elevated-pengu-setup", @"X:\s.exe", "--sha256", "ABC123", "--result", @"X:\out.json", "--no-self-install"
            });
            Assert.Equal(@"X:\p", o.PenguDir);
            Assert.Equal(@"X:\c.json", o.CatalogPath);
            Assert.Equal(@"X:\r", o.ReleaseDir);
            Assert.Equal(@"X:\s.exe", o.ElevatedSetupPath);
            Assert.Equal("ABC123", o.ElevatedSetupSha256);
            Assert.Equal(@"X:\out.json", o.ResultPath);
            Assert.True(o.NoSelfInstall);
            Assert.Equal(13, o.RawArgs.Length);
        }

        [Fact]
        public void BackgroundAndOnceTakeNoValue()
        {
            Options o = Options.Parse(new[] { "--background", "--once" });
            Assert.True(o.Background);
            Assert.True(o.Once);
            Assert.False(o.NoSelfInstall);
            Assert.False(Options.Parse(new string[0]).Background);
        }

        [Fact]
        public void GuideFlagForcesTheGuide()
        {
            Options o = Options.Parse(new[] { "--guide" });
            Assert.True(o.ForceGuide);
            Assert.False(o.NoSelfInstall);
            Assert.False(Options.Parse(new string[0]).ForceGuide);
        }

        // For the smoke test: a fake Pengu Loader folder is never on, so the guide cannot get past step 2 by itself.
        [Fact]
        public void AppsDirFlagTakesAValue()
        {
            Options o = Options.Parse(new[] { "--apps-dir", @"X:\a" });
            Assert.Equal(@"X:\a", o.AppsDir);
            Assert.True(o.NoSelfInstall);
            Assert.Null(Options.Parse(new[] { "--apps-dir", "--guide" }).AppsDir);
        }

        [Fact]
        public void GuideStepFlagStartsTheGuideAtThatStep()
        {
            Options o = Options.Parse(new[] { "--guide-step", "Install" });
            Assert.True(o.ForceGuide);
            Assert.False(o.NoSelfInstall);
            Assert.Equal(PluginManager.App.GuideStep.Install, o.GuideStart);
            Assert.Equal(PluginManager.App.GuideStep.Install, Guide.FirstStep(o));
            Assert.Equal(PluginManager.App.GuideStep.Choose, Options.Parse(new[] { "--guide-step", "choose" }).GuideStart);
            // The step of 1.2 is gone: ignored like any unknown value.
            Assert.Null(Options.Parse(new[] { "--guide-step", "plugins" }).GuideStart);

            Options bad = Options.Parse(new[] { "--guide-step", "nonsense" });
            Assert.Null(bad.GuideStart);
            Assert.False(bad.ForceGuide);
            Assert.Equal(PluginManager.App.GuideStep.Welcome, Guide.FirstStep(new Options()));

            Options withTestFlag = Options.Parse(new[] { "--background", "--pengu-dir", @"X:\p" });
            Assert.True(withTestFlag.Background);
            Assert.Equal(@"X:\p", withTestFlag.PenguDir);
            Assert.True(withTestFlag.NoSelfInstall);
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
            Assert.True(last.NoSelfInstall);

            Options before = Options.Parse(new[] { "--pengu-dir", "--no-self-install" });
            Assert.Null(before.PenguDir);
            Assert.True(before.NoSelfInstall);
        }

        [Theory]
        [InlineData("--pengu-dir")]
        [InlineData("--catalog")]
        [InlineData("--release-dir")]
        public void TestFlagWithoutValueStillDisablesSelfInstall(string flag)
        {
            Assert.True(Options.Parse(new[] { flag }).NoSelfInstall);
            Assert.True(Options.Parse(new[] { flag, "--result", "x" }).NoSelfInstall);
        }

        [Fact]
        public void PenguDirWithoutValueIsStillGiven()
        {
            Options o = Options.Parse(new[] { "--pengu-dir" });
            Assert.True(o.PenguDirGiven);
            Assert.Null(o.PenguDir);
            Assert.False(Options.Parse(new[] { "--catalog", "a" }).PenguDirGiven);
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
