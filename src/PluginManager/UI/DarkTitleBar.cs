using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace PluginManager.UI
{
    /// <summary>Asks Windows for a dark title bar in the theme's caption colours (Windows 10 20H1 and later; ignored elsewhere).</summary>
    internal static class DarkTitleBar
    {
        private const int UseImmersiveDarkMode = 20;
        private const int UseImmersiveDarkModeBefore20H1 = 19;
        private const int CaptionColor = 35;
        private const int TextColor = 36;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        public static void Apply(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero || Theme.HighContrast) return;
            try
            {
                int on = 1;
                if (DwmSetWindowAttribute(hwnd, UseImmersiveDarkMode, ref on, sizeof(int)) != 0)
                    DwmSetWindowAttribute(hwnd, UseImmersiveDarkModeBefore20H1, ref on, sizeof(int));
                // Caption colours need Windows 11; earlier versions return an error, which is fine.
                int caption = ColorRef(Theme.Dark.Caption);
                DwmSetWindowAttribute(hwnd, CaptionColor, ref caption, sizeof(int));
                int text = ColorRef(Theme.Dark.CaptionText);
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
