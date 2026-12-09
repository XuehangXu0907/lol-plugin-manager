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
