using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using Screenshot.Core;

namespace Screenshot
{
    internal static class ScreenCapture
    {
        /// <summary>Photographs all monitors at once. <paramref name="bounds"/> is the area in screen coordinates.</summary>
        public static Bitmap CaptureVirtualScreen(out Rectangle bounds)
        {
            bounds = SystemInformation.VirtualScreen;
            var bitmap = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppRgb);
            try
            {
                using (var graphics = Graphics.FromImage(bitmap))
                {
                    graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size, CopyPixelOperation.SourceCopy);
                }
                return bitmap;
            }
            catch
            {
                bitmap.Dispose();
                throw;
            }
        }

        /// <summary>
        /// Cuts <paramref name="area"/> (screen coordinates) out of a picture of the whole
        /// screen. Returns null if the area lies completely outside the screen.
        /// </summary>
        public static Bitmap? Crop(Bitmap screen, Rectangle screenBounds, Rectangle area)
        {
            var visible = Geometry.Clamp(area, screenBounds);
            if (visible.IsEmpty) return null;

            visible.Offset(-screenBounds.X, -screenBounds.Y);
            return screen.Clone(visible, PixelFormat.Format32bppRgb);
        }
    }
}
