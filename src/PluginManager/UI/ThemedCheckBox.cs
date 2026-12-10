using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PluginManager.UI
{
    /// <summary>A CheckBox drawn as a square box in the theme (gold with a white check when ticked), followed by its text.</summary>
    public class ThemedCheckBox : CheckBox
    {
        private const TextFormatFlags Flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
            TextFormatFlags.NoPadding;

        public ThemedCheckBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw, true);
            AutoSize = true;
            Cursor = Cursors.Hand;
        }

        private int Box
        {
            get { return Math.Max(13, (int)Math.Round(FontHeight * 0.8)); }
        }

        private int Gap
        {
            get { return Math.Max(6, FontHeight / 2); }
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            Size text = Theme.MeasureLine(Text, Font);
            return new Size(Box + Gap + text.Width + 4, Math.Max(Box, text.Height) + 4);
        }

        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
        protected override void OnCheckedChanged(EventArgs e) { base.OnCheckedChanged(e); Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            using (var back = new SolidBrush(BackColor)) g.FillRectangle(back, ClientRectangle);
            bool hc = Theme.HighContrast;

            int box = Box;
            var r = new Rectangle(1, (Height - box) / 2, box - 1, box - 1);
            Color fill = hc ? (Checked ? SystemColors.Highlight : SystemColors.Window)
                : Checked ? (Enabled ? Theme.Palette.Gold : Theme.Palette.Disabled) : Theme.Palette.SwitchOff;
            Color frame = hc ? SystemColors.WindowText : Checked ? fill : Enabled ? Theme.Palette.PlainBorder : Theme.Palette.Disabled;
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = Pill.Rounded(r, Math.Max(2, box / 6)))
            {
                using (var brush = new SolidBrush(fill)) g.FillPath(brush, path);
                using (var pen = new Pen(frame)) g.DrawPath(pen, path);
            }
            if (Checked)
            {
                float w = r.Width;
                Color mark = hc ? SystemColors.HighlightText : Theme.Palette.Mark;
                using (var pen = new Pen(mark, Math.Max(1.6f, w / 7f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    g.DrawLines(pen, new[]
                    {
                        new PointF(r.Left + w * 0.22f, r.Top + w * 0.52f),
                        new PointF(r.Left + w * 0.42f, r.Top + w * 0.72f),
                        new PointF(r.Left + w * 0.78f, r.Top + w * 0.30f)
                    });
            }
            g.SmoothingMode = old;

            var textRect = new Rectangle(r.Right + Gap, 0, Width - r.Right - Gap, Height);
            Color textColor = hc ? (Enabled ? SystemColors.WindowText : SystemColors.GrayText) : Enabled ? Theme.Palette.Text : Theme.Palette.CaptionText;
            TextRenderer.DrawText(g, Text, Font, textRect, textColor, Flags | (ShowKeyboardCues ? 0 : TextFormatFlags.HidePrefix));

            if (Focused && ShowFocusCues)
            {
                Size text = Theme.MeasureLine(Text, Font);
                ControlPaint.DrawFocusRectangle(g, new Rectangle(textRect.Left - 2, (Height - text.Height) / 2 - 1, text.Width + 4, text.Height + 2),
                    textColor, BackColor);
            }
        }
    }
}
