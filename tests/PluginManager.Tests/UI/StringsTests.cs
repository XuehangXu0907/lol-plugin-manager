using System.Globalization;
using PluginManager.UI;
using Xunit;

namespace PluginManager.Tests.UI
{
    public class StringsTests
    {
        [Fact]
        public void EveryKeyHasBothLanguages()
        {
            foreach (string key in Strings.Keys)
            {
                foreach (string lang in new[] { "zh", "en" })
                {
                    Strings.UseLanguage(lang);
                    string text = Strings.Get(key);
                    Assert.False(string.IsNullOrEmpty(text), key + " / " + lang + " is empty");
                    Assert.NotEqual(key, text);
                }
            }
            Strings.UseLanguage("en");
        }

        [Fact]
        public void TitleIsLeagueforgeInBothLanguages()
        {
            foreach (string lang in new[] { "zh", "en" })
            {
                Strings.UseLanguage(lang);
                Assert.Equal("Leagueforge", Strings.Get("title"));
            }
            Strings.UseLanguage("en");
        }

        [Fact]
        public void NoTextNamesTheOldProduct()
        {
            foreach (string key in Strings.Keys)
            {
                foreach (string lang in new[] { "zh", "en" })
                {
                    Strings.UseLanguage(lang);
                    string text = Strings.Get(key);
                    Assert.False(text.Contains("插件管家") || text.Contains("LoL Plugin Manager"), key + " / " + lang + ": " + text);
                }
            }
            Strings.UseLanguage("en");
        }

        [Theory]
        [InlineData("zh-CN", "zh")]
        [InlineData("zh-TW", "zh")]
        [InlineData("en-US", "en")]
        [InlineData("fr-FR", "en")]
        public void LanguageFor(string culture, string expected)
        {
            Assert.Equal(expected, Strings.LanguageFor(new CultureInfo(culture)));
        }

        [Fact]
        public void AutomaticUpdateTextsExist()
        {
            Strings.UseLanguage("zh");
            Assert.Equal("开机后自动更新插件", Strings.Get("auto.update"));
            Assert.Equal("后台正在更新插件，请过几秒再试。", Strings.Get("busy.background"));
            Strings.UseLanguage("en");
            Assert.Equal("Update plugins automatically after sign-in", Strings.Get("auto.update"));
            Assert.Equal("Plugins are being updated in the background. Try again in a few seconds.", Strings.Get("busy.background"));
        }

        [Fact]
        public void FormatFillsArguments()
        {
            Strings.UseLanguage("en");
            Assert.Equal("1.3.0 → 1.4.0", Strings.Format("plugin.outdated", "1.3.0", "1.4.0"));
        }

        [Fact]
        public void UnknownKeyReturnsTheKey()
        {
            Assert.Equal("no.such.key", Strings.Get("no.such.key"));
            Assert.Equal("no.such.key", Strings.Format("no.such.key", 1));
        }

        [Fact]
        public void FormatUsesTheCurrentLanguage()
        {
            Strings.UseLanguage("zh");
            Assert.Equal("1.3.0 最新", Strings.Format("plugin.current", "1.3.0"));
            Strings.UseLanguage("en");
            Assert.Equal("1.3.0 up to date", Strings.Format("plugin.current", "1.3.0"));
        }

        [Fact]
        public void EveryFormatPlaceholderMatchesAcrossLanguages()
        {
            foreach (string key in Strings.Keys)
            {
                Strings.UseLanguage("zh");
                string zh = Strings.Get(key);
                Strings.UseLanguage("en");
                string en = Strings.Get(key);
                foreach (string ph in new[] { "{0}", "{1}" })
                    Assert.Equal(zh.Contains(ph), en.Contains(ph));
            }
        }
    }
}
