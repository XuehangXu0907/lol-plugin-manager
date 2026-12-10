using System;
using System.Drawing;
using System.Windows.Forms;
using static PluginManager.UI.UiScale;

namespace PluginManager.UI
{
    public enum ButtonKind
    {
        /// <summary>The action the row or step is about: gold frame, bold light text.</summary>
        Primary,
        /// <summary>Everything else: grey frame, grey text.</summary>
        Plain
    }

    /// <summary>
    /// A Button drawn in the theme. It stays a real Button: the name, click, keyboard, AcceptButton and UI Automation
    /// behave as before; only the painting and the measured size are ours.
    /// </summary>
    public class ThemedButton : Button
    {
        private ButtonKind _kind = ButtonKind.Plain;
        private bool _hover;
        private bool _pressed;
        private Font _boldFont;

        public ThemedButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw, true);
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = Pad(14, 4, 14, 4);
            Cursor = Cursors.Hand;
        }

        public ButtonKind Kind
        {
            get { return _kind; }
            set
            {
                if (_kind == value) return;
                _kind = value;
                if (AutoSize && Parent != null) Parent.PerformLayout(this, "Kind");
                Invalidate();
            }
        }

        private Font TextFont
        {
            get
            {
                if (_kind != ButtonKind.Primary) return Font;
                if (_boldFont == null) _boldFont = new Font(Font, FontStyle.Bold);
                return _boldFont;
            }
        }

        protected override void OnFontChanged(EventArgs e)
        {
            DropBoldFont();
            base.OnFontChanged(e);
        }

        protected override void OnParentFontChanged(EventArgs e)
        {
            DropBoldFont();
            base.OnParentFontChanged(e);
        }

        private void DropBoldFont()
        {
            if (_boldFont == null) return;
            _boldFont.Dispose();
            _boldFont = null;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) DropBoldFont();
            base.Dispose(disposing);
        }

        private const TextFormatFlags Flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;

        public override Size GetPreferredSize(Size proposedSize)
        {
            // Measured with the bold face a primary button draws, plus the padding and a 1 px frame on each side.
            Size text = Theme.MeasureLine(Text, TextFont);
            int width = text.Width + Padding.Horizontal + 2;
            int height = text.Height + Padding.Vertical + 2;
            width = Math.Max(width, MinimumSize.Width);
            height = Math.Max(height, MinimumSize.Height);
            if (MaximumSize.Width > 0) width = Math.Min(width, MaximumSize.Width);
            if (MaximumSize.Height > 0) height = Math.Min(height, MaximumSize.Height);
            return new Size(width, height);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            if (mevent.Button == MouseButtons.Left) { _pressed = true; Invalidate(); }
            base.OnMouseDown(mevent);
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            if (_pressed) { _pressed = false; Invalidate(); }
            base.OnMouseUp(mevent);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            if (!Enabled) { _hover = false; _pressed = false; }
            base.OnEnabledChanged(e);
            Invalidate();
        }

        // ---- Colours for the current state (tests read these) ----

        internal Color FillColor
        {
            get
            {
                if (Theme.HighContrast) return _pressed || _hover ? SystemColors.ControlLight : SystemColors.Control;
                if (_pressed) return Theme.Palette.ButtonPressed;
                return Theme.Palette.ButtonBottom;
            }
        }

        internal Color TextColor
        {
            get
            {
                if (Theme.HighContrast) return Enabled ? SystemColors.ControlText : SystemColors.GrayText;
                if (!Enabled) return Theme.Palette.Disabled;
                if (_kind == ButtonKind.Primary || _hover) return Theme.Palette.Text;
                return Theme.Palette.PlainText;
            }
        }

        internal Color FrameColor
        {
            get
            {
                if (Theme.HighContrast) return Focused || _hover ? SystemColors.Highlight : SystemColors.ControlText;
                if (!Enabled) return Theme.Palette.Disabled;
                if (_kind == ButtonKind.Primary) return _hover ? Theme.Palette.GoldLight : Theme.Palette.Gold;
                return _hover ? Theme.Palette.Gold : Theme.Palette.PlainBorder;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            var bounds = new Rectangle(0, 0, Width, Height);
            using (var back = new SolidBrush(BackColor)) g.FillRectangle(back, bounds);

            Rectangle face = new Rectangle(0, 0, Width - 1, Height - 1);
            if (!Theme.HighContrast && Enabled && !_pressed)
            {
                using (var fill = new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0, 0, Width, Height + 1),
                    _hover ? Theme.Blend(Theme.Palette.ButtonTop, Theme.Palette.Gold, 0.08) : Theme.Palette.ButtonTop, Theme.Palette.ButtonBottom,
                    System.Drawing.Drawing2D.LinearGradientMode.Vertical))
                    g.FillRectangle(fill, face);
            }
            else
            {
                using (var fill = new SolidBrush(FillColor)) g.FillRectangle(fill, face);
            }

            using (var frame = new Pen(FrameColor)) g.DrawRectangle(frame, face);
            if (!Theme.HighContrast && Enabled && _kind == ButtonKind.Primary)
            {
                // A faint teal line inside the gold frame: the "glow" of the drafts.
                using (var glow = new Pen(Color.FromArgb(70, Theme.Palette.Teal)))
                    g.DrawLine(glow, 2, Height - 3, Width - 3, Height - 3);
            }

            TextFormatFlags flags = Flags | (ShowKeyboardCues ? TextFormatFlags.Default : TextFormatFlags.HidePrefix);
            TextRenderer.DrawText(g, Text, TextFont, new Rectangle(0, 0, Width, Height), TextColor, flags);

            if (Focused && ShowFocusCues)
            {
                Rectangle focus = Rectangle.Inflate(bounds, -3, -3);
                ControlPaint.DrawFocusRectangle(g, focus, TextColor, FillColor);
            }
        }
    }
}
