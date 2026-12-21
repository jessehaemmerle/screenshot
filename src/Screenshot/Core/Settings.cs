using System;
using System.Text;

namespace Screenshot.Core
{
    /// <summary>What happens right after a screenshot was taken.</summary>
    public enum AfterCapture { ShowPreview, Copy, Save, Print }

    /// <summary>What "whole screen" means when several monitors are attached.</summary>
    public enum FullScreenMode { MonitorWithCursor, AllMonitors }

    /// <summary>
    /// User settings, stored as plain "Name=Value" lines. Reading never fails:
    /// whatever cannot be understood or is not safe to use falls back to its default.
    /// </summary>
    public sealed class Settings
    {
        /// <summary>Larger inputs are certainly not a settings file written by this program.</summary>
        public const int MaxTextLength = 64 * 1024;

        private const int VkPrintScreen = 0x2C;

        public Hotkey RegionHotkey { get; set; } = new Hotkey(HotkeyModifiers.None, VkPrintScreen);

        public Hotkey WindowHotkey { get; set; } = new Hotkey(HotkeyModifiers.Alt, VkPrintScreen);

        public Hotkey FullScreenHotkey { get; set; } = new Hotkey(HotkeyModifiers.Control, VkPrintScreen);

        /// <summary>Absolute folder for saved screenshots; empty means "Pictures\Screenshots".</summary>
        public string SaveFolder { get; set; } = "";

        public AfterCapture AfterCapture { get; set; } = AfterCapture.ShowPreview;

        public FullScreenMode FullScreenMode { get; set; } = FullScreenMode.MonitorWithCursor;

        public bool ClosePreviewAfterAction { get; set; } = true;

        public bool PrintWithoutDialog { get; set; }

        public bool WelcomeShown { get; set; }

        public static Settings Parse(string? text)
        {
            var settings = new Settings();
            if (text == null || text.Length > MaxTextLength) return settings;

            foreach (var rawLine in text.Split('\n'))
            {
                var line = rawLine.Trim();
                if (line.Length == 0 || line[0] == '#') continue;

                int separator = line.IndexOf('=');
                if (separator <= 0) continue;

                settings.Apply(line.Substring(0, separator).Trim(), line.Substring(separator + 1).Trim());
            }

            settings.Normalize();
            return settings;
        }

        public string Serialize()
        {
            var text = new StringBuilder();
            text.Append("# Screenshot settings\r\n");
            Append(text, "RegionHotkey", RegionHotkey.ToString());
            Append(text, "WindowHotkey", WindowHotkey.ToString());
            Append(text, "FullScreenHotkey", FullScreenHotkey.ToString());
            Append(text, "SaveFolder", SaveFolder);
            Append(text, "AfterCapture", AfterCapture.ToString());
            Append(text, "FullScreenMode", FullScreenMode.ToString());
            Append(text, "ClosePreviewAfterAction", ClosePreviewAfterAction ? "true" : "false");
            Append(text, "PrintWithoutDialog", PrintWithoutDialog ? "true" : "false");
            Append(text, "WelcomeShown", WelcomeShown ? "true" : "false");
            return text.ToString();
        }

        /// <summary>Brings the settings into a state that is safe to act on.</summary>
        public void Normalize()
        {
            var defaults = new Settings();
            if (!RegionHotkey.IsEmpty && !RegionHotkey.IsValid) RegionHotkey = defaults.RegionHotkey;
            if (!WindowHotkey.IsEmpty && !WindowHotkey.IsValid) WindowHotkey = defaults.WindowHotkey;
            if (!FullScreenHotkey.IsEmpty && !FullScreenHotkey.IsValid) FullScreenHotkey = defaults.FullScreenHotkey;

            // One key combination can only trigger one thing; the first use wins.
            if (!WindowHotkey.IsEmpty && WindowHotkey == RegionHotkey) WindowHotkey = Hotkey.None;
            if (!FullScreenHotkey.IsEmpty && (FullScreenHotkey == RegionHotkey || FullScreenHotkey == WindowHotkey))
            {
                FullScreenHotkey = Hotkey.None;
            }

            if (SaveFolder == null || (SaveFolder.Length > 0 && !PathRules.IsSafeFolder(SaveFolder))) SaveFolder = "";
            SaveFolder = SaveFolder.Replace('/', '\\');
            if (!Enum.IsDefined(typeof(AfterCapture), AfterCapture)) AfterCapture = defaults.AfterCapture;
            if (!Enum.IsDefined(typeof(FullScreenMode), FullScreenMode)) FullScreenMode = defaults.FullScreenMode;
        }

        public Settings Clone() { return (Settings)MemberwiseClone(); }

        private void Apply(string name, string value)
        {
            switch (name)
            {
                case "RegionHotkey": RegionHotkey = ParseHotkey(value, RegionHotkey); break;
                case "WindowHotkey": WindowHotkey = ParseHotkey(value, WindowHotkey); break;
                case "FullScreenHotkey": FullScreenHotkey = ParseHotkey(value, FullScreenHotkey); break;
                case "SaveFolder": SaveFolder = value; break;
                case "AfterCapture": AfterCapture = ParseChoice(value, AfterCapture); break;
                case "FullScreenMode": FullScreenMode = ParseChoice(value, FullScreenMode); break;
                case "ClosePreviewAfterAction": ClosePreviewAfterAction = ParseBool(value, ClosePreviewAfterAction); break;
                case "PrintWithoutDialog": PrintWithoutDialog = ParseBool(value, PrintWithoutDialog); break;
                case "WelcomeShown": WelcomeShown = ParseBool(value, WelcomeShown); break;
            }
        }

        private static Hotkey ParseHotkey(string value, Hotkey fallback)
        {
            if (value.Length == 0) return Hotkey.None;   // explicitly switched off
            Hotkey hotkey;
            return Hotkey.TryParse(value, out hotkey) && hotkey.IsValid ? hotkey : fallback;
        }

        private static T ParseChoice<T>(string value, T fallback) where T : struct
        {
            // Names only: Enum.TryParse would also accept arbitrary numbers.
            foreach (var name in Enum.GetNames(typeof(T)))
            {
                if (string.Equals(name, value, StringComparison.OrdinalIgnoreCase)) return (T)Enum.Parse(typeof(T), name);
            }
            return fallback;
        }

        private static bool ParseBool(string value, bool fallback)
        {
            if (string.Equals(value, "true", StringComparison.OrdinalIgnoreCase)) return true;
            if (string.Equals(value, "false", StringComparison.OrdinalIgnoreCase)) return false;
            return fallback;
        }

        private static void Append(StringBuilder text, string name, string value)
        {
            text.Append(name).Append('=').Append(value).Append("\r\n");
        }
    }
}
