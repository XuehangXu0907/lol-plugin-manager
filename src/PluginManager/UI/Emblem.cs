using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace PluginManager.UI
{
    public enum EmblemKind
    {
        /// <summary>A gold ring with a "P".</summary>
        Pengu,
        /// <summary>A gold hexagon with two figures.</summary>
        LobbyBuddy,
        /// <summary>A gold hexagon with the plugin's initials.</summary>
        Initials
    }

    /// <summary>The badge at the left of a card. Our own drawing: no game art.</summary>
    public class Emblem : Control
    {
        private EmblemKind _kind = EmblemKind.Initials;
        private string _initials = "?";

        public Emblem()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            AccessibleRole = AccessibleRole.Graphic;
        }

        public EmblemKind Kind
        {
            get { return _kind; }
            set { _kind = value; Invalidate(); }
        }

        public string Initials
        {
            get { return _initials; }
            set { _initials = string.IsNullOrEmpty(value) ? "?" : value; Invalidate(); }
        }

        public static EmblemKind KindFor(string pluginKey)
        {
            return string.Equals(pluginKey, "lobby-buddy", StringComparison.OrdinalIgnoreCase) ? EmblemKind.LobbyBuddy : EmblemKind.Initials;
        }

        /// <summary>First letters of up to two words ("Lobby Buddy" → "LB"); a name starting with CJK gives its first character.</summary>
        public static string InitialsOf(string displayName)
        {
            if (string.IsNullOrWhiteSpace(displayName)) return "?";
            string trimmed = displayName.Trim();
            if (trimmed[0] > 0x2E7F) return trimmed.Substring(0, 1);
            string result = string.Empty;
            foreach (string word in trimmed.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (!char.IsLetterOrDigit(word[0])) continue;
                result += char.ToUpper(word[0], CultureInfo.InvariantCulture);
                if (result.Length == 2) break;
            }
            return result.Length == 0 ? "?" : result;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            using (var back = new SolidBrush(BackColor)) g.FillRectangle(back, ClientRectangle);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool hc = Theme.HighContrast;
            Color frame = hc ? SystemColors.WindowText : Theme.Palette.BadgeGold;
            int size = Math.Min(Width, Height) - 2;
            float stroke = Math.Max(1.5F, size / 22F);
            var box = new RectangleF((Width - size) / 2F, (Height - size) / 2F, size, size);

            if (_kind == EmblemKind.Pengu)
            {
                RectangleF ring = RectangleF.Inflate(box, -stroke / 2, -stroke / 2);
                using (var fill = new SolidBrush(hc ? SystemColors.Window : Theme.Palette.BadgeFill)) g.FillEllipse(fill, ring);
                using (var pen = new Pen(frame, stroke)) g.DrawEllipse(pen, ring);
                DrawLetters(g, "P", box, hc ? SystemColors.WindowText : Theme.Palette.BadgeText, 0.5F);
                return;
            }

            using (GraphicsPath hex = Hexagon(RectangleF.Inflate(box, -stroke / 2, -stroke / 2)))
            {
                using (var fill = new SolidBrush(hc ? SystemColors.Window : Theme.Palette.BadgeFill)) g.FillPath(fill, hex);
                using (var pen = new Pen(frame, stroke)) g.DrawPath(pen, hex);
            }

            if (_kind == EmblemKind.LobbyBuddy)
            {
                DrawFigure(g, box, -0.13F, hc ? SystemColors.WindowText : Theme.Palette.BadgeText);
                DrawFigure(g, box, 0.13F, hc ? SystemColors.WindowText : Theme.Palette.BadgeGold);
            }
            else
            {
                DrawLetters(g, _initials, box, hc ? SystemColors.WindowText : Theme.Palette.BadgeGold, _initials.Length > 1 ? 0.32F : 0.42F);
            }
        }

        // One person: a head and rounded shoulders, centred at an offset of the box width.
        private static void DrawFigure(Graphics g, RectangleF box, float offset, Color color)
        {
            float cx = box.X + box.Width * (0.5F + offset);
            float head = box.Width * 0.17F;
            float headTop = box.Y + box.Height * 0.27F;
            float bodyWidth = box.Width * 0.3F;
            float bodyTop = headTop + head + box.Height * 0.04F;
            using (var brush = new SolidBrush(color))
            {
                g.FillEllipse(brush, cx - head / 2, headTop, head, head);
                using (var body = new GraphicsPath())
                {
                    body.AddArc(cx - bodyWidth / 2, bodyTop, bodyWidth, bodyWidth * 0.8F, 180, 180);
                    body.AddLine(cx + bodyWidth / 2, bodyTop + bodyWidth * 0.4F, cx + bodyWidth / 2, bodyTop + bodyWidth * 0.55F);
                    body.AddLine(cx - bodyWidth / 2, bodyTop + bodyWidth * 0.55F, cx - bodyWidth / 2, bodyTop + bodyWidth * 0.4F);
                    body.CloseFigure();
                    g.FillPath(brush, body);
                }
            }
        }

        private void DrawLetters(Graphics g, string text, RectangleF box, Color color, float scale)
        {
            float px = Math.Max(6F, box.Height * scale);
            using (var font = new Font(Font.FontFamily, px, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                Rectangle r = Rectangle.Round(box);
                TextRenderer.DrawText(g, text, font, r, color,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding |
                    TextFormatFlags.NoPrefix);
            }
        }

        internal static GraphicsPath Hexagon(RectangleF r)
        {
            var path = new GraphicsPath();
            float cx = r.X + r.Width / 2;
            path.AddPolygon(new[]
            {
                new PointF(cx, r.Top),
                new PointF(r.Right, r.Top + r.Height * 0.25F),
                new PointF(r.Right, r.Top + r.Height * 0.75F),
                new PointF(cx, r.Bottom),
                new PointF(r.Left, r.Top + r.Height * 0.75F),
                new PointF(r.Left, r.Top + r.Height * 0.25F)
            });
            return path;
        }
    }
}
