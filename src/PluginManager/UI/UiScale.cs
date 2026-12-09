using System;
using System.Drawing;
using System.Windows.Forms;

namespace PluginManager.UI
{
    /// <summary>
    /// Sizes written for 96 DPI, converted to device pixels. Use these for every control built after the
    /// window's own scale pass (anything created at render time, and dialogs); controls built inside the
    /// window's constructor are scaled by that pass and keep plain 96-DPI numbers.
    /// </summary>
    /// <remarks>
    /// Control.LogicalToDeviceUnits cannot be used: on .NET Framework 4.8 it returns the value unchanged
    /// unless the app opts in to the high-DPI improvements in its .exe.config, which is not shipped. The
    /// factor here comes from the screen DPI, the same number AutoScaleMode.Dpi scales the window by.
    /// </remarks>
    internal static class UiScale
    {
        private static readonly Lazy<float> ScreenFactor = new Lazy<float>(ReadScreenFactor);

        public static float Factor
        {
            get { return ScreenFactor.Value; }
        }

        public static int Px(int value)
        {
            return (int)Math.Round(value * Factor);
        }

        public static Size PxSize(int width, int height)
        {
            return new Size(Px(width), Px(height));
        }

        public static Padding Pad(int left, int top, int right, int bottom)
        {
            return new Padding(Px(left), Px(top), Px(right), Px(bottom));
        }

        private static float ReadScreenFactor()
        {
            try
            {
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                    return g.DpiX > 0 ? g.DpiX / 96F : 1F;
            }
            catch (Exception)
            {
                return 1F;
            }
        }
    }
}
