using System.Drawing;
using System.Windows.Forms;
using PluginManager.UI;
using Xunit;

namespace PluginManager.Tests.UI
{
    public class ThemeTests
    {
        [Fact]
        public void EveryTextPairMeetsFourPointFive()
        {
            Assert.NotEmpty(Theme.TextPairs);
            foreach (var pair in Theme.TextPairs)
            {
                double ratio = Theme.Contrast(pair.Fore, pair.Back);
                Assert.True(ratio >= 4.5, pair.Name + " is " + ratio.ToString("0.00") + ":1");
            }
        }

        [Fact]
        public void ContrastOfBlackOnWhiteIs21()
        {
            Assert.Equal(21.0, Theme.Contrast(Color.Black, Color.White), 2);
            Assert.Equal(1.0, Theme.Contrast(Color.White, Color.White), 2);
        }

        [Fact]
        public void ThemedButtonIsAButtonAndKeepsItsName()
        {
            using (var button = new ThemedButton { Name = "update-all", Kind = ButtonKind.Primary })
            {
                Assert.IsAssignableFrom<Button>(button);
                Assert.Equal("update-all", button.Name);
            }
        }

        [Fact]
        public void ThemedButtonGrowsWithItsText()
        {
            using (var small = new Font("Segoe UI", 9F))
            using (var large = new Font("Segoe UI", 18F))
            using (var shortText = new ThemedButton { Text = "OK", Font = small })
            using (var longText = new ThemedButton { Text = "Install Pengu Loader", Font = small })
            using (var largeText = new ThemedButton { Text = "Install Pengu Loader", Font = large })
            {
                Assert.True(longText.PreferredSize.Width > shortText.PreferredSize.Width);
                Assert.True(largeText.PreferredSize.Width > longText.PreferredSize.Width);
                Assert.True(largeText.PreferredSize.Height > longText.PreferredSize.Height);
                int textWidth = TextRenderer.MeasureText("Install Pengu Loader", large).Width;
                Assert.True(largeText.PreferredSize.Width > textWidth, "the text must fit with room to spare");
            }
        }

        // MeasureText with VerticalCenter and no size returns a too-small height; every control must fit a full line.
        [Fact]
        public void EveryOwnerDrawnControlIsAtLeastOneLineTall()
        {
            using (var large = new Font("Segoe UI", 18F))
            {
                int line = TextRenderer.MeasureText("Ag", large).Height;
                using (var button = new ThemedButton { Text = "Update all", Font = large })
                    Assert.True(button.PreferredSize.Height > line, "button " + button.PreferredSize.Height + " vs line " + line);
                using (var toggle = new ToggleSwitch { Text = "Update", Font = large })
                    Assert.True(toggle.PreferredSize.Height >= line, "switch " + toggle.PreferredSize.Height + " vs line " + line);
                using (var pill = new Pill { Text = "New 1.4.0", Font = large })
                    Assert.True(pill.PreferredSize.Height >= line, "pill " + pill.PreferredSize.Height + " vs line " + line);
                using (var chip = new StepChip { Text = "Pengu Loader", Number = 2, Font = large })
                    Assert.True(chip.PreferredSize.Height >= line, "step " + chip.PreferredSize.Height + " vs line " + line);
                using (var check = new ThemedCheckBox { Text = "Lobby Buddy", Font = large })
                    Assert.True(check.PreferredSize.Height >= line, "check box " + check.PreferredSize.Height + " vs line " + line);
                using (var header = new SectionHeader { Text = "Plugins  1", Font = large })
                {
                    header.ApplyWidth(400);
                    Assert.True(header.Height >= line, "header " + header.Height + " vs line " + line);
                }
            }
        }

        [Fact]
        public void ThemedButtonKeepsItsMinimumSize()
        {
            using (var button = new ThemedButton { Text = "OK", MinimumSize = new Size(90, 28) })
            {
                Assert.True(button.PreferredSize.Width >= 90);
                Assert.True(button.PreferredSize.Height >= 28);
            }
        }

        [Fact]
        public void ToggleSwitchIsACheckBox()
        {
            using (var toggle = new ToggleSwitch { Name = "auto-update", Text = "Update plugins automatically" })
            {
                Assert.IsAssignableFrom<CheckBox>(toggle);
                int textWidth = TextRenderer.MeasureText(toggle.Text, toggle.Font).Width;
                Assert.True(toggle.PreferredSize.Width > textWidth, "the switch sits before the text");
            }
        }

        [Theory]
        [InlineData("Lobby Buddy", "LB")]
        [InlineData("dev-link", "D")]
        [InlineData("开黑助手", "开")]
        [InlineData("开黑助手 Lobby Buddy", "开")]
        [InlineData("one two three", "OT")]
        [InlineData("", "?")]
        [InlineData(null, "?")]
        public void EmblemInitials(string name, string initials)
        {
            Assert.Equal(initials, Emblem.InitialsOf(name));
        }

        [Fact]
        public void EmblemKindForLobbyBuddy()
        {
            Assert.Equal(EmblemKind.LobbyBuddy, Emblem.KindFor("lobby-buddy"));
            Assert.Equal(EmblemKind.Initials, Emblem.KindFor("x"));
        }

        [Fact]
        public void DarkThemeUsesThePalette()
        {
            Theme.UseHighContrast(false);
            try
            {
                Assert.Equal(Color.FromArgb(0xF0, 0xE6, 0xD2).ToArgb(), Theme.Text.ToArgb());
                Assert.Equal(Color.FromArgb(0x0D, 0x1B, 0x2C).ToArgb(), Theme.Panel.ToArgb());
                Assert.Equal(Color.FromArgb(0x0A, 0xC8, 0xB9).ToArgb(), Theme.Teal.ToArgb());
                using (var card = new Card())
                    Assert.Equal(Theme.Panel.ToArgb(), card.BackColor.ToArgb());
            }
            finally { Theme.UseHighContrast(null); }
        }

        [Fact]
        public void HighContrastFallsBackToSystemColours()
        {
            Theme.UseHighContrast(true);
            try
            {
                Assert.Equal(SystemColors.WindowText, Theme.Text);
                Assert.Equal(SystemColors.Window, Theme.Panel);
                using (var card = new Card())
                    Assert.Equal(SystemColors.Window, card.BackColor);
                using (var button = new ThemedButton { Kind = ButtonKind.Primary })
                {
                    Assert.Equal(SystemColors.ControlText, button.TextColor);
                    Assert.Equal(SystemColors.Control, button.FillColor);
                }
            }
            finally { Theme.UseHighContrast(null); }
        }
    }
}
