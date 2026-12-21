using System;
using System.Collections.Generic;
using System.Text;

namespace Screenshot.Core
{
    /// <summary>Values match the MOD_* constants of the Win32 RegisterHotKey function.</summary>
    [Flags]
    public enum HotkeyModifiers
    {
        None = 0,
        Alt = 1,
        Control = 2,
        Shift = 4,
        Win = 8,
    }

    /// <summary>A global keyboard shortcut: modifier keys plus one Windows virtual-key code.</summary>
    public struct Hotkey : IEquatable<Hotkey>
    {
        public static readonly Hotkey None = new Hotkey(HotkeyModifiers.None, 0);

        private const int VkPause = 0x13;
        private const int VkPrintScreen = 0x2C;
        private const int VkScrollLock = 0x91;
        private const int VkF1 = 0x70;
        private const int VkF4 = 0x73;
        private const int VkF13 = 0x7C;
        private const int VkF24 = 0x87;

        private struct KeyName
        {
            public KeyName(int virtualKey, string name, string germanName, string? englishName = null)
            {
                VirtualKey = virtualKey;
                Name = name;
                GermanName = germanName;
                EnglishName = englishName ?? name;
            }

            public readonly int VirtualKey;
            public readonly string Name;          // spelling in the settings file
            public readonly string GermanName;    // as printed on a German keyboard
            public readonly string EnglishName;   // as shown in the English interface
        }

        private static readonly KeyName[] Keys = BuildKeys();

        public Hotkey(HotkeyModifiers modifiers, int virtualKey)
        {
            Modifiers = modifiers;
            VirtualKey = virtualKey;
        }

        public HotkeyModifiers Modifiers { get; }

        public int VirtualKey { get; }

        public bool IsEmpty { get { return VirtualKey == 0; } }

        /// <summary>
        /// A registered hotkey is taken away from every other program, so only
        /// combinations nobody types by accident or relies on elsewhere are valid.
        /// </summary>
        public bool IsValid
        {
            get
            {
                if (!IsSupportedKey(VirtualKey)) return false;
                if (((int)Modifiers & ~0xF) != 0) return false;

                bool standsAlone = VirtualKey == VkPrintScreen || VirtualKey == VkPause
                    || VirtualKey == VkScrollLock || (VirtualKey >= VkF13 && VirtualKey <= VkF24);
                if (standsAlone) return true;

                // Alt+F4 closes windows, with or without further modifiers.
                if (VirtualKey == VkF4 && (Modifiers & HotkeyModifiers.Alt) != 0) return false;

                bool hasStrongModifier = (Modifiers & (HotkeyModifiers.Control | HotkeyModifiers.Alt | HotkeyModifiers.Win)) != 0;
                if (!hasStrongModifier) return false;

                bool isCharacter = (VirtualKey >= '0' && VirtualKey <= '9') || (VirtualKey >= 'A' && VirtualKey <= 'Z');
                if (isCharacter) return CountModifiers(Modifiers) >= 2;   // Ctrl+C, Alt+S, ... stay free

                return true;
            }
        }

        /// <summary>Reads the text form written by <see cref="ToString"/> (e.g. "Ctrl+Alt+PrintScreen").</summary>
        public static bool TryParse(string? text, out Hotkey hotkey)
        {
            hotkey = None;
            if (text == null || text.Length > 64) return false;

            var modifiers = HotkeyModifiers.None;
            int virtualKey = 0;
            foreach (var rawPart in text.Split('+'))
            {
                var part = rawPart.Trim();
                if (part.Length == 0) return false;

                if (Is(part, "Ctrl")) modifiers |= HotkeyModifiers.Control;
                else if (Is(part, "Alt")) modifiers |= HotkeyModifiers.Alt;
                else if (Is(part, "Shift")) modifiers |= HotkeyModifiers.Shift;
                else if (Is(part, "Win")) modifiers |= HotkeyModifiers.Win;
                else
                {
                    int key = FindKey(part);
                    if (key == 0 || virtualKey != 0) return false;
                    virtualKey = key;
                }
            }

            if (virtualKey == 0) return false;
            hotkey = new Hotkey(modifiers, virtualKey);
            return true;
        }

