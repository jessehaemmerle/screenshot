using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Screenshot.Core;

namespace Screenshot.Look
{
    /// <summary>
    /// A rounded panel holding setting rows: a title (and optional description) on the left,
    /// one control on the right, hairlines in between. The card positions everything itself,
    /// so it looks the same wherever it runs.
    /// </summary>
    internal sealed class Card : Control
    {
        private sealed class Row
        {
            public string Title = "";
            public string? Description;
            public Control? Control;
            public bool IsNote;          // a paragraph of small text across the whole width
            public bool IsWide;          // a control across the whole width
            public bool JoinsPrevious;   // no hairline above
            public Color? Color;
            public IconKind? Icon;
            public int Indent;
            public int Top, Height;
        }

        private readonly List<Row> _rows = new List<Row>();
        private readonly Palette _palette;
        private readonly float _scale;
        private readonly Font _smallFont;

        public Card(Palette palette, float scale, Font font, Font smallFont, int width)
        {
            _palette = palette;
            _scale = scale;
            _smallFont = smallFont;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            Font = font;
            BackColor = palette.Surface;   // what the controls inside paint behind their rounded corners
            ForeColor = palette.Text;
            Width = width;
            Margin = Padding.Empty;
        }

        /// <summary>Adds "title … control" and returns the row's index.</summary>
        public int AddRow(string title, string? description, Control? control, IconKind? icon = null)
        {
            if (control != null)
            {
                if (control.AccessibleName == null) control.AccessibleName = title;
                Controls.Add(control);
            }
            _rows.Add(new Row { Title = title, Description = description, Control = control, Icon = icon });
            Arrange();
            return _rows.Count - 1;
        }

        /// <summary>Adds a paragraph of small text and returns the row's index.</summary>
        public int AddNote(string text, bool joinsPrevious = false)
        {
            _rows.Add(new Row { Title = text, IsNote = true, JoinsPrevious = joinsPrevious });
            Arrange();
            return _rows.Count - 1;
        }

        /// <summary>Adds a control that spans the card's width (for example a link).</summary>
        public void AddWide(Control control, bool joinsPrevious = false, bool alignWithIconText = false)
        {
            Controls.Add(control);
            _rows.Add(new Row { Control = control, IsWide = true, JoinsPrevious = joinsPrevious, Indent = alignWithIconText ? Px(32) : 0 });
            Arrange();
        }

        public void SetText(int row, string title, string? description = null, Color? color = null)
        {
            _rows[row].Title = title;
            _rows[row].Description = description;
            _rows[row].Color = color;
            Arrange();
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);

            // Clicking a row's text acts on its control, like clicking the label of a check box.
            foreach (var row in _rows)
            {
                if (row.Control == null || row.IsWide || e.Y < row.Top || e.Y >= row.Top + row.Height) continue;
                var toggle = row.Control as CheckBox;
                if (toggle != null) toggle.Checked = !toggle.Checked;
                else row.Control.Focus();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent == null ? _palette.Window : Parent.BackColor);
            Draw.Rounded(g, ClientRectangle, 7 * _scale, _palette.Surface, _palette.Border);

            for (int i = 0; i < _rows.Count; i++)
            {
                var row = _rows[i];
                if (i > 0 && !row.JoinsPrevious)
                {
                    using (var pen = new Pen(_palette.Border)) g.DrawLine(pen, 1, row.Top, Width - 2, row.Top);
                }
                if (row.IsWide) continue;

                int left = PadX;
                int width = TextWidth(row);
                if (row.Icon.HasValue)
                {
                    int size = Px(20);
                    Icons.Paint(g, row.Icon.Value, new RectangleF(left, row.Top + (row.Height - size) / 2f, size, size), row.Color ?? _palette.Text);
                    left += size + Px(12);
                }

                var wrap = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak;
                if (row.IsNote)
                {
                    Draw.Text(g, row.Title, _smallFont, row.Color ?? _palette.TextMuted,
                        new Rectangle(left, row.Top + (row.JoinsPrevious ? 0 : PadY), width, row.Height), wrap);
                    continue;
                }

                int titleHeight = Draw.MeasureWrapped(row.Title, Font, width).Height;
                int descriptionHeight = row.Description == null ? 0 : Draw.MeasureWrapped(row.Description, _smallFont, width).Height + Px(2);
                int top = row.Top + (row.Height - titleHeight - descriptionHeight) / 2;
                Draw.Text(g, row.Title, Font, row.Color ?? _palette.Text, new Rectangle(left, top, width, titleHeight), wrap);
                if (row.Description != null)
                {
                    Draw.Text(g, row.Description, _smallFont, _palette.TextMuted,
                        new Rectangle(left, top + titleHeight + Px(2), width, descriptionHeight), wrap);
                }
            }
        }

        private int PadX { get { return Px(16); } }

        private int PadY { get { return Px(7); } }

        private int TextWidth(Row row)
        {
            int width = Width - 2 * PadX;
            if (row.Icon.HasValue) width -= Px(32);
            if (row.Control != null && !row.IsWide) width -= row.Control.Width + Px(14);
            return Math.Max(Px(40), width);
        }

        private void Arrange()
        {
            int y = 0;
            foreach (var row in _rows)
            {
                row.Top = y;
                if (row.IsWide)
                {
                    var control = row.Control!;
                    row.Height = control.Height + (row.JoinsPrevious ? PadY : 2 * PadY);
                    control.Location = new Point(PadX + row.Indent, y + (row.JoinsPrevious ? 0 : PadY));
                }
                else if (row.IsNote)
                {
                    int textHeight = Draw.MeasureWrapped(row.Title, _smallFont, TextWidth(row)).Height;
                    row.Height = textHeight + (row.JoinsPrevious ? PadY : 2 * PadY);
                }
                else
                {
                    int width = TextWidth(row);
                    int textHeight = Draw.MeasureWrapped(row.Title, Font, width).Height;
                    if (row.Description != null) textHeight += Draw.MeasureWrapped(row.Description, _smallFont, width).Height + Px(2);
                    int controlHeight = row.Control == null ? 0 : row.Control.Height + Px(4);
                    row.Height = Math.Max(Px(40), Math.Max(textHeight + 2 * PadY, controlHeight));
                    if (row.Control != null)
                    {
                        row.Control.Location = new Point(Width - PadX - row.Control.Width, y + (row.Height - row.Control.Height) / 2);
                    }
                }
                y += row.Height;
            }
            Height = Math.Max(Px(8), y);
        }

        private int Px(float value) { return (int)Math.Round(value * _scale); }
    }
}
