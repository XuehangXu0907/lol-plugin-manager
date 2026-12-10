using System.Drawing;
using System.Windows.Forms;
using static PluginManager.UI.UiScale;

namespace PluginManager.UI
{
    /// <summary>A panel in the theme: dark fill, thin dark-gold frame and a coloured edge on the left.</summary>
    public class Card : TableLayoutPanel
    {
        private Color? _edge;

        public Card()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                ControlStyles.UserPaint, true);
            BackColor = Theme.Panel;
            ForeColor = Theme.Text;
            Padding = Pad(16, 10, 14, 10);
        }

        /// <summary>The left edge; defaults to the theme's card edge.</summary>
        public Color Edge
        {
            get { return _edge ?? Theme.CardEdge; }
            set { _edge = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            using (var frame = new Pen(Theme.Border)) g.DrawRectangle(frame, 0, 0, Width - 1, Height - 1);
            using (var edge = new SolidBrush(Edge)) g.FillRectangle(edge, 0, 0, Px(2) < 2 ? 2 : Px(2), Height);
        }
    }
}
