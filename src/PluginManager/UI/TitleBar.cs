using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace PluginManager.UI
{
    /// <summary>
    /// A light title bar in the window's top colour, so it reads as part of the window (caption colours need
    /// Windows 11; elsewhere Windows keeps its own light title bar).
    /// </summary>
    internal static class TitleBar
    {
        private const int UseImmersiveDarkMode = 20;
        private const int CaptionColor = 35;
        private const int TextColor = 36;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        public static void Apply(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero || Theme.HighContrast) return;
            try
            {
                int off = 0;
                DwmSetWindowAttribute(hwnd, UseImmersiveDarkMode, ref off, sizeof(int));
                int caption = ColorRef(Theme.Palette.WindowTop);
                DwmSetWindowAttribute(hwnd, CaptionColor, ref caption, sizeof(int));
                int text = ColorRef(Theme.Palette.Text);
                DwmSetWindowAttribute(hwnd, TextColor, ref text, sizeof(int));
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
        }

        private static int ColorRef(Color c)
        {
            return c.R | (c.G << 8) | (c.B << 16);
        }
    }
}
