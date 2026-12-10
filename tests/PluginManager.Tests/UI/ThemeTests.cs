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

        // Paths, descriptions and notes were 5:1 on navy and read as faint: secondary text keeps at least 6:1.
        [Fact]
        public void SecondaryTextIsClearlyReadable()
        {
            foreach (Color back in new[] { Theme.Palette.Panel, Theme.Palette.WindowTop, Theme.Palette.WindowBottom, Theme.Palette.Caption })
            {
                double ratio = Theme.Contrast(Theme.Palette.Muted, back);
                Assert.True(ratio >= 6.0, "muted on " + back + " is " + ratio.ToString("0.00") + ":1");
            }
        }

        // A disabled button ("Update all" with nothing to update) was 2.7:1, nearly invisible: at least 3:1.
        [Fact]
        public void DisabledTextStaysVisible()
        {
            foreach (Color back in new[] { Theme.Palette.ButtonBottom, Theme.Palette.Caption, Theme.Palette.Panel })
            {
                double ratio = Theme.Contrast(Theme.Palette.Disabled, back);
                Assert.True(ratio >= 3.0, "disabled on " + back + " is " + ratio.ToString("0.00") + ":1");
            }
        }

        // Emblems stay dark badges like the app icon; their letters and figures must read on the badge.
        [Fact]
        public void BadgeLettersReadOnTheBadge()
        {
            Assert.True(Theme.Contrast(Theme.Palette.BadgeText, Theme.Palette.BadgeFill) >= 4.5);
            Assert.True(Theme.Contrast(Theme.Palette.BadgeGold, Theme.Palette.BadgeFill) >= 4.5);
            Assert.True(Theme.Contrast(Theme.Palette.BadgeFill, Theme.Palette.Panel) >= 3.0, "the badge stands out on a card");
        }

        // Check marks and the switch knob are white on the gold or teal fill.
        [Fact]
        public void MarksStandOutOnTheirFill()
        {
            Assert.True(Theme.Contrast(Theme.Palette.Mark, Theme.Palette.Gold) >= 3.0);
            Assert.True(Theme.Contrast(Theme.Palette.Mark, Theme.Palette.Teal) >= 3.0);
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

        // The user found the dark navy window hard to read and its colours uncomfortable, and chose the light
        // option (B) from three renders on 2026-12-10: warm off-white window, white cards, dark text, gold accents.
        [Fact]
        public void ThemeUsesTheLightPalette()
        {
            Theme.UseHighContrast(false);
            try
            {
                Assert.Equal(Color.FromArgb(0x1F, 0x23, 0x28).ToArgb(), Theme.Text.ToArgb());
                Assert.Equal(Color.FromArgb(0xFF, 0xFF, 0xFF).ToArgb(), Theme.Panel.ToArgb());
                Assert.Equal(Color.FromArgb(0xF6, 0xF3, 0xEC).ToArgb(), Theme.WindowTop.ToArgb());
                Assert.Equal(Color.FromArgb(0x0A, 0x75, 0x6B).ToArgb(), Theme.Teal.ToArgb());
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
