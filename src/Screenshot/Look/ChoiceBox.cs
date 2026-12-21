using System;
using System.Drawing;
using System.Windows.Forms;
using Screenshot.Core;

namespace Screenshot.Look
{
    /// <summary>
    /// A drop-down list for a handful of choices, drawn in the program's own style (the
    /// standard Windows one cannot follow the dark theme). Space or a click opens the list,
    /// the arrow keys step through it directly.
    /// </summary>
    internal sealed class ChoiceBox : Control
    {
        private readonly Palette _palette;
        private readonly float _scale;
        private readonly string[] _items;
        private readonly ContextMenuStrip _menu = new ContextMenuStrip();
        private int _selectedIndex;
        private bool _hover;

        public ChoiceBox(Palette palette, float scale, Font font, string accessibleName, string[] items, int selectedIndex, int width)
        {
            _palette = palette;
            _scale = scale;
            _items = items;
            _selectedIndex = Math.Max(0, Math.Min(items.Length - 1, selectedIndex));

            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Font = font;
            TabStop = true;
            AccessibleName = accessibleName;
            AccessibleRole = AccessibleRole.ComboBox;
            Size = new Size(width + 2 * Ring, Math.Max(Px(32), font.Height + Px(14)) + 2 * Ring);

            for (int i = 0; i < items.Length; i++)
            {
                int index = i;
                _menu.Items.Add(new ToolStripMenuItem(items[i], null, (s, e) => SelectedIndex = index));
            }
            MenuStyle.Apply(_menu, palette, scale, font);
        }

        public event EventHandler? SelectedIndexChanged;

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                int index = Math.Max(0, Math.Min(_items.Length - 1, value));
                if (index == _selectedIndex) return;
                _selectedIndex = index;
                Invalidate();
                var handler = SelectedIndexChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            return key == Keys.Up || key == Keys.Down || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Down && e.Alt || e.KeyCode == Keys.Space || e.KeyCode == Keys.F4) OpenList();
            else if (e.KeyCode == Keys.Down) SelectedIndex = _selectedIndex + 1;
            else if (e.KeyCode == Keys.Up) SelectedIndex = _selectedIndex - 1;
            else return;
            e.Handled = true;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (e.Button == MouseButtons.Left) OpenList();
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }

        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }

        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);

            var body = Rectangle.Inflate(ClientRectangle, -Ring, -Ring);
            Draw.Rounded(g, body, 5 * _scale, _hover ? _palette.ControlHover : _palette.ControlFill, _palette.ControlBorder);
            if (Focused && ShowFocusCues) Draw.FocusRing(g, ClientRectangle, 7 * _scale, _palette.Text, Math.Max(2f, 2 * _scale));

            int chevron = Px(14);
            var text = new Rectangle(body.Left + Px(11), body.Top, body.Width - Px(11) - chevron - Px(14), body.Height);
            Draw.Text(g, _items[_selectedIndex], Font, _palette.Text, text, Draw.Plain | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            Icons.Paint(g, IconKind.ChevronDown, new RectangleF(body.Right - chevron - Px(9), body.Top + (body.Height - chevron) / 2f, chevron, chevron), _palette.TextMuted);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _menu.Dispose();
            base.Dispose(disposing);
        }

        private void OpenList()
        {
            // As wide as the field, with every entry spanning the list so the hover highlight does too.
            int listWidth = Width - 2 * Ring;
            for (int i = 0; i < _menu.Items.Count; i++)
            {
                var item = (ToolStripMenuItem)_menu.Items[i];
                item.Checked = i == _selectedIndex;
                item.AutoSize = true;
                int height = item.GetPreferredSize(Size.Empty).Height;
                item.AutoSize = false;
                item.Size = new Size(Math.Max(item.Width, listWidth - _menu.Padding.Horizontal), height);
            }
            _menu.MinimumSize = new Size(listWidth, 0);
            _menu.Show(this, new Point(Ring, Height - Ring + Px(2)));
        }

        private int Ring { get { return Px(3); } }

        private int Px(float value) { return (int)Math.Round(value * _scale); }
    }
}
