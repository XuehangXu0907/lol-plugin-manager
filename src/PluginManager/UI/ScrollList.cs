using System.Windows.Forms;

namespace PluginManager.UI
{
    /// <summary>The scrolling plugin list: shows the window gradient behind its cards, and repaints it when it scrolls.</summary>
    public class ScrollList : FlowLayoutPanel
    {
        public ScrollList()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint |
                ControlStyles.ResizeRedraw, true);
        }

        private bool _relayout;

        // WinForms decides on the horizontal bar with the width measured before the vertical bar appeared, so the
        // first pass that needs a vertical bar also shows a horizontal one. A second pass, with the narrower client
        // area, drops it again when every card fits.
        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (_relayout || !HorizontalScroll.Visible || !ChildrenFit()) return;
            _relayout = true;
            try { base.OnLayout(levent); }
            finally { _relayout = false; }
        }

        private bool ChildrenFit()
        {
            foreach (Control c in Controls)
                if (c.Visible && c.Right - AutoScrollPosition.X + c.Margin.Right > ClientSize.Width) return false;
            return true;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Theme.PaintBackdrop(this, e.Graphics, e.ClipRectangle);
        }

        // Scrolling moves the painted pixels; the gradient behind them belongs to the window and has to be drawn again.
        protected override void OnScroll(ScrollEventArgs se)
        {
            base.OnScroll(se);
            Invalidate(true);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            Invalidate(true);
        }
    }
}
