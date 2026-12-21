using System;
using System.Drawing;
using System.Windows.Forms;
using Screenshot.Core;

namespace Screenshot
{
    /// <summary>A field that shows a hotkey; click it and press the wanted combination to change it.</summary>
    internal sealed class HotkeyBox : TextBox
    {
        private Hotkey _value;

        public HotkeyBox()
        {
            ReadOnly = true;
            ShortcutsEnabled = false;
            BackColor = SystemColors.Window;
            Cursor = Cursors.Hand;
            TextAlign = HorizontalAlignment.Center;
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
                Text = value.IsEmpty ? L.T("(kein Tastenkürzel)", "(no hotkey)") : value.ToDisplayString(L.German);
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
    }
}
