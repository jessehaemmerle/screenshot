using System;
using System.Drawing;

namespace Screenshot.Core
{
    public enum ThemeKind { Light, Dark, HighContrast }

    public static class ThemeChoice
    {
        /// <param name="appsUseLightTheme">The Windows "app mode" setting (1 = light, 0 = dark), or null if absent.</param>
        /// <param name="highContrast">Whether a Windows contrast theme is active; it always wins.</param>
        public static ThemeKind From(int? appsUseLightTheme, bool highContrast)
        {
            if (highContrast) return ThemeKind.HighContrast;
            return appsUseLightTheme.HasValue && appsUseLightTheme.Value == 0 ? ThemeKind.Dark : ThemeKind.Light;
        }
    }

    public static class Contrast
    {
        /// <summary>The WCAG contrast ratio of two opaque colours, from 1 (none) to 21 (black on white).</summary>
        public static double Ratio(Color a, Color b)
        {
            double first = Luminance(a), second = Luminance(b);
            return (Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05);
        }

        /// <summary>The colour <paramref name="amount"/> (0..1) of the way from background to foreground.</summary>
        public static Color Blend(Color background, Color foreground, double amount)
        {
            amount = Math.Max(0, Math.Min(1, amount));
            return Color.FromArgb(
                Mix(background.R, foreground.R, amount),
                Mix(background.G, foreground.G, amount),
                Mix(background.B, foreground.B, amount));
        }

        private static int Mix(int from, int to, double amount)
        {
            return (int)Math.Round(from + (to - from) * amount, MidpointRounding.AwayFromZero);
        }

        private static double Luminance(Color color)
        {
            return 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);
        }

        private static double Linear(int channel)
        {
            double value = channel / 255.0;
            return value <= 0.03928 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }
    }

    /// <summary>The colours of one theme. The values follow the Windows 11 look; tests check their readability.</summary>
    public sealed class Palette
    {
        public static readonly Palette Light = new Palette
        {
            IsDark = false,
            Window = Rgb(0xF3F3F3),
            Surface = Rgb(0xFFFFFF),
            Canvas = Rgb(0xE4E4E4),
            Border = Rgb(0xDCDCDC),
            ControlFill = Rgb(0xFBFBFB),
            ControlHover = Rgb(0xF0F0F0),
            ControlPressed = Rgb(0xE8E8E8),
            ControlBorder = Rgb(0x868686),
            Text = Rgb(0x1B1B1B),
            TextMuted = Rgb(0x5C5C5C),
            Accent = Rgb(0x0067C0),
            AccentHover = Rgb(0x1A76C6),
            AccentPressed = Rgb(0x005A9E),
            OnAccent = Rgb(0xFFFFFF),
            Success = Rgb(0x0F7B0F),
            Danger = Rgb(0xC42B1C),
        };

        public static readonly Palette Dark = new Palette
        {
            IsDark = true,
            Window = Rgb(0x202020),
            Surface = Rgb(0x2B2B2B),
            Canvas = Rgb(0x161616),
            Border = Rgb(0x3F3F3F),
            ControlFill = Rgb(0x343434),
            ControlHover = Rgb(0x3D3D3D),
            ControlPressed = Rgb(0x2E2E2E),
            ControlBorder = Rgb(0x808080),
            Text = Rgb(0xFFFFFF),
            TextMuted = Rgb(0xC8C8C8),
            Accent = Rgb(0x60CDFF),
            AccentHover = Rgb(0x56BDEB),
            AccentPressed = Rgb(0x4CA8D1),
            OnAccent = Rgb(0x000000),
            Success = Rgb(0x6CCB5F),
            Danger = Rgb(0xFF99A4),
        };

        public bool IsDark { get; set; }

        /// <summary>Background of a window.</summary>
        public Color Window { get; set; }

        /// <summary>Background of cards, bars and menus lying on the window.</summary>
        public Color Surface { get; set; }

        /// <summary>Backdrop behind the screenshot in the preview.</summary>
        public Color Canvas { get; set; }

        /// <summary>Hairlines: card outlines, dividers, button outlines.</summary>
        public Color Border { get; set; }

        public Color ControlFill { get; set; }

        public Color ControlHover { get; set; }

        public Color ControlPressed { get; set; }

        /// <summary>Outline of input fields and switches; strong enough to find them by.</summary>
        public Color ControlBorder { get; set; }

        public Color Text { get; set; }

        public Color TextMuted { get; set; }

        public Color Accent { get; set; }

        public Color AccentHover { get; set; }

        public Color AccentPressed { get; set; }

        /// <summary>Text and icons on top of the accent colour.</summary>
        public Color OnAccent { get; set; }

        public Color Success { get; set; }

        public Color Danger { get; set; }

        private static Color Rgb(int value)
        {
            return Color.FromArgb((value >> 16) & 0xFF, (value >> 8) & 0xFF, value & 0xFF);
        }
    }

    public static class PathText
    {
        private const string Ellipsis = "…";

        /// <summary>
        /// Shortens a folder path for display: the drive or server and the last folders stay,
        /// the middle becomes "…". The result is never longer than <paramref name="maxLength"/>.
        /// </summary>
        public static string Shorten(string path, int maxLength)
        {
            if (path == null) return "";
            if (path.Length <= maxLength || maxLength < 2) return path;

            string trimmed = path.TrimEnd('\\');
            int rootLength = RootLength(trimmed);
            string root = trimmed.Substring(0, rootLength);
            string[] folders = trimmed.Substring(rootLength).Split('\\');

            string best = "";
            string tail = "";
            for (int i = folders.Length - 1; i >= 1; i--)
            {
                tail = "\\" + folders[i] + tail;
                string candidate = root + Ellipsis + tail;
                if (candidate.Length > maxLength) break;
                best = candidate;
            }
            if (best.Length > 0) return best;

            return Ellipsis + path.Substring(path.Length - (maxLength - 1));
        }

        /// <summary>Length of "C:\" or "\\server\" at the start of the path (0 if neither).</summary>
        private static int RootLength(string path)
        {
            if (path.StartsWith(@"\\", StringComparison.Ordinal))
            {
                int end = path.IndexOf('\\', 2);
                return end < 0 ? 0 : end + 1;
            }
            return path.Length >= 3 && path[1] == ':' && path[2] == '\\' ? 3 : 0;
        }
    }
}
