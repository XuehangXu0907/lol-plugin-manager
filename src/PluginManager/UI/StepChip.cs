using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PluginManager.UI
{
    /// <summary>
    /// One step of the guide's stepper: a numbered circle (a check mark when done) and the step's name, then a short line
    /// towards the next step. The current step is gold; later steps are muted. Drawn on the window's gradient.
    /// </summary>
    public class StepChip : Control
    {
        private const TextFormatFlags Flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
            TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;

        private int _number = 1;
        private bool _done;
        private bool _current;
        private bool _last;

        public StepChip()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            AutoSize = true;
            AccessibleRole = AccessibleRole.StaticText;
        }

        public int Number
        {
            get { return _number; }
            set { _number = value; Invalidate(); }
        }

        public bool Done
        {
            get { return _done; }
            set { _done = value; Describe(); Invalidate(); }
        }

        public bool Current
        {
            get { return _current; }
            set { _current = value; Describe(); Invalidate(); }
        }

        /// <summary>The last step draws no line after its name.</summary>
        public bool Last
        {
            get { return _last; }
            set { _last = value; Invalidate(); }
        }

        // Screen readers hear the state the colours show.
        private void Describe()
        {
            AccessibleDescription = _current ? (_done ? "current, done" : "current") : _done ? "done" : null;
        }

        private int Circle
        {
            get { return Math.Max(16, (int)Math.Round(FontHeight * 1.3)); }
        }

        private int Gap
        {
            get { return Math.Max(5, FontHeight / 2); }
        }

        private int Line
        {
            get { return _last ? 0 : Math.Max(16, FontHeight * 2); }
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            Size text = Theme.MeasureLine(Text, Font);
            int width = Circle + Gap + text.Width + (_last ? 0 : Gap + Line + Gap);
            return new Size(width, Math.Max(Circle, text.Height) + 2);
        }

        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); AccessibleName = Text; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.PaintBackdrop(this, g, e.ClipRectangle);
            bool hc = Theme.HighContrast;

            Color accent = hc ? SystemColors.WindowText : _current ? Theme.Palette.Gold : _done ? Theme.Palette.Teal : Theme.Palette.PlainBorder;
            Color label = hc ? SystemColors.WindowText : _current ? Theme.Palette.GoldLight : _done ? Theme.Palette.Text : Theme.Palette.Muted;

            int circle = Circle;
            var ring = new Rectangle(1, (Height - circle) / 2, circle - 2, circle - 2);
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (_done)
            {
                using (var fill = new SolidBrush(hc ? SystemColors.Highlight : Theme.Palette.Teal)) g.FillEllipse(fill, ring);
                if (_current && !hc)
                    using (var pen = new Pen(Theme.Palette.Gold, Math.Max(1.5f, circle / 12f))) g.DrawEllipse(pen, ring);
                DrawCheck(g, ring, hc ? SystemColors.HighlightText : Theme.Palette.Mark);
            }
            else
            {
                using (var fill = new SolidBrush(hc ? SystemColors.Window : _current ? Theme.Palette.ButtonTop : Theme.Palette.WindowMid))
                    g.FillEllipse(fill, ring);
                using (var pen = new Pen(accent, _current ? Math.Max(1.5f, circle / 12f) : 1f)) g.DrawEllipse(pen, ring);
                TextRenderer.DrawText(g, _number.ToString(), Font, ring, label,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            }
            g.SmoothingMode = old;

            int textX = circle + Gap;
            Size text = Theme.MeasureLine(Text, Font);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(textX, 0, text.Width + 2, Height), label, Flags);

            if (!_last)
            {
                int x = textX + text.Width + Gap;
                using (var pen = new Pen(hc ? SystemColors.WindowText : _done ? Theme.Palette.GoldDark : Theme.Palette.Border))
                    g.DrawLine(pen, x, Height / 2, x + Line, Height / 2);
            }
        }

        private static void DrawCheck(Graphics g, Rectangle r, Color color)
        {
            float w = r.Width;
            using (var pen = new Pen(color, Math.Max(1.6f, w / 9f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                g.DrawLines(pen, new[]
                {
                    new PointF(r.Left + w * 0.28f, r.Top + w * 0.52f),
                    new PointF(r.Left + w * 0.44f, r.Top + w * 0.67f),
                    new PointF(r.Left + w * 0.72f, r.Top + w * 0.36f)
                });
        }
    }
}
