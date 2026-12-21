using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Screenshot.Core;

namespace Screenshot
{
    /// <summary>
    /// Registers global hotkeys through the documented Windows hotkey service.
    /// Windows only reports the registered combinations; the program never sees
    /// any other keystroke (no keyboard hook).
    /// </summary>
    internal sealed class HotkeyManager : NativeWindow, IDisposable
    {
        private static readonly IntPtr MessageOnlyParent = new IntPtr(-3);
        private readonly HashSet<int> _registered = new HashSet<int>();

        public HotkeyManager()
        {
            CreateHandle(new CreateParams { Parent = MessageOnlyParent });
        }

        public event Action<int>? Pressed;

        /// <summary>Replaces the hotkey with the given id. Returns false if another program already owns it.</summary>
        public bool Register(int id, Hotkey hotkey)
        {
            Unregister(id);
            if (hotkey.IsEmpty) return true;
            if (!hotkey.IsValid) return false;

            uint modifiers = (uint)hotkey.Modifiers | NativeMethods.MOD_NOREPEAT;
            if (!NativeMethods.RegisterHotKey(Handle, id, modifiers, (uint)hotkey.VirtualKey)) return false;

            _registered.Add(id);
            return true;
        }

        public void Unregister(int id)
        {
            if (_registered.Remove(id)) NativeMethods.UnregisterHotKey(Handle, id);
        }

        public void Dispose()
        {
            if (Handle == IntPtr.Zero) return;
            foreach (int id in new List<int>(_registered)) Unregister(id);
            DestroyHandle();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_HOTKEY)
            {
                var handler = Pressed;
                if (handler != null) handler(m.WParam.ToInt32());
                return;
            }
            base.WndProc(ref m);
        }
    }
}