        /// <summary>Language-neutral text form used in the settings file.</summary>
        public override string ToString() { return Format(null); }

        /// <summary>Text for the user interface, with the key names printed on a German keyboard if requested.</summary>
        public string ToDisplayString(bool german) { return Format(german); }

        public bool Equals(Hotkey other) { return Modifiers == other.Modifiers && VirtualKey == other.VirtualKey; }

        public override bool Equals(object? obj) { return obj is Hotkey && Equals((Hotkey)obj); }

        public override int GetHashCode() { return ((int)Modifiers << 16) ^ VirtualKey; }

        public static bool operator ==(Hotkey left, Hotkey right) { return left.Equals(right); }

        public static bool operator !=(Hotkey left, Hotkey right) { return !left.Equals(right); }

        public static bool IsSupportedKey(int virtualKey)
        {
            foreach (var key in Keys)
            {
                if (key.VirtualKey == virtualKey) return true;
            }
            return false;
        }

        /// <param name="display">null: spelling of the settings file; true: German key names; false: English ones.</param>
        private string Format(bool? display)
        {
            if (IsEmpty) return "";

            bool german = display == true;
            var text = new StringBuilder();
            if ((Modifiers & HotkeyModifiers.Control) != 0) text.Append(german ? "Strg+" : "Ctrl+");
            if ((Modifiers & HotkeyModifiers.Alt) != 0) text.Append("Alt+");
            if ((Modifiers & HotkeyModifiers.Shift) != 0) text.Append(german ? "Umschalt+" : "Shift+");
            if ((Modifiers & HotkeyModifiers.Win) != 0) text.Append("Win+");

            foreach (var key in Keys)
            {
                if (key.VirtualKey != VirtualKey) continue;
                return text.Append(display == null ? key.Name : german ? key.GermanName : key.EnglishName).ToString();
            }
            return text.Append("0x").Append(VirtualKey.ToString("X2")).ToString();
        }

        private static bool Is(string part, string name)
        {
            return string.Equals(part, name, StringComparison.OrdinalIgnoreCase);
        }

        private static int FindKey(string name)
        {
            foreach (var key in Keys)
            {
                if (Is(name, key.Name)) return key.VirtualKey;
            }
            return 0;
        }

        private static int CountModifiers(HotkeyModifiers modifiers)
        {
            int count = 0;
            for (int bits = (int)modifiers & 0xF; bits != 0; bits >>= 1) count += bits & 1;
            return count;
        }

        private static KeyName[] BuildKeys()
        {
            var keys = new List<KeyName>
            {
                new KeyName(VkPrintScreen, "PrintScreen", "Druck", "Print Screen"),
                new KeyName(VkPause, "Pause", "Pause"),
                new KeyName(VkScrollLock, "ScrollLock", "Rollen", "Scroll Lock"),
                new KeyName(0x2D, "Insert", "Einfg"),
                new KeyName(0x24, "Home", "Pos1"),
                new KeyName(0x23, "End", "Ende"),
                new KeyName(0x21, "PageUp", "Bild-auf", "Page Up"),
                new KeyName(0x22, "PageDown", "Bild-ab", "Page Down"),
            };
            for (int i = 0; i < 24; i++)
            {
                string name = "F" + (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
                keys.Add(new KeyName(VkF1 + i, name, name));
            }
            for (char c = 'A'; c <= 'Z'; c++) keys.Add(new KeyName(c, c.ToString(), c.ToString()));
            for (char c = '0'; c <= '9'; c++) keys.Add(new KeyName(c, c.ToString(), c.ToString()));
            return keys.ToArray();
        }
    }
}
