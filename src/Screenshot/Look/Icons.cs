using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Screenshot.Look
{
    internal enum IconKind { Copy, Save, Print, Region, Screen, Window, Folder, Settings, Exit, Check, ChevronDown, Info, Warning }

    /// <summary>
    /// Line icons drawn as vectors on a 20 x 20 grid. Drawing them (instead of shipping
    /// image files or relying on an icon font) keeps them sharp at every scaling and in
    /// every colour, and the program remains a single file.
    /// </summary>
    internal static class Icons
    {
        public static void Paint(Graphics g, IconKind icon, RectangleF box, Color color)
        {
            var state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TranslateTransform(box.X, box.Y);
            g.ScaleTransform(box.Width / 20f, box.Height / 20f);

            using (var pen = new Pen(color, 1.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            using (var brush = new SolidBrush(color))
            {
                switch (icon)
                {
                    case IconKind.Copy:
                        var front = new RectangleF(3.5f, 6.5f, 9.5f, 11f);
                        g.SetClip(new RectangleF(2f, 5f, 12.5f, 14f), CombineMode.Exclude);
                        RoundRect(g, pen, new RectangleF(7f, 2.5f, 9.5f, 11f), 2f);
                        g.ResetClip();
                        RoundRect(g, pen, front, 2f);
                        break;

                    case IconKind.Save:
                        using (var body = new GraphicsPath())
                        {
                            body.AddLines(new[]
                            {
                                new PointF(4.5f, 3f), new PointF(13.5f, 3f), new PointF(17f, 6.5f), new PointF(17f, 15.5f),
                                new PointF(15.5f, 17f), new PointF(4.5f, 17f), new PointF(3f, 15.5f), new PointF(3f, 4.5f),
                            });
                            body.CloseFigure();
                            g.DrawPath(pen, body);
                        }
                        g.DrawLines(pen, new[] { new PointF(6.5f, 3.2f), new PointF(6.5f, 7f), new PointF(12.5f, 7f), new PointF(12.5f, 3.2f) });
                        g.DrawLines(pen, new[] { new PointF(6f, 16.8f), new PointF(6f, 11.5f), new PointF(14f, 11.5f), new PointF(14f, 16.8f) });
                        break;

                    case IconKind.Print:
                        g.DrawLines(pen, new[] { new PointF(6f, 7f), new PointF(6f, 3f), new PointF(14f, 3f), new PointF(14f, 7f) });
                        using (var body = new GraphicsPath())
                        {
                            body.AddLine(6f, 14f, 5f, 14f);
                            body.AddArc(3f, 10f, 4f, 4f, 90, 90);
                            body.AddArc(3f, 7f, 4f, 4f, 180, 90);
                            body.AddArc(13f, 7f, 4f, 4f, 270, 90);
                            body.AddArc(13f, 10f, 4f, 4f, 0, 90);
                            body.AddLine(15f, 14f, 14f, 14f);
                            g.DrawPath(pen, body);
                        }
                        g.DrawRectangle(pen, 6f, 11.5f, 8f, 5.5f);
                        break;

                    case IconKind.Region:
                        Corner(g, pen, 3.5f, 3.5f, 1, 1);
                        Corner(g, pen, 16.5f, 3.5f, -1, 1);
                        Corner(g, pen, 3.5f, 16.5f, 1, -1);
                        Corner(g, pen, 16.5f, 16.5f, -1, -1);
                        g.FillEllipse(brush, 8.2f, 8.2f, 3.6f, 3.6f);
                        break;

                    case IconKind.Screen:
                        RoundRect(g, pen, new RectangleF(2.5f, 3.5f, 15f, 10f), 1.5f);
                        g.DrawLine(pen, 10f, 13.5f, 10f, 16.5f);
                        g.DrawLine(pen, 6.5f, 16.5f, 13.5f, 16.5f);
                        break;

                    case IconKind.Window:
                        RoundRect(g, pen, new RectangleF(3f, 4f, 14f, 12f), 2f);
                        g.DrawLine(pen, 3f, 7.5f, 17f, 7.5f);
                        break;

                    case IconKind.Folder:
                        using (var body = new GraphicsPath())
                        {
                            body.AddLines(new[]
                            {
                                new PointF(3f, 4.5f), new PointF(7.5f, 4.5f), new PointF(9.5f, 7f),
                                new PointF(17f, 7f), new PointF(17f, 15.5f), new PointF(3f, 15.5f),
                            });
                            body.CloseFigure();
                            g.DrawPath(pen, body);
                        }
                        break;

                    case IconKind.Settings:
                        Slider(g, pen, brush, 5f, 12.5f);
                        Slider(g, pen, brush, 10f, 7f);
                        Slider(g, pen, brush, 15f, 11.5f);
                        break;

                    case IconKind.Exit:
                        g.DrawArc(pen, 4f, 4.5f, 12f, 12f, -60, 300);
                        g.DrawLine(pen, 10f, 3f, 10f, 9.5f);
                        break;

                    case IconKind.Check:
                        pen.Width = 1.8f;
                        g.DrawLines(pen, new[] { new PointF(4.5f, 10.5f), new PointF(8.3f, 14.3f), new PointF(15.5f, 6.2f) });
                        break;

                    case IconKind.ChevronDown:
                        g.DrawLines(pen, new[] { new PointF(5.5f, 8f), new PointF(10f, 12.5f), new PointF(14.5f, 8f) });
                        break;

                    case IconKind.Info:
                        g.DrawEllipse(pen, 3f, 3f, 14f, 14f);
                        g.FillEllipse(brush, 9f, 5.6f, 2f, 2f);
                        g.DrawLine(pen, 10f, 9.5f, 10f, 14f);
                        break;

                    case IconKind.Warning:
                        using (var body = new GraphicsPath())
                        {
                            body.AddLines(new[] { new PointF(10f, 3f), new PointF(17.5f, 16.5f), new PointF(2.5f, 16.5f) });
                            body.CloseFigure();
                            g.DrawPath(pen, body);
                        }
                        g.DrawLine(pen, 10f, 8f, 10f, 12f);
                        g.FillEllipse(brush, 9.1f, 13.4f, 1.8f, 1.8f);
                        break;
                }
            }
            g.Restore(state);
        }

        /// <summary>The icon as a picture, for places that need one (menu entries).</summary>
        public static Bitmap Render(IconKind icon, int size, Color color)
        {
            var bitmap = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(bitmap))
            {
                Paint(g, icon, new RectangleF(0, 0, size, size), color);
            }
            return bitmap;
        }

        private static void RoundRect(Graphics g, Pen pen, RectangleF bounds, float radius)
        {
            using (var path = Draw.RoundedRect(bounds, radius)) g.DrawPath(pen, path);
        }

        private static void Corner(Graphics g, Pen pen, float x, float y, int dx, int dy)
        {
            g.DrawLines(pen, new[] { new PointF(x + 4f * dx, y), new PointF(x, y), new PointF(x, y + 4f * dy) });
        }

        private static void Slider(Graphics g, Pen pen, Brush brush, float x, float knobY)
        {
            g.DrawLine(pen, x, 3.5f, x, 16.5f);
            g.FillEllipse(brush, x - 2.2f, knobY - 2.2f, 4.4f, 4.4f);
        }
    }
}
