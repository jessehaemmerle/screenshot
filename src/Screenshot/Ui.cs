using System;
using System.Drawing;
using System.Windows.Forms;

namespace Screenshot
{
    /// <summary>
    /// Sizes windows for the monitor they open on. All layouts derive from the font
    /// size, so scaling the font (and a few explicit paddings) scales the whole window.
    /// </summary>
    internal static class Ui
    {
        private static readonly float SystemDpiValue = ReadSystemDpi();

        public static float SystemDpi { get { return SystemDpiValue; } }

        public static float DpiOf(Screen screen)
        {
            try
            {
                var centre = new NativeMethods.POINT
                {
                    X = screen.Bounds.Left + screen.Bounds.Width / 2,
                    Y = screen.Bounds.Top + screen.Bounds.Height / 2,
                };
                IntPtr monitor = NativeMethods.MonitorFromPoint(centre, NativeMethods.MONITOR_DEFAULTTONEAREST);
                uint dpiX, dpiY;
                if (monitor != IntPtr.Zero && NativeMethods.GetDpiForMonitor(monitor, 0, out dpiX, out dpiY) == 0 && dpiX >= 48 && dpiX <= 960)
                {
                    return dpiX;
                }
            }
            catch (DllNotFoundException) { }          // Windows without per-monitor DPI
            catch (EntryPointNotFoundException) { }
            return SystemDpi;
        }

        /// <summary>Converts a length designed at 100 % scaling to pixels on the given monitor.</summary>
        public static int Px(Screen screen, int designPixels)
        {
            return (int)Math.Round(designPixels * DpiOf(screen) / 96f);
        }

        public static Font Font(Screen screen, float points, FontStyle style = FontStyle.Regular)
        {
            // GDI turns points into pixels with the system DPI; correct for the target monitor.
            return new Font(SystemFonts.MessageBoxFont.FontFamily, points * DpiOf(screen) / SystemDpi, style);
        }

        public static Screen ScreenWithCursor()
        {
            return Screen.FromPoint(Cursor.Position);
        }

        private static float ReadSystemDpi()
        {
            try
            {
                using (var graphics = Graphics.FromHwnd(IntPtr.Zero)) return graphics.DpiX > 0 ? graphics.DpiX : 96f;
            }
            catch (Exception)
            {
                return 96f;
            }
        }
    }
}
