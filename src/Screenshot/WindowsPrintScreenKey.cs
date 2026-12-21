using System;
using System.Diagnostics;
using System.Windows.Forms;
using Microsoft.Win32;
using Screenshot.Core;

namespace Screenshot
{
    /// <summary>The Windows option that lets the Print Screen key open the Snipping Tool.</summary>
    internal static class WindowsPrintScreenKey
    {
        /// <summary>True if Windows most likely keeps the Print Screen key for its own Snipping Tool.</summary>
        public static bool ReservedBySnippingTool
        {
            get
            {
                int? setting = null;
                try
                {
                    using (var key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Keyboard", writable: false))
                    {
                        object? value = key == null ? null : key.GetValue("PrintScreenKeyForSnippingEnabled");
                        if (value is int) setting = (int)value;
                    }
                }
                catch (Exception e) when (e is System.Security.SecurityException || e is UnauthorizedAccessException || e is System.IO.IOException)
                {
                }
                return PrintScreenConflict.IsLikely(setting, Environment.OSVersion.Version.Build);
            }
        }

        /// <summary>Opens Windows Settings > Accessibility > Keyboard, where the option can be switched off.</summary>
        public static void OpenWindowsSetting(IWin32Window? owner)
        {
            try
            {
                // A fixed address of the Windows settings app; nothing user-supplied is started here.
                using (Process.Start(new ProcessStartInfo("ms-settings:easeofaccess-keyboard") { UseShellExecute = true })) { }
            }
            catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is InvalidOperationException)
            {
                OutputActions.ShowError(owner, L.T(
                    "Die Windows-Einstellungen konnten nicht geöffnet werden. Die Option steht unter Einstellungen > Barrierefreiheit > Tastatur.",
                    "Windows Settings could not be opened. You find the option under Settings > Accessibility > Keyboard."));
            }
        }
    }
}
