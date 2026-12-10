using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PluginManager.UI
{
    /// <summary>
    /// The Leagueforge palette: dark navy with gold and teal. In Windows high-contrast mode every colour comes from
    /// the system instead, so text never mixes our dark backgrounds with the user's high-contrast colours.
    /// </summary>
    public static class Theme
    {
        /// <summary>The dark palette itself, regardless of high-contrast mode.</summary>
        public static class Dark
        {
            public static readonly Color WindowTop = Color.FromArgb(0x0C, 0x1B, 0x30);
            public static readonly Color WindowMid = Color.FromArgb(0x06, 0x12, 0x1F);
            public static readonly Color WindowBottom = Color.FromArgb(0x01, 0x0A, 0x13);
            public static readonly Color Caption = Color.FromArgb(0x01, 0x0A, 0x13);
            public static readonly Color CaptionText = Color.FromArgb(0xA0, 0x9B, 0x8C);
            public static readonly Color Panel = Color.FromArgb(0x0D, 0x1B, 0x2C);
            public static readonly Color Border = Color.FromArgb(0x3C, 0x2F, 0x12);
            public static readonly Color CardEdge = Color.FromArgb(0x78, 0x5A, 0x28);
            public static readonly Color Gold = Color.FromArgb(0xC8, 0xAA, 0x6E);
            public static readonly Color GoldLight = Color.FromArgb(0xF0, 0xE6, 0xD2);
            public static readonly Color GoldDark = Color.FromArgb(0x78, 0x5A, 0x28);
            public static readonly Color Text = Color.FromArgb(0xF0, 0xE6, 0xD2);
            public static readonly Color Muted = Color.FromArgb(0x8C, 0x8A, 0x82);
            public static readonly Color Teal = Color.FromArgb(0x0A, 0xC8, 0xB9);
            public static readonly Color Error = Color.FromArgb(0xFF, 0x5A, 0x6E);

            // Buttons and switches.
            public static readonly Color ButtonTop = Color.FromArgb(0x1E, 0x23, 0x28);
            public static readonly Color ButtonBottom = Color.FromArgb(0x10, 0x15, 0x1C);
            public static readonly Color ButtonPressed = Color.FromArgb(0x0A, 0x0E, 0x13);
            public static readonly Color PlainBorder = Color.FromArgb(0x4A, 0x4A, 0x46);
            public static readonly Color PlainText = CaptionText;
            public static readonly Color Disabled = Color.FromArgb(0x5B, 0x5A, 0x56);
            public static readonly Color SwitchOff = Color.FromArgb(0x2A, 0x2F, 0x36);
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

        public static Color WindowTop { get { return Pick(Dark.WindowTop, SystemColors.Window); } }
        public static Color WindowMid { get { return Pick(Dark.WindowMid, SystemColors.Window); } }
        public static Color WindowBottom { get { return Pick(Dark.WindowBottom, SystemColors.Window); } }
        public static Color Caption { get { return Pick(Dark.Caption, SystemColors.Control); } }
        public static Color CaptionText { get { return Pick(Dark.CaptionText, SystemColors.ControlText); } }
        public static Color Panel { get { return Pick(Dark.Panel, SystemColors.Window); } }
        public static Color Border { get { return Pick(Dark.Border, SystemColors.WindowFrame); } }
        public static Color CardEdge { get { return Pick(Dark.CardEdge, SystemColors.WindowFrame); } }
        public static Color Gold { get { return Pick(Dark.Gold, SystemColors.HotTrack); } }
        public static Color GoldLight { get { return Pick(Dark.GoldLight, SystemColors.HotTrack); } }
        public static Color GoldDark { get { return Pick(Dark.GoldDark, SystemColors.WindowFrame); } }
        public static Color Text { get { return Pick(Dark.Text, SystemColors.WindowText); } }
        public static Color Muted { get { return Pick(Dark.Muted, SystemColors.WindowText); } }
        public static Color Teal { get { return Pick(Dark.Teal, SystemColors.Highlight); } }
        public static Color Error { get { return Pick(Dark.Error, SystemColors.WindowText); } }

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

        /// <summary>Every text colour the dark theme draws, with the background it is drawn on.</summary>
        public static readonly IReadOnlyList<(string Name, Color Fore, Color Back)> TextPairs = new List<(string, Color, Color)>
        {
            ("text on panel", Dark.Text, Dark.Panel),
            ("text on window top", Dark.Text, Dark.WindowTop),
            ("text on window bottom", Dark.Text, Dark.WindowBottom),
            ("muted on panel", Dark.Muted, Dark.Panel),
            ("muted on window top", Dark.Muted, Dark.WindowTop),
            ("muted on window middle", Dark.Muted, Dark.WindowMid),
            ("muted on footer", Dark.Muted, Dark.Caption),
            ("gold on panel", Dark.Gold, Dark.Panel),
            ("gold on window top", Dark.Gold, Dark.WindowTop),
            ("gold on footer", Dark.Gold, Dark.Caption),
            ("teal on panel", Dark.Teal, Dark.Panel),
            ("teal on window", Dark.Teal, Dark.WindowMid),
            ("error on panel", Dark.Error, Dark.Panel),
            ("error on window", Dark.Error, Dark.WindowMid),
            ("caption text on caption", Dark.CaptionText, Dark.Caption),
            ("button text on button top", Dark.Text, Dark.ButtonTop),
            ("button text on button bottom", Dark.Text, Dark.ButtonBottom),
            ("plain button text on panel", Dark.PlainText, Dark.Panel),
            ("plain button text on footer", Dark.PlainText, Dark.Caption),
            ("switch text on footer", Dark.Text, Dark.Caption),
            ("chip text on muted chip", Dark.CaptionText, Blend(Dark.Panel, Dark.Muted, 0.12)),
            ("teal chip text on teal chip", Dark.Teal, Blend(Dark.Panel, Dark.Teal, 0.12)),
            ("gold chip text on gold chip", Dark.Gold, Blend(Dark.Panel, Dark.Gold, 0.12)),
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
            link.LinkColor = Dark.Gold;
            link.VisitedLinkColor = Dark.Gold;
            link.ActiveLinkColor = Dark.GoldLight;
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
                Dark.WindowTop, Dark.WindowBottom, LinearGradientMode.Vertical))
            {
                brush.InterpolationColors = new ColorBlend
                {
                    Colors = new[] { Dark.WindowTop, Dark.WindowMid, Dark.WindowBottom },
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
