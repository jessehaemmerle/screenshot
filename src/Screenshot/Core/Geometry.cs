using System;
using System.Collections.Generic;
using System.Drawing;

namespace Screenshot.Core
{
    public static class Geometry
    {
        /// <summary>The rectangle spanned by two corner points, whichever way the mouse was dragged.</summary>
        public static Rectangle FromPoints(Point a, Point b)
        {
            return Rectangle.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));
        }

        /// <summary>
        /// The pixels selected by dragging the mouse from one pixel to another, both included -
        /// otherwise the last row and column of the screen could never be selected.
        /// </summary>
        public static Rectangle FromDrag(Point start, Point end)
        {
            var area = FromPoints(start, end);
            return new Rectangle(area.X, area.Y, area.Width + 1, area.Height + 1);
        }

        /// <summary>The part of <paramref name="rectangle"/> inside <paramref name="bounds"/>; empty if there is none.</summary>
        public static Rectangle Clamp(Rectangle rectangle, Rectangle bounds)
        {
            var result = Rectangle.Intersect(rectangle, bounds);
            return result.Width > 0 && result.Height > 0 ? result : Rectangle.Empty;
        }

        /// <summary>True if the mouse barely moved between press and release.</summary>
        public static bool IsClick(Point down, Point up, int tolerance)
        {
            return Math.Abs(up.X - down.X) <= tolerance && Math.Abs(up.Y - down.Y) <= tolerance;
        }

        /// <summary>Index of the first (= topmost) rectangle containing the point, or -1.</summary>
        public static int IndexOfTopmostContaining(IReadOnlyList<Rectangle> topToBottom, Point point)
        {
            for (int i = 0; i < topToBottom.Count; i++)
            {
                if (topToBottom[i].Contains(point)) return i;
            }
            return -1;
        }
    }

    public static class PrintLayout
    {
        private const int ScreenDpi = 96;
        private const int PrintUnitsPerInch = 100;

        public static bool PreferLandscape(Size imagePixels)
        {
            return imagePixels.Width > imagePixels.Height;
        }

        /// <summary>
        /// Where to draw the picture on the page (all values in 1/100 inch): at its
        /// natural size if it fits, otherwise shrunk to the margins; never enlarged
        /// or distorted. Centred horizontally, starting at the top margin.
        /// </summary>
        public static Rectangle Fit(Size imagePixels, Rectangle marginBounds)
        {
            double width = Math.Max(1, imagePixels.Width) * (double)PrintUnitsPerInch / ScreenDpi;
            double height = Math.Max(1, imagePixels.Height) * (double)PrintUnitsPerInch / ScreenDpi;

            double scale = Math.Min(1.0, Math.Min(marginBounds.Width / width, marginBounds.Height / height));
            int fittedWidth = Math.Max(1, (int)Math.Round(width * scale));
            int fittedHeight = Math.Max(1, (int)Math.Round(height * scale));

            int left = marginBounds.Left + (marginBounds.Width - fittedWidth) / 2;
            return new Rectangle(left, marginBounds.Top, fittedWidth, fittedHeight);
        }
    }
}
