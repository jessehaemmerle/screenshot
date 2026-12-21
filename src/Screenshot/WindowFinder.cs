using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace Screenshot
{
    internal static class WindowFinder
    {
        /// <summary>The visible outline of a window in screen coordinates, without its invisible resize border.</summary>
        public static Rectangle GetBounds(IntPtr window)
        {
            if (window == IntPtr.Zero) return Rectangle.Empty;

            NativeMethods.RECT rect;
            bool found;
            try
            {
                found = NativeMethods.DwmGetWindowAttribute(window, NativeMethods.DWMWA_EXTENDED_FRAME_BOUNDS,
                    out rect, System.Runtime.InteropServices.Marshal.SizeOf(typeof(NativeMethods.RECT))) == 0;
            }
            catch (DllNotFoundException)
            {
                rect = default(NativeMethods.RECT);
                found = false;
            }

            if (!found && !NativeMethods.GetWindowRect(window, out rect)) return Rectangle.Empty;

            var bounds = Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom);
            if (bounds.Width <= 0 || bounds.Height <= 0) return Rectangle.Empty;

            // A maximised window reaches a few pixels beyond its monitor; those are never shown.
            if (NativeMethods.IsZoomed(window)) bounds.Intersect(Screen.FromHandle(window).Bounds);
            return bounds;
        }

        /// <summary>Outlines of the windows currently shown, frontmost first, without this program's own windows.</summary>
        public static List<Rectangle> VisibleWindows()
        {
            var result = new List<Rectangle>();
            uint ownProcess = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
            var className = new StringBuilder(64);

            NativeMethods.EnumWindows((window, _) =>
            {
                if (!NativeMethods.IsWindowVisible(window) || NativeMethods.IsIconic(window)) return true;

                uint process;
                NativeMethods.GetWindowThreadProcessId(window, out process);
                if (process == ownProcess) return true;

                // Click-through overlays and hidden ("cloaked") store-app windows are not something one can see.
                if ((NativeMethods.GetWindowLong(window, NativeMethods.GWL_EXSTYLE) & NativeMethods.WS_EX_TRANSPARENT) != 0) return true;
                if (IsCloaked(window)) return true;

                // The desktop itself is not a window to pick; dragging is for that.
                className.Length = 0;
                NativeMethods.GetClassName(window, className, className.Capacity);
                string name = className.ToString();
                if (name == "Progman" || name == "WorkerW") return true;

                var bounds = GetBounds(window);
                if (!bounds.IsEmpty) result.Add(bounds);
                return true;
            }, IntPtr.Zero);

            return result;
        }

        private static bool IsCloaked(IntPtr window)
        {
            try
            {
                int cloaked;
                return NativeMethods.DwmGetWindowAttribute(window, NativeMethods.DWMWA_CLOAKED, out cloaked, sizeof(int)) == 0 && cloaked != 0;
            }
            catch (DllNotFoundException)
            {
                return false;
            }
        }
    }
}
