using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PluginManager.UI
{
    /// <summary>
    /// The Leagueforge palette: a light window (warm off-white, white cards, dark text) with gold and teal accents,
    /// chosen by the user over the first dark navy design, which read as faint and uncomfortable. In Windows
    /// high-contrast mode every colour comes from the system instead.
    /// </summary>
    public static class Theme
    {
        /// <summary>The palette itself, regardless of high-contrast mode.</summary>
        public static class Palette
        {
            public static readonly Color WindowTop = Color.FromArgb(0xF6, 0xF3, 0xEC);
            public static readonly Color WindowMid = Color.FromArgb(0xF2, 0xEE, 0xE5);
            public static readonly Color WindowBottom = Color.FromArgb(0xEE, 0xE9, 0xDE);
            public static readonly Color Caption = Color.FromArgb(0xED, 0xE8, 0xDD);
            public static readonly Color CaptionText = Color.FromArgb(0x33, 0x37, 0x3D);
            public static readonly Color Panel = Color.FromArgb(0xFF, 0xFF, 0xFF);
            public static readonly Color Border = Color.FromArgb(0xD6, 0xCD, 0xBB);
            public static readonly Color CardEdge = Color.FromArgb(0xB8, 0x92, 0x4A);
            public static readonly Color Gold = Color.FromArgb(0x7F, 0x5D, 0x24);
            /// <summary>The deeper gold of headings on cards and of a primary button under the mouse.</summary>
            public static readonly Color GoldLight = Color.FromArgb(0x6B, 0x4C, 0x1A);
            /// <summary>Lines: the gold rule's fade and a done step's connector.</summary>
            public static readonly Color GoldDark = Color.FromArgb(0xCD, 0xB7, 0x8A);
            public static readonly Color Text = Color.FromArgb(0x1F, 0x23, 0x28);
            public static readonly Color Muted = Color.FromArgb(0x4F, 0x54, 0x5B);
            public static readonly Color Teal = Color.FromArgb(0x0A, 0x75, 0x6B);
            public static readonly Color Error = Color.FromArgb(0xC2, 0x25, 0x36);

            // Buttons and switches.
            public static readonly Color ButtonTop = Color.FromArgb(0xFF, 0xFF, 0xFF);
            public static readonly Color ButtonBottom = Color.FromArgb(0xF3, 0xEF, 0xE6);
            public static readonly Color ButtonPressed = Color.FromArgb(0xE2, 0xDC, 0xCF);
            public static readonly Color PlainBorder = Color.FromArgb(0xC4, 0xBB, 0xA8);
            public static readonly Color PlainText = CaptionText;
            public static readonly Color Disabled = Color.FromArgb(0x80, 0x7B, 0x71);
            public static readonly Color SwitchOff = Color.FromArgb(0xD3, 0xCD, 0xC1);
            /// <summary>Check marks and the switch knob, on the gold or teal fill.</summary>
            public static readonly Color Mark = Color.FromArgb(0xFF, 0xFF, 0xFF);

            // Emblems are dark badges like the app icon: navy fill, light gold frame and letters.
            public static readonly Color BadgeFill = Color.FromArgb(0x13, 0x23, 0x3A);
            public static readonly Color BadgeText = Color.FromArgb(0xF0, 0xE6, 0xD2);
            public static readonly Color BadgeGold = Color.FromArgb(0xC8, 0xAA, 0x6E);
        }

        [ThreadStatic] private static bool? _highContrastOverride;

        /// <summary>For tests: forces high-contrast mode on or off on this thread; null follows Windows again.</summary>
        internal static void UseHighContrast(bool? on)
        {
            _highContrastOverride = on;
        }

        public static bool HighContrast
        {
            get { return _highContrastOverride ?? SystemInformation.HighContrast; }
        }

        private static Color Pick(Color dark, Color system)
        {
            return HighContrast ? system : dark;
        }

        public static Color WindowTop { get { return Pick(Palette.WindowTop, SystemColors.Window); } }
        public static Color WindowMid { get { return Pick(Palette.WindowMid, SystemColors.Window); } }
        public static Color WindowBottom { get { return Pick(Palette.WindowBottom, SystemColors.Window); } }
        public static Color Caption { get { return Pick(Palette.Caption, SystemColors.Control); } }
        public static Color CaptionText { get { return Pick(Palette.CaptionText, SystemColors.ControlText); } }
        public static Color Panel { get { return Pick(Palette.Panel, SystemColors.Window); } }
        public static Color Border { get { return Pick(Palette.Border, SystemColors.WindowFrame); } }
        public static Color CardEdge { get { return Pick(Palette.CardEdge, SystemColors.WindowFrame); } }
        public static Color Gold { get { return Pick(Palette.Gold, SystemColors.HotTrack); } }
        public static Color GoldLight { get { return Pick(Palette.GoldLight, SystemColors.HotTrack); } }
        public static Color GoldDark { get { return Pick(Palette.GoldDark, SystemColors.WindowFrame); } }
        public static Color Text { get { return Pick(Palette.Text, SystemColors.WindowText); } }
        public static Color Muted { get { return Pick(Palette.Muted, SystemColors.WindowText); } }
        public static Color Teal { get { return Pick(Palette.Teal, SystemColors.Highlight); } }
        public static Color Error { get { return Pick(Palette.Error, SystemColors.WindowText); } }

        /// <summary>A chip's background: the accent laid thinly over the background it sits on.</summary>
        public static Color ChipFill(Color accent, Color back)
        {
            return HighContrast ? back : Blend(back, accent, 0.12);
        }

        /// <summary>A soft chip's text: muted grey reads too dark on a tinted fill, so these use the caption grey.</summary>
        public static Color ChipText
        {
            get { return CaptionText; }
        }

        public static Color Blend(Color from, Color to, double amount)
        {
            return Color.FromArgb(
                (int)Math.Round(from.R + (to.R - from.R) * amount),
                (int)Math.Round(from.G + (to.G - from.G) * amount),
                (int)Math.Round(from.B + (to.B - from.B) * amount));
        }

        /// <summary>WCAG 2 contrast ratio between two opaque colours, from 1 to 21.</summary>
        public static double Contrast(Color a, Color b)
        {
            double la = Luminance(a), lb = Luminance(b);
            return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
        }

        private static double Luminance(Color c)
        {
            return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
        }

        private static double Channel(int value)
        {
            double v = value / 255.0;
            return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        }

        /// <summary>Every text colour the theme draws, with the background it is drawn on.</summary>
        public static readonly IReadOnlyList<(string Name, Color Fore, Color Back)> TextPairs = new List<(string, Color, Color)>
        {
            ("text on panel", Palette.Text, Palette.Panel),
            ("text on window top", Palette.Text, Palette.WindowTop),
            ("text on window bottom", Palette.Text, Palette.WindowBottom),
            ("muted on panel", Palette.Muted, Palette.Panel),
            ("muted on window top", Palette.Muted, Palette.WindowTop),
            ("muted on window middle", Palette.Muted, Palette.WindowMid),
            ("muted on footer", Palette.Muted, Palette.Caption),
            ("gold on panel", Palette.Gold, Palette.Panel),
            ("gold on window top", Palette.Gold, Palette.WindowTop),
            ("gold on footer", Palette.Gold, Palette.Caption),
            ("teal on panel", Palette.Teal, Palette.Panel),
            ("teal on window", Palette.Teal, Palette.WindowMid),
            ("error on panel", Palette.Error, Palette.Panel),
            ("error on window", Palette.Error, Palette.WindowMid),
            ("caption text on caption", Palette.CaptionText, Palette.Caption),
            ("button text on button top", Palette.Text, Palette.ButtonTop),
            ("button text on button bottom", Palette.Text, Palette.ButtonBottom),
            ("plain button text on panel", Palette.PlainText, Palette.Panel),
            ("plain button text on footer", Palette.PlainText, Palette.Caption),
            ("switch text on footer", Palette.Text, Palette.Caption),
            ("chip text on muted chip", Palette.CaptionText, Blend(Palette.Panel, Palette.Muted, 0.12)),
            ("teal chip text on teal chip", Palette.Teal, Blend(Palette.Panel, Palette.Teal, 0.12)),
            ("gold chip text on gold chip", Palette.Gold, Blend(Palette.Panel, Palette.Gold, 0.12)),
            ("heading gold on panel", Palette.GoldLight, Palette.Panel),
            ("plain button text on button", Palette.PlainText, Palette.ButtonBottom),
            ("badge text on badge", Palette.BadgeText, Palette.BadgeFill),
        };

        /// <summary>
        /// One line of text, measured. Alignment flags must stay out: with VerticalCenter and no size, MeasureText
        /// returns about half the real height.
        /// </summary>
        public static Size MeasureLine(string text, Font font)
        {
            return TextRenderer.MeasureText(text ?? string.Empty, font, Size.Empty,
                TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }

        /// <summary>Gold links that underline on hover (system link colours in high-contrast mode).</summary>
        public static void StyleLink(LinkLabel link)
        {
            if (HighContrast) return;
            link.LinkColor = Palette.Gold;
            link.VisitedLinkColor = Palette.Gold;
            link.ActiveLinkColor = Palette.GoldLight;
            link.LinkBehavior = LinkBehavior.HoverUnderline;
        }

        /// <summary>The window's vertical gradient (solid in high-contrast mode).</summary>
        public static void PaintWindow(Graphics g, Rectangle area, Rectangle clip)
        {
            if (HighContrast || area.Height <= 0 || area.Width <= 0)
            {
                using (var solid = new SolidBrush(WindowMid)) g.FillRectangle(solid, clip);
                return;
            }
            using (var brush = new LinearGradientBrush(new Rectangle(area.X, area.Y - 1, area.Width, area.Height + 2),
                Palette.WindowTop, Palette.WindowBottom, LinearGradientMode.Vertical))
            {
                brush.InterpolationColors = new ColorBlend
                {
                    Colors = new[] { Palette.WindowTop, Palette.WindowMid, Palette.WindowBottom },
                    Positions = new[] { 0F, 0.45F, 1F }
                };
                g.FillRectangle(brush, clip);
            }
        }

        /// <summary>
        /// Paints the window gradient behind <paramref name="control"/> as if the window showed through it, so a
        /// scrolling panel matches the window around it.
        /// </summary>
        public static void PaintBackdrop(Control control, Graphics g, Rectangle clip)
        {
            Form form = control.FindForm();
            if (form == null || !form.IsHandleCreated || !control.IsHandleCreated)
            {
                PaintWindow(g, control.ClientRectangle, clip);
                return;
            }
            Point origin = control.PointToClient(form.PointToScreen(Point.Empty));
            PaintWindow(g, new Rectangle(origin, form.ClientSize), clip);
        }
    }
}
