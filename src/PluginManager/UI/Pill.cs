using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using static PluginManager.UI.UiScale;

namespace PluginManager.UI
{
    /// <summary>A small rounded tag: a status ("● on") or a version chip. Outlined in its accent, or a soft fill.</summary>
    public class Pill : Label
    {
        private Color _accent = Theme.Dark.Teal;
        private bool _outlined;
        private bool _dot;

        public Pill()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw, true);
            AutoSize = true;
            UseMnemonic = false;
            Padding = Pad(7, 1, 7, 1);
            Margin = Pad(0, 0, 6, 0);
        }

        public Color Accent
        {
            get { return _accent; }
            set { _accent = value; Invalidate(); }
        }

        public bool Outlined
        {
            get { return _outlined; }
            set { _outlined = value; Invalidate(); }
        }

        /// <summary>A small filled dot before the text, for a status.</summary>
        public bool Dot
        {
            get { return _dot; }
            set
            {
                _dot = value;
                if (AutoSize && Parent != null) Parent.PerformLayout(this, "Dot");
                Invalidate();
            }
        }

        private int DotSpace
        {
            get { return _dot ? Math.Max(8, Font.Height / 2) : 0; }
        }

        private const TextFormatFlags Flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
            TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;

        public override Size GetPreferredSize(Size proposedSize)
        {
            Size text = TextRenderer.MeasureText(Text ?? string.Empty, Font, Size.Empty, Flags);
            return new Size(text.Width + DotSpace + Padding.Horizontal + 2, text.Height + Padding.Vertical + 2);
        }

        internal Color TextColor
        {
            get
            {
                if (Theme.HighContrast) return SystemColors.WindowText;
                return _outlined || _accent.ToArgb() != Theme.Dark.Muted.ToArgb() ? _accent : Theme.ChipText;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Color back = BackColor;
            using (var brush = new SolidBrush(back)) g.FillRectangle(brush, ClientRectangle);

            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = Rounded(r, Math.Max(3, Height / 4)))
            {
                using (var fill = new SolidBrush(Theme.ChipFill(_accent, back))) g.FillPath(fill, path);
                if (_outlined || Theme.HighContrast)
                    using (var pen = new Pen(Theme.HighContrast ? SystemColors.WindowText : _accent)) g.DrawPath(pen, path);
            }
            int x = Padding.Left + 1;
            if (_dot)
            {
                int d = Math.Max(4, Font.Height / 4);
                using (var fill = new SolidBrush(TextColor)) g.FillEllipse(fill, x, (Height - d) / 2, d, d);
                x += DotSpace;
            }
            g.SmoothingMode = old;
            TextRenderer.DrawText(g, Text, Font, new Rectangle(x, 0, Width - x, Height), TextColor, Theme.ChipFill(_accent, back), Flags);
        }

        internal static GraphicsPath Rounded(Rectangle r, int radius)
        {
            var path = new GraphicsPath();
            int d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d < 2) { path.AddRectangle(r); return path; }
            path.AddArc(r.Left, r.Top, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
