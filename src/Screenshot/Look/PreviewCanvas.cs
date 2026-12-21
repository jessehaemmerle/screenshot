using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Screenshot.Core;

namespace Screenshot.Look
{
    /// <summary>Shows the screenshot like a print lying on a table: centred, with a thin edge and a soft shadow.</summary>
    internal sealed class PreviewCanvas : Control
    {
        private readonly Palette _palette;
        private readonly float _scale;
        private readonly Image _image;   // owned by the window

        public PreviewCanvas(Palette palette, float scale, Image image)
        {
            _palette = palette;
            _scale = scale;
            _image = image;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            BackColor = palette.Canvas;
            TabStop = false;
        }

        /// <summary>Free space kept around the picture.</summary>
        public int Inset { get { return (int)Math.Round(22 * _scale); } }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(_palette.Canvas);

            int availableWidth = Math.Max(1, Width - 2 * Inset), availableHeight = Math.Max(1, Height - 2 * Inset);
            double zoom = Math.Min(1.0, Math.Min((double)availableWidth / _image.Width, (double)availableHeight / _image.Height));
            int width = Math.Max(1, (int)Math.Round(_image.Width * zoom)), height = Math.Max(1, (int)Math.Round(_image.Height * zoom));
            var target = new Rectangle((Width - width) / 2, (Height - height) / 2, width, height);

            // a small picture gets a small shadow, or the shadow would be bigger than the picture
            int shadow = Math.Max((int)Math.Round(3 * _scale), Math.Min((int)Math.Round(14 * _scale), Math.Min(width, height) / 5));
            Draw.Shadow(g, target, shadow, Math.Max(1, shadow / 4), (_palette.IsDark ? 110 : 60) * shadow / (int)Math.Round(14 * _scale));

            if (zoom >= 1.0)
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor;   // exact pixels at full size
                g.PixelOffsetMode = PixelOffsetMode.Half;
            }
            else
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            }
            using (var attributes = new System.Drawing.Imaging.ImageAttributes())
            {
                attributes.SetWrapMode(WrapMode.TileFlipXY);   // no pale fringe at the edges when shrinking
                g.DrawImage(_image, target, 0, 0, _image.Width, _image.Height, GraphicsUnit.Pixel, attributes);
            }

            g.PixelOffsetMode = PixelOffsetMode.Default;
            using (var pen = new Pen(Color.FromArgb(_palette.IsDark ? 90 : 60, _palette.IsDark ? Color.White : Color.Black)))
            {
                g.DrawRectangle(pen, target.X - 1, target.Y - 1, target.Width + 1, target.Height + 1);
            }
        }
    }
}
