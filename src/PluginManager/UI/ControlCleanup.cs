using System.Linq;
using System.Windows.Forms;

namespace PluginManager.UI
{
    public static class ControlCleanup
    {
        /// <summary>Removes every child and disposes it (Clear alone leaves the window handles allocated).</summary>
        public static void ClearAndDispose(Control.ControlCollection controls)
        {
            Control[] children = controls.Cast<Control>().ToArray();
            controls.Clear();
            foreach (Control child in children) child.Dispose();
        }
    }
}
