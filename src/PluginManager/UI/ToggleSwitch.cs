using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PluginManager.UI
{
    /// <summary>A CheckBox drawn as an on/off switch followed by its text; teal when on.</summary>
    public class ToggleSwitch : CheckBox
    {
        private const TextFormatFlags Flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
            TextFormatFlags.NoPadding;

        public ToggleSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw, true);
            AutoSize = true;
            Cursor = Cursors.Hand;
        }

        private Size TrackSize
        {
            get
            {
                int height = Math.Max(14, (int)Math.Round(Font.Height * 0.85));
                return new Size(height * 2 - 2, height);
            }
        }

        private int Gap
        {
            get { return Math.Max(6, Font.Height / 2); }
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            Size track = TrackSize;
            Size text = TextRenderer.MeasureText(Text ?? string.Empty, Font, Size.Empty, Flags);
            return new Size(track.Width + Gap + text.Width + 4, Math.Max(track.Height, text.Height) + 4);
        }

        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
        protected override void OnCheckedChanged(EventArgs e) { base.OnCheckedChanged(e); Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            using (var back = new SolidBrush(BackColor)) g.FillRectangle(back, ClientRectangle);

            Size track = TrackSize;
            var trackRect = new Rectangle(1, (Height - track.Height) / 2, track.Width, track.Height);
            bool hc = Theme.HighContrast;
            Color trackColor = hc ? (Checked ? SystemColors.Highlight : SystemColors.Window)
                : !Enabled ? Theme.Dark.SwitchOff : Checked ? Theme.Dark.Teal : Theme.Dark.SwitchOff;
            Color knobColor = hc ? (Checked ? SystemColors.HighlightText : SystemColors.WindowText)
                : !Enabled ? Theme.Dark.Disabled : Checked ? Theme.Dark.Text : Theme.Dark.Muted;

            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = Pill(trackRect))
            {
                using (var fill = new SolidBrush(trackColor)) g.FillPath(fill, path);
                if (hc || !Checked)
                    using (var frame = new Pen(hc ? SystemColors.WindowText : Theme.Dark.PlainBorder)) g.DrawPath(frame, path);
            }
            int knob = track.Height - 6;
            int knobX = Checked ? trackRect.Right - 3 - knob : trackRect.Left + 3;
            using (var fill = new SolidBrush(knobColor)) g.FillEllipse(fill, knobX, trackRect.Top + 3, knob, knob);
            g.SmoothingMode = old;

            var textRect = new Rectangle(trackRect.Right + Gap, 0, Width - trackRect.Right - Gap, Height);
            Color textColor = hc ? (Enabled ? SystemColors.WindowText : SystemColors.GrayText)
                : Enabled ? Theme.Dark.Text : Theme.Dark.Disabled;
            TextRenderer.DrawText(g, Text, Font, textRect, textColor, Flags | (ShowKeyboardCues ? 0 : TextFormatFlags.HidePrefix));

            if (Focused && ShowFocusCues)
            {
                Size text = TextRenderer.MeasureText(Text ?? string.Empty, Font, Size.Empty, Flags);
                var focus = new Rectangle(textRect.Left - 2, (Height - text.Height) / 2 - 1, text.Width + 3, text.Height + 2);
                ControlPaint.DrawFocusRectangle(g, focus, textColor, BackColor);
            }
        }

        internal static GraphicsPath Pill(Rectangle r)
        {
            var path = new GraphicsPath();
            int d = Math.Max(2, Math.Min(r.Height, r.Width));
            path.AddArc(r.Left, r.Top, d, d, 90, 180);
            path.AddArc(r.Right - d, r.Top, d, d, 270, 180);
            path.CloseFigure();
            return path;
        }
    }
}
