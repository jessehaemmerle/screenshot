using System;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;
using Screenshot.Core;

namespace Screenshot.Look
{
    /// <summary>Picks the colours (light, dark or the user's contrast theme) and styles window frames to match.</summary>
    internal static class Theme
    {
        private const int DwmUseImmersiveDarkMode = 20;
        private const int DwmUseImmersiveDarkModeOld = 19;   // Windows 10 before version 2004
        private const int DwmWindowCornerPreference = 33;    // Windows 11
        private const int CornersRound = 2;
        private const int CornersRoundSmall = 3;

        /// <summary>The palette matching the current Windows settings.</summary>
        public static Palette Detect()
        {
            int? appsUseLightTheme = null;
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", writable: false))
                {
                    object? value = key == null ? null : key.GetValue("AppsUseLightTheme");
                    if (value is int) appsUseLightTheme = (int)value;
                }
            }
            catch (Exception e) when (e is System.Security.SecurityException || e is UnauthorizedAccessException || e is System.IO.IOException)
            {
            }

            switch (ThemeChoice.From(appsUseLightTheme, SystemInformation.HighContrast))
            {
                case ThemeKind.Dark: return Palette.Dark;
                case ThemeKind.HighContrast: return HighContrast();
                default: return Palette.Light;
            }
        }

        /// <summary>Gives a window the palette's colours and a title bar that matches.</summary>
        public static void StyleWindow(Form form, Palette palette)
        {
            form.BackColor = palette.Window;
            form.ForeColor = palette.Text;
            form.HandleCreated += (sender, e) => SetAttribute(form.Handle, DwmUseImmersiveDarkMode, DwmUseImmersiveDarkModeOld, palette.IsDark ? 1 : 0);
        }

        /// <summary>Asks Windows 11 to round the corners of a borderless window (ignored elsewhere).</summary>
        public static void RoundCorners(IntPtr window, bool small)
        {
            SetAttribute(window, DwmWindowCornerPreference, 0, small ? CornersRoundSmall : CornersRound);
        }

        /// <summary>Makes the scroll bars of a control dark in the dark theme (where Windows supports it).</summary>
        public static void StyleScrollBars(Control control, Palette palette)
        {
            if (!palette.IsDark || SystemInformation.HighContrast) return;
            try
            {
                NativeMethods.SetWindowTheme(control.Handle, "DarkMode_Explorer", null);
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
        }

        private static void SetAttribute(IntPtr window, int attribute, int fallbackAttribute, int value)
        {
            try
            {
                if (NativeMethods.DwmSetWindowAttribute(window, attribute, ref value, sizeof(int)) != 0 && fallbackAttribute != 0)
                {
                    NativeMethods.DwmSetWindowAttribute(window, fallbackAttribute, ref value, sizeof(int));
                }
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
        }

        /// <summary>With a Windows contrast theme active, use exactly the colours the user chose there.</summary>
        private static Palette HighContrast()
        {
            return new Palette
            {
                IsDark = SystemColors.Window.GetBrightness() < 0.5f,
                Window = SystemColors.Window,
                Surface = SystemColors.Window,
                Canvas = SystemColors.Window,
                Border = SystemColors.WindowText,
                ControlFill = SystemColors.Control,
                ControlHover = SystemColors.Control,
                ControlPressed = SystemColors.Control,
                ControlBorder = SystemColors.WindowText,
                Text = SystemColors.WindowText,
                TextMuted = SystemColors.WindowText,
                Accent = SystemColors.Highlight,
                AccentHover = SystemColors.Highlight,
                AccentPressed = SystemColors.Highlight,
                OnAccent = SystemColors.HighlightText,
                Success = SystemColors.WindowText,
                Danger = SystemColors.WindowText,
            };
        }
    }
}
