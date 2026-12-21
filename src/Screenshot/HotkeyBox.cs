using System;
using System.Drawing;
using System.Windows.Forms;
using Screenshot.Core;
using Screenshot.Look;

namespace Screenshot
{
    /// <summary>A field that shows a hotkey as key caps; click it and press the wanted combination to change it.</summary>
    internal sealed class HotkeyBox : Control
    {
        private readonly Palette _palette;
        private readonly float _scale;
        private readonly Font _keyFont;
        private Hotkey _value;
        private bool _hover;

        public HotkeyBox(Palette palette, float scale, Font font, Font keyFont, Hotkey value, int width)
        {
            _palette = palette;
            _scale = scale;
            _keyFont = keyFont;
            _value = value;

            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Font = font;
            TabStop = true;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.HotkeyField;
            Size = new Size(width + 2 * Ring, Math.Max(Px(30), keyFont.Height + Px(13)) + 2 * Ring);
            UpdateAccessibleValue();
        }

        /// <summary>Raised when a pressed combination was refused; the argument is its display text.</summary>
        public event Action<string>? Rejected;

        public event EventHandler? ValueChanged;

        public Hotkey Value
        {
            get { return _value; }
            set
            {
                _value = value;
                UpdateAccessibleValue();
                Invalidate();
                var handler = ValueChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        /// <summary>Tries to take over a combination; refuses the ones that would get in the user's way.</summary>
        public bool Offer(Hotkey hotkey)
        {
            if (!hotkey.IsValid)
            {
                var handler = Rejected;
                if (handler != null) handler(hotkey.ToDisplayString(L.German));
                return false;
            }
            Value = hotkey;
            return true;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            bool plain = (keyData & Keys.Modifiers) == Keys.None;

            // Leave the keys alone that are needed to get around in the dialog.
            if (key == Keys.Tab || (plain && (key == Keys.Escape || key == Keys.Enter))) return base.ProcessCmdKey(ref msg, keyData);

            if (plain && (key == Keys.Delete || key == Keys.Back))
            {
                Value = Hotkey.None;
                return true;
            }

            if (key != Keys.ControlKey && key != Keys.ShiftKey && key != Keys.Menu && key != Keys.LWin && key != Keys.RWin && key != Keys.None)
            {
                Offer(new Hotkey(ModifiersOf(keyData & Keys.Modifiers), (int)key));
            }
            return true;   // nothing typed into this field does anything else
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            // Windows reports the Print Screen key only when it is released.
            if (e.KeyCode == Keys.PrintScreen)
            {
                Offer(new Hotkey(ModifiersOf(e.Modifiers), (int)Keys.PrintScreen));
                e.Handled = true;
            }
            base.OnKeyUp(e);
        }

        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); Focus(); }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }

        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }

        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);

            var body = Rectangle.Inflate(ClientRectangle, -Ring, -Ring);
            if (Focused)
            {
                // "armed": the next key combination pressed is taken
                Draw.Rounded(g, body, 5 * _scale, _palette.ControlFill, _palette.Accent, Math.Max(2f, 2 * _scale));
            }
            else
            {
                Draw.Rounded(g, body, 5 * _scale, _hover ? _palette.ControlHover : _palette.ControlFill, _palette.ControlBorder);
            }

            if (_value.IsEmpty)
            {
                string text = Focused ? L.T("Tasten drücken …", "Press keys …") : L.T("Kein Tastenkürzel", "No hotkey");
                Draw.Text(g, text, Font, _palette.TextMuted, body, Draw.Plain | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            var keys = Draw.Keys(_value.ToDisplayString(L.German));
            var size = Draw.MeasureKeys(keys, _keyFont, _scale);
            Draw.KeyCaps(g, keys, _keyFont, new Point(body.Left + (body.Width - size.Width) / 2, body.Top + (body.Height - size.Height) / 2), _palette, _scale);
        }

        private void UpdateAccessibleValue()
        {
            AccessibleDescription = _value.IsEmpty ? L.T("Kein Tastenkürzel", "No hotkey") : _value.ToDisplayString(L.German);
        }

        private static HotkeyModifiers ModifiersOf(Keys modifiers)
        {
            var result = HotkeyModifiers.None;
            if ((modifiers & Keys.Control) != 0) result |= HotkeyModifiers.Control;
            if ((modifiers & Keys.Alt) != 0) result |= HotkeyModifiers.Alt;
            if ((modifiers & Keys.Shift) != 0) result |= HotkeyModifiers.Shift;
            if (NativeMethods.GetKeyState(NativeMethods.VK_LWIN) < 0 || NativeMethods.GetKeyState(NativeMethods.VK_RWIN) < 0)
            {
                result |= HotkeyModifiers.Win;
            }
            return result;
        }

        private int Ring { get { return Px(3); } }

        private int Px(float value) { return (int)Math.Round(value * _scale); }
    }
}
