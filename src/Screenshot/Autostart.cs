using System;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Screenshot
{
    /// <summary>"Start with Windows" for the current user only (no administrator rights involved).</summary>
    internal static class Autostart
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "Screenshot";

        private static string Command { get { return "\"" + Application.ExecutablePath + "\""; } }

        public static bool IsEnabled
        {
            get
            {
                try
                {
                    using (var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: false))
                    {
                        var value = key == null ? null : key.GetValue(ValueName) as string;
                        return string.Equals(value, Command, StringComparison.OrdinalIgnoreCase);
                    }
                }
                catch (Exception e) when (e is System.Security.SecurityException || e is UnauthorizedAccessException || e is System.IO.IOException)
                {
                    return false;
                }
            }
        }

        public static void Set(bool enabled)
        {
            using (var key = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (key == null) return;
                if (enabled) key.SetValue(ValueName, Command, RegistryValueKind.String);
                else key.DeleteValue(ValueName, throwOnMissingValue: false);
            }
        }
    }
}
