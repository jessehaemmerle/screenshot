using System;
using System.Drawing;
using System.Windows.Forms;
using Screenshot.Core;

namespace Screenshot.Look
{
    /// <summary>Gives popup menus the same look as the rest of the program.</summary>
    internal static class MenuStyle
    {
        public static void Apply(ContextMenuStrip menu, Palette palette, float scale, Font font)
        {
            menu.Renderer = new Renderer(palette, scale);
            menu.Font = font;
            menu.BackColor = palette.Surface;
            menu.ForeColor = palette.Text;
            menu.ShowImageMargin = true;
            menu.ImageScalingSize = new Size(Px(18, scale), Px(18, scale));
            menu.Padding = new Padding(Px(2, scale), Px(5, scale), Px(2, scale), Px(5, scale));
            foreach (ToolStripItem item in menu.Items)
            {
                if (item is ToolStripMenuItem) item.Padding = new Padding(Px(2, scale), Px(5, scale), Px(8, scale), Px(5, scale));
            }

            menu.HandleCreated -= RoundCorners;
            menu.HandleCreated += RoundCorners;
        }

        /// <summary>Replaces a menu entry's icon, drawn in the palette's text colour.</summary>
        public static void SetIcon(ToolStripMenuItem item, IconKind icon, Palette palette, float scale)
        {
            var previous = item.Image;
            item.Image = Icons.Render(icon, Px(18, scale), palette.Text);
            if (previous != null) previous.Dispose();
        }

        private static void RoundCorners(object? sender, EventArgs e)
        {
            var menu = sender as Control;
            if (menu != null) Theme.RoundCorners(menu.Handle, small: true);
        }

        private static int Px(float value, float scale) { return (int)Math.Round(value * scale); }

        private sealed class Renderer : ToolStripProfessionalRenderer
        {
            private readonly Palette _palette;
            private readonly float _scale;

            public Renderer(Palette palette, float scale)
            {
                _palette = palette;
                _scale = scale;
                RoundedEdges = false;
            }

            protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
            {
                using (var brush = new SolidBrush(_palette.Surface)) e.Graphics.FillRectangle(brush, e.AffectedBounds);
            }

            protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
            {
                // no separate strip behind the icons
            }

            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
            {
                using (var pen = new Pen(_palette.Border))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
                }
            }

            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
            {
                if (!e.Item.Selected || !e.Item.Enabled) return;
                var bounds = new Rectangle(Px(4, _scale), 1, e.Item.Width - Px(8, _scale), e.Item.Height - 2);
                Draw.Rounded(e.Graphics, bounds, 4 * _scale, _palette.ControlHover);
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                // The shortcut ("Strg+Druck") is rendered through here too; keep it quieter than the label.
                bool isShortcut = !string.Equals(e.Text, e.Item.Text, StringComparison.Ordinal);
                e.TextColor = !e.Item.Enabled || isShortcut ? _palette.TextMuted : _palette.Text;
                base.OnRenderItemText(e);
            }

            protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
            {
                int y = e.Item.Height / 2;
                using (var pen = new Pen(_palette.Border))
                {
                    e.Graphics.DrawLine(pen, Px(10, _scale), y, e.Item.Width - Px(10, _scale), y);
                }
            }

            protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
            {
                var box = e.ImageRectangle;
                Icons.Paint(e.Graphics, IconKind.Check, new RectangleF(box.X, box.Y, box.Width, box.Height), _palette.Accent);
            }

            protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
            {
                e.ArrowColor = _palette.Text;
                base.OnRenderArrow(e);
            }
        }
    }
}
