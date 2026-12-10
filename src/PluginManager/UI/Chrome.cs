using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PluginManager.UI
{
    /// <summary>The thin gold line under the window header, fading out to the right.</summary>
    public class GoldRule : Control
    {
        public GoldRule()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width <= 0 || Height <= 0) return;
            if (Theme.HighContrast)
            {
                using (var solid = new SolidBrush(SystemColors.WindowFrame)) e.Graphics.FillRectangle(solid, ClientRectangle);
                return;
            }
            using (var brush = new LinearGradientBrush(new Rectangle(-1, 0, Width + 2, Height), Theme.Palette.Gold,
                Theme.Blend(Theme.Palette.WindowTop, Theme.Palette.GoldDark, 0.5), LinearGradientMode.Horizontal))
                e.Graphics.FillRectangle(brush, ClientRectangle);
        }
    }

    /// <summary>The darker strip at the bottom of the window, with a thin line along its top.</summary>
    public class FooterBar : TableLayoutPanel
    {
        public FooterBar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                ControlStyles.UserPaint, true);
            BackColor = Theme.Caption;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(Theme.Border)) e.Graphics.DrawLine(pen, 0, 0, Width, 0);
        }
    }
}
