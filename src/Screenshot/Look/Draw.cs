using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Screenshot.Core;

namespace Screenshot.Look
{
    /// <summary>Small drawing helpers shared by the custom controls: rounded shapes, text, key caps.</summary>
    internal static class Draw
    {
        public const TextFormatFlags Plain = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;

        public static GraphicsPath RoundedRect(RectangleF bounds, float radius)
        {
            var path = new GraphicsPath();
            float d = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
            if (d <= 0.5f)
            {
                path.AddRectangle(bounds);
                return path;
            }
            path.AddArc(bounds.Left, bounds.Top, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Top, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.Left, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        /// <summary>A filled rounded rectangle with an optional hairline outline, both exactly inside <paramref name="bounds"/>.</summary>
        public static void Rounded(Graphics g, Rectangle bounds, float radius, Color fill, Color? outline = null, float outlineWidth = 1f)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0) return;
            var previous = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float inset = outline.HasValue ? outlineWidth / 2f : 0f;
            var shape = new RectangleF(bounds.X + inset, bounds.Y + inset, bounds.Width - 2 * inset - (outline.HasValue ? 0 : 0), bounds.Height - 2 * inset);
            using (var path = RoundedRect(shape, radius))
            {
                using (var brush = new SolidBrush(fill)) g.FillPath(brush, path);
                if (outline.HasValue)
                {
                    using (var pen = new Pen(outline.Value, outlineWidth)) g.DrawPath(pen, path);
                }
            }
            g.SmoothingMode = previous;
        }

        /// <summary>The ring shown around the control that has the keyboard focus.</summary>
        public static void FocusRing(Graphics g, Rectangle bounds, float radius, Color color, float width)
        {
            var previous = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var shape = new RectangleF(bounds.X + width / 2f, bounds.Y + width / 2f, bounds.Width - width, bounds.Height - width);
            using (var path = RoundedRect(shape, radius))
            using (var pen = new Pen(color, width))
            {
                g.DrawPath(pen, path);
            }
            g.SmoothingMode = previous;
        }

        /// <summary>A soft shadow below and around <paramref name="bounds"/>.</summary>
        public static void Shadow(Graphics g, Rectangle bounds, int size, int offsetY, int strength)
        {
            if (size <= 0) return;
            var previous = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Stacked translucent layers: the outermost is covered once, the innermost by all.
            double perLayer = Math.Max(1.0, (double)strength / size);
            using (var brush = new SolidBrush(Color.FromArgb((int)Math.Round(perLayer), 0, 0, 0)))
            {
                for (int i = size; i >= 1; i--)
                {
                    var layer = new RectangleF(bounds.X - i, bounds.Y - i + offsetY, bounds.Width + 2 * i, bounds.Height + 2 * i);
                    using (var path = RoundedRect(layer, i + 1)) g.FillPath(brush, path);
                }
            }
            g.SmoothingMode = previous;
        }

        public static Size Measure(string text, Font font)
        {
            return TextRenderer.MeasureText(text, font, new Size(int.MaxValue, int.MaxValue), Plain);
        }

        public static Size MeasureWrapped(string text, Font font, int width)
        {
            return TextRenderer.MeasureText(text, font, new Size(Math.Max(1, width), int.MaxValue),
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak);
        }

        public static void Text(Graphics g, string text, Font font, Color color, Rectangle bounds, TextFormatFlags flags = Plain | TextFormatFlags.VerticalCenter)
        {
            TextRenderer.DrawText(g, text, font, bounds, color, flags);
        }

        // ---------------------------------------------------------------- key caps

        /// <summary>Splits "Strg+Alt+Druck" into its keys.</summary>
        public static string[] Keys(string hotkeyText)
        {
            return hotkeyText.Length == 0 ? new string[0] : hotkeyText.Split('+');
        }

        public static Size MeasureKeys(string[] keys, Font font, float scale)
        {
            if (keys.Length == 0) return Size.Empty;
            int padding = (int)Math.Round(7 * scale), gap = (int)Math.Round(4 * scale);
            int height = font.Height + (int)Math.Round(7 * scale);
            int width = 0;
            foreach (var key in keys)
            {
                width += Math.Max(height, Measure(key, font).Width + 2 * padding);
            }
            return new Size(width + gap * (keys.Length - 1), height);
        }

        /// <summary>Draws keys as little key caps, e.g. [Strg] [Druck].</summary>
        public static void KeyCaps(Graphics g, string[] keys, Font font, Point location, Palette palette, float scale)
        {
            int padding = (int)Math.Round(7 * scale), gap = (int)Math.Round(4 * scale);
            int height = font.Height + (int)Math.Round(7 * scale);
            int lip = Math.Max(1, (int)Math.Round(2 * scale));
            int x = location.X;
            foreach (var key in keys)
            {
                int width = Math.Max(height, Measure(key, font).Width + 2 * padding);
                var cap = new Rectangle(x, location.Y, width, height);

                // the darker lower edge makes it read as a physical key
                Rounded(g, cap, 4 * scale, Contrast.Blend(palette.ControlFill, palette.ControlBorder, 0.55));
                Rounded(g, new Rectangle(cap.X, cap.Y, cap.Width, cap.Height - lip), 4 * scale, palette.ControlFill, Contrast.Blend(palette.ControlFill, palette.ControlBorder, 0.45));
                Text(g, key, font, palette.Text, new Rectangle(cap.X, cap.Y, cap.Width, cap.Height - lip),
                    Plain | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                x += width + gap;
            }
        }
    }
}
