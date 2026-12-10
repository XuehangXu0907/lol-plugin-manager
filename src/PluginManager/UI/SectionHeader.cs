using System;
using System.Drawing;
using System.Windows.Forms;
using static PluginManager.UI.UiScale;

namespace PluginManager.UI
{
    /// <summary>A section title in gold ("Plugins  1") with a thin line running to the right edge.</summary>
    public class SectionHeader : Label
    {
        private const TextFormatFlags Flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
            TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;

        public SectionHeader()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            AutoSize = false;
            UseMnemonic = false;
            BackColor = Color.Transparent;
            Margin = Pad(0, 6, 0, 8);
        }

        /// <summary>As wide as the cards; as tall as one line of text.</summary>
        public void ApplyWidth(int width)
        {
            Size = new Size(width, Theme.MeasureLine("Ag", Font).Height + Px(4));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Color color = Theme.HighContrast ? SystemColors.WindowText : Theme.Palette.Gold;
            int textWidth = Theme.MeasureLine(Text, Font).Width;
            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, color, Flags);
            int x = textWidth + Px(10);
            if (x >= Width) return;
            using (var pen = new Pen(Theme.Border)) e.Graphics.DrawLine(pen, x, Height / 2, Width, Height / 2);
        }
    }
}
